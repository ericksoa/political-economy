using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CivicObserver
{
    // One paired pass. A matching state for the same actor at the same
    // decision point gets one answer in both worlds. The clock is in the state.
    internal sealed class FirmBatch
    {
        internal readonly FirmMarket[] Markets;
        internal readonly List<FirmRequest>[] Uses;
        internal readonly List<ModelAnswer> Calls = new List<ModelAnswer>();
        internal int Arm { get; private set; }
        internal int Reused { get; private set; }
        internal string Failure { get; private set; }
        internal bool Done { get { return Arm == Markets.Length || Failure != null; } }
        internal FirmRequest Current { get { return Done ? null : cursor.Current; } }
        private IEnumerator<FirmRequest> cursor;
        private readonly Dictionary<string, int> known = new Dictionary<string, int>();
        private readonly Stopwatch elapsed = new Stopwatch();
        private Task<ModelAnswer> pending;

        internal FirmBatch(int rotation = 0)
            : this(new[] { new FirmMarket(false, rotation), new FirmMarket(true, rotation) }) { }

        internal FirmBatch(FirmMarket[] markets)
        {
            Markets = markets;
            Uses = Array.ConvertAll(Markets, _ => new List<FirmRequest>());
            cursor = Markets[0].Run().GetEnumerator();
            Advance();
        }

        private void Record(int number)
        {
            var request = Current;
            request.Call = number;
            request.Pick = Calls[number - 1].Selection;
            Uses[Arm].Add(request);
        }

        private void Advance()
        {
            while (!Done)
            {
                if (!cursor.MoveNext())
                {
                    cursor.Dispose();
                    Arm++;
                    if (!Done)
                    {
                        // Fixed controls may share an elected term's exact market
                        // decisions. A new term always starts a fresh decision cache.
                        if (Markets[Arm].Cycle != Markets[Arm - 1].Cycle ||
                            Markets[Arm].TermNumber != Markets[Arm - 1].TermNumber ||
                            (Markets[Arm].Work != null && Markets[Arm].TermNumber > 1)) known.Clear();
                        cursor = Markets[Arm].Run().GetEnumerator();
                    }
                    continue;
                }
                int existing;
                if (!known.TryGetValue(Current.Key, out existing)) break;
                Record(existing);
                Reused++;
            }
        }

        // Never advance the iterator past a question with missing evidence.
        internal void Apply(ModelAnswer answer)
        {
            if (Done || pending != null) return;
            if (answer == null || answer.Failure != null || answer.ElapsedMs < 0 ||
                answer.ElapsedMs >= LocalModel.DeadlineMs || !LocalModel.Permitted(Current.Question, answer.Selection))
            {
                Failure = (answer == null ? null : answer.Failure) ?? "Invalid or expired choice";
                cursor.Dispose();
                return;
            }
            if (Current.StillValid != null && !Current.StillValid())
            {
                Failure = "Offer changed";
                cursor.Dispose();
                return;
            }
            Calls.Add(answer);
            known.Add(Current.Key, Calls.Count);
            Record(Calls.Count);
            Advance();
        }

        internal void Tick()
        {
            if (Done) return;
            if (pending == null)
            {
                var request = Current;
                pending = Inference.TryStart(request.Ask);
                if (pending != null) elapsed.Restart();
                return;
            }
            if (!pending.IsCompleted) return;
            ModelAnswer answer = pending.Status == TaskStatus.RanToCompletion ? pending.Result : null;
            if (elapsed.ElapsedMilliseconds >= LocalModel.DeadlineMs)
                answer = new ModelAnswer { Failure = "Expired" };
            pending = null;
            Apply(answer);
        }
    }
}
