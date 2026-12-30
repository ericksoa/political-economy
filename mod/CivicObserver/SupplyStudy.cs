using System;
using System.Collections.Generic;
using Game.Citizens;
using Game.Economy;
using Unity.Entities;

namespace CivicObserver
{
    // Passive visits are collected before one later checkout is assigned to
    // the existing access intervention. Keys are versioned within this world.
    internal sealed class SupplyStudy
    {
        internal const int Limit = 384;
        private readonly List<SupplyCase> visits = new List<SupplyCase>();
        private readonly int homes;
        private int ticks, gaps, checkouts, completed, interruptions;
        private uint previous;
        internal SupplyCase Control, Treatment;
        internal bool Done;
        internal AccessTrial Gate { get { return Treatment == null ? null : Treatment.Trial; } }

        internal readonly bool FoodMode;
        internal FoodShadow Food { get; private set; }

        internal SupplyStudy(int count, bool food = false) { homes = count; FoodMode = food; }
        internal string Cohort { get { return homes + " homes / " + checkouts + " rows / " + visits.Count + " passive trips"; } }
        internal string Progress { get { return completed + " passive visits / " + interruptions +
            " interrupted / " + ticks + " sim ticks"; } }
        internal string Pairing { get { return Treatment == null ? "Waiting for a repeat at a visited merchant" :
            "Same company, building and item / different households"; } }
        internal string Quality { get { return "Sim gaps " + gaps + (Treatment == null ? "" :
            " / brackets " + Control.Brackets + " and " + Treatment.Brackets +
            " / restrictions " + Treatment.Trial.AppliedCount); } }

        internal void Pair(EntityManager em, ResidentReader reader, ReceiptAudit.Row row,
            ReceiptAudit.Snapshot after, Entity family, Entity[] people, int before, int? itemBefore)
        {
            if (Done || Treatment != null) return;
            checkouts++;
            if (FoodMode && (row.Frame > uint.MaxValue - RefundCase.Window ||
                (row.Item != Resource.Food && row.Item != Resource.ConvenienceFood && row.Item != Resource.Meals))) return;
            if (!(row.Goods > 0) || !(row.StockOut > 0) || !(row.Shopping > 0) || before < 0 ||
                !em.HasComponent<Household>(family)) return;
            var at = ComponentReads.Read<Household>(em, family);
            if (at.m_Resources <= 0 || (long)at.m_Resources - before != row.Goods) return;
            SupplyCase match = null;
            foreach (var c in visits)
            {
                if (c.Family == family) return;
                if (match == null && (!FoodMode || c.Ledger.Gaps == 0) && c.CanMatch(row, after.Site, people)) match = c;
            }
            bool deny = match != null;
            var trial = new AccessTrial(deny, row.Frame, deny);
            trial.Pair(em, reader, row, after, family, people);
            if (!trial.Watching) return;
            var ledger = new SupplyLedger(row.Frame, before, at.m_Resources, at.m_ConsumptionPerDay,
                itemBefore, ComponentReads.ObservedAmount(em, family, row.Item));
            var next = new SupplyCase(trial, ledger, row, after.Site, family, people, deny);
            if (!deny) visits.Add(next);
            else
            {
                Control = match;
                Treatment = next;
                if (FoodMode)
                    Food = new FoodShadow(Control.Ledger.Paid, Control.Ledger.MarkFrame.Value, row.Frame);
            }
        }

        internal void Sample(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            if (Done) return;
            if (phase == "Sim")
            {
                if (ticks > 0 && frame != previous + 1) gaps++;
                previous = frame;
                ticks++;
            }
            if (Treatment == null)
            {
                foreach (var candidate in visits)
                {
                    if (!candidate.Trial.Watching) continue;
                    bool wasMarked = candidate.Ledger.MarkFrame.HasValue;
                    candidate.Sample(em, reader, frame, phase);
                    if (!wasMarked && candidate.Ledger.MarkFrame.HasValue) completed++;
                    if (candidate.Interrupted) interruptions++;
                }
                return;
            }
            Control.Sample(em, reader, frame, phase);
            Treatment.Sample(em, reader, frame, phase);
            if (Food != null)
            {
                var trip = Treatment.Trial;
                var signal = FoodShadow.Signal.None;
                if (Treatment.Interrupted || Treatment.Ledger.Gaps > 0 || (trip.Reached && trip.HadFailure))
                    signal = FoodShadow.Signal.Unresolved;
                else if (trip.Reached) signal = FoodShadow.Signal.Visit;
                else if (trip.DenialFailed) signal = FoodShadow.Signal.RestrictedFailure;
                else if (trip.HadFailure) signal = FoodShadow.Signal.Unresolved;
                Food.Advance(frame, signal);
            }
            Done = Control.Trial.Done && Treatment.Trial.Done;
        }

