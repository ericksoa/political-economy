using System;
using System.Collections.Generic;
using Unity.Entities;

namespace CivicObserver
{
    // This adapter owns the game identities. The market model gets snapshots only.
    internal sealed class LaborSession
    {
        internal readonly LaborMarket Market;
        private readonly List<Society.Seat> seats;
        private readonly Neighborhood district;
        private readonly HouseholdSession.Adult[] worker;
        private readonly LaborMarket.Bid[] prior;
        private uint opening;
        private bool awaiting;
        private int cursor;

        internal LaborSession(List<Society.Seat> roster, Neighborhood council, List<FirmPool.Firm> firms)
        {
            seats = roster;
            district = council;
            Market = new LaborMarket(firms, roster.Count);
            worker = new HouseholdSession.Adult[roster.Count];
            prior = new LaborMarket.Bid[roster.Count];
            district.LaborHistory = Market.History;
        }

        internal void Open(uint frame)
        {
            opening = frame;
            Array.Clear(prior, 0, prior.Length);
            foreach (var bid in Market.Bids) prior[bid.Home] = bid;
            Market.Reset();
            awaiting = true;
        }

        private void Invite(int i, bool returning)
        {
            var seat = seats[i];
            var previous = prior[i];
            if (Market.Bids.Count == 4 || seat.Session.Finished || seat.Session.InCheckout || district.Surveyor == i ||
                returning != (previous != null && previous.Paid)) return;
            var adult = returning ? worker[i] : seat.Delegate;
            if (adult == null || adult.Facts == null || !seat.Session.Includes(adult.Person)) return;
            bool same = previous != null && worker[i] == adult;
            Market.Bids.Add(new LaborMarket.Bid {
                Home = i, Name = adult.Label, Role = adult.Facts.Role, Facts = adult.Facts,
                Prior = returning ? previous.Firm : -1, LastPay = returning ? previous.Wage : 0,
                PreviouslyJoined = same && previous.Joined,
                History = returning ? "Paid " + previous.Wage + " / " + (previous.Firm == 0 ? "A" : "B") :
                    same ? previous.Result : null
            });
            worker[i] = adult;
        }

        internal void Refresh(EntityManager em, ResidentReader reader)
        {
            if (awaiting && !district.Deliberating)
            {
                awaiting = false;
                foreach (var firm in Market.Firms)
                    if (!FirmPool.Refresh(em, reader, firm)) { Market.Status = "Firm unavailable / no round"; return; }
                for (int i = 0; i < seats.Count; ++i)
                    if (!seats[i].Session.Finished)
                        Market.Observe(i < district.Split ? 0 : 1, seats[i].Session.Adults[0].Facts);
                // Incumbents can renew, switch or leave. Rotate priority and fill
                // remaining invitations from alternating buildings.
                for (int i = 0; i < seats.Count; ++i) Invite((cursor + i) % seats.Count, true);
                int secondCount = seats.Count - district.Split;
                for (int i = 0; i < Math.Max(district.Split, secondCount); ++i)
                {
                    if (i < district.Split) Invite((cursor + i) % district.Split, false);
                    if (i < secondCount) Invite(district.Split + (cursor + i) % secondCount, false);
                }
                cursor = (cursor + 1) % seats.Count;
                Market.Start();
            }
            if (Market.Validate(b => !seats[b.Home].Session.Finished && worker[b.Home].Facts.Role == b.Role))
                Market.Refresh();
        }

        private Entity Account(int id)
        {
            return id >= 24 ? Market.Firms[id - 24].Company : seats[id].Family;
        }

        internal bool Settle(EntityManager em, ResidentReader reader, uint frame)
        {
            if (frame < opening || frame - opening >= Neighborhood.Term) return true;
            // Keep a completed report pending during the paired buying samples
            // and follow-up. Do not mistake temporary checkout for a departure.
            foreach (var b in Market.Bids)
                if (seats[b.Home].Session.InCheckout && !seats[b.Home].Session.Finished)
                {
                    Market.Status = "Waiting for checkout to clear";
                    return true;
                }
            if (!Market.Validate(b => district.Eligible(em, reader, b.Home, frame) &&
                worker[b.Home].Facts.Role == b.Role)) return true;
            bool ok = Market.Settle(b => {
                var adult = worker[b.Home];
                return adult != null && reader.Family(adult.Person) == seats[b.Home].Family &&
                    FirmPool.Refresh(em, reader, Market.Firms[b.Firm]) &&
                    Account(24 + b.Firm) != Account(b.Home);
            }, i => ComponentReads.Money(em, Account(i)),
                (i, cash) => ComponentReads.SetMoney(em, Account(i), cash), frame);
            if (ok)
                foreach (var firm in Market.Firms) FirmPool.Refresh(em, reader, firm);
            return ok;
        }
    }
}
