using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CivicObserver
{
    // One invocation captures four fresh batches, preserving failed calls.
    // Executable independent of the game. A scored answer has no explanation.
    internal static class RecoveryRunner
    {
        private static string Score(ModelAnswer a, string label)
        {
            double number;
            return a.Scores != null && a.Scores.TryGetValue(label, out number) ? number.ToString("R") : "";
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1 || !Directory.Exists(args[0])) return 2;
            var results = Path.Combine(args[0], "recovery.csv");
            var calls = Path.Combine(args[0], "recovery-calls.csv");
            if (File.Exists(results) || File.Exists(calls)) return 3;
            using (var log = new StreamWriter(new FileStream(calls, FileMode.CreateNew)))
            using (var outcomes = new StreamWriter(new FileStream(results, FileMode.CreateNew)))
            {
                log.AutoFlush = outcomes.AutoFlush = true;
                log.WriteLine("batch,call,market,home,retry,menu,choice,fast,saver,wait,ms,input,output,failure");
                outcomes.WriteLine("batch,market,home,first_call,retry_call,first,retry,seller,cash,pantry,eaten,missed,held,fast_till,saver_till,fast_stock,saver_stock,balanced");
                for (int n = 1; n <= 4; n++)
                {
                    var batch = new RecoveryBatch(n == 2 || n == 3);
                    var numbers = new Dictionary<ModelAnswer, int>();
                    while (!batch.Done)
                    {
                        var market = batch.Current;
                        int home = market.NextHome, index = batch.Position;
                        bool retry = market.Retrying;
                        var question = market.Question;
                        var answer = LocalModel.Ask(DecisionClient.Model, market.Prompt, question);
                        batch.Apply(answer);
                        numbers.Add(answer, batch.Calls);
                        string picked = retry ? market.Retry(home) : market.First(home);
                        log.WriteLine(string.Join(",", new object[] { n, batch.Calls, index, home, retry ? 1 : 0,
                            string.Join("/", LocalModel.Options(question)), picked, Score(answer, "fast"),
                            Score(answer, "saver"), Score(answer, "wait"), answer.ElapsedMs,
                            answer.Input, answer.Output, answer.Failure ?? (picked == "error" ? "Invalid" : "") }));
                    }
                    for (int i = 0; i < batch.Markets.Length; i++)
                    {
                        var m = batch.Markets[i];
                        var b = m.Book;
                        for (int h = 0; h < 2; h++)
                        {
                            var retry = m.Reply(h, true);
                            outcomes.WriteLine(string.Join(",", new object[] { n, i, h, numbers[m.Reply(h, false)],
                                retry == null ? "" : numbers[retry].ToString(), m.First(h), m.Retry(h), m.Seller(h),
                                b.Cash(h), b.Pantry(h), m.Eaten(h), m.Missed(h), b.Held("original"), b.Till(1),
                                b.Till(2), b.Stock(1), b.Stock(2), m.Healthy && b.Audit() ? 1 : 0 }));
                        }
                    }
                    Console.WriteLine("Batch {0} / {1} calls / {2} reused / {3} invalid", n, batch.Calls,
                        batch.Reused, batch.Invalid);
                }
            }
            return 0;
        }
    }
}
