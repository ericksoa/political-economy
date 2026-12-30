using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

namespace CivicObserver
{
    // One local request at a time. No city, writes to households or cross-person requests.
    internal static class Scale
    {
        private const int Window = 100000;
        private static readonly int[] Stages = { 20, 100, 500, 1000 };
        private static readonly List<string> Prompts = new List<string>();

        private static void Prepare()
        {
            var unique = new HashSet<string>();
            int total = 1; // Startup has its own profile.
            foreach (int size in Stages) total += size;
            for (int i = 0; i < total; ++i)
            {
                int people = 1 + i % 4, use = 730 * people + i % 97, rent = 530 + i % 211;
                var facts = new HouseholdFacts {
                    Live = true, Neighborhood = true, People = people, Dependents = people / 2,
                    Health = 35 + i % 60, Role = i % 5 == 1 ? "student" : "worker",
                    Cash = rent + new[] { -65, 100, 1800 }[i % 3], Rent = rent,
                    Shopping = (uint)(335 * people), Income = 1800 + (719 * i) % 2003,
                    Goods = i % 7 == 0 ? 0 : use / (11 + i % 13), DailyUse = use,
                    Traits = Disposition.FromCitizen((ushort)i, 91), Memory = null,
                    RecentStrain = false, RecentShortage = false
                };
                string prompt = facts.Prompt();
                if (10L * facts.Goods > facts.Usage || !unique.Add(prompt))
                    throw new InvalidDataException("Invalid synthetic queue");
                Prompts.Add(prompt);
            }
        }

        private static StreamWriter Table(string folder, string name, string header)
        {
            var writer = new StreamWriter(new FileStream(Path.Combine(folder, name + ".tsv"),
                FileMode.CreateNew), new UTF8Encoding(false)) { AutoFlush = true };
            writer.WriteLine(header);
            return writer;
        }

        private static string Ms(double value) { return value.ToString("F4"); }
        private static string Count(long value) { return value < 0 ? "" : value.ToString(); }

        private static string Percentile(List<double> values, double p)
        {
            if (values.Count == 0) return "";
            values.Sort();
            return Ms(values[(int)Math.Ceiling(p * values.Count) - 1]);
        }

        private static string Stage(StreamWriter log, StreamWriter summary, int start, int size, ref double startup)
        {
            var waits = new List<double>();
            var durations = new List<double>();
            int invalid = 0, late = 0, delivered = 0, known = 0;
            long input = 0, output = 0;
            string stop = "";
            double finish = 0;
            string stage = start == 0 ? "startup" : size.ToString();
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < size; ++i)
            {
                double wait = clock.Elapsed.TotalMilliseconds;
                if (wait >= Window) { stop = "window"; finish = wait; break; }
                ModelAnswer a = DecisionClient.Ask(Prompts[start + i], LocalModel.Question.Shop);
                finish = clock.Elapsed.TotalMilliseconds;
                double service = finish - wait;
                waits.Add(wait);
                durations.Add(service);
                string failure = a.Failure;
                if (service >= LocalModel.DeadlineMs) failure = failure ?? "TimeoutException";
                if (!a.Valid || !a.Scored) failure = failure ?? "InvalidChoice";
                if (failure != null) ++invalid;
                else if (finish > Window) ++late;
                else ++delivered;
                if (a.Input >= 0 && a.Output >= 0) { input += a.Input; output += a.Output; ++known; }
                log.WriteLine(string.Join("\t", stage, start + i, Ms(wait), Ms(service), Ms(finish),
                    a.Selection, failure, Count(a.Input), Count(a.Output), LocalModel.DeadlineMs, Window,
                    finish <= Window ? 1 : 0, failure == null && finish <= Window ? 1 : 0));
                if (failure == "SocketException" || failure == "WebException") stop = "unavailable";
                else if (finish > Window) stop = "window";
                else if (invalid * 20 > size) stop = "invalid";
                if (stop.Length != 0) break;
            }
            int sent = waits.Count;
            for (int i = sent; i < size; ++i)
                log.WriteLine(string.Join("\t", stage, start + i, "", "", "", "", "unsent_" + stop,
                    "", "", LocalModel.DeadlineMs, Window, "", 0));
            if (start == 0) startup = finish;
            summary.WriteLine(string.Join("\t", stage, size, sent, delivered, invalid, late, size - sent,
                Percentile(waits, 0.95), Percentile(waits, 1), Percentile(durations, 0.5),
                Percentile(durations, 0.95), Ms(finish), start == 1 ? Ms(startup + finish) : "",
                known, Count(known == 0 ? -1 : input), Count(known == 0 ? -1 : output), stop));
            Console.WriteLine("{0} {1}/{2} delivered in {3} ms {4}", stage, delivered, size, Ms(finish), stop);
            return stop;
        }

