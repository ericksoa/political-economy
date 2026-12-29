using System;
using System.Collections.Generic;

namespace CivicObserver
{
    internal sealed class Membership<T>
    {
        private readonly HashSet<T> families = new HashSet<T>();
        private readonly HashSet<T> members = new HashSet<T>();

        internal bool Add(T family, T[] people)
        {
            if (people == null || people.Length == 0 || families.Contains(family)) return false;
            var roster = new HashSet<T>(people);
            if (roster.Count != people.Length || members.Overlaps(roster)) return false;
            families.Add(family);
            members.UnionWith(roster);
            return true;
        }
    }

    internal enum Ballot { Pending, Abstain, Reserve, Restock }

    // One round on the game thread. Only the caller maps seats to households.
    internal sealed class Council
    {
        private readonly Ballot[] votes;
        internal int Count { get { return votes.Length; } }
        internal int Pending { get { return Count - Reserve - Restock - Abstain; } }
        internal int Reserve { get; private set; }
        internal int Restock { get; private set; }
        internal int Abstain { get; private set; }

        internal Council(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            votes = new Ballot[count];
        }

        internal Ballot Vote(int seat)
        {
            return votes[seat];
        }

        internal bool Cast(int seat, Ballot vote)
        {
            if (seat < 0 || seat >= Count || votes[seat] != Ballot.Pending) return false;
            switch (vote)
            {
                case Ballot.Reserve: Reserve++; break;
                case Ballot.Restock: Restock++; break;
                case Ballot.Abstain: Abstain++; break;
                default: return false;
            }
            votes[seat] = vote;
            return true;
        }

        // Abstentions close seats but do not count toward turnout.
        private static Ballot Result(int eligible, int reserve, int restock)
        {
            if (reserve + restock <= eligible / 2 || reserve == restock) return Ballot.Abstain;
            return reserve > restock ? Ballot.Reserve : Ballot.Restock;
        }

        internal Ballot Outcome
        {
            get { return Pending > 0 ? Ballot.Pending : Result(Count, Reserve, Restock); }
        }

        internal Ballot Advice(int seat)
        {
            if (Pending > 0 || seat < 0 || seat >= Count) return Ballot.Abstain;
            int reserve = Reserve - (votes[seat] == Ballot.Reserve ? 1 : 0);
            int restock = Restock - (votes[seat] == Ballot.Restock ? 1 : 0);
            if (reserve + restock < 2) return Ballot.Abstain;
            return Result(Count - 1, reserve, restock);
        }
    }
}
