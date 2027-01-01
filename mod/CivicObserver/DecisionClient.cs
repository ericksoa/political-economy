using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    // A single worker snapshot in, one scored choice out. Settlement stays with the caller.
    internal static class DecisionClient
    {
        internal const string Model = "nemotron-3.5-decision:8b";
        private const string Endpoint = "http://127.0.0.1:11434/v1/systemone";
        private const int Limit = 65536;

        [DataContract]
        private sealed class Request
        {
            [DataMember] public string model { get; set; }
            [DataMember] public string state { get; set; }
            [DataMember] public Dictionary<string, Query> questions { get; set; }
        }

        [DataContract]
        private sealed class Query
        {
            [DataMember] public string type { get; set; }
            [DataMember] public string instructions { get; set; }
            [DataMember] public Dictionary<string, string> criteria { get; set; }
        }

        [DataContract]
        private sealed class Reply
        {
            [DataMember] public string model { get; set; }
            [DataMember] public Dictionary<string, Answer> answers { get; set; }
            [DataMember] public Usage usage { get; set; }
            [DataMember] public object error { get; set; }
        }

        [DataContract]
        private sealed class Answer
        {
            [DataMember] public string type { get; set; }
            [DataMember] public string choice { get; set; }
            [DataMember] public Dictionary<string, object> probabilities { get; set; }
            [DataMember] public object confidence { get; set; }
        }

        [DataContract]
        private sealed class Usage
        {
            [DataMember] public object input_tokens { get; set; }
            [DataMember] public object output_tokens { get; set; }
        }

        private static DataContractJsonSerializer Serializer(Type type)
        {
            return new DataContractJsonSerializer(type, new DataContractJsonSerializerSettings {
                UseSimpleDictionaryFormat = true, MaxItemsInObjectGraph = 128 });
        }

        // Keep the question key fixed in menu-order probes. Only option
        // presentation changes. Other studies retain their original keys.
        internal static string Key(Question q)
        {
            switch (q)
            {
                case Question.CoverageAB:
                case Question.CoverageBA: return Question.Coverage.ToString();
                case Question.MealABC:
                case Question.MealCBA: return Question.BothStores.ToString();
                case Question.RenamedQuote: return Question.WholesaleQuote.ToString();
                case Question.RenamedAnswer: return Question.CounterAnswer.ToString();
                case Question.RenamedTake: return Question.TakeQuote.ToString();
                case Question.RenamedCounter: return Question.CounterQuote.ToString();
                case Question.BorrowOrDecline:
                case Question.LoanAB:
                case Question.LoanBA:
                case Question.LoanGate:
                case Question.BuyHere:
                case Question.SwapBuy:
                case Question.SwappedStores: return Question.BothStores.ToString();
                case Question.NorthAsSouth: return Question.NorthOnly.ToString();
                case Question.SouthAsNorth: return Question.SouthOnly.ToString();
                case Question.RecoveryReverse: return Question.Recovery.ToString();
                case Question.FastReverse: return Question.FastOnly.ToString();
                case Question.SaverReverse: return Question.SaverOnly.ToString();
                default: return q.ToString();
            }
        }

        internal static string Payload(string prompt, Question q, int rotation = 0)
        {
            if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > Limit) throw new InvalidDataException();
            string state = prompt.Replace("Give your main reason in 5 to 10 words. Then choose", "Choose")
                .Replace(" Give a reason in 5 to 10 words.", "").Replace(" Give a short reason.", "");
            // Keep the meaning of each label in the snapshot, including paired presentation probes.
            var criteria = new Dictionary<string, string>();
            foreach (string label in LocalModel.Menu(q, rotation))
                criteria.Add(label, "Choose " + label + " as described in the state.");
            var query = new Query { type = "choice", criteria = criteria,
                instructions = Key(q) == "Coverage" ? "Which answer about full repayment is factually correct?" :
                    "Which option would the decision maker in this state choose?" };
            var request = new Request { model = Model, state = state,
                questions = new Dictionary<string, Query> { { Key(q), query } } };
            using (var buffer = new MemoryStream())
            {
                Serializer(typeof(Request)).WriteObject(buffer, request);
                if (buffer.Length > Limit) throw new InvalidDataException();
                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }

        // Decode JSON numbers as objects so strings and booleans cannot coerce to valid scores.
        private static double Probability(object value)
        {
            if (!(value is int || value is long || value is decimal || value is double))
                throw new InvalidDataException();
            double p = Convert.ToDouble(value);
            if (!(p >= 0 && p <= 1)) throw new InvalidDataException();
            return p;
        }

        private static int Tokens(object value)
        {
            if (!(value is int || value is long)) throw new InvalidDataException();
            long count = Convert.ToInt64(value);
            if (count < 0 || count > int.MaxValue) throw new InvalidDataException();
            return (int)count;
        }

        internal static ModelAnswer Parse(byte[] bytes, Question q)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > Limit) throw new InvalidDataException();
            Reply reply;
            using (var input = new MemoryStream(bytes))
                reply = (Reply)Serializer(typeof(Reply)).ReadObject(input);
            Answer answer;
            string[] labels = LocalModel.Options(q);
            if (reply == null || reply.error != null || reply.model != Model || reply.answers == null ||
                reply.answers.Count != 1 || !reply.answers.TryGetValue(Key(q), out answer) ||
                answer == null || answer.type != "choice" || !LocalModel.Permitted(q, answer.choice) ||
                answer.probabilities == null || answer.probabilities.Count != labels.Length)
                throw new InvalidDataException();
            var scores = new Dictionary<string, double>();
            double sum = 0, maximum = 0;
            foreach (string label in labels)
            {
                object value;
                if (!answer.probabilities.TryGetValue(label, out value)) throw new InvalidDataException();
                double p = Probability(value);
                scores.Add(label, p);
                maximum = Math.Max(maximum, p);
                sum += p;
            }
            // Allow four-decimal rounding of up to three probabilities. Never repair a bad distribution.
            if (Math.Abs(sum - 1) > 0.0002 || scores[answer.choice] != maximum)
                throw new InvalidDataException();
            return new ModelAnswer {
                Scored = true, Scores = scores, Selection = answer.choice, Reason = null,
                Confidence = answer.confidence == null ? (double?)null : Probability(answer.confidence),
                Action = q != Question.Shop ? Choice.Unchanged : answer.choice == "allow" ? Choice.Allow : Choice.Defer,
                Vote = q != Question.Poll ? Ballot.Pending : answer.choice == "restock" ? Ballot.Restock : Ballot.Reserve,
                Input = reply.usage == null ? -1 : Tokens(reply.usage.input_tokens),
                Output = reply.usage == null ? -1 : Tokens(reply.usage.output_tokens) };
        }

        internal static ModelAnswer Ask(string prompt, Question q, int rotation = 0, int deadline = LocalModel.DeadlineMs)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                byte[] body = Encoding.UTF8.GetBytes(Payload(prompt, q, rotation));
                var request = (HttpWebRequest)WebRequest.Create(Endpoint);
                request.Proxy = null;
                request.AllowAutoRedirect = false;
                request.Method = "POST";
                request.ContentType = "application/json";
                request.ContentLength = body.Length;
                long started = watch.ElapsedMilliseconds;
                if (started >= deadline) throw new TimeoutException();
                int remaining = deadline - (int)started;
                request.Timeout = request.ReadWriteTimeout = remaining;
                // A per-read timeout alone lets a slow trickle keep the worker occupied.
                using (new Timer(_ => request.Abort(), null, remaining, Timeout.Infinite))
                {
                    using (var stream = request.GetRequestStream()) stream.Write(body, 0, body.Length);
                    using (var response = (HttpWebResponse)request.GetResponse())
                    using (var stream = response.GetResponseStream())
                    using (var buffer = new MemoryStream())
                    {
                        if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > Limit)
                            throw new InvalidDataException();
                        var chunk = new byte[4096];
                        int count;
                        while ((count = stream.Read(chunk, 0, chunk.Length)) > 0)
                        {
                            if (watch.ElapsedMilliseconds >= deadline) throw new TimeoutException();
                            if (buffer.Length + count > Limit) throw new InvalidDataException();
                            buffer.Write(chunk, 0, count);
                        }
                        var result = Parse(buffer.ToArray(), q);
                        result.ElapsedMs = watch.ElapsedMilliseconds;
                        if (result.ElapsedMs >= deadline) throw new TimeoutException();
                        return result;
                    }
                }
            }
            catch (Exception ex)
            {
                var web = ex as WebException;
                if (web != null && web.Response != null) web.Response.Close();
                long elapsed = watch.ElapsedMilliseconds;
                bool timeout = elapsed >= deadline || (web != null && web.Status == WebExceptionStatus.Timeout);
                return new ModelAnswer { Failure = timeout ? "TimeoutException" : ex.GetBaseException().GetType().Name,
                    ElapsedMs = elapsed, Input = -1, Output = -1 };
            }
        }
    }
}