        internal void Behavior(EntityManager em, ResidentReader reader, uint frame, bool before)
        {
            if (Done) return;
            if (Treatment == null)
            {
                foreach (var candidate in visits) candidate.Behavior(em, reader, frame, before);
                return;
            }
            Control.Behavior(em, reader, frame, before);
            Treatment.Behavior(em, reader, frame, before);
        }
    }

    internal sealed class SupplyCase
    {
        internal readonly AccessTrial Trial;
        internal readonly SupplyLedger Ledger;
        internal readonly Entity Family;
        private readonly Entity seller, site;
        private readonly Entity[] roster;
        private readonly Resource item;
        private readonly bool deny;
        private readonly long? debit, stock;
        private uint? pending;
        internal int Brackets;
        internal bool Interrupted;

        internal SupplyCase(AccessTrial trial, SupplyLedger ledger, ReceiptAudit.Row row, Entity building,
            Entity family, Entity[] members, bool restrict)
        {
            Trial = trial;
            Ledger = ledger;
            Family = family;
            seller = row.Destination;
            site = building;
            item = row.Item;
            roster = members;
            deny = restrict;
            debit = row.Debit;
            stock = row.StockOut;
        }

        internal string Shopper { get { return Trial.Person + " / " + roster.Length + " members"; } }
        internal string Purchase { get { return Trial.Request + " / stock out " + stock; } }
        internal string Merchant { get { return Trial.Destination; } }
        internal string Route { get { return deny ? Trial.Applied + " / " + Trial.Readback : "Observed / no access change"; } }
        internal string Travel { get { return deny ? Trial.Failure + (Trial.Reached ? " / later visit" : "") : Trial.Visit; } }
        internal string Cash { get { return "Both sides " + debit + " / " + Trial.Reversal; } }
        internal string Status
        {
            get
            {
                string outcome = deny ? (Trial.Reached ? "Visit seen" : Trial.DenialFailed ? "Path failed" :
                    Trial.AppliedCount > 0 ? "Restricted" : "No denial yet") : "Visit seen";
                return outcome + " / " + (Interrupted ? "interrupted" : Trial.Done ? "three hours" : "following") +
                    " / " + Trial.End;
            }
        }

        // Selection cannot depend on how fast supplies fall. Require an
        // earlier verified visit, the identical site and no overlapping people.
        internal bool CanMatch(ReceiptAudit.Row row, Entity building, Entity[] people)
        {
            if (Interrupted || !Trial.Reached || Trial.HadFailure || !Ledger.MarkFrame.HasValue ||
                Ledger.MarkFrame.Value >= row.Frame || row.Item != item || row.Destination != seller || building != site)
                return false;
            foreach (var p in people) if (Array.IndexOf(roster, p) >= 0) return false;
            return true;
        }

        private bool Read(EntityManager em, ResidentReader reader, uint frame, bool bracket)
        {
            if (!reader.Valid(Family) || !em.HasComponent<Household>(Family))
            {
                Ledger.Gap();
                return false;
            }
            var h = ComponentReads.Read<Household>(em, Family);
            Ledger.Sample(frame, h.m_Resources, h.m_ConsumptionPerDay,
                ComponentReads.ObservedAmount(em, Family, item), bracket);
            return true;
        }

        internal void Sample(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            if (!Trial.Watching) return;
            Trial.Sample(em, reader, frame, phase);
            if (Trial.Done && !Trial.FollowedToEnd)
            {
                Interrupted = true;
                Ledger.Gap();
                return;
            }
            if (pending.HasValue && pending.Value != frame)
            {
                Ledger.Gap();
                pending = null;
            }
            // When the Sim callback falls inside a bracket, let its closing
            // read classify the movement. A concurrent outcome is ambiguous.
            if (!pending.HasValue) Read(em, reader, frame, false);
            if (!Ledger.MarkFrame.HasValue && (deny ? Trial.DenialFailed : Trial.Reached))
            {
                if (pending.HasValue) Ledger.Gap();
                Ledger.Mark(frame);
            }
            if (Trial.Done && pending.HasValue) Ledger.Gap();
        }

        internal void Behavior(EntityManager em, ResidentReader reader, uint frame, bool before)
        {
            if (!Trial.Watching) return;
            if (before)
            {
                if (pending.HasValue) Ledger.Gap();
                pending = Read(em, reader, frame, false) ? (uint?)frame : null;
                return;
            }
            if (!pending.HasValue && frame == Ledger.Paid) return;
            if (pending != frame) Ledger.Gap();
            if (Read(em, reader, frame, pending == frame) && pending == frame) Brackets++;
            pending = null;
        }
    }
}
