using System.Globalization;
using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private LaborMarket.Bid inspectedBid;

        private void DrawLabor(LaborMarket m)
        {
            Section(312, "SHORT PAID JOBS   /   REGULAR EMPLOYMENT UNCHANGED");
            GUI.Label(new Rect(16, 335, 398, 21), m.Status ?? "Waiting for firms", value);
            for (int i = 0; i < m.Firms.Count; ++i)
                DrawLaborFirm(m, i, 360 + 64 * i);

            int minimum = m.Organized ? LaborBook.Collective : LaborBook.Minimum;
            Section(489, "MEMBERS  " + m.Members + "     /     MEMBER MINIMUM  " + minimum +
                "     /     BASE  " + LaborBook.Minimum);

            // A new round can replace the whole roster without changing its size.
            if (!m.Bids.Contains(inspectedBid))
                inspectedBid = m.Bids.Count == 0 ? null : m.Bids[0];
            for (int i = 0; i < m.Bids.Count; ++i)
            {
                var b = m.Bids[i];
                int x = 16 + i % 2 * 203, y = 518 + i / 2 * 35;
                string state = b.Result ?? (b.Wage > 0 && b.Firm >= 0 ?
                    "Agreed " + b.Wage + " / " + (b.Firm == 0 ? "A" : "B") :
                    b.Choice ?? b.Membership ?? "Waiting");
                if (b == inspectedBid) Fill(new Rect(x - 2, y - 2, 199, 32), Aqua);
                if (Click(x, 195, "Home " + Group.District.Seat(b.Home) + "    " + state, y)) inspectedBid = b;
            }
            if (inspectedBid != null) DrawApplicant(inspectedBid);
            else GUI.Label(new Rect(16, 518, 398, 24), "No applicants this round", label);

            GUI.Label(new Rect(16, 846, 398, 21), m.Previous ?? "First round", small);
            Section(873, "LABOR MARKET   /   THIS SESSION");
            Row(896, "Wages paid", m.TotalPaid.ToString("N0", CultureInfo.InvariantCulture));
            Row(918, "Model calls", m.Calls + "     Missed replies  " + m.Failed);
            Row(940, "Accepted tokens", m.Tokens.ToString("N0", CultureInfo.InvariantCulture));
        }

        private void DrawLaborFirm(LaborMarket m, int i, int y)
        {
            var f = m.Firms[i];
            var book = m.Book;
            GUI.Label(new Rect(16, y, 294, 20), (i == 0 ? "Firm A    " : "Firm B    ") + f.Name, accent);
            GUI.Label(new Rect(316, y, 98, 20), "Posted pay  " + (m.Posted[i] == 0 ? "-" : m.Posted[i].ToString()), accent);
            GUI.Label(new Rect(16, y + 20, 142, 20), "Cash  " + f.Cash.ToString("N0", CultureInfo.InvariantCulture), small);
            GUI.Label(new Rect(160, y + 20, 152, 20), "Payroll  " + f.Payroll.ToString("N0", CultureInfo.InvariantCulture), small);
            GUI.Label(new Rect(316, y + 20, 98, 20), "Staff  " + (f.Workers < 0 ? "-" : f.Workers.ToString()), small);
            GUI.Label(new Rect(16, y + 40, 142, 20), "Budget  " + (book == null ? "-" : book.Limit(i).ToString()), value);
            GUI.Label(new Rect(160, y + 40, 152, 20), "Paid  " + (book == null ? "-" : book.Paid(i).ToString()), value);
            GUI.Label(new Rect(316, y + 40, 98, 20), "Signed  " + (book == null ? "-" : book.Hires(i).ToString()), value);
        }

        private void DrawApplicant(LaborMarket.Bid b)
        {
            Section(590, Group.District.Seat(b.Home) + "    /    " + b.Name + "    /    " + b.Role);
            Row(613, "Group  " + (b.Membership ?? "-"), "Prior   " + (b.History ?? "No record"));
            Row(635, "Offers  " + (b.Offers ?? "-"), b.Deal ?? "No bargain recorded");
            Row(657, "Decision", b.Choice ?? "-");
            GUI.Label(new Rect(16, 681, 398, 46), "Model text    /    " + (b.Reason ?? "-"), prose);
            GUI.Label(new Rect(16, 730, 398, 46), "Work report    /    " + (b.Report ?? "-"), prose);
            Section(780, "WAGE   /   " + (b.Result ?? "No payment recorded"));
            GUI.Label(new Rect(16, 806, 398, 36), b.Receipt ?? "No payment receipt", prose);
        }
    }
}
