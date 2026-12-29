using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace CivicObserver
{
    // The GPU serves one request at a time. Dropping a session cannot free its
    // slot early, and a busy slot never queues a stale prompt.
    internal static class Inference
    {
        private static int busy;
        internal static Task<ModelAnswer> TryStart(Func<ModelAnswer> ask)
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return null;
            try
            {
                return Task.Run(() =>
                {
                    try { return ask(); }
                    finally { Interlocked.Exchange(ref busy, 0); }
                });
            }
            catch { Interlocked.Exchange(ref busy, 0); throw; }
        }
    }

    internal sealed class Rotation
    {
        private int cursor;
        internal bool Dispatch(int count, Func<int, bool> trySeat)
        {
            for (int i = 0; i < count; ++i)
            {
                int seat = (cursor + i) % count;
                if (!trySeat(seat)) continue;
                cursor = (seat + 1) % count;
                return true;
            }
            return false;
        }
    }

    // Each instance belongs to one adult in one pinned household in one loaded world.
    // A discarded task can finish, but cannot deliver into another instance.
    internal sealed class AdvanceChoice
    {
        private Task<ModelAnswer> work;
        private Stopwatch waiting;
        private uint requested, answered, acceptedStart;
        private HouseholdFacts input;
        internal ModelAnswer Answer { get; private set; }
        internal HouseholdFacts Input { get { return input; } }
        internal uint AnswerFrame { get { return answered; } }
        internal int Attempts { get; private set; }
        internal int Rejected { get; private set; }
        internal int Tokens { get; private set; }
        internal string LastFailure { get; private set; }
        internal bool Waiting { get { return work != null; } }

        internal bool Ready(uint frame, HouseholdFacts current)
        {
            return Usable(frame, acceptedStart, answered, Answer, input, current);
        }

        // Different household facts can produce identical motive scores.
        internal static bool SameSituation(HouseholdFacts a, HouseholdFacts b)
        {
            return a != null && b != null && a.Traits.Equals(b.Traits) &&
                a.People == b.People && a.Dependents == b.Dependents && a.Role == b.Role &&
                a.RecentStrain == b.RecentStrain && a.RecentShortage == b.RecentShortage &&
                a.Neighborhood == b.Neighborhood && a.RecentUse == b.RecentUse &&
                a.AdvisoryTrust == b.AdvisoryTrust && a.Neighbors == b.Neighbors && a.Memory == b.Memory && a.Shopping == b.Shopping && a.Live == b.Live && a.HealthCue == b.HealthCue &&
                a.DailyUse == b.DailyUse && a.Income == b.Income && a.Rule == b.Rule &&
                (a.Live ? a.BudgetCue == b.BudgetCue && a.SuppliesCue == b.SuppliesCue &&
                    a.Replenish == b.Replenish && a.Protect == b.Protect :
                    a.Goods == b.Goods && a.Cash == b.Cash && a.Rent == b.Rent);
        }

        internal static bool Usable(uint frame, uint start, uint arrived, ModelAnswer result,
            HouseholdFacts snapshot, HouseholdFacts current)
        {
            return result != null && result.Valid && result.ElapsedMs < LocalModel.DeadlineMs &&
                start <= arrived && arrived < frame && frame - start <= 10922 &&
                SameSituation(snapshot, current);
        }

        internal void Refresh(uint frame, HouseholdFacts facts, string model, bool canStart = true)
        {
            if (string.IsNullOrEmpty(model) || facts == null)
            {
                Invalidate();
                return;
            }
            bool same = SameSituation(input, facts);
            if (!same || frame < acceptedStart || frame - acceptedStart > 10922) Answer = null;
            if (work != null)
            {
                if (!work.IsCompleted)
                {
                    if (waiting.ElapsedMilliseconds >= LocalModel.DeadlineMs) LastFailure = "Timed out";
                    return;
                }
                Answer = work.Status == TaskStatus.RanToCompletion ? work.Result : null;
                if (Answer == null || !Answer.Valid || waiting.ElapsedMilliseconds >= LocalModel.DeadlineMs ||
                    frame < requested || !SameSituation(input, facts))
                {
                    LastFailure = Answer == null ? "No answer" : Answer.Failure ??
                        (waiting.ElapsedMilliseconds >= LocalModel.DeadlineMs ? "Timed out" : "Facts changed");
                    Answer = null;
                    Rejected++;
                }
                else
                {
                    LastFailure = null;
                    acceptedStart = requested;
                    answered = frame;
                    Tokens += Answer.Input + Answer.Output;
                }
                work = null;
            }
            if (same && frame >= requested && frame - requested < 8192) return;
            // Wait until a purchase is plausible. Never hold the game while waiting for a reply.
            if ((long)facts.Goods * 10 > facts.Usage)
            {
                Invalidate();
                return;
            }
            if (!canStart) return;
            var timer = Stopwatch.StartNew();
            work = Inference.TryStart(() => LocalModel.Ask(model, facts));
            if (work == null) return;
            LastFailure = null;
            input = facts;
            requested = frame;
            // Keep a still-current answer during a periodic refresh of the identical prompt.
            Attempts++;
            waiting = timer;
        }

        internal void Invalidate()
        {
            work = null;
            Answer = null;
            input = null;
            waiting = null;
            LastFailure = null;
        }
    }

    internal static class BuyingWindow
    {
        // ceil(262144 ticks/day * 10/1440 days / 16 ticks per check) = 114 checks.
        internal const uint FollowUp = 114 * Decision.Interval;
        internal static bool ReadyForNext(uint frame, uint firstFrame, bool requestCleared, int completed)
        {
            return requestCleared && completed > 0 && frame > firstFrame &&
                frame - firstFrame >= Decision.Interval + FollowUp;
        }
    }
}
