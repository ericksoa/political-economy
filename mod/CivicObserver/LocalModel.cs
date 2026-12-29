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
        internal Choice Action;
        internal Ballot Vote;
        internal string Reason, Failure;
        internal long ElapsedMs, LoadMs;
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

        private static readonly string PollSchema = Schema.Replace("allow", "restock").Replace("defer", "reserve");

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
            var reply = Decode<Reply>(bytes);
            if (reply == null || !reply.done || reply.done_reason != "stop" || reply.model != model ||
                string.IsNullOrEmpty(reply.response)) throw new InvalidDataException("Incomplete model reply");
            var result = Decode<Selection>(Encoding.UTF8.GetBytes(reply.response));
            string first = poll ? "restock" : "allow", second = poll ? "reserve" : "defer";
            if (result == null || (result.choice != first && result.choice != second) ||
                string.IsNullOrWhiteSpace(result.reason) || result.reason.Length > 120 ||
                Array.Exists(result.reason.ToCharArray(), char.IsControl))
                throw new InvalidDataException("Invalid choice or reason");
            return new ModelAnswer {
                Action = poll ? Choice.Unchanged : result.choice == "allow" ? Choice.Allow : Choice.Defer,
                Vote = !poll ? Ballot.Pending : result.choice == "restock" ? Ballot.Restock : Ballot.Reserve,
                Reason = result.reason.Trim(), Input = reply.prompt_eval_count, Output = reply.eval_count,
                LoadMs = reply.load_duration / 1000000 };
        }

        internal static ModelAnswer Ask(string model, HouseholdFacts facts, bool poll = false)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                if (model != "qwen3:0.6b" && model != "qwen3:1.7b" && model != "nemotron-mini:latest")
                    throw new ArgumentException("Model outside trial");
                string json = "{\"model\":" + Quote(model) + ",\"prompt\":" + Quote(poll ? facts.BallotPrompt() : facts.Prompt()) +
                    ",\"stream\":false,\"think\":false,\"format\":" + (poll ? PollSchema : Schema) +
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
                    var answer = Parse(model, buffer.ToArray(), poll);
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
