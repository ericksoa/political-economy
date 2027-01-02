using System;
using CivicObserver;

internal static class Checks
{
    private static int tested;

    private static void Check(bool ok, string test)
    {
        if (!ok) throw new InvalidOperationException(test);
        tested++;
    }

    private static Observation Read(string id, string household, int? money, string place)
    {
        return new Observation {
            Resident = id, Citizen = "Test resident", Clock = "Day 1",
            LocationId = place, EmployerId = "#80.3",
            HouseholdId = household, Money = money, Location = place,
            Profile = "Adult", Household = household, Home = "Home",
            Workplace = "Office", Occupation = "Worker", Position = "Unknown",
            Purpose = "Work", Members = 1, Income = 100, Rent = 25,
            Goods = 3, Consumption = 1, Shopping = 4,
            EmployerPayroll = 500, EmployerProfit = 60
        };
    }

    private static Purchase Sale()
    {
        return new Purchase {
            Payer = "#90.4", Holder = "Second member #8.1", Seller = "#32.1", Clock = "Frame 9",
            Product = "Food", Quantity = 7, Bought = true, Online = false,
            Incomplete = false, Competing = false,
            Before = new Accounts { Payer = 3015, Seller = 100, Stock = 40, Resources = 0, Shopping = 0, Day = 2 },
            After = new Accounts { Payer = 2315, Seller = 800, Stock = 33, Resources = 700, Shopping = 700, Day = 2 }
        };
    }

    private static void CheckPurchases()
    {
        var p = Sale();
        Check(p.Finding == "Record, cash and stock agree" && p.Debit == 700 && p.StockOut == 7 &&
            p.HouseholdActivity, "amount need not equal payment");
        p.Bought = false;
        p.Online = true;
        Check(p.CashMatched && p.Finding == "Cash matches / request only", "balanced online request still has no receipt");
        p.Before.Payer = 2684;
        p.After.Payer = 1427;
        p.Before.Seller = -161876;
        p.After.Seller = -160619;
        p.Before.Stock = 7775;
        p.After.Stock = 7759;
        p.Quantity = 93;
        p.After.Shopping = 1256;
        p.After.Resources = 1256;
        Check(p.Debit == 1257 && p.CashMatched && p.StockOut == 16 &&
            p.Detail.Contains("-1 ") && p.Detail.EndsWith("-77"), "Martin net flows and differences");
        p.Before.Payer = 2992;
        p.After.Payer = 2312;
        p.After.Shopping = 680;
        p.After.Resources = 680;
        p.Quantity = 99;
        p.Before.Seller = p.After.Seller = p.Before.Stock = p.After.Stock = 0;
        Check(!p.CashMatched && p.Finding.StartsWith("Request only"), "Carter debit with unchanged target");
        p.Holder = null;
        p.Seller = null;
        p.Before.Seller = p.After.Seller = p.Before.Stock = p.After.Stock = null;
        Check(p.Finding == "Unlinked household change", "Carter cash and resources without seller");
        p = Sale();
        p.Competing = true;
        Check(p.Finding.Contains("competing"), "two purchase records");
        p = Sale();
        p.Incomplete = true;
        Check(p.Finding.Contains("incomplete"), "unverified household membership");
        p = Sale();
        p.After.Seller = 790;
        Check(p.Finding.Contains("cash gap +10"), "unexplained fee");
        p.After.Seller = 1500;
        Check(p.Finding.Contains("cash gap -700"), "extra seller inflow");
        p = Sale();
        p.After.Stock = p.Before.Stock;
        Check(p.Finding.Contains("stock differs"), "stock mismatch");
        p = Sale();
        p.After.Payer = p.Before.Payer;
        Check(p.Finding.Contains("no net debit"), "retained record without new payment");
        p = Sale();
        p.Before.Seller = null;
        Check(p.Finding.Contains("missing account"), "missing seller cash");
        p = Sale();
        p.After.Stock = null;
        Check(p.Finding.Contains("missing account"), "missing stock");
        p = Sale();
        p.After.Day++;
        Check(!p.ShoppingChange.HasValue && p.Finding.Contains("day changed"), "shopping day roll");
        p = Sale();
        p.After.Shopping = 0;
        Check(p.Finding.Contains("household mismatch"), "shopping total missing change");
        p = Sale();
        p.After.Resources = 0;
        Check(p.Finding.Contains("household mismatch"), "no household resource gain");
        p = Sale();
        p.Seller = p.Payer;
        Check(p.Finding.Contains("invalid record"), "same account");
        Check(Purchase.Pair(null, 0) == "?  ->  0    (?)", "zero distinct from missing");
        Check(Purchase.Change(int.MinValue, int.MaxValue) == 4294967295L, "large cash change");
        p = Sale();
        p.After = p.Before;
        Check(!p.Show(true) && p.Show(false), "differentiate retained and fresh records without a debit");
        p.Competing = true;
        Check(p.Show(true), "conflict cannot leave a previous match on screen");
        p = Sale();
        p.Bought = false;
        p.After = p.Before;
        Check(!p.Show(false), "idle request does not overwrite last activity");
        var roster = new[] { "#7.1", "#8.1" };
        Check(Purchase.SameRoster(roster, new[] { "#8.1", "#7.1" }), "member order");
        Check(!Purchase.SameRoster(roster, new[] { "#7.2", "#8.1" }), "same-size household changed");
        Check(!Purchase.SameRoster(roster, new[] { "#7.1", "#7.1" }), "duplicate members");
    }

