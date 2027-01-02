using System;

namespace CivicObserver
{
    // Observations are latched in order. A consumed queue entry is not a departure,
    // nor is a home marker by itself proof of a physical journey.
    internal sealed class VisitEvidence
    {
        internal readonly uint Start;
        internal readonly bool Watch;
        internal bool QueueGone, Left, Targeted, Avatar, Moved, Destination, Together, Failed, Conflicted;
        internal int Samples;
        internal uint Last, Departure, Arrival;
        private double x, z;
        private bool measured;
        internal bool Done;
        internal string State { get; private set; }
        internal bool Verified
        {
            get { return !Watch && QueueGone && Left && Targeted && Avatar && Moved &&
                Destination && !Conflicted && !Failed && Arrival > Departure; }
        }

        internal VisitEvidence(uint frame, bool watch)
        {
            Start = Last = frame;
            Watch = watch;
            State = watch ? "Watching without a request" : "Queued once / resume city";
        }

        internal void Stop(string reason)
        {
            if (!Done) State = reason;
            Done = true;
        }

        // The exact tuple is required for the write and same-frame cancellation only.
        // While observing, priority/data may be updated in place by the simulation.
        internal static string Classify(int count, bool exact, bool sameTarget, bool leisure, bool emptyResource)
        {
            if (count == 0) return "empty";
            if (count != 1) return "multiple";
            if (exact) return "exact";
            if (!sameTarget) return "different target";
            if (!leisure) return "different purpose";
            if (!emptyResource) return "different resource";
            return "same trip / metadata changed";
        }

        internal void Sample(uint frame, bool queued, bool atHome, bool atDestination,
            bool hostPresent, bool targetMatches, bool movingAvatar, bool conflicting,
            bool failure, bool positionKnown, double px, double pz)
        {
            if (Done) return;
            if (frame < Last) { Stop("Clock reset"); return; }
            Last = frame;
            Samples++;
            if (!queued) QueueGone = true;
            if (!atHome && !atDestination && !Left)
            {
                Left = true;
                Departure = frame;
            }
            if (failure) Failed = true;
            if (conflicting) Conflicted = true;
            if (targetMatches) Targeted = true;
            if (movingAvatar && !atDestination)
            {
                Avatar = true;
                if (positionKnown && !double.IsNaN(px) && !double.IsNaN(pz) &&
                    !double.IsInfinity(px) && !double.IsInfinity(pz))
                {
                    if (!measured) { x = px; z = pz; measured = true; }
                    else if ((x - px)*(x - px) + (z - pz)*(z - pz) >= 4) Moved = true;
                }
            }
            if (atDestination)
            {
                Destination = true;
                Together = hostPresent;
                Arrival = frame;
                Stop(Watch ? "Destination reached during control" :
                    !Verified ? "At destination / incomplete trip evidence" :
                    Together ? "Arrival verified / both in host building" : "Arrival verified / host away");
                return;
            }
            if (Failed) { Stop("Route failed / arrival unverified"); return; }
            if (frame - Start >= 16384) { Stop("Observation ended / no arrival observed"); return; }
            // A competing request invalidates attribution permanently. Keep observing
            // the linked resident passively, even if the subsequent trip is ambiguous.
            if (Conflicted) State = "Competing trip / observing only";
            else if (Watch) State = "Watching without a request";
            else if (Moved) State = Targeted ? "Moving toward host site" : "Moved / target unverified";
            else if (Left) State = "Departed / checking movement";
            else if (QueueGone) State = "Queue cleared / checking for departure";
            else State = "Waiting for game to take the trip";
        }
    }
}
