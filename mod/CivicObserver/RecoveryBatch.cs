using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CivicObserver
{
    // Eight markets. For each price and refund condition, fork both
    // priority orders from the very same pair of initial intentions.
    internal sealed class RecoveryBatch
    {
        internal readonly RecoveryMarket[] Markets = new RecoveryMarket[8];
        internal int Position { get; private set; }
        internal bool Done { get { return Position == Markets.Length; } }
        internal RecoveryMarket Current { get { return Done ? null : Markets[Position]; } }
        internal int Calls { get; private set; }
        internal int Invalid { get; private set; }
        internal int Reused { get; private set; }
        internal readonly uint Delay;
        private Task<ModelAnswer> pending;
        private readonly Stopwatch timer = new Stopwatch();
        private readonly Dictionary<string, ModelAnswer> decisions = new Dictionary<string, ModelAnswer>();

        internal RecoveryBatch(bool reverse = false, uint delay = RecoveryMarket.RecordedDelay)
        {
            Delay = delay;
            for (int i = 0; i < Markets.Length; ++i)
                Markets[i] = new RecoveryMarket((i & 2) == 0, i < 4 ? 9 : 6, i % 2, reverse, delay);
        }

        private string Key()
        {
            return Current.NextHome + "|" + Current.Question + "|" + Current.Prompt;
        }

        // A single worker reads a copy of one shopper's menu. Only the owner
        // advances the simulation. Discarding this batch discards any late reply.
        internal void Tick()
        {
            if (Done) return;
            if (pending == null)
            {
                string prompt = Current.Prompt;
                var question = Current.Question;
                pending = Inference.TryStart(() => LocalModel.Ask(DecisionClient.Model, prompt, question));
                if (pending != null) timer.Restart();
                return;
            }
            if (!pending.IsCompleted) return;
            ModelAnswer reply = pending.Status == TaskStatus.RanToCompletion ? pending.Result : null;
            if (timer.ElapsedMilliseconds >= LocalModel.DeadlineMs)
                reply = new ModelAnswer { Failure = "Expired", Input = -1, Output = -1, ElapsedMs = timer.ElapsedMilliseconds };
            pending = null;
            Apply(reply);
        }

        // Also used by the standalone evidence runner. A failed request is
        // retained as missing in every identical branch, never re-rolled.
        internal void Apply(ModelAnswer reply)
        {
            if (Done || pending != null) return;
            Calls++;
            decisions.Add(Key(), reply);
            int errors = Current.Errors;
            Current.Answer(reply);
            if (Current.Errors > errors) Invalid++;
            while (true)
            {
                if (Current.Done) Position++;
                if (Done) break;
                ModelAnswer previous;
                if (!decisions.TryGetValue(Key(), out previous)) break;
                Reused++;
                Current.Answer(previous);
            }
        }
    }
}
