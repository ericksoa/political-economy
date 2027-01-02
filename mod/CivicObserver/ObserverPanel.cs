using System.Globalization;
using UnityEngine;

namespace CivicObserver
{
    // Drawing never queries the game world or changes the game's selection.
    public sealed partial class ObserverPanel : MonoBehaviour
    {
        internal Watch Data;
        internal PurchaseProbe Purchases;
        internal string Status, BuildingNote;
        internal bool StartBuilding, StartNeighborhood, StartLabor;
        internal bool StartCapital, AllowMachines, SwapOwners, StartScored;
        private bool preferScored;
        private bool showCapital, capitalConsent;
        private bool showLabor, timing;
        private string[] metrics;
        private float nextTiming;
        private bool confirm, showHomes;
        internal uint SampleFrame, RequestFrame;
        internal Society Group;
        internal bool StartTrace, FollowOrder, CheckRefunds;
        internal ReceiptAudit Trace;
        internal int AccessMode;
        private bool accessMenu;
        private int home, member;
        private bool follow;

        internal void ClearRequest()
        {
            ClearRecovery();
            ClearFirms();
            StartTrace = FollowOrder = CheckRefunds = receiptDetail = false;
            ClearRefundView();
            ClearAccessView();
            ClearSupplyView();
            accessMenu = false;
            AccessMode = 0;
            viewedOrder = null;
            receiptIndex = 0;
            StartBuilding = StartNeighborhood = confirm = showHomes = false;
            inspectedBid = null;
            timing = false;
            metrics = null;
            StartLabor = showLabor = StartScored = preferScored = false;
            StartCapital = showCapital = capitalConsent = SwapOwners = capitalProof = false;
            AllowMachines = true;
            capitalFirm = 0;
            BuildingNote = null;
            home = member = 0;
            follow = false;
        }
        private const float Width = 430f;
        private const float FullHeight = 966f;
        private const float Bar = 42f;
        private Rect bounds;
        private bool folded;
        private GUIStyle title, label, value, small, accent, button, empty, prose;
        private int page;
        private static readonly Color Ink = new Color(0.042f, 0.105f, 0.128f, 0.97f);
        private static readonly Color Strip = new Color(0.075f, 0.193f, 0.215f);
        private static readonly Color Aqua = new Color(0.49f, 0.92f, 0.80f);
        private static readonly Color Pale = new Color(0.72f, 0.81f, 0.83f);

        private static GUIStyle Text(int size, Color color, bool bold)
        {
            var s = new GUIStyle(GUI.skin.label);
            s.fontSize = size;
            s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            s.alignment = TextAnchor.MiddleLeft;
            s.clipping = TextClipping.Clip;
            s.wordWrap = false;
            s.richText = false;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.normal.textColor = color;
            return s;
        }

        private void InitStyles()
        {
            empty = new GUIStyle();
            title = Text(17, Color.white, true);
            label = Text(13, Pale, false);
            value = Text(13, Color.white, false);
            small = Text(12, Pale, false);
            prose = Text(12, Color.white, false);
            prose.wordWrap = true;
            prose.alignment = TextAnchor.UpperLeft;
            accent = Text(12, Aqua, true);
            button = Text(13, Color.white, true);
            button.alignment = TextAnchor.MiddleCenter;
        }

