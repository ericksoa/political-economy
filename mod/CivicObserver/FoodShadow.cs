using System;
using System.Collections.Generic;

namespace CivicObserver
{
    // One fixed experiment. No game types, account handles or route controls.
    // A visit is a handoff assumption here, never evidence of native delivery.
    internal sealed class FoodShadow
    {
        internal enum Signal { None, Visit, RestrictedFailure, Unresolved }
        internal readonly FoodLedger Book = new FoodLedger(0, 8, 12, 12);
        private static readonly uint[] due = { 10923, 21846, 32768 };
        private readonly uint[] paid;
        private readonly int[] meals = new int[2];
        private readonly List<uint> frames = new List<uint>();
        private Signal result;
        private uint through;
        internal bool Healthy { get; private set; }
        internal uint FrameAt(int index) { return frames[index]; }

        internal string Outcome(int home)
        {
            if (home == 0 || result == Signal.Visit) return "Delivered";
            if (result == Signal.RestrictedFailure) return "Refunded";
            return result == Signal.Unresolved ? "Unresolved" : "Pending";
        }

        internal FoodShadow(uint first, uint visit, uint second)
        {
            if (first > visit || visit >= second || visit - first > due[2] || second > uint.MaxValue - due[2])
                throw new ArgumentException("Invalid paired checkout frames");
            paid = new[] { first, second };
            Healthy = true;
            // Pairing requires an earlier visit. Replay only what was observed
            // before the second checkout, including any meals already due.
            Open(first, "A", 0);
            Meals(visit);
            Post(visit, Book.Deliver("A.deliver", "A", 3));
            Meals(second);
            Open(second, "B", 1);
            through = second;
        }

        private void Open(uint at, string order, int home)
        {
            Post(at, Book.Reserve(order + ".reserve", order, home, 3, 2));
            Post(at, Book.Dispatch(order + ".dispatch", order));
        }

        private void Post(uint frame, bool accepted)
        {
            if (accepted) frames.Add(frame);
            if (!accepted || !Book.Audit() || frames.Count != Book.Journal.Count) Healthy = false;
        }

        private uint Next(int home)
        {
            return meals[home] == due.Length ? uint.MaxValue : paid[home] + due[meals[home]];
        }

        private void Meals(uint until)
        {
            // Resolve ties in household order. A meal uses only the pantry
            // available before that frame's travel evidence.
            while (meals[0] < due.Length || meals[1] < due.Length)
            {
                int home = meals[0] == due.Length || Next(1) < Next(0) ? 1 : 0;
                uint at = Next(home);
                if (at > until) break;
                meals[home]++;
                Post(at, Book.Eat("meal." + home + "." + meals[home], home, 1));
            }
        }

        // Multiple phases can observe the same frame. The first conclusive
        // event closes B. A retry never creates another order or undoes a refund.
        internal void Advance(uint frame, Signal signal)
        {
            if (frame < through || !Healthy) return;
            through = frame;
            Meals(frame);
            if (result != Signal.None) return;
            uint age = frame - paid[1];
            if (age > due[2] || (age == due[2] && signal == Signal.None))
                signal = Signal.Unresolved;
            if (signal == Signal.Visit)
                Post(frame, Book.Deliver("B.deliver", "B", 3));
            else if (signal == Signal.RestrictedFailure)
            {
                Post(frame, Book.Fail("B.fail", "B", 0));
                Post(frame, Book.Refund("B.refund", "B"));
            }
            result = signal;
        }
    }
}