        // Separate from the production one-question client. Both questions describe one immutable state.
        private const string Urgency = @"""urgency"":{""type"":""choice"",""instructions"":""Is stock below one day of use?"",""criteria"":{""yes"":""Stock below daily use."",""no"":""Stock at least daily use.""}}";
        private const string Coverage = @"""coverage"":{""type"":""choice"",""instructions"":""Can cash cover the rent?"",""criteria"":{""yes"":""Cash at least rent."",""no"":""Cash below rent.""}}";
        private const int Limit = 65536;

        [DataContract]
        private sealed class Answer
        {
            [DataMember] public string type { get; set; }
            [DataMember] public string choice { get; set; }
            [DataMember] public Dictionary<string, object> probabilities { get; set; }
            [DataMember] public object confidence { get; set; }
        }

        [DataContract]
        private sealed class Read
        {
            [DataMember] public string model { get; set; }
            [DataMember] public Dictionary<string, Answer> answers { get; set; }
            [DataMember] public Dictionary<string, object> usage { get; set; }
            [DataMember] public object error { get; set; }
            internal double Elapsed;
            internal int Input = -1, Output = -1;
        }

        private static double Score(object value)
        {
            if (!(value is int || value is long || value is decimal || value is double))
                throw new InvalidDataException();
            double p = Convert.ToDouble(value);
            if (!(p >= 0 && p <= 1)) throw new InvalidDataException();
            return p;
        }

        private static int Tokens(Dictionary<string, object> counters, string key)
        {
            if (counters == null) return -1;
            object n;
            if (!counters.TryGetValue(key, out n) || !(n is int) || (int)n < 0) throw new InvalidDataException();
            return (int)n;
        }

        private static Read Parse(Stream stream, string[] keys)
        {
            var serializer = new DataContractJsonSerializer(typeof(Read), new DataContractJsonSerializerSettings {
                UseSimpleDictionaryFormat = true, MaxItemsInObjectGraph = 128 });
            var result = (Read)serializer.ReadObject(stream);
            if (result == null || result.error != null || result.model != DecisionClient.Model ||
                result.answers == null || result.answers.Count != keys.Length) throw new InvalidDataException();
            foreach (string key in keys)
            {
                Answer a;
                if (!result.answers.TryGetValue(key, out a) || a == null || a.type != "choice" ||
                    (a.choice != "yes" && a.choice != "no") || a.probabilities == null || a.probabilities.Count != 2)
                    throw new InvalidDataException();
                double yes = Score(a.probabilities["yes"]), no = Score(a.probabilities["no"]);
                if (Math.Abs(yes + no - 1) > 0.0002 || Score(a.probabilities[a.choice]) != Math.Max(yes, no))
                    throw new InvalidDataException();
                if (a.confidence != null) Score(a.confidence);
            }
            result.Input = Tokens(result.usage, "input_tokens");
            result.Output = Tokens(result.usage, "output_tokens");
            return result;
        }