        private static void Fill(Rect box, Color tint)
        {
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private bool Click(float x, float w, string text, float y = 7)
        {
            var box = new Rect(x, y, w, 28);
            bool hover = box.Contains(Event.current.mousePosition);
            Fill(box, hover ? new Color(0.12f, 0.46f, 0.43f) : new Color(0.11f, 0.33f, 0.34f));
            return GUI.Button(box, text, button);
        }

        private void OnGUI()
        {
            if (Data == null || !ResidentSystem.Active || Screen.height < 1 || Screen.width < 1) return;
            if (title == null) InitStyles();
            var oldMatrix = GUI.matrix;
            int oldDepth = GUI.depth;
            var oldColor = GUI.color;
            try
            {
                if (DrawMonth()) return;
                float scale = Mathf.Min(Mathf.Clamp(Screen.height / 990f, 0.9f, 2.3f),
                    Screen.width / (Width + 12f), Screen.height / (FullHeight + 12f));
                float wide = Screen.width / scale;
                float high = Screen.height / scale;
                if (bounds.width == 0) bounds = new Rect(wide - Width - 24, 82, Width, Bar);
                bounds.height = folded || Data.Latest == null ? Bar : FullHeight;
                bounds.x = Mathf.Clamp(bounds.x, 4f, wide - Width - 4f);
                bounds.y = Mathf.Clamp(bounds.y, 4f, high - bounds.height - 4f);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                GUI.depth = -90;
                GUI.color = Color.white;
                bounds = GUI.Window(GetInstanceID(), bounds, Draw, GUIContent.none, empty);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.depth = oldDepth;
                GUI.color = oldColor;
            }
        }

        private void Section(float y, string text)
        {
            Fill(new Rect(16, y, Width - 32, 1), Strip);
            GUI.Label(new Rect(16, y + 3, Width - 32, 20), text, accent);
        }

        private void Row(float y, string field, string text)
        {
            GUI.Label(new Rect(16, y, 126, 21), field, label);
            GUI.Label(new Rect(148, y, Width - 162, 21), text ?? "Unknown", value);
        }

        private void Draw(int id)
        {
            Fill(new Rect(0, 0, Width, bounds.height), Ink);
            Fill(new Rect(0, 0, Width, Bar), Strip);
            Fill(new Rect(0, 0, 4, Bar), Aqua);
            GUI.Label(new Rect(16, 6, 150, 29), "Civic Observer", title);
            var s = Data.Latest;
            if (s == null)
                GUI.Label(new Rect(155, 6, Width - 175, 29), Status ?? "Select a citizen", small);
            else
            {
                string mode = Judgment != null ? (Judgment.Financing ? "Financing" : "Judgment") :
                    Firms != null ? "Firms" : Recovery != null ? "Recovery" : Trace != null ? "Trace" : Group != null ? (Group.Model == DecisionClient.Model ? "Decision 8B" : "Society") :
                    Purchases.Lab.Session != null && !Purchases.Lab.Session.Finished ? "Nemotron" :
                    Data.Pinned ? "Pinned" : "Selected";
                if (Data.Pinned)
                {
                    if (Click(151, 108, timing ? "Back" : mode)) { timing = !timing; metrics = null; }
                }
                else GUI.Label(new Rect(158, 7, 109, 28), mode, accent);
                if (Click(266, 84, Data.Pinned ? "Release" : "Pin"))
                {
                    Data.TogglePin();
                    if (!Data.Pinned)
                    {
                        if (Group != null) Group.Stopping = true;
                        if (Trace != null) Trace.Stopping = true;
                        ClearRequest();
                        Purchases.Lab.Reset();
                    }
                }
            }
            if (s != null && Click(355, 66, folded ? "Show" : "Hide")) folded = !folded;
            GUI.DragWindow(new Rect(0, 0, 145, Bar));
            if (folded || s == null || bounds.height < FullHeight) return;

            if (timing && Inference.Current != null)
            {
                if (metrics == null || Time.realtimeSinceStartup >= nextTiming)
                {
                    metrics = Inference.Current.Read();
                    nextTiming = Time.realtimeSinceStartup + 0.5f;
                }
                GUI.Label(new Rect(16, 48, 398, 24), "Session timing", title);
                GUI.Label(new Rect(16, 77, 398, 22), s.Clock, small);
                Section(112, "SIMULATION   /   CURRENT SPEED");
                Row(142, "Samples", metrics[0]);
                Row(168, "Frame p50 / p95", metrics[1]);
                Row(194, "Throughput", metrics[2]);
                Section(238, "LOCAL MODEL   /   COMPLETED CALLS");
                Row(268, "Requests", metrics[3]);
                Row(294, "Call p50 / p95", metrics[4]);
                Row(320, "Reported tokens", metrics[5]);
                Row(346, "Missing counts", metrics[6]);
                GUI.Label(new Rect(16, 390, 394, 125),
                    "Percentiles use up to 4,096 recent Unity frame samples and 512 calls. " +
                    "Speed changes reset frame statistics. Call times exclude the queue. " +
                    "These counts include plans that may never be used. Check the action and payment separately.", prose);
                return;
            }
            if (Judgment != null)
            {
                if (Judgment.Financing) DrawFinancing();
                else DrawJudgment();
                return;
            }
            if (Firms != null)
            {
                DrawFirms();
                return;
            }
            if (Recovery != null)
            {
                DrawRecovery();
                return;
            }
            if (Trace != null)
            {
                if (Trace.Supply != null)
                {
                    DrawSupplyStudy();
                    if (CanRecover(Trace))
                    {
                        Fill(new Rect(16, 100, 398, 35), Ink);
                        if (Click(16, 398, "Replay this failure with Decision 8B", 102))
                            StartRecovery = true;
                    }
                }
                else if (Trace.Access != null) DrawAccessTrial();
                else if (Trace.Refunds != null) DrawRefunds();
                else if (Trace.Order != null) DrawOrderTrail();
                else DrawReceipts(s);
                return;
            }
            if (Group != null)
            {
                if (Group.District != null) DrawNeighborhood(s);
                else DrawSociety(s);
                return;
            }
            GUI.Label(new Rect(16, 48, Width - 32, 25), s.Citizen, title);
            GUI.Label(new Rect(16, 74, Width - 32, 20), s.Profile, label);
            GUI.Label(new Rect(16, 94, Width - 32, 20), s.Clock, small);
            Section(120, "MOVEMENT");
            Row(143, "Location", s.Location);
            Row(164, "Map position", s.Position);
            Row(185, "Trip purpose", s.Purpose);
            Section(211, "HOUSEHOLD   /   RAW GAME VALUES");
            Row(234, "Household", s.Household + "    Members: " + Observation.Amount(s.Members));
            Row(255, "Home", s.Home);
            Row(276, "Money", Observation.Amount(s.Money));
            Row(297, "Income / rent", Observation.Amount(s.Income) + "   /   " + Observation.Amount(s.Rent));
            Row(318, "Resources / use", Observation.Amount(s.Goods) + "   /   " + Observation.Amount(s.Consumption));
            Row(339, "Prior day shopping", s.Shopping.HasValue
                ? s.Shopping.Value.ToString("N0", CultureInfo.InvariantCulture) : "Unknown");
            Section(365, "WORK OR STUDY   /   COMPANY TOTALS");
            Row(388, "Role", s.Occupation);
            Row(409, "Site", s.Workplace);
            Row(430, "Payroll / profit", Observation.Amount(s.EmployerPayroll) + "   /   " + Observation.Amount(s.EmployerProfit));
            var session = Purchases.Lab.Session;
            if (session == null)
            {
                Section(457, "LAST OBSERVED CHANGES");
                GUI.Label(new Rect(16, 482, Width - 32, 21), Data.LastChange ?? "No change in location, trip, household ID or work/school", value);
                GUI.Label(new Rect(16, 504, Width - 32, 21), Data.LastBalance ?? "No balance change observed", value);
            }
            else
            {
                DrawSession(session);
                return;
            }
            if (confirm && Data.Pinned && Purchases.Lab.Buttons)
            {
                DrawConsent();
                return;
            }
            confirm = preferScored = false;
            if (accessMenu && Data.Pinned && Purchases.Lab.Buttons && Purchases.Lab.Manual)
            {
                DrawAccessChoice();
                return;
            }
            accessMenu = false;
            DrawPurchase(s);
            DrawDecision();
        }

        private static readonly Color Gold = new Color(0.99f, 0.75f, 0.38f);
        private static string Advice(Ballot b)
        {
            return b == Ballot.Abstain ? "No advice" : b.ToString();
        }

        private void DrawConsent()
        {
            if (capitalConsent)
            {
                Section(539, "FIRM OWNERSHIP   /   PROJECT CASH");
                GUI.Label(new Rect(16, 568, 398, 34), "Fund report production?", title);
                GUI.Label(new Rect(16, 610, 396, 173),
                    "Includes council transfers and labor pay. Each term another company buys up to four reports at 60 each. Half of eligible earnings goes to household owners.\n\n" +
                    "When enabled, each producer can pay a supplier 24 from project cash. Starting next term a machine replaces one of its two paid openings for two terms. Regular jobs stay intact. Saves can keep cash changes. Stop, release or reload erases ownership, machines and project books.", prose);
                if (Click(16, 398, SwapOwners ? "A   Worker owners     /     B   Investors" :
                    "A   Investors     /     B   Worker owners", 785)) SwapOwners = !SwapOwners;
                if (Click(16, 398, AllowMachines ? "Automation     /     Firms decide" :
                    "Automation     /     Manual only", 822)) AllowMachines = !AllowMachines;
                if (Click(16, 125, "Back", 874)) capitalConsent = false;
                if (Click(149, 265, "Start production", 874))
                {
                    bool machines = AllowMachines, swap = SwapOwners;
                    BeginNeighborhood(true);
                    StartCapital = showCapital = true;
                    showLabor = false;
                    AllowMachines = machines;
                    SwapOwners = swap;
                }
                return;
            }
            Section(539, "NEIGHBORHOOD   /   TWO BUILDINGS");
            GUI.Label(new Rect(16, 574, 398, 36), "Choose which accounts can pay", title);
            GUI.Label(new Rect(16, 615, 398, 223),
                "Both modes elect a council and let up to 24 households shop. Every three game hours, two homes can fund aid and a survey job (up to 40 each, 60 combined).\n\n" +
                "Add labor to let two firms pay up to 120 each per term for demand reports. Adults may organize, negotiate or leave. Regular employment stays with Cities II.\n\n" +
                "Transfers move game cash and can persist in saves. Stop or release ends future decisions. Reload clears session memory.", prose);
            if (Click(16, 398, preferScored ? "Experimental   /   Decision 8B scores" :
                "Model   /   Nemotron Mini   (change)", 760)) preferScored = !preferScored;
            if (Click(16, 398, "Add ownership and production...", 805))
            {
                capitalConsent = AllowMachines = true;
                SwapOwners = false;
            }
            if (Click(16, 398, "Council and labor market", 843)) BeginNeighborhood(true);
            if (Click(16, 246, "Council only", 883)) BeginNeighborhood(false);
            if (Click(270, 144, "Back", 883)) confirm = preferScored = false;
        }

        private void BeginNeighborhood(bool labor)
        {
            bool selectedScorer = preferScored;
            ClearRequest();
            StartScored = selectedScorer;
            RequestFrame = SampleFrame;
            StartBuilding = StartNeighborhood = true;
            StartLabor = showLabor = labor;
        }

        private void DrawNeighborhood(Observation sample)
        {
            var g = Group;
            var n = g.District;
            var poll = n.Poll;
            int active = 0, people = 0, ai = 0, requests = 0, calls = 0, tokens = 0, deferred = 0;
            uint newest = 0;
            int latest = 0;
            for (int i = 0; i < g.Seats.Count; ++i)
            {
                var h = g.Seats[i].Session;
                if (!h.Finished) { active++; people += h.Adults[0].Facts.People; }
                requests += h.Opportunities;
                ai += h.Answered;
                deferred += h.Deferred;
                foreach (var a in h.Adults) { calls += a.Plan.Attempts; tokens += a.Plan.Tokens; }
                if (h.Latest != null && h.Latest.Frame > newest)
                {
                    latest = i;
                    newest = h.Latest.Frame;
                }
            }
            if (follow && home != latest) { home = latest; member = 0; }
            GUI.Label(new Rect(16, 49, 301, 26), "Neighborhood council", title);
            if (Click(330, 80, g.StopReason == null ? "Stop" : "Close", 51))
            {
                g.Stopping = true;
                ClearRequest();
                return;
            }
            GUI.Label(new Rect(16, 77, 396, 21), g.StopReason ?? sample.Clock, accent);
            GUI.Label(new Rect(16, 101, 398, 20), "2 buildings    /    " + active + " of " + g.Seats.Count +
                " homes    /    " + people + " people", value);
            GUI.Label(new Rect(16, 123, 398, 20), "A  " + ResidentReader.Id(g.Seats[0].Building) +
                "     B  " + ResidentReader.Id(g.Seats[n.Split].Building) + "     Term " + g.Round, small);
            Section(149, "ELECTION   /   ONE VOTE PER HOME");
            GUI.Label(new Rect(16, 177, 196, 25), "Relief   " + poll.Relief, title);
            GUI.Label(new Rect(219, 177, 197, 25), "Jobs   " + poll.Jobs, title);
            Fill(new Rect(16, 207, 396, 7), Strip);
            Fill(new Rect(16, 207, 396f * poll.Relief / g.Seats.Count, 7), Gold);
            Fill(new Rect(412 - 396f * poll.Jobs / g.Seats.Count, 207, 396f * poll.Jobs / g.Seats.Count, 7), Aqua);
            GUI.Label(new Rect(16, 219, 192, 22), n.Delegate(poll.ReliefSeat), value);
            GUI.Label(new Rect(219, 219, 195, 22), n.Delegate(poll.JobsSeat), value);
            GUI.Label(new Rect(16, 242, 398, 22), poll.Pending > 0 ? "Voting     " + poll.Pending + " pending" :
                (poll.Leader < 0 ? "No mandate" : "Elected    " + n.Delegate(poll.Leader)) + "     Abstain " + poll.Abstain, accent);
            if (g.Capital != null)
            {
                if (Click(16, 94, "Budget", 270)) showCapital = showHomes = showLabor = false;
                if (Click(117, 94, "Homes", 270)) { showHomes = true; showLabor = showCapital = false; }
                if (Click(218, 94, "Labor", 270)) { showLabor = true; showCapital = showHomes = false; }
                if (Click(319, 94, "Firms", 270)) { showCapital = true; showLabor = showHomes = false; }
                Fill(new Rect(showCapital ? 319 : showLabor ? 218 : showHomes ? 117 : 16, 296, 94, 3), Aqua);
                if (showCapital) { DrawCapital(g.Capital.Project); return; }
                if (showLabor) { DrawLabor(g.Labor.Market); return; }
            }
            else if (g.Labor != null)
            {
                if (Click(16, 126, "Budget", 270)) showHomes = showLabor = false;
                if (Click(151, 126, "Homes", 270)) { showHomes = true; showLabor = false; }
                if (Click(286, 126, "Labor", 270)) { showLabor = true; showHomes = false; }
                Fill(new Rect(showLabor ? 286 : showHomes ? 151 : 16, 296, 126, 3), Aqua);
                if (showLabor) { DrawLabor(g.Labor.Market); return; }
            }
            else
            {
                if (Click(16, 193, showHomes ? "Budget" : "Budget   /   open", 270)) showHomes = false;
                if (Click(217, 195, showHomes ? "Homes   /   open" : "Explore homes", 270)) showHomes = true;
            }
            if (showHomes)
            {
                for (int i = 0; i < g.Seats.Count; ++i)
                {
                    var h = g.Seats[i].Session;
                    var vote = poll.Vote(i);
                    int x = 16 + i % 6 * 67, y = 311 + i / 6 * 34;
                    if (i == home) Fill(new Rect(x - 2, y - 2, 65, 32), Color.white);
                    if (Click(x, 61, n.Seat(i) + (h.Finished ? " x" : h.Latest != null ? " *" : ""), y))
                    {
                        home = i;
                        member = 0;
                        follow = false;
                    }
                    Fill(new Rect(x, y + 25, 61, 3), vote == Platform.Relief ? Gold : vote == Platform.Jobs ? Aqua : Strip);
                }
                var seat = g.Seats[home];
                var session = seat.Session;
                Section(451, n.Seat(home) + "    /    " + seat.Label);
                if (Click(306, 104, follow ? "Following" : "Latest order", 452)) follow = !follow;
                Row(484, "Delegate / vote", seat.Delegate.Label + "   " + poll.Vote(home));
                GUI.Label(new Rect(16, 508, 398, 44), seat.Reason == null ? "Ballot pending" : seat.Reason, prose);
                Row(554, "Trust at vote", "Relief  " + n.ReliefTrust[home] + "     Jobs  " + n.JobsTrust[home]);
                Row(576, "Civic net", "Term  " + n.TermChange[home] + "     Session  " + n.BalanceChange[home] +
                    (g.Capital == null ? "" : "   Div  " + g.Capital.Project.Payouts[home]));
                if (session.Adults.Length > 1 && Click(309, 101, "Next adult", 602))
                    member = (member + 1) % session.Adults.Length;
                var adult = session.Adults[member];
                var f = adult.Facts;
                var plan = adult.Plan;
                GUI.Label(new Rect(16, 605, 285, 21), adult.Label + "    " + f.Role, accent);
                GUI.Label(new Rect(16, 637, 398, 20), "Cash  " + f.Cash + "    Rent  " + f.Rent + "    Supplies  " +
                    f.Goods + "    Use  " + f.DailyUse + (f.RecentUse > 0 ? "  est " + f.RecentUse : ""), value);
                GUI.Label(new Rect(16, 661, 398, 20), "Survey  " + Advice(session.Advice) + "    Trust  " +
                    session.AdvisoryTrust + "    Plan  " + (session.Finished ? "Off" : plan.Answer != null ?
                    plan.Answer.Action.ToString() : plan.LastFailure ?? (plan.Waiting ? "Deciding" : "Waiting")), small);
                GUI.Label(new Rect(16, 685, 398, 21), "Restock " + f.Replenish + "    Protect " + f.Protect +
                    "    Shopping requests " + session.Opportunities, small);
                DrawOrder(session, plan);
                return;
            }
            Section(312, "TERM BUDGET   /   GAME CASH");
            Row(338, "Mandate", "Grant  " + poll.Grant + "     Survey wage  " + poll.Wage);
            Row(362, "Paid this term", n.Paid + " of " + (poll.Grant + poll.Wage) + "     Session  " + n.TotalPaid);
            GUI.Label(new Rect(16, 388, 398, 20), n.Status, accent);
            Section(418, "MUTUAL AID");
            Row(442, "Grant rule", (n.Policy ?? "Pending") + "     Home  " + n.Seat(n.Aid));
            GUI.Label(new Rect(16, 469, 398, 44), n.Allocation == null ? "The elected resident chooses a cash or supply test." : n.Allocation, prose);
            Section(517, "PAID WORK   /   NEIGHBORHOOD SURVEY");
            Row(541, "Report by", n.Surveyor >= 0 ? n.Delegate(n.Surveyor) : "No completed report");
            GUI.Label(new Rect(16, 566, 398, 43), n.Offer == null ? "One short job. Up to three offers. No report, no wage." : n.Offer, prose);
            GUI.Label(new Rect(16, 613, 398, 45), n.Bulletin ?? "No recommendation yet", prose);
            Section(666, "ACCOUNT CHECK   /   PAYER AND RECIPIENT");
            for (int i = 0; i < 2; ++i)
            {
                string target = n.Seat(i == 0 ? n.Aid : n.Surveyor);
                GUI.Label(new Rect(16, 695 + i * 44, 398, 42), (i == 0 ? "Grant    " : "Wage    ") +
                    (n.Receipts[i] ?? (n.Payers[i] < 0 || target == "-" ? "No assignment" : n.Seat(n.Payers[i]) + " to " + target + "   /   unpaid")), prose);
            }
            GUI.Label(new Rect(16, 780, 398, 23), n.Previous ?? "First term   /   three game hours per election", small);
            Section(812, g.Model == DecisionClient.Model ? "DECISION 8B   /   THIS SESSION" : "NEMOTRON MINI   /   THIS SESSION");
            Row(838, "Shopping", ai + " AI of " + requests + "     " + deferred + " defer");
            Row(862, "Model calls", n.Calls + " civic     " + calls + " shopping");
            Row(886, "Accepted tokens", (n.Tokens + tokens).ToString("N0", CultureInfo.InvariantCulture));
            GUI.Label(new Rect(16, 916, 398, 42), "Civic replies missed  " + n.Failed + "     Offers declined this term  " + n.Declined, small);
        }

        private void DrawSociety(Observation s)
        {
            var group = Group;
            var seats = group.Seats;
            var poll = group.Poll;
            int active = 0, adults = 0, people = 0, low = 0, strained = 0, requests = 0;
            int ai = 0, advised = 0, deferred = 0, callers = 0, rejected = 0, tokens = 0, latest = 0;
            long cash = 0;
            uint newest = 0;
            for (int i = 0; i < seats.Count; ++i)
            {
                var family = seats[i].Session;
                requests += family.Opportunities;
                ai += family.Answered;
                deferred += family.Deferred;
                advised += family.Advised;
                if (family.Latest != null && family.Latest.Frame > newest)
                {
                    newest = family.Latest.Frame;
                    latest = i;
                }
                foreach (var a in family.Adults)
                {
                    callers += a.Plan.Attempts;
                    tokens += a.Plan.Tokens;
                    rejected += a.Plan.Rejected;
                }
                if (family.Finished) continue;
                var h = family.Adults[0].Facts;
                active++;
                people += h.People;
                adults += family.Adults.Length;
                cash += h.Cash;
                if (h.Cash < h.Rent) strained++;
                if (h.DailyUse > 0 && h.Goods * 10L <= h.DailyUse) low++;
            }
            if (follow && home != latest) { home = latest; member = 0; }
            GUI.Label(new Rect(16, 49, 311, 24), "Residents' association", title);
            if (Click(330, 80, group.StopReason == null ? "Stop" : "Close", 51))
            {
                group.Stopping = true;
                ClearRequest();
                return;
            }
            GUI.Label(new Rect(16, 76, 398, 20), s.Home + "   /   " + active + " active", value);
            GUI.Label(new Rect(16, 97, 398, 20), group.StopReason ?? s.Clock, accent);
            Section(123, "BUILDING   /   " + seats.Count + " OF " + group.Eligible + " ELIGIBLE HOUSEHOLDS");
            Row(147, "Active residents", people + " people    /    " + adults + " adults");
            Row(168, "Household cash", cash.ToString("N0", CultureInfo.InvariantCulture) + "    /    " + strained + " below rent");
            Row(189, "Low on supplies", low + " homes with positive daily use");
            Section(218, "ADVISORY VOTE   /   ROUND " + group.Round + "   /   NEMOTRON MINI");
            GUI.Label(new Rect(16, 245, 195, 24), "Reserve  " + poll.Reserve, title);
            GUI.Label(new Rect(219, 245, 190, 24), "Restock  " + poll.Restock, title);
            Fill(new Rect(16, 274, 396, 7), Strip);
            Fill(new Rect(16, 274, 396f * poll.Reserve / poll.Count, 7), Gold);
            Fill(new Rect(412 - 396f * poll.Restock / poll.Count, 274, 396f * poll.Restock / poll.Count, 7), Aqua);
            GUI.Label(new Rect(16, 286, 395, 20), (poll.Pending > 0 ? "Voting   /   " + poll.Pending + " pending" :
                "Result   /   " + Advice(poll.Outcome)) + "      Abstained  " + poll.Abstain, value);
            Section(314, "HOUSEHOLDS   /   R  RESERVE     S  RESTOCK     *  REQUEST");
            for (int i = 0; i < seats.Count; ++i)
            {
                var b = poll.Vote(i);
                var h = seats[i].Session;
                string mark = b == Ballot.Pending ? "." : b == Ballot.Abstain ? "-" : b == Ballot.Reserve ? "R" : "S";
                int x = 16 + i % 6 * 67, y = 342 + i / 6 * 33;
                if (i == home) Fill(new Rect(x - 2, y - 2, 65, 32), Color.white);
                if (Click(x, 61, (i + 1) + " " + mark + (h.Finished ? " x" : h.Latest != null ? " *" : ""), y))
                {
                    home = i;
                    member = 0;
                    follow = false;
                }
                Fill(new Rect(x, y + 25, 61, 3), b == Ballot.Reserve ? Gold : b == Ballot.Restock ? Aqua : Strip);
            }
            Section(478, "SHOPPING   /   " + requests + " REQUESTS     " + ai + " AI     " + (requests - ai) + " GAME");
            GUI.Label(new Rect(16, 503, 398, 20), "AI   /   " + (ai - deferred) + " allow    " + deferred +
                " defer    " + advised + " with peer advice", value);
            GUI.Label(new Rect(16, 524, 398, 20), "Calls   " + group.Calls + " vote   " + callers + " shop   " +
                rejected + " rejected plans   " + (group.Tokens + tokens) + " tokens", small);
            var seat = seats[home];
            var session = seat.Session;
            Section(552, "HOME " + (home + 1) + "    /    " + seat.Label);
            if (Click(302, 109, follow ? "Following" : "Latest order", 553)) follow = !follow;
            GUI.Label(new Rect(16, 581, 398, 20), seat.Delegate.Label + "   /   " + poll.Vote(home) +
                "    Peers  " + Advice(session.Advice), value);
            GUI.Label(new Rect(16, 605, 396, 42), seat.Reason ?? "Waiting for this household's vote", prose);
            if (session.Adults.Length > 1 && Click(307, 104, "Next adult", 647))
                member = (member + 1) % session.Adults.Length;
            var adult = session.Adults[member];
            var f = adult.Facts;
            var plan = adult.Plan;
            GUI.Label(new Rect(16, 649, 287, 21), adult.Label + "    /    " + f.Role, accent);
            GUI.Label(new Rect(16, 676, 398, 21), "Cash  " + f.Cash + "    Rent  " + f.Rent + "    Supplies  " +
                f.Goods + "    Use  " + f.DailyUse, value);
            GUI.Label(new Rect(16, 699, 398, 20), "Restock " + f.Replenish + "    Protect " + f.Protect +
                "    Peer +" + f.PeerWeight + "    Plan  " + (session.Finished ? "Off" : plan.Answer != null ? plan.Answer.Action.ToString() :
                plan.LastFailure ?? (plan.Waiting ? "Deciding" : "Waiting")), small);
            DrawOrder(session, plan);
        }

        private void DrawOrder(HouseholdSession session, AdvanceChoice plan)
        {
            var d = session.Latest;
            Section(728, session.Finished ? "STOPPED   /   " + session.Status : "LAST REQUEST   /   THIS HOUSEHOLD");
            if (d == null)
            {
                GUI.Label(new Rect(16, 762, 398, 62), plan.Answer == null ? session.Status : plan.Answer.Evidence, prose);
                GUI.Label(new Rect(16, 844, 398, 92),
                    Group.District != null ? "A surveyor may advise other households. Estimated use is shown only for a brief gap in reported use. " +
                    "Check the budget view for payments made outside shopping." :
                    "One adult votes per home every six game hours. Peers exclude this home. The bonus raises the recommended " +
                    "priority up to 100. Shoppers can disagree. Cities II handles payments and unanswered requests.", prose);
                return;
            }
            GUI.Label(new Rect(16, 751, 398, 20), session.Action + "    /    " + Advice(session.AppliedAdvice), value);
            GUI.Label(new Rect(16, 772, 398, 20), session.Request, small);
            GUI.Label(new Rect(16, 795, 398, 42), session.Reason, prose);
            GUI.Label(new Rect(16, 837, 398, 20), (session.AnsweredAt ?? "Game") + "    " + (d.Stop ?? d.Status), accent);
            GUI.Label(new Rect(16, 857, 398, 20), "Frame      Household cash / target cash / stock / shopping", small);
            Row(877, d.Frame.ToString(), Decision.Flows(d.First));
            Row(897, (d.Frame + Decision.Interval).ToString(), Decision.Flows(d.Next));
            GUI.Label(new Rect(16, 917, 398, 20), (d.Mode != Choice.Defer ? "No hold" :
                d.Restored ? "Hold cleared and checked" : "Release unverified") +
                (d.SharedTarget ? "    /    Shared target" : ""), small);
            GUI.Label(new Rect(16, 940, 398, 24), session.FollowUp ?? "Waiting for ten game minutes", prose);
        }

        private void DrawSession(HouseholdSession session)
        {
            Section(457, session.Finished ? "HOUSEHOLD   /   STOPPED" : "NEMOTRON MINI   /   HOUSEHOLD");
            if (Click(330, 78, session.Finished ? "Close" : "Stop", 458))
            {
                Purchases.Lab.Reset();
                page = 0;
                return;
            }
            if (session.Adults.Length > 2 && Click(244, 79, "More", 458))
                page = (page + 2) % (session.Adults.Length + session.Adults.Length % 2);
            if (page >= session.Adults.Length) page = 0;
            int calls = 0, tokens = 0, rejected = 0;
            foreach (var a in session.Adults)
            {
                calls += a.Plan.Attempts;
                rejected += a.Plan.Rejected;
                tokens += a.Plan.Tokens;
            }
            GUI.Label(new Rect(16, 486, 398, 20), session.Finished ? session.Status :
                "Requests " + session.Opportunities + "    AI " + session.Answered + "    Calls " + calls +
                "    Rejected " + rejected + "    Tokens " + tokens, small);
            for (int i = page; i < session.Adults.Length && i < page + 2; ++i)
            {
                int y = 510 + 96 * (i - page);
                var adult = session.Adults[i];
                var plan = adult.Plan;
                var answer = plan.Answer;
                var facts = adult.Facts;
                var state = answer != null ? answer.Action + "  /  rule " + plan.Input.Rule :
                    plan.LastFailure ?? (plan.Waiting ? "Deciding..." : "Waiting");
                GUI.Label(new Rect(16, y, 217, 20), adult.Label, accent);
                GUI.Label(new Rect(234, y, 180, 20), state, value);
                if (facts == null) continue;
                GUI.Label(new Rect(16, y + 20, 398, 20), facts.Role + "    Restock " + facts.Replenish +
                    "    Protect " + facts.Protect + (answer == null ? "" : "    " + answer.ElapsedMs + " ms"), small);
                GUI.Label(new Rect(16, y + 42, 398, 50), answer != null ? answer.Evidence :
                    adult.Last ?? "Patience / loss / social / novelty     " + facts.Traits.Summary, prose);
            }
            Section(705, "LATEST HOUSEHOLD REQUEST");
            if (session.Latest == null)
            {
                GUI.Label(new Rect(16, 734, 398, 42), session.Status, value);
                GUI.Label(new Rect(16, 790, 398, 80),
                    "When supplies run low each adult can decide in advance. The game handles any request with no current answer.", prose);
                return;
            }
            var d = session.Latest;
            GUI.Label(new Rect(16, 729, 398, 20), session.Action, value);
            GUI.Label(new Rect(16, 750, 398, 20), session.Request, small);
            GUI.Label(new Rect(16, 770, 398, 20), (session.AnsweredAt ?? "Game") + "    " + (d.Stop ?? d.Status), accent);
            GUI.Label(new Rect(16, 792, 398, 48), session.Reason, prose);
            GUI.Label(new Rect(16, 841, 398, 20), "Frame       Household cash / target cash / stock / shopping", small);
            Row(862, d.Frame.ToString(), Decision.Flows(d.First));
            Row(883, (d.Frame + Decision.Interval).ToString(), Decision.Flows(d.Next));
            GUI.Label(new Rect(16, 905, 398, 20), d.Mode == Choice.Defer ?
                (d.Restored ? "Hold cleared and checked" : "Hold release unverified") : "No route change", small);
            GUI.Label(new Rect(16, 928, 398, 32), session.FollowUp ?? "Waiting for ten game minutes", prose);
        }

        private void DrawAccessChoice()
        {
            Section(540, "ACCESS EXPERIMENT   /   DISPOSABLE LAB ONLY");
            GUI.Label(new Rect(16, 575, 171, 35), "Market experiments", title);
            bool financing = Click(193, 100, "Financing", 576);
            if (Click(300, 114, "Judgment", 576) || financing)
            {
                ClearRequest();
                StartFinancing = financing;
                StartJudgment = StartFirms = true;
                RequestFrame = SampleFrame;
                return;
            }
            GUI.Label(new Rect(16, 605, 398, 78),
                "AI markets use fictional accounts. Route control, Deny once, Supplies and Food ledger can affect trips. Keep autosave off and exit without saving.", prose);
            bool reliability = Click(16, 90, "Reliability", 685);
            bool refill = Click(190, 57, "Refill", 685);
            bool liquidity = Click(253, 81, "Liquidity", 685);
            bool quality = Click(112, 72, "Quality", 685);
            bool credit = Click(340, 74, "Credit", 685);
            bool warehouse = Click(16, 86, "Warehouse", 725);
            bool wholesale = Click(268, 83, "Wholesale", 725);
            bool margins = Click(108, 85, "Production", 725);
            bool banking = Click(199, 63, "Banking", 725);
            bool sequence = Click(357, 57, "Steps", 725);
            bool election = Click(16, 74, "Elections", 766);
            bool wealth = Click(95, 60, "Wealth", 766);
            bool jobs = Click(160, 48, "Jobs", 766);
            bool debt = Click(213, 49, "Debt", 766);
            bool prices = Click(267, 61, "Prices", 766);
            bool capacity = Click(333, 81, "Capacity", 766);
            bool learning = Click(166, 81, "Learning", 807);
            bool policy = Click(253, 74, "Food aid", 807);
            bool framing = Click(333, 81, "Framing", 807);
            if (Click(107, 53, "Firms", 807) || learning || policy || election || wealth || jobs || warehouse || margins || wholesale || reliability || quality || refill || liquidity || credit || banking || debt || framing || prices || sequence || capacity)
            {
                ClearRequest();
                StartLiquidity = liquidity;
                StartCredit = credit;
                StartBanking = banking;
                StartDebt = debt;
                StartFraming = framing;
                StartPrice = prices;
                StartSequence = sequence;
                StartCapacity = capacity;
                if (capacity) { plantTerm = 2; plantPath = 4; plantHome = 0; }
                if (sequence) { plantTerm = 2; plantPath = 5; plantHome = 0; }
                if (prices) { plantTerm = 2; plantPath = 2; plantHome = 0; }
                if (debt || framing) { plantTerm = 2; plantPath = 1; plantHome = 0; }
                if (banking) { plantTerm = 2; plantPath = 0; plantHome = 0; }
                if (liquidity || credit) plantPath = 1;
                StartRefill = refill;
                StartQuality = quality;
                StartReliability = reliability;
                if (reliability || quality || refill) plantPath = 3;
                StartWholesale = wholesale;
                StartMargins = margins;
                if (margins) plantPath = 1;
                StartWarehouse = warehouse;
                StartJobs = jobs;
                StartWealth = wealth;
                StartElection = election;
                StartPolicy = policy;
                StartLearning = learning;
                StartFirms = true;
                RequestFrame = SampleFrame;
                return;
            }
            if (Click(16, 85, "Recovery", 807))
            {
                ClearRequest();
                StartRecovery = true;
                RequestFrame = SampleFrame;
                return;
            }
            bool food = Click(268, 146, "Food ledger", 900);
            if (Click(126, 130, "Supplies", 900) || food)
            {
                ClearRequest();
                RequestFrame = SampleFrame;
                AccessMode = food ? 5 : 4;
                StartTrace = true;
                return;
            }
            if (Click(16, 98, "Back", 900)) { accessMenu = false; return; }
            bool control = Click(16, 119, "Unchanged", 851);
            bool refresh = Click(142, 137, "Route control", 851);
            if (Click(286, 128, "Deny once", 851) || control || refresh)
            {
                ClearRequest();
                RequestFrame = SampleFrame;
                AccessMode = control ? 1 : refresh ? 3 : 2;
                StartTrace = true;
            }
        }

        private void DrawDecision()
        {
            var lab = Purchases.Lab;
            var trial = lab.Trial;
            bool canTrace = lab.Buttons && Data.Pinned && trial.Mode == Choice.Unchanged &&
                !trial.Started && !lab.Holding;
            if (!canTrace) Section(822, "HOUSEHOLD   /   CONTROLS");
            if (canTrace)
            {
                if (lab.Manual && Click(293, 121, "Access lab", 850))
                {
                    accessMenu = true;
                    return;
                }
                bool order = Click(16, 115, "Follow order", 823);
                bool refunds = Click(137, 128, "Trip outcomes", 823);
                if (Click(271, 143, "Trace payments", 823) || order || refunds)
                {
                    ClearRequest();
                    RequestFrame = SampleFrame;
                    FollowOrder = order;
                    CheckRefunds = refunds;
                    StartTrace = true;
                    return;
                }
            }
            GUI.Label(new Rect(16, 850, canTrace && lab.Manual ? 264 : Width - 32, 22),
                trial.Mode + "   |   " + (trial.Stop ?? trial.Status ?? lab.Gate), value);
            if (trial.Started && !(lab.Buttons && trial.Mode == Choice.Unchanged))
            {
                GUI.Label(new Rect(16, 867, Width - 32, 20),
                    "Frame      Household cash / target cash / stock / shopping", small);
                Row(887, trial.Frame.ToString(), Decision.Flows(trial.First));
                Row(908, (trial.Frame + Decision.Interval).ToString(), Decision.Flows(trial.Next));
                GUI.Label(new Rect(16, 932, Width - 32, 21), trial.Mode == Choice.Defer ?
                    (trial.Restored ? "Pending flag cleared and checked" : "Release unverified") :
                    "No change to the route", small);
            }
            else if (lab.Buttons && Data.Pinned)
            {
                if (lab.Manual && trial.CanArm)
                {
                    if (Click(16, 124, "Allow next", 877)) lab.Arm(Choice.Allow);
                    if (Click(151, 124, "Defer once", 877)) lab.Arm(Choice.Defer);
                    if (Click(286, 124, "Cancel", 877)) lab.Arm(Choice.Unchanged);
                }
                else GUI.Label(new Rect(16, 874, 398, 28), "Nemotron Mini   /   opt in until stopped, released or reloaded", small);
                if (trial.Mode == Choice.Unchanged)
                {
                    if (Click(16, 108, "Household", 908)) lab.StartSession();
                    if (Click(130, 146, "Building society", 908))
                    {
                        ClearRequest();
                        RequestFrame = SampleFrame;
                        StartBuilding = true;
                    }
                    if (Click(282, 130, "Neighborhood", 908)) confirm = true;
                    GUI.Label(new Rect(16, 938, 398, 21), BuildingNote ??
                        "Top row is read only. Neighborhood can transfer money.", small);
                }
            }
        }

        private void DrawPurchase(Observation sample)
        {
            Section(535, "HOUSEHOLD PURCHASE   /   LATEST EVIDENCE");
            GUI.Label(new Rect(16, 556, Width - 32, 20),
                Purchases.Status ?? "Waiting for simulation", small);
            var p = Purchases.Latest;
            if (p == null || p.Payer != sample.HouseholdId)
            {
                GUI.Label(new Rect(16, 581, Width - 32, 20), "No purchase evidence captured yet", value);
                GUI.Label(new Rect(16, 607, Width - 32, 20),
                    "A balance change alone cannot identify a purchase.", small);
                return;
            }
            GUI.Label(new Rect(16, 577, Width - 32, 22), p.Finding, title);
            GUI.Label(new Rect(16, 600, Width - 32, 20), p.Clock, small);
            Row(621, p.Bought ? "Record on" : "Request on", p.Competing ? "Multiple records" : p.Holder);
            Row(642, p.Bought ? "Seller" : "Possible seller", Purchases.SellerLabel);
            Row(663, p.Bought ? "Item / amount" : "Requested",
                p.Product == null || p.Competing ? null : p.Product + "  /  " + Observation.Amount(p.Quantity));
            Row(684, "Household cash", Purchase.Pair(p.Before.Payer, p.After.Payer));
            Row(705, p.Bought ? "Seller cash" : "Target cash", Purchase.Pair(p.Before.Seller, p.After.Seller));
            Row(726, p.Bought ? "Seller stock" : "Target stock", Purchase.Pair(p.Before.Stock, p.After.Stock));
            Row(747, "Resources", Purchase.Pair(p.Before.Resources, p.After.Resources));
            Row(768, "Shopping change", Purchase.Signed(p.ShoppingChange));
            GUI.Label(new Rect(16, 796, Width - 32, 20), p.Detail, small);
        }
    }
}
