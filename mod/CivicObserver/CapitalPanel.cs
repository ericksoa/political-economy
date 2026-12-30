using System.Globalization;
using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        internal int capitalFirm;
        internal bool capitalProof;

        private void DrawCapital(Production p)
        {
            if (Click(16, 94, "Producer A", 314)) capitalFirm = 0;
            if (Click(118, 94, "Producer B", 314)) capitalFirm = 1;
            Fill(new Rect(capitalFirm == 0 ? 16 : 118, 340, 94, 3), Aqua);
            var f = p.Plants[capitalFirm];
            var a = f.Account;
            // The council can start a new term before either producer closes its books.
            bool current = a.Term > 0 && a.Term == Group.Round;
            if (!current) GUI.Label(new Rect(224, 314, 190, 28), "Awaiting settlement", accent);
            else if (Click(224, 190, capitalProof ? "Show reports and owners" : "Show cash receipts", 314))
                capitalProof = !capitalProof;
            Row(350, f.Charter, f.Name);
            GUI.Label(new Rect(16, 375, 398, 32), p.Status ?? "Waiting for reports", prose);

            if (capitalProof || !current) DrawCapitalCash(p, f, current);
            else DrawCapitalReports(p, f);

            Section(802, "REPORT PROJECT   /   " + (a.Term == 0 ? "OPENING BALANCE" : "THROUGH TERM " + a.Term));
            Row(826, "Net project cash", a.NetCash.ToString("N0", CultureInfo.InvariantCulture));
            Row(848, "Machine", "Book value  " + a.BookValue + "      Terms left  " + a.Life);
            Row(870, "Retained earnings", a.NetCash + " cash + " + a.BookValue + " book = " + a.Retained);

            Section(896, "CITIES II   /   SEPARATE COMPANY STATISTIC");
            Row(919, "Native snapshot", (f.NativeOutput.HasValue ? f.NativeOutput.Value.ToString() : "?") + "     (m_LastUpdateProduce)");
            GUI.Label(new Rect(16, 941, 398, 20), "Firm calls  " + p.Calls + "    Missed  " + p.Failed +
                "    Session tokens  " + p.Tokens.ToString("N0", CultureInfo.InvariantCulture), small);
        }

        private void DrawCapitalReports(Production p, Production.Plant f)
        {
            var a = f.Account;
            int output = f.Human + (f.MachineReport == null ? 0 : 1);
            int sold = a.Revenue / CapitalAccount.Price;
            Section(410, "DEMAND REPORTS   /   " + (p.Enabled ? "AUTOMATION ALLOWED" : "MANUAL ONLY"));
            Row(434, "Human reports", f.Human + "      Wages paid  " + f.Wages);
            Row(456, "Machine forecast", f.MachineReport ?? (f.Automated ? "No report delivered" : "None"));
            Row(478, "Total output", output + "      Sold  " + sold + "      Unsold  " + (output - sold));
            GUI.Label(new Rect(16, 502, 398, 20), f.Prior ?? "First term", small);
            GUI.Label(new Rect(16, 523, 398, 20), f.Exposure ?? "No prior contracts", value);
            GUI.Label(new Rect(16, 544, 398, 20), "Short jobs only. Nonrenewal alone cannot show displacement.", small);

            Section(570, "REPORT INCOME   /   THIS TERM");
            Row(594, "Revenue", sold + " sold x " + CapitalAccount.Price + " = " + a.Revenue);
            Row(616, "Cost per report", output == 0 ? "No output" :
                "(" + f.Wages + " pay + " + a.Depreciation + " depreciation) / " + output + " = " +
                ((f.Wages + a.Depreciation) / (decimal)output).ToString("0.#", CultureInfo.InvariantCulture));
            Row(638, "Profit", a.Revenue + " - " + f.Wages + " pay - " + a.Depreciation + " depreciation = " + a.Profit);

            Section(664, "OWNERSHIP   /   DIVIDENDS PAID  " + a.Dividends);
            Row(688, "Shares / payouts", f.Owners);
            Row(710, "Investment", f.Action ?? "No decision recorded");
            GUI.Label(new Rect(16, 736, 398, 64), f.Reason == null ? "" : "Model text    /    " + f.Reason, prose);
        }

        private void DrawCapitalCash(Production p, Production.Plant f, bool current)
        {
            Section(410, "GAME CASH   /   THIS TERM");
            Row(434, "Report buyer", p.Client);
            Row(456, "Machine supplier", p.Supplier);
            GUI.Label(new Rect(16, 480, 398, 20), "See Labor for each worker's wage receipt.", small);
            if (!current)
            {
                Section(510, "DEMAND REPORTS   /   " + (p.Enabled ? "AUTOMATION ALLOWED" : "MANUAL ONLY"));
                Row(536, "Report price", CapitalAccount.Price + " per report sold");
                if (p.Enabled) Row(558, "Machine price", CapitalAccount.Cost + " for use starting next term");
                return;
            }

            Section(510, "RECEIPTS   /   BEFORE > AFTER");
            GUI.Label(new Rect(16, 534, 398, 20), "Payer balances first, then recipient balances", small);
            if (f.Receipts.Count == 0)
                GUI.Label(new Rect(16, 558, 398, 21), "No sale, dividend or machine payment recorded", value);
            for (int i = 0; i < f.Receipts.Count; ++i)
                GUI.Label(new Rect(16, 558 + 31 * i, 398, 31), f.Receipts[i], prose);

            var a = f.Account;
            int change = a.Revenue - f.Wages - a.Dividends - a.Investment;
            Section(684, "PROJECT CASH   /   THIS TERM");
            Row(708, "Operating cash", a.Revenue + " sales - " + f.Wages + " wages = " + (a.Revenue - f.Wages));
            Row(730, "Other payments", a.Dividends + " dividends + " + a.Investment + " equipment");
            Row(752, "Net change", (a.Revenue - f.Wages) + " - " + a.Dividends + " - " + a.Investment + " = " + change);
            Row(774, "Opening / closing", (a.NetCash - change) + "   /   " + a.NetCash);
        }
    }
}
