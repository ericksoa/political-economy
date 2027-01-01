// Compile with .NET Framework 4.8. Only the bounded answer and numeric usage leave this process.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

internal static class EffortClient
{
    private const string Host = "http://127.0.0.1:19176";
    private const string Alias = "qwen3-effort";
    private const int Deadline = 20000;

    [DataContract] private sealed class Template
    {
        [DataMember(IsRequired=true)] public string prompt { get; set; }
    }
    // No member for private reasoning, logprobs, or unconstrained error bodies.
    [DataContract] private sealed class Message
    {
        [DataMember] public string content { get; set; }
    }
    [DataContract] private sealed class Choice
    {
        [DataMember] public string finish_reason { get; set; }
        [DataMember] public Message message { get; set; }
    }
    [DataContract] private sealed class Details
    {
        [DataMember(IsRequired=true)] public int cached_tokens { get; set; }
    }
    [DataContract] private sealed class Usage
    {
        [DataMember(IsRequired=true)] public int prompt_tokens { get; set; }
        [DataMember(IsRequired=true)] public int completion_tokens { get; set; }
        [DataMember(IsRequired=true)] public int total_tokens { get; set; }
        [DataMember(IsRequired=true)] public Details prompt_tokens_details { get; set; }
    }
    [DataContract] private sealed class Reply
    {
        [DataMember] public string model { get; set; }
        [DataMember] public Choice[] choices { get; set; }
        [DataMember] public Usage usage { get; set; }
    }

    private static T Post<T>(string path, byte[] body)
    {
        var request = (HttpWebRequest)WebRequest.Create(Host + path);
        request.Proxy = null;
        request.Method = "POST";
        request.ContentType = "application/json";
        request.ContentLength = body.Length;
        request.AllowAutoRedirect = false;
        request.Timeout = request.ReadWriteTimeout = Deadline;
        using (new Timer(_ => request.Abort(), null, Deadline, Timeout.Infinite))
        {
            using (var output = request.GetRequestStream()) output.Write(body,0,body.Length);
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var input = response.GetResponseStream())
            {
                if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > 65536)
                    throw new InvalidDataException("Invalid response size or code");
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(input);
            }
        }
    }

    private static string Decode(Reply reply, bool probe, bool order, out string selection)
    {
        selection = "-";
        if (reply == null || reply.choices == null || reply.choices.Length != 1 ||
            reply.choices[0] == null) return "invalid";
        Choice c = reply.choices[0];
        if (c.finish_reason == "length") return "truncated";
        if (c.finish_reason != "stop" || c.message == null || c.message.content == null ||
            c.message.content.Length > 100) return "invalid";
        string labels = order ? "a|b|c" : probe ? "earlier|noon|later" : "north|south|wait";
        Match m = Regex.Match(c.message.content,
            "^\\s*\\{\\s*\"choice\"\\s*:\\s*\"(" + labels + ")\"\\s*\\}\\s*$");
        if (!m.Success) return "invalid";
        selection = m.Groups[1].Value;
        return "ok";
    }

    private static string Hash(string text)
    {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();
    }

    private static int Run(string[] args)
    {
        if (args.Length < 2 || args.Length > 3) return 2;
        bool allocation = args.Length == 3 && args[2] == "--allocation";
        bool order = allocation || (args.Length == 3 && args[2] == "--order");
        bool probe = args[0] == "probe";
        if ((!probe && args[0] != (order ? "qwen" : "study")) || (args.Length == 3 && !order)) return 2;
        int outputLimit = order ? 3072 : 384;
        string[] lines = File.ReadAllLines(args[0] + ".tsv", Encoding.ASCII);
        if (lines.Length != (probe ? 8 : allocation ? 672 : order ? 2160 : 240)) return 3;
        ServicePointManager.Expect100Continue = false;
        var session = Stopwatch.StartNew();
        int[] counts = new int[lines.Length];
        using (var log = new StreamWriter(new FileStream(args[1], FileMode.CreateNew),Encoding.ASCII))
        {
            log.AutoFlush = true;
            log.WriteLine("index,limit,prompt_sha256,status,choice,ms,input,output,cached");
            for (int i=0; i<lines.Length; i++)
            {
                string[] fields = lines[i].Split('\t');
                if (fields.Length != 4 || fields[0] != (i+1).ToString() ||
                    (fields[1] != "32" && fields[1] != "256" && !(order && !allocation && !probe && fields[1] == "-1")) ||
                    !fields[3].Contains("\"max_tokens\":"+outputLimit+",") ||
                    !fields[3].Contains("\"reasoning_budget_tokens\":"+fields[1]+","))
                    throw new InvalidDataException("Malformed schedule");
                byte[] body = Encoding.ASCII.GetBytes(fields[3]);
                string digest = Hash(Post<Template>("/apply-template",body).prompt);
                if (digest != fields[2]) throw new InvalidDataException("Prompt drift");
                string answer = "-", status = "error", usage = "-,-,-";
                Reply reply = null;
                var watch = Stopwatch.StartNew();
                try { reply = Post<Reply>("/v1/chat/completions",body); }
                catch (WebException ex) { if (ex.Response != null) ex.Response.Close(); }
                catch (SerializationException) { status = "invalid"; }
                if (reply != null)
                {
                    if (reply.model != Alias) throw new InvalidDataException("Changed model");
                    Usage u = reply.usage;
                    if (u != null && u.prompt_tokens_details != null)
                    {
                        if (u.completion_tokens < 1 || u.completion_tokens > outputLimit || u.prompt_tokens < 1 ||
                            u.completion_tokens + u.prompt_tokens != u.total_tokens ||
                            u.prompt_tokens_details.cached_tokens != 0) throw new InvalidDataException("Usage drift");
                        counts[i] = u.completion_tokens;
                        usage = u.prompt_tokens+","+u.completion_tokens+",0";
                        status = Decode(reply, probe, order, out answer);
                    }
                    else status = "invalid";
                }
                watch.Stop();
                if (watch.ElapsedMilliseconds >= Deadline) {status = "late"; answer = "-";}
                log.WriteLine((i+1)+","+fields[1]+","+digest+","+status+","+answer+","+watch.ElapsedMilliseconds+","+usage);
                if (probe && status != "ok") return 4;
            }
        }
        if (probe)
        {
            int separated = 0;
            for (int k=0; k<lines.Length; k+=2)
            {
                int shortIndex = lines[k].Split('\t')[1]=="32" ? k : k+1;
                if (counts[k*2+1-shortIndex] - counts[shortIndex] >= 64) separated++;
            }
            if (separated < 3) return 5;
        }
        Console.WriteLine("{0} completed {1} requests in {2} ms", args[0], lines.Length, session.ElapsedMilliseconds);
        return 0;
    }

    public static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Halted: {0} {1}", ex.GetType().Name,
                ex is InvalidDataException ? ex.Message : "Unexpected response or execution failure");
            return 1;
        }
    }
}