    private static void CheckDecision()
    {
        var ready = Sale();
        Check(!Decision.Eligible(ready, true, true), "already purchased");
        ready.Bought = false;
        Check(Decision.Eligible(ready, true, true), "request may proceed");
        Check(!Decision.Eligible(ready, false, true), "another shopper");
        Check(!Decision.Eligible(ready, true, false), "route still pending");
        ready.Incomplete = true;
        Check(!Decision.Eligible(ready, true, true), "changed roster");
        ready.Incomplete = false;
        ready.Competing = true;
        Check(!Decision.Eligible(ready, true, true), "two simultaneous requests");
        ready.Competing = false;
        ready.Seller = ready.Payer;
        Check(!Decision.Eligible(ready, true, true), "seller cannot be payer");
        var idle = Sale();
        idle.Bought = false;
        idle.After = idle.Before;
        var retry = Sale();
        retry.Bought = false;
        var d = new Decision();
        Check(d.Mode == Choice.Unchanged && d.CanArm, "off by default");
        d.Arm(Choice.Allow);
        d.Arm(Choice.Unchanged);
        Check(d.Mode == Choice.Unchanged, "cancel before request");
        d.Arm(Choice.Defer);
        d.Begin(123);
        d.Arm(Choice.Allow);
        Check(d.Mode == Choice.Defer && !d.CanArm, "one-shot choice");
        d.Finish(123, idle, true, true);
        Check(d.Restored && d.Next == null, "zero debit alone is not success");
        d.Finish(139, retry, true, true);
        Check(d.Status == "Debit on next update" && d.First.Debit == 0 && d.Next.Debit == 700, "matched retry");
        d.Finish(155, idle, true, false);
        Check(d.Next == retry, "no overwrite");
        foreach (var mode in new[] { Choice.Unchanged, Choice.Allow })
        {
            var control = new Decision();
            control.Arm(mode);
            control.Begin(10);
            control.Finish(10, retry, false, false);
            control.Finish(26, idle, false, false);
            Check(control.Status == "No route change" && !control.Restored, mode + " comparison");
        }
        for (int i = 0; i < 6; i++)
        {
            d = new Decision();
            d.Arm(Choice.Defer);
            d.Begin(20);
            d.Finish(20, i == 0 ? retry : idle, i != 1, i != 2);
            d.Finish(i == 3 ? 52u : 36u, i == 4 ? idle : retry, true, i != 5);
            Check(d.Stop != null || d.Status != "Debit on next update", "reject ambiguous delay " + i);
        }
        d = new Decision();
        d.Arm(Choice.Defer);
        d.Begin(40);
        d.Finish(40, idle, true, true);
        retry.Before.Payer--;
        d.Finish(56, retry, true, true);
        Check(d.Status == "Household changed before retry", "intervening debit");
        Check(Decision.Flows(idle) == "0  /  0  /  0  /  0", "zero update visible");
        Check(Decision.Flows(null) == "Waiting", "missing update separate from zero");
    }

