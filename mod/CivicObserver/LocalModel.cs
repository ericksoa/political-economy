using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace CivicObserver
{
    internal sealed class ModelAnswer
    {
        internal ModelAnswer[] Samples { get; set; }
        internal Choice Action;
        internal Ballot Vote;
        internal string Reason, Failure, Selection;
        internal long ElapsedMs, LoadMs;
        internal bool Scored { get; set; }
        internal System.Collections.Generic.Dictionary<string, double> Scores { get; set; }
        internal double? Confidence { get; set; }
        internal string Evidence
        {
            get
            {
                if (!Scored) return Reason;
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                var values = new StringBuilder("Scores");
                foreach (var pair in Scores)
                    values.Append("  ").Append(pair.Key).Append(" ").Append(pair.Value.ToString("0.000", culture));
                if (Confidence.HasValue) values.Append("  conf ").Append(Confidence.Value.ToString("0.000", culture));
                return values.ToString();
            }
        }
        internal int CountedTokens { get { return Math.Max(0, Input) + Math.Max(0, Output); } }
        internal int Input, Output;
        internal bool Valid { get { return Failure == null && (Action == Choice.Allow || Action == Choice.Defer); } }
    }

    // Called on a worker thread with a snapshot only. No access to Unity or simulation objects.
    internal static class LocalModel
    {
        internal const int DeadlineMs = 20000;
        private const string Endpoint = "http://127.0.0.1:11434/api/generate";
        private const string Schema = "{\"type\":\"object\",\"properties\":{\"reason\":{\"type\":\"string\",\"maxLength\":120}," +
            "\"choice\":{\"type\":\"string\",\"enum\":[\"allow\",\"defer\"]}}," +
            "\"required\":[\"reason\",\"choice\"],\"additionalProperties\":false}";

        internal enum Question
        {
            Shop, Poll, Elect, Allocate, Offer, Report, Post, Join, Match, Choose,
            LongOnly, ShortOnly, Compare, OriginalChoice, Bargain, Respond, Final, Forecast, Invest,
            Recovery, FastOnly, SaverOnly, RecoveryReverse, FastReverse, SaverReverse,
            FirmPrice, Demand, Restock, SmallRestock, BothStores, NorthOnly, SouthOnly, SwappedStores, FoodVote,
            Headcount, OneJob, PayThree, PayTwo, WageReply, WageResponse, WageFinal,
            WholesaleQuote, TakeQuote, CounterQuote, CounterAnswer, RenamedCounter, RenamedTake, RenamedQuote, RenamedAnswer, RefillOne, RefillTwo, StorageBill, BridgeLoan,
            BuyHere, SwapBuy, NorthAsSouth, SouthAsNorth, LoanGate, BorrowOrDecline, LoanAB, LoanBA,
            Coverage, CoverageAB, CoverageBA, MealABC, MealCBA
        }

        internal static string[] Options(Question q)
        {
            switch (q)
            {
                case Question.Shop: return new[] { "allow", "defer" };
                case Question.Poll:
                case Question.Report: return new[] { "restock", "reserve" };
                case Question.Elect: return new[] { "relief", "jobs" };
                case Question.Allocate: return new[] { "cash", "supplies" };
                case Question.Offer: return new[] { "accept", "decline" };
                case Question.Post: return new[] { "regular", "premium", "pause" };
                case Question.Join: return new[] { "join", "solo" };
                case Question.Match: return new[] { "match", "hold" };
                case Question.OriginalChoice: return new[] { "long", "short", "leave" };
                case Question.Compare: return new[] { "area", "local" };
                case Question.Choose: return new[] { "area", "local", "leave" };
                case Question.LongOnly: return new[] { "area", "leave" };
                case Question.ShortOnly: return new[] { "local", "leave" };
                case Question.Bargain: return new[] { "request", "settle" };
                case Question.Respond: return new[] { "raise", "stand" };
                case Question.Final: return new[] { "accept", "decline" };
                case Question.Invest: return new[] { "invest", "retain" };
                case Question.Forecast: return new[] { "strong", "weak" };
                case Question.Recovery: return new[] { "fast", "saver", "wait" };
                case Question.FastOnly: return new[] { "fast", "wait" };
                case Question.SaverOnly: return new[] { "saver", "wait" };
                case Question.RecoveryReverse: return new[] { "wait", "saver", "fast" };
                case Question.FastReverse: return new[] { "wait", "fast" };
                case Question.SaverReverse: return new[] { "wait", "saver" };
                case Question.Headcount: return new[] { "zero", "one", "two" };
                case Question.OneJob: return new[] { "zero", "one" };
                case Question.PayThree: return new[] { "low", "standard", "high" };
                case Question.PayTwo: return new[] { "low", "standard" };
                case Question.WageReply: return new[] { "accept", "counter", "leave" };
                case Question.WageResponse: return new[] { "match", "stand" };
                case Question.WholesaleQuote: return new[] { "three", "five", "seven" };
                case Question.BridgeLoan: return new[] { "take", "pass" };
                case Question.StorageBill: return new[] { "pay", "wait" };
                case Question.RefillOne: return new[] { "skip", "one" };
                case Question.RefillTwo: return new[] { "skip", "one", "two" };
                case Question.RenamedQuote: return new[] { "low", "middle", "high" };
                case Question.RenamedAnswer: return new[] { "agree", "refuse" };
                case Question.RenamedTake: return new[] { "take", "pass" };
                case Question.RenamedCounter: return new[] { "take", "revise", "pass" };
                case Question.TakeQuote: return new[] { "accept", "reject" };
                case Question.CounterQuote: return new[] { "accept", "counter", "reject" };
                case Question.CounterAnswer: return new[] { "match", "decline" };
                case Question.WageFinal: return new[] { "accept", "leave" };
                case Question.FoodVote: return new[] { "none", "target", "universal" };
                case Question.FirmPrice: return new[] { "four", "six", "eight" };
                case Question.Demand: return new[] { "one", "two", "three" };
                case Question.Restock: return new[] { "none", "regular", "large" };
                case Question.SmallRestock: return new[] { "none", "regular" };
                case Question.BorrowOrDecline: return new[] { "borrow", "decline" };
                case Question.LoanAB: return new[] { "a", "b" };
                case Question.LoanBA: return new[] { "b", "a" };
                case Question.Coverage: return new[] { "enough", "short" };
                case Question.CoverageAB: return new[] { "a", "b" };
                case Question.CoverageBA: return new[] { "b", "a" };
                case Question.MealABC: return new[] { "a", "b", "c" };
                case Question.MealCBA: return new[] { "c", "b", "a" };
                case Question.LoanGate: return new[] { "take", "wait" };
                case Question.BuyHere: return new[] { "north", "south" };
                case Question.SwapBuy: return new[] { "south", "north" };
                case Question.SouthAsNorth: return new[] { "north", "wait" };
                case Question.NorthAsSouth: return new[] { "south", "wait" };
                case Question.SwappedStores: return new[] { "south", "north", "wait" };
                case Question.BothStores: return new[] { "north", "south", "wait" };
                case Question.NorthOnly: return new[] { "north", "wait" };
                case Question.SouthOnly: return new[] { "south", "wait" };
                default: throw new ArgumentException("Unknown question");
            }
        }

        internal static string[] Menu(Question q, int rotation)
        {
            var labels = Options(q);
            if (rotation < 0 || rotation > (labels.Length == 3 ? 5 : 2))
                throw new ArgumentOutOfRangeException("rotation");
            if (rotation >= 3) Array.Reverse(labels);
            var result = new string[labels.Length];
            for (int i = 0; i < labels.Length; ++i) result[i] = labels[(i + rotation) % labels.Length];
            return result;
        }

        internal static bool Permitted(Question q, string selection)
        {
            return Array.IndexOf(Options(q), selection) >= 0;
        }

        [DataContract]
        private sealed class Reply
        {
            [DataMember] public string response { get; set; }
            [DataMember] public string model { get; set; }
            [DataMember] public string done_reason { get; set; }
            [DataMember] public bool done { get; set; }
            [DataMember] public long load_duration { get; set; }
            [DataMember] public int prompt_eval_count { get; set; }
            [DataMember] public int eval_count { get; set; }
        }

        [DataContract]
        private sealed class Selection
        {
            [DataMember] public string choice { get; set; }
            [DataMember] public string reason { get; set; }
        }

        private static T Decode<T>(byte[] bytes)
        {
            using (var input = new MemoryStream(bytes))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(input);
        }

        private static string Quote(string text)
        {
            using (var buffer = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(string)).WriteObject(buffer, text);
                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }

        internal static ModelAnswer Parse(string model, byte[] bytes, bool poll = false)
        {
            return Parse(model, bytes, poll ? Question.Poll : Question.Shop);
        }

        internal static ModelAnswer Parse(string model, byte[] bytes, Question q)
        {
            var reply = Decode<Reply>(bytes);
            if (reply == null || !reply.done || reply.done_reason != "stop" || reply.model != model ||
                string.IsNullOrEmpty(reply.response)) throw new InvalidDataException("Incomplete model reply");
            var result = Decode<Selection>(Encoding.UTF8.GetBytes(reply.response));
            if (result == null || !Permitted(q, result.choice) ||
                string.IsNullOrWhiteSpace(result.reason) || result.reason.Length > 120 ||
                Array.Exists(result.reason.ToCharArray(), char.IsControl))
                throw new InvalidDataException("Invalid choice or reason");
            return new ModelAnswer {
                Selection = result.choice,
                Action = q != Question.Shop ? Choice.Unchanged : result.choice == "allow" ? Choice.Allow : Choice.Defer,
                Vote = q != Question.Poll ? Ballot.Pending : result.choice == "restock" ? Ballot.Restock : Ballot.Reserve,
                Reason = result.reason.Trim(), Input = reply.prompt_eval_count, Output = reply.eval_count,
                LoadMs = reply.load_duration / 1000000 };
        }

        internal static ModelAnswer Ask(string model, HouseholdFacts facts, bool poll = false)
        {
            return Ask(model, poll ? facts.BallotPrompt() : facts.Prompt(), poll ? Question.Poll : Question.Shop);
        }

        internal static ModelAnswer Ask(string model, string prompt, Question q)
        {
            if (model == DecisionClient.Model) return DecisionClient.Ask(prompt, q);
            var watch = Stopwatch.StartNew();
            try
            {
                if (model != "qwen3:0.6b" && model != "qwen3:1.7b" && model != "nemotron-mini:latest")
                    throw new ArgumentException("Model outside trial");
                var options = Options(q);
                string schema = Schema.Replace("\"allow\",\"defer\"", "\"" + string.Join("\",\"", options) + "\"");
                string json = "{\"model\":" + Quote(model) + ",\"prompt\":" + Quote(prompt) +
                    ",\"stream\":false,\"think\":false,\"format\":" + schema +
                    ",\"options\":{\"temperature\":0,\"num_ctx\":2048,\"num_predict\":96}}";
                byte[] body = Encoding.UTF8.GetBytes(json);
                var request = (HttpWebRequest)WebRequest.Create(Endpoint);
                request.Proxy = null;
                request.AllowAutoRedirect = false;
                request.Timeout = request.ReadWriteTimeout = DeadlineMs;
                request.Method = "POST";
                request.ContentType = "application/json";
                request.ContentLength = body.Length;
                using (var stream = request.GetRequestStream()) stream.Write(body, 0, body.Length);
                using (var reply = (HttpWebResponse)request.GetResponse())
                using (var stream = reply.GetResponseStream())
                using (var buffer = new MemoryStream())
                {
                    var chunk = new byte[4096];
                    int count;
                    while ((count = stream.Read(chunk, 0, chunk.Length)) > 0)
                    {
                        if (buffer.Length + count > 65536) throw new InvalidDataException("Reply too large");
                        if (watch.ElapsedMilliseconds >= DeadlineMs) throw new TimeoutException();
                        buffer.Write(chunk, 0, count);
                    }
                    var answer = Parse(model, buffer.ToArray(), q);
                    answer.ElapsedMs = watch.ElapsedMilliseconds;
                    if (answer.ElapsedMs >= DeadlineMs) throw new TimeoutException();
                    return answer;
                }
            }
            catch (Exception ex)
            {
                return new ModelAnswer { Failure = ex.GetBaseException().GetType().Name,
                    ElapsedMs = watch.ElapsedMilliseconds };
            }
        }
    }
}
