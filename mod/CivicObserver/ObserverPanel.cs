using System.Globalization;
using UnityEngine;

namespace CivicObserver
{
    // Drawing never queries the game world or changes the game's selection.
    public sealed class ObserverPanel : MonoBehaviour
    {
        internal Watch Data;
        internal PurchaseProbe Purchases;
        internal string Status;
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
                GUI.Label(new Rect(158, 7, 109, 28), Purchases.Lab.Session != null && !Purchases.Lab.Session.Finished ?
                    "NEMOTRON" : Data.Pinned ? "PINNED" : "SELECTED", accent);
                if (Click(266, 84, Data.Pinned ? "Release" : "Pin"))
                {
                    Data.TogglePin();
                    if (!Data.Pinned) Purchases.Lab.Reset();
                }
            }
            if (s != null && Click(355, 66, folded ? "Show" : "Hide")) folded = !folded;
            GUI.DragWindow(new Rect(0, 0, 260, Bar));
            if (folded || s == null || bounds.height < FullHeight) return;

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
            DrawPurchase(s);
            DrawDecision();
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
                GUI.Label(new Rect(16, y + 42, 398, 50), answer != null ? answer.Reason :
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

        private void DrawDecision()
        {
            var lab = Purchases.Lab;
            var trial = lab.Trial;
            Section(822, "HOUSEHOLD   /   DECISION CONTROLS");
            GUI.Label(new Rect(16, 845, Width - 32, 22),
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
                else GUI.Label(new Rect(16, 874, 398, 40), "Applies to this household until stopped or unpinned.", small);
                if (trial.Mode == Choice.Unchanged && Click(16, 394, "Start Nemotron for this household", 917))
                    lab.StartSession();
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