    private static HouseholdFacts Profile()
    {
        return new HouseholdFacts { People = 3, Dependents = 1, Income = 2400, Rent = 52,
            Cash = 2684, Goods = 51, DailyUse = 2816, Shopping = 1260, Health = 63,
            Role = "student", Memory = null, RecentShortage = false, RecentStrain = false,
            Traits = Disposition.FromCitizen(172, 388) };
    }

    private static void CheckAgency()
    {
        var a = Profile();
        var b = Profile();
        var disabled = new AdvanceChoice();
        disabled.Refresh(27, a, string.Empty);
        Check(!disabled.Ready(28, a) && !disabled.Waiting && disabled.Attempts == 0,
            "empty model cannot generate or arm a decision");
        var stocked = Profile();
        stocked.Goods = stocked.DailyUse;
        disabled.Refresh(28, stocked, "qwen3:1.7b");
        Check(!disabled.Waiting && disabled.Attempts == 0, "adequate supplies skip inference");
        Check(a.Prompt() == b.Prompt(), "same individual and facts");
        b.Traits = Disposition.FromCitizen(171, 388);
        Check(a.Traits.Summary != b.Traits.Summary && !AdvanceChoice.SameSituation(a, b), "different dispositions");
        b = Profile();
        b.Role = "worker";
        Check(a.Traits.Summary == b.Traits.Summary && a.Protect > b.Protect &&
            a.Replenish < b.Replenish && !AdvanceChoice.SameSituation(a, b), "changing role");
        b = Profile();
        b.Dependents++;
        Check(!AdvanceChoice.SameSituation(a, b), "dependent change");
        b = Profile();
        b.Health = 28;
        Check(!AdvanceChoice.SameSituation(a, b) && b.Replenish > a.Replenish, "health pressure");
        b = Profile();
        b.Memory = "previous delay with resources exhausted";
        b.RecentShortage = true;
        Check(!AdvanceChoice.SameSituation(a, b) && b.Replenish > a.Replenish, "last experience");
        b = Profile();
        b.RecentStrain = true;
        Check(b.Protect > a.Protect, "recent cash strain");
        b = Profile();
        b.Cash = 1;
        Check(b.Rule == Choice.Allow, "needs first when depleted");
        b.Goods = 300;
        Check(b.Rule == Choice.Defer, "protect rent when well supplied");
        var r = new ModelAnswer { Action = Choice.Defer, Reason = "test", ElapsedMs = 80 };
        Check(AdvanceChoice.Usable(20, 5, 12, r, a, Profile()), "earlier answer");
        var changed = Profile();
        changed.Goods++;
        Check(!AdvanceChoice.Usable(20, 5, 12, r, a, changed), "same scarcity band, different supply");
        changed = Profile();
        changed.Rent++;
        Check(!AdvanceChoice.Usable(20, 5, 12, r, a, changed), "same pressure, different rent");
        changed = Profile();
        changed.Health++;
        Check(!AdvanceChoice.Usable(20, 5, 12, r, a, changed), "changed health");
        var live = Profile();
        live.Live = changed.Live = true;
        live.Health = 71;
        changed.Health = 72;
        Check(live.Prompt() == changed.Prompt() && AdvanceChoice.Usable(20, 5, 12, r, live, changed),
            "live 71 to 72 does not invalidate the identical prompt");
        changed.Health = 39;
        Check(live.Prompt() != changed.Prompt() && !AdvanceChoice.Usable(20, 5, 12, r, live, changed),
            "health threshold invalidates advance instruction");
        Check(live.Prompt() != a.Prompt(), "exact benchmark health kept separate");
        changed = Profile();
        changed.Live = true;
        changed.Cash += 74;
        changed.Rent -= 1;
        changed.Goods -= 1;
        Check(AdvanceChoice.SameSituation(live, changed) && live.Prompt() == changed.Prompt(),
            "same live budget and supply facts");
        changed.Cash = 500;
        Check(!AdvanceChoice.SameSituation(live, changed) && live.Prompt() != changed.Prompt(),
            "new cash pressure invalidates answer even if rule stays allow");
        changed.Cash = live.Cash;
        changed.Goods = 0;
        Check(!AdvanceChoice.SameSituation(live, changed), "empty is different from low");
        changed.Goods = 999;
        Check(!AdvanceChoice.SameSituation(live, changed), "replenishment cancels old advice");
        changed = Profile();
        changed.Cash++;
        Check(!AdvanceChoice.Usable(20, 5, 12, r, a, changed), "changed balance");
        Check(!AdvanceChoice.Usable(20, 5, 20, r, a, a), "same tick is late");
        Check(!AdvanceChoice.Usable(4, 5, 12, r, a, a), "rewind");
        Check(!AdvanceChoice.Usable(10928, 5, 12, r, a, a), "expired");
        Check(!AdvanceChoice.Usable(20, 5, 12, null, a, a), "missing response");
        Check(!AdvanceChoice.Usable(20, 5, 12, r, a, b), "changed circumstances");
        r.ElapsedMs = LocalModel.DeadlineMs;
        Check(!AdvanceChoice.Usable(20, 5, 12, r, a, a), "timeout");
        Check(!BuyingWindow.ReadyForNext(116, 100, true, 1), "retry excluded");
        Check(!BuyingWindow.ReadyForNext(1940, 100, false, 1), "request must clear");
        Check(BuyingWindow.ReadyForNext(1940, 100, true, 1), "after follow-up");
        Check(BuyingWindow.ReadyForNext(1940, 100, true, 2), "third opportunity after clearance");
        Check(BuyingWindow.ReadyForNext(5190, 100, true, 12), "ongoing household session");
        Check(!BuyingWindow.ReadyForNext(5190, 100, false, 12), "ongoing request cannot be repeated");
        Check(!BuyingWindow.ReadyForNext(5190, 100, true, 0), "no previous opportunity");
        string wire = "{\"model\":\"test\",\"done\":true,\"done_reason\":\"stop\",\"response\":\"{\\\"choice\\\":\\\"allow\\\",\\\"reason\\\":\\\"Need supplies.\\\"}\"}";
        Check(LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire)).Action == Choice.Allow, "bounded answer");
        foreach (var q in new[] { LocalModel.Question.Elect, LocalModel.Question.Allocate,
            LocalModel.Question.Offer, LocalModel.Question.Report })
        {
            string word = q == LocalModel.Question.Elect ? "jobs" : q == LocalModel.Question.Allocate ?
                "supplies" : q == LocalModel.Question.Offer ? "accept" : "reserve";
            var answer = LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire.Replace("allow", word)), q);
            Check(!answer.Valid && answer.Selection == word && answer.Vote == Ballot.Pending,
                "civic answer is not a checkout or a personal ballot");
            bool reject = false;
            try { LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire), q); }
            catch (System.IO.InvalidDataException) { reject = true; }
            Check(reject, "only valid choices for " + q);
        }
        foreach (var item in new[] { "regular", "premium", "pause" })
        {
            var offer = LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire.Replace("allow", item)),
                LocalModel.Question.Post);
            Check(offer.Selection == item && !offer.Valid, "firm output " + item);
        }
        bool invalidChoice = false;
        try { LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire.Replace("allow", "local")),
            LocalModel.Question.LongOnly); }
        catch (System.IO.InvalidDataException) { invalidChoice = true; }
        Check(invalidChoice, "cannot take an unfunded short job");
        var vote = LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire.Replace("allow", "reserve")), true);
        Check(vote.Vote == Ballot.Reserve && !vote.Valid, "votes cannot arm a purchase");
        bool refused = false;
        try { LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(wire), true); }
        catch (System.IO.InvalidDataException) { refused = true; }
        Check(refused, "purchase choices cannot be votes");
        foreach (string bad in new[] { wire.Replace("allow", "buy"), wire.Replace("allow", "restock"), wire.Replace("test", "wrong"),
            wire.Replace("stop", "length"), wire.Replace("Need supplies.", " "), wire.Replace("true", "false") })
        {
            bool rejected = false;
            try { LocalModel.Parse("test", System.Text.Encoding.UTF8.GetBytes(bad)); }
            catch (System.IO.InvalidDataException) { rejected = true; }
            Check(rejected, "reject outside response contract");
        }
    }

    public static void Main()
    {
        MonthStoryChecks.Run(Check);
        VisitChecks.Run(Check);
        Check(Observation.Amount(null) == "Unknown", "missing amount");
        Check(Observation.Amount(0) == "0", "observed zero");
        Check(Observation.Stamp(2026, 0.5f, 23) == "2026  12:00   |   Frame 23", "half day");
        Check(Observation.Stamp(2026, float.NaN, 10) == "Frame 10", "missing time");
        Check(Observation.Stamp(2026, 1f, 11).Contains("00:00"), "midnight");
        Check(Observation.DisplayLabel(null, "#4.7") == "#4.7", "no rendered name");
        Check(Observation.DisplayLabel("City Fire House", "#425618.1") ==
            "City Fire House  #425618.1", "short workplace label");
        string large = Observation.DisplayLabel("Mediterranean Heritage Medium Density Housing", "#123456.7");
        Check(large.StartsWith("#123456.7  ") && large.EndsWith("...") && large.Length <= 30,
            "visible identity on long housing label");
        Check(Observation.DisplayLabel(new string('A', 20), "#123456.7").Length <= 30,
            "include the two spaces in the label width");
        var start = Read("#7.1", "#90.4", 150, "Home");
        var next = Read("#7.1", "#90.4", 120, "Home");
        var watch = new Watch();
        watch.TogglePin();
        Check(!watch.Pinned, "cannot pin an empty selection");
        watch.Observe(start);
        Check(watch.LastChange == null, "first sample");
        watch.TogglePin();
        Check(watch.Pinned, "pin selected resident");
        watch.Observe(next);
        Check(watch.Pinned, "pin survives a new sample of the same resident");
        Check(watch.LastBalance == "Day 1   Balance -30", "difference without attributing a sale");
        next = Read("#7.1", "#90.4", 120, "Home");
        next.Location = "Renamed home";
        next.Workplace = "Renamed office";
        watch.Observe(next);
        Check(watch.LastChange == null, "rename cannot imply a trip or a job change");
        var moved = Read("#7.1", "#90.4", 144, "Vehicle");
        watch.Observe(moved);
        Check(watch.LastChange == "Day 1   Previously at Renamed home", "departure");
        Check(watch.LastBalance == "Day 1   Balance +24", "balance and trip may change together");
        watch.Observe(Read("#7.1", "#90.4", 120, "Work"));
        Check(watch.LastChange == "Day 1   Previously at Vehicle", "arrival");
        var job = Read("#7.1", "#90.4", 120, "Work");
        job.EmployerId = "#81.1";
        watch.Observe(job);
        Check(watch.LastChange.Contains("Work or school"), "new employer in the same building");
        watch.Observe(Read("#7.1", "#91.2", 600, "Work"));
        Check(watch.LastBalance == null, "drop previous household balance on family change");
        Check(watch.LastChange.Contains("Household reference changed"), "household boundary");
        watch.Observe(Read("#7.2", "#91.2", 200, "Work"));
        Check(watch.LastChange == null, "reused index, different entity version");
        Check(!watch.Pinned, "pin cannot transfer to a recycled entity");
        watch.Observe(Read("#7.2", "#91.2", 0, "Work"));
        watch.Observe(Read("#7.2", "#91.2", null, "Work"));
        Check(watch.LastBalance == null, "stale balance hidden on missing data");
        Check(Observation.BalanceChange(start, Read("#7.1", "#90.4", null, "Home")) == null,
            "missing balance is not spending");
        Check(Observation.BalanceChange(start, Read("#7.1", "#19.3", 0, "Home")) == null,
            "different household");
        Check(Observation.BalanceChange(Read("A", "H", int.MinValue, "X"),
            Read("A", "H", int.MaxValue, "X")) == "Balance +4,294,967,295", "wide subtraction");
        watch.TogglePin();
        watch.TogglePin();
        Check(!watch.Pinned, "release pin");
        watch.TogglePin();
        watch.Clear();
        Check(!watch.Pinned && watch.LastBalance == null, "clear session-only information");
        Check(watch.Latest == null && watch.LastChange == null, "clear at city transition");
        watch.Observe(Read("#3.1", "#90.4", 1, "Vehicle"));
        var gap = Read("#3.1", "#90.4", 1, "Unknown");
        gap.LocationId = null;
        watch.Observe(gap);
        Check(watch.Pinned == false && watch.LastChange.Contains("Location unavailable"), "location gap");
        watch.Observe(Read("#3.1", "#90.4", 1, "On map"));
        Check(watch.LastChange.Contains("reacquired after gap"), "do not invent transition through a gap");
        CheckPurchases();
        CheckDecision();
        CheckAgency();
        CouncilChecks.Run(Check);
        SharedSellerChecks.Run(Check);
        ReceiptWindowChecks.Run(Check);
        ReceiptRuleChecks.Run(Check);
        ReverseFlowsChecks.Run(Check);
        SupplyLedgerChecks.Run(Check);
        FoodLedgerChecks.Run(Check);
        FoodShadowChecks.Run(Check);
        RecoveryChecks.Run(Check);
        FirmChecks.Run(Check);
        LearningChecks.Run(Check);
        PolicyChecks.Run(Check);
        ElectionChecks.Run(Check);
        WealthChecks.Run(Check);
        JobsChecks.Run(Check);
        WarehouseChecks.Run(Check);
        MarginsChecks.Run(Check);
        WholesaleChecks.Run(Check);
        ReliabilityChecks.Run(Check);
        QualityChecks.Run(Check);
        RefillChecks.Run(Check);
        LiquidityChecks.Run(Check);
        CreditChecks.Run(Check);
        BankingChecks.Run(Check);
        DebtChecks.Run(Check);
        FramingChecks.Run(Check);
        PriceChecks.Run(Check);
        SequenceChecks.Run(Check);
        CapacityChecks.Run(Check);
        FirmBatchChecks.Run(Check);
        TransferChecks.Run(Check);
        LaborBookChecks.Run(Check);
        CapitalAccountChecks.Run(Check);
        DecisionClientChecks.Run(Check);
        var automated = new LaborBook(5000, 5000, true, false);
        Check(automated.Reserve(0, 0, 36, false) && !automated.CanOffer(0, 36) &&
            automated.Reserve(1, 1, 36, false) && automated.CanOffer(1, 36),
            "an automated slot reduces only that producer's vacancies");
        Check(LocalModel.Permitted(LocalModel.Question.Invest, "invest") &&
            LocalModel.Permitted(LocalModel.Question.Invest, "retain") &&
            !LocalModel.Permitted(LocalModel.Question.Invest, "pay"), "investment choices cannot command a transfer");
        NeighborhoodChecks.Run(Check);
        var isolated = Profile();
        var neighbors = Profile();
        neighbors.Neighbors = Ballot.Reserve;
        Check(isolated.BallotPrompt() == neighbors.BallotPrompt(), "no peer cue during voting");
        Check(isolated.Prompt() != neighbors.Prompt() && !AdvanceChoice.SameSituation(isolated, neighbors),
            "peer cue invalidates old plan");
        isolated.Neighbors = Ballot.Restock;
        Check(!AdvanceChoice.SameSituation(isolated, neighbors) && isolated.Prompt().Contains("restocking supplies"),
            "opposite priority invalidates old plan");
        var voter = Profile();
        voter.Live = true;
        voter.Traits = new Disposition(95, 90, 35, 5);
        voter.Role = "worker";
        string votePrompt = voter.BallotPrompt();
        Check(voter.PeerWeight == 0 && voter.Replenish == 56, "private restock motive");
        voter.Neighbors = Ballot.Restock;
        Check(voter.PeerWeight == 5 && voter.Prompt().Contains("Restocking matters 61/100") &&
            voter.BallotPrompt() == votePrompt, "weighted cue is shopping only");
        voter.Neighbors = Ballot.Reserve;
        Check(voter.Prompt().Contains("Protecting cash matters 51/100") &&
            voter.Prompt().Contains("Restocking matters 56/100"), "only recommended motive changes");
        voter.Traits = new Disposition(95, 99, 100, 5);
        voter.Cash = 1;
        Check(voter.PeerWeight == 15 && voter.Prompt().Contains("Protecting cash matters 100/100"),
            "cap weighted motive");
        var usageGap = Profile();
        usageGap.Neighborhood = usageGap.Live = true;
        usageGap.Goods = usageGap.DailyUse = 0;
        var prior = Profile();
        prior.Neighborhood = prior.Live = true;
        prior.Goods = prior.DailyUse = 0;
        prior.RecentUse = 2816;
        Check(prior.Replenish > usageGap.Replenish && prior.Prompt().Contains("2816") &&
            !AdvanceChoice.SameSituation(usageGap, prior), "bounded recent use distinct from current zero");
        usageGap.RecentUse = 2816;
        usageGap.AdvisoryTrust = 2;
        usageGap.Neighbors = prior.Neighbors = Ballot.Restock;
        Check(!AdvanceChoice.SameSituation(prior, usageGap) && usageGap.Prompt() != prior.Prompt(), "trust changes the cue");
        var resident = Profile();
        resident.Role = "worker";
        resident.Traits = new Disposition(60, 60, 60, 45);
        resident.Dependents = 0;
        string trustRelief = CivicPriorities.Ballot(resident, 0, 3, -4, true);
        Check(trustRelief.Contains("is very important") &&
            trustRelief != CivicPriorities.Ballot(resident, 0, -4, 3, true),
            "candidate trust affects program description");
        Check(CivicPriorities.Offer(resident, 0, 20, true).Contains("earn 20") &&
            CivicPriorities.Offer(resident, 0, 40, true).Contains("earn 40"),
            "only the legislated wage is offered");
        var ring = new Rotation();
        int nextSeat = -1;
        foreach (int expected in new[] { 0, 2, 3, 0, 2 })
        {
            Check(ring.Dispatch(4, i => { nextSeat = i; return i != 1; }) && nextSeat == expected,
                "rotate among ready adults");
            Check(!ring.Dispatch(4, i => false), "busy slot has no effect on rotation");
        }
        using (var gate = new System.Threading.ManualResetEvent(false))
        {
            var pending = Inference.TryStart(() => { gate.WaitOne(2000); return new ModelAnswer(); });
            Check(pending != null && Inference.TryStart(() => null) == null, "one worker even across a reset");
            gate.Set();
            Check(pending.Wait(3000) && Inference.TryStart(() => null).Wait(3000), "slot released at completion");
        }
        Console.WriteLine("Passed {0} observation checks.", tested);
    }
}