        private static Read Request(string state, string[] keys, Stopwatch clock)
        {
            string queries = string.Join(",", Array.ConvertAll(keys, key => key == "urgency" ? Urgency : Coverage));
            // The only variable state fields in this probe are integers.
            byte[] body = Encoding.UTF8.GetBytes("{\"model\":\"" + DecisionClient.Model +
                "\",\"state\":\"" + state + "\",\"questions\":{" + queries + "}}");
            var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:11434/v1/systemone");
            request.Proxy = null;
            request.AllowAutoRedirect = false;
            request.Method = "POST";
            request.ContentType = "application/json";
            request.ContentLength = body.Length;
            int remaining = LocalModel.DeadlineMs - (int)clock.ElapsedMilliseconds;
            if (remaining <= 0) throw new TimeoutException();
            request.Timeout = request.ReadWriteTimeout = remaining;
            using (new Timer(_ => request.Abort(), null, remaining, Timeout.Infinite))
            {
                using (var output = request.GetRequestStream()) output.Write(body, 0, body.Length);
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var input = response.GetResponseStream())
                using (var buffer = new MemoryStream())
                {
                    if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > Limit)
                        throw new InvalidDataException();
                    var chunk = new byte[4096];
                    int n;
                    while ((n = input.Read(chunk, 0, chunk.Length)) > 0)
                    {
                        if (buffer.Length + n > Limit) throw new InvalidDataException();
                        buffer.Write(chunk, 0, n);
                    }
                    buffer.Position = 0;
                    return Parse(buffer, keys);
                }
            }
        }

        private static Read Measure(StreamWriter log, int id, string state, params string[] keys)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var read = Request(state, keys, watch);
                read.Elapsed = watch.Elapsed.TotalMilliseconds;
                if (read.Elapsed >= LocalModel.DeadlineMs) throw new TimeoutException();
                foreach (string key in keys)
                {
                    Answer a = read.answers[key];
                    log.WriteLine(string.Join("\t", id, string.Join("+", keys), key, a.choice,
                        Score(a.probabilities["yes"]).ToString("R"), Score(a.probabilities["no"]).ToString("R"),
                        key == keys[0] ? Ms(read.Elapsed) : "", key == keys[0] ? Count(read.Input) : "",
                        key == keys[0] ? Count(read.Output) : "", LocalModel.DeadlineMs, ""));
                }
                return read;
            }
            catch (Exception ex)
            {
                var web = ex as WebException;
                if (web != null && web.Response != null) web.Response.Close();
                bool timeout = watch.ElapsedMilliseconds >= LocalModel.DeadlineMs ||
                    (web != null && web.Status == WebExceptionStatus.Timeout);
                log.WriteLine(string.Join("\t", id, string.Join("+", keys), "", "", "", "",
                    Ms(watch.Elapsed.TotalMilliseconds), "", "", LocalModel.DeadlineMs,
                    timeout ? "TimeoutException" : ex.GetBaseException().GetType().Name));
                throw;
            }
        }

        private static string Sum(int a, int b) { return a < 0 || b < 0 ? "" : Count((long)a + b); }

        private static void Compare(string folder)
        {
            using (var log = Table(folder, "reads", "case\trequest\tquestion\tchoice\tp_yes\tp_no\trequest_ms\tinput\toutput\tdeadline_ms\tfailure"))
            using (var pairs = Table(folder, "pairs", "case\tgroup_first\tquestion\texpected\tseparate\tgrouped\tmatch\tdelta_yes\tdelta_no\tseparate_ms\tgrouped_ms\tseparate_input\tgrouped_input\tseparate_output\tgrouped_output"))
            for (int i = 0; i < 16; ++i)
            {
                bool urgent = (i & 1) != 0, covered = (i & 2) != 0;
                bool first = ((i / 4 + i) % 2 == 0);
                string[] keys = (i / 8 + i / 2) % 2 == 0 ?
                    new[] { "urgency", "coverage" } : new[] { "coverage", "urgency" };
                string state = "One household. Stock " + (urgent ? 10 + i : 120 + i) +
                    ". Daily use 100. Cash " + (covered ? 720 + i : 350 + i) + ". Rent 500.";
                Read group = first ? Measure(log, i, state, keys) : null;
                var singles = new[] { Measure(log, i, state, keys[0]), Measure(log, i, state, keys[1]) };
                if (!first) group = Measure(log, i, state, keys);
                for (int j = 0; j < 2; ++j)
                {
                    string key = keys[j];
                    Answer a = singles[j].answers[key], b = group.answers[key];
                    pairs.WriteLine(string.Join("\t", i, first ? 1 : 0, key,
                        (key == "urgency" ? urgent : covered) ? "yes" : "no", a.choice, b.choice,
                        a.choice == b.choice ? 1 : 0,
                        (Score(b.probabilities["yes"]) - Score(a.probabilities["yes"])).ToString("R"),
                        (Score(b.probabilities["no"]) - Score(a.probabilities["no"])).ToString("R"),
                        j == 0 ? Ms(singles[0].Elapsed + singles[1].Elapsed) : "", j == 0 ? Ms(group.Elapsed) : "",
                        j == 0 ? Sum(singles[0].Input, singles[1].Input) : "", j == 0 ? Count(group.Input) : "",
                        j == 0 ? Sum(singles[0].Output, singles[1].Output) : "", j == 0 ? Count(group.Output) : ""));
                }
            }
        }

        private static int Main(string[] args)
        {
            if (args.Length != 1 || Directory.Exists(args[0])) return 2;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Prepare();
            Directory.CreateDirectory(args[0]);
            using (var log = Table(args[0], "scale", "stage\tid\tqueue_ms\tservice_ms\tcomplete_ms\tchoice\tfailure\tinput\toutput\tdeadline_ms\twindow_ms\tin_window\tdelivered"))
            using (var summary = Table(args[0], "stages", "stage\tplanned\tsent\tdelivered\tinvalid\tlate_valid\tunsent\tqueue_p95_ms\tqueue_max_ms\tservice_p50_ms\tservice_p95_ms\ttotal_ms\twith_startup_ms\tusage_known\tknown_input\tknown_output\tstop"))
            {
                double startup = 0;
                if (Stage(log, summary, 0, 1, ref startup) != "") return 1;
                int start = 1;
                foreach (int size in Stages)
                {
                    string stop = Stage(log, summary, start, size, ref startup);
                    if (stop != "") return stop == "window" ? 0 : 1;
                    if (start == 1) Compare(args[0]);
                    start += size;
                }
            }
            return 0;
        }
    }
}
