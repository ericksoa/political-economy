using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CivicObserver
{
    // Each instance belongs to one adult in one pinned household in one loaded world.
    // A discarded task can finish, but cannot deliver into another instance.
    internal sealed class AdvanceChoice
    {
        private Task<ModelAnswer> work;
        private Stopwatch waiting;
        private uint requested, answered;
        private HouseholdFacts input;
        internal ModelAnswer Answer { get; private set; }
        internal HouseholdFacts Input { get { return input; } }
        internal uint AnswerFrame { get { return answered; } }
        internal int Attempts { get; private set; }
        internal int Rejected { get; private set; }
        internal int Tokens { get; private set; }
        internal bool Waiting { get { return work != null; } }

        internal bool Ready(uint frame, HouseholdFacts current)
        {
            return Usable(frame, requested, answered, Answer, input, current);
        }

        // Material changes end a standing instruction. Tiny fluctuations in a continuous
        // balance do not send a new prompt on every simulation tick.
        internal static bool SameSituation(HouseholdFacts a, HouseholdFacts b)
        {
            return a != null && b != null && a.Traits.Summary == b.Traits.Summary &&
                a.People == b.People && a.Dependents == b.Dependents && a.Role == b.Role &&
                a.Replenish == b.Replenish && a.Protect == b.Protect && a.Rule == b.Rule &&
                a.Memory == b.Memory && a.Shopping == b.Shopping &&
                Math.Abs((long)a.Income - b.Income) <= Math.Max(1, a.Income / 5) &&
                Math.Abs((long)a.Cash - b.Cash) <= Math.Max(1, Math.Abs((long)a.Cash) / 5);
        }

        internal static bool Usable(uint frame, uint start, uint arrived, ModelAnswer result,
            HouseholdFacts snapshot, HouseholdFacts current)
        {
            return result != null && result.Valid && result.ElapsedMs < LocalModel.DeadlineMs &&
                start <= arrived && arrived < frame && frame - start <= 10922 &&
                SameSituation(snapshot, current);
        }

        internal void Refresh(uint frame, HouseholdFacts facts, string model)
        {
            if (string.IsNullOrEmpty(model) || facts == null)
            {
                Invalidate();
                return;
            }
            if (work != null)
            {
                if (!work.IsCompleted) return;
                Answer = work.Status == TaskStatus.RanToCompletion ? work.Result : null;
                if (Answer == null || !Answer.Valid || waiting.ElapsedMilliseconds >= LocalModel.DeadlineMs ||
                    frame < requested || !SameSituation(input, facts))
                {
                    Answer = null;
                    Rejected++;
                }
                else
                {
                    answered = frame;
                    Tokens += Answer.Input + Answer.Output;
                }
                work = null;
            }
            if (SameSituation(input, facts) && frame >= requested && frame - requested < 8192) return;
            // Wait until a purchase is plausible. Never hold the game while waiting for a reply.
            if (facts.DailyUse > 0 && (long)facts.Goods * 10 > facts.DailyUse)
            {
                Invalidate();
                return;
            }
            input = facts;
            requested = frame;
            Answer = null;
            Attempts++;
            waiting = Stopwatch.StartNew();
            work = Task.Run(() => LocalModel.Ask(model, facts));
        }

        internal void Invalidate()
        {
            work = null;
            Answer = null;
            input = null;
            waiting = null;
        }
    }

    internal static class BuyingWindow
    {
        // ceil(262144 ticks/day * 10/1440 days / 16 ticks per check) = 114 checks.
        internal const uint FollowUp = 114 * Decision.Interval;
        internal static bool ReadyForNext(uint frame, uint firstFrame, bool requestCleared, int completed)
        {
            return requestCleared && completed == 1 && frame > firstFrame &&
                frame - firstFrame >= Decision.Interval + FollowUp;
        }
    }
}
