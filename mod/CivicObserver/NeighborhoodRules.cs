using System;

namespace CivicObserver
{
    internal enum Platform { Pending, Abstain, Relief, Jobs }

    // Seats are fixed for the life of this neighborhood. Abstentions close a
    // ballot without shrinking the electorate or contributing to turnout.
    internal sealed class Election
    {
        private readonly Platform[] votes;
        private bool recorded;
        internal int ReliefSeat { get; private set; }
        internal int JobsSeat { get; private set; }
        internal int Pending { get { return votes.Length - Relief - Jobs - Abstain; } }
        internal int Relief { get; private set; }
        internal int Jobs { get; private set; }
        internal int Abstain { get; private set; }

        internal Election(int count, int reliefSeat, int jobsSeat)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            votes = new Platform[count];
            ReliefSeat = reliefSeat;
            JobsSeat = jobsSeat;
        }

        internal Platform Vote(int seat)
        {
            return votes[seat];
        }

        internal bool Cast(int seat, Platform vote)
        {
            if (seat < 0 || seat >= votes.Length || votes[seat] != Platform.Pending) return false;
            switch (vote)
            {
                case Platform.Relief: Relief++; break;
                case Platform.Jobs: Jobs++; break;
                case Platform.Abstain: Abstain++; break;
                default: return false;
            }
            votes[seat] = vote;
            return true;
        }

        internal Platform Winner
        {
            get
            {
                if (Pending > 0) return Platform.Pending;
                if (ReliefSeat < 0 || ReliefSeat >= votes.Length || JobsSeat < 0 ||
                    JobsSeat >= votes.Length || ReliefSeat == JobsSeat ||
                    Relief + Jobs <= votes.Length / 2 || Relief == Jobs) return Platform.Abstain;
                return Relief > Jobs ? Platform.Relief : Platform.Jobs;
            }
        }

        internal int Leader
        {
            get
            {
                switch (Winner)
                {
                    case Platform.Relief: return ReliefSeat;
                    case Platform.Jobs: return JobsSeat;
                    default: return -1;
                }
            }
        }

        internal int Grant { get { return Winner == Platform.Relief ? 40 : Winner == Platform.Jobs ? 20 : 0; } }
        internal int Wage { get { return Winner == Platform.Jobs ? 40 : Winner == Platform.Relief ? 20 : 0; } }

        // The game thread can revisit a closed poll. Keep the guard with the
        // ballots so relationships need no history of previous elections.
        internal bool TryRecord(int count)
        {
            if (recorded || Pending != 0 || votes.Length != count) return false;
            recorded = true;
            return true;
        }
    }

    internal sealed class Relationships
    {
        private readonly int[,] trust;

        internal Relationships(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            trust = new int[count, count];
        }

        internal int Trust(int from, int to)
        {
            return trust[from, to];
        }

        private void Adjust(int from, int to, int change)
        {
            if (from == to) return;
            trust[from, to] = Math.Max(-5, Math.Min(5, trust[from, to] + change));
        }

        internal void Record(Election closed)
        {
            int count = trust.GetLength(0);
            if (closed == null || !closed.TryRecord(count)) return;
            // Positions are observable even if turnout or a tie prevents a mandate.
            for (int a = 0; a < count; a++)
            {
                Platform position = closed.Vote(a);
                if (position == Platform.Abstain) continue;
                for (int b = a + 1; b < count; b++)
                {
                    Platform other = closed.Vote(b);
                    if (other == Platform.Abstain) continue;
                    int change = position == other ? 1 : -1;
                    Adjust(a, b, change);
                    Adjust(b, a, change);
                }
            }
        }

        internal void Paid(int donor, int recipient, int leader)
        {
            int count = trust.GetLength(0);
            if (donor < 0 || donor >= count || recipient < 0 || recipient >= count || donor == recipient) return;
            Adjust(recipient, donor, 2);
            if (leader >= 0 && leader < count) Adjust(recipient, leader, 1);
        }
    }
}
