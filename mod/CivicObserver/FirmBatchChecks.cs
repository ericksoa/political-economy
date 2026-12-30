using System;
using System.Linq;

namespace CivicObserver
{
    internal static class FirmBatchChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            foreach (var invalid in new[] { null, new ModelAnswer { Selection = "north" },
                new ModelAnswer { Selection = "four", Failure = "offline" },
                new ModelAnswer { Selection = "six", ElapsedMs = LocalModel.DeadlineMs } })
            {
                var bad = new FirmBatch();
                bad.Apply(invalid);
                bad.Apply(new ModelAnswer { Selection = "four" });
                check(bad.Done && bad.Failure != null && bad.Calls.Count == 0 &&
                    bad.Markets[0].Book.Journal.Count == 0, "invalid answer stops without settlement");
            }
            for (int i = 0; i < 3; ++i)
            {
                var batch = new FirmBatch(i);
                while (!batch.Done && batch.Calls.Count < 225)
                {
                    var request = batch.Current;
                    string[] labels = LocalModel.Menu(request.Question, i);
                    string payload = DecisionClient.Payload(request.Prompt, request.Question, i);
                    int offset = payload.IndexOf("criteria", StringComparison.Ordinal);
                    foreach (string label in labels)
                    {
                        int found = payload.IndexOf("\"" + label + "\":", offset, StringComparison.Ordinal);
                        if (found < offset) throw new InvalidOperationException("Incorrect menu order");
                        offset = found + 1;
                    }
                    string choice = request.Stage == "price" ? "four" : request.Stage == "forecast" ? "two" :
                        request.Stage == "order" ? "regular" : labels.Contains("north") ? "north" : "south";
                    batch.Apply(new ModelAnswer { Selection = choice });
                }
                check(batch.Done && batch.Failure == null && batch.Markets.All(m => m.History.Count == 8),
                    "finish the paired markets");
                var a = batch.Uses[0];
                var b = batch.Uses[1];
                check(a.Where(r => r.Day <= 3).Select(r => r.Call).SequenceEqual(
                    b.Where(r => r.Day <= 3).Select(r => r.Call)) && a[0].Call != a[1].Call &&
                    a.First(r => r.Day == 4).Call != b.First(r => r.Day == 4).Call,
                    "reuse only identical actor states and separate the first changed quote");
                check(batch.Calls.Count + batch.Reused == a.Count + b.Count && batch.Reused > 0 &&
                    batch.Markets[0].Book.Eaten == 32 && batch.Markets[1].Book.Eaten == 26,
                    "count each decision and every ration under a binding cap");
                int old = batch.Calls.Count;
                batch.Apply(new ModelAnswer { Selection = "six" });
                check(batch.Calls.Count == old, "closed results ignore late replies");
            }
        }
    }
}
