using System;
using System.Collections.Generic;
using Unity.Entities;

namespace CivicObserver
{
    // One cohort, four distinct game companies. Market payroll always precedes
    // report invoices. The additional cash movements occur only in this mode.
    internal sealed class CapitalSession
    {
        internal readonly Production Project;
        private readonly Society group;
        private readonly List<FirmPool.Firm> firms;

        internal CapitalSession(Society society, List<FirmPool.Firm> partners, bool allow, bool swap)
        {
            group = society;
            firms = new List<FirmPool.Firm>(group.Labor.Market.Firms);
            firms.AddRange(partners);
            var ids = new HashSet<Entity>();
            string[] names = new string[4];
            for (int i = 0; i < firms.Count; ++i)
            {
                if (!ids.Add(firms[i].Company)) throw new InvalidOperationException("Duplicate company");
                names[i] = firms[i].Name;
            }
            string[] labels = new string[group.Seats.Count];
            int[] wealth = new int[labels.Length];
            for (int h = 0; h < labels.Length; ++h)
            {
                labels[h] = group.District.Seat(h);
                wealth[h] = group.Seats[h].Session.Adults[0].Facts.Cash;
            }
            Project = new Production(names, labels, wealth, allow, swap);
            for (int i = 0; i < 2; ++i) Project.Plants[i].NativeOutput = firms[i].NativeOutput;
        }

        private Entity Account(int i)
        {
            return i < 24 ? group.Seats[i].Family : firms[i - 24].Company;
        }

        // Never put a ledger transfer between the hold and the retry. The longer
        // follow-up is a net observation and does not disqualify an owner.
        internal bool BetweenSamples()
        {
            foreach (var seat in group.Seats)
            {
                var check = seat.Probe.Lab.Trial;
                if (!seat.Session.Finished && check.Started && check.Stop == null && check.Next == null) return true;
            }
            return false;
        }

        internal bool Due
        {
            get
            {
                var market = group.Labor.Market;
                return Project.Buying || (!Project.Closed && market.Book != null && !market.Running && !market.Ready);
            }
        }

        internal bool Settle(EntityManager em, ResidentReader reader, uint frame)
        {
            if (!Due) return true;
            var market = group.Labor.Market;
            Func<int, bool> valid = i => i < 24 ? group.District.Eligible(em, reader, i, frame, true) :
                FirmPool.Refresh(em, reader, firms[i - 24]);
            Func<int, int> read = i => ComponentReads.Money(em, Account(i));
            Action<int, int> set = (i, amount) => ComponentReads.SetMoney(em, Account(i), amount);
            if (!Project.Closed)
            {
                if (!Project.Close(market, valid, read, set)) return false;
                Project.Status = "Accounts checked at frame " + frame;
            }
            for (int i = 0; i < 2; ++i)
            {
                if (Project.Plants[i].Buy)
                {
                    if (!Project.Purchase(i, valid, read, set)) return false;
                    Project.Status = "Investment checked at frame " + frame;
                }
                Project.Plants[i].NativeOutput = valid(24 + i) ? (int?)firms[i].NativeOutput : null;
            }
            return true;
        }
    }
}
