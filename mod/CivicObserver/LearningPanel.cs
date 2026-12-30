using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private int learningCycle, learningPolicy;
        private static readonly string[] learningNames = { "Fresh", "Memory", "Fill 2", "Fill 3", "Shared" };

        private void DrawLearning()
        {
            var batch = Firms;
            GUI.Label(new Rect(16, 48, 300, 28), "Do shops learn?", title);
            if (Click(330, 84, batch.Done ? "Close" : "Stop", 49)) StopFirms = true;
            GUI.Label(new Rect(16, 81, 398, 22), "DECISION 8B    /    FICTIONAL MARKETS    /    MENU A", accent);
            Row(107, "Progress", batch.Failure != null ? "Stopped / " + batch.Failure :
                batch.Done ? "20 markets complete" :
                batch.Arm + " / 20    " + learningNames[batch.Arm % 5] + "    day " +
                batch.Current.Day + "    " + batch.Current.Stage);
            Row(130, "Model", batch.Calls.Count + " calls / " + batch.Reused + " matched replies");
            GUI.Label(new Rect(16, 157, 398, 46),
                "Each cycle resets food and money. Memory keeps the shop's earlier results. Only cycle 4 cuts deliveries on days 4 and 5.", prose);
            Section(210, "MEALS OUT OF 32    /    FOUR EIGHT-DAY CYCLES");
            GUI.Label(new Rect(20, 235, 118, 22), "Policy", label);
            for (int c = 0; c < 4; c++)
            {
                int x = 133 + 71 * c;
                GUI.Label(new Rect(x, 235, 68, 22), c == 3 ? "4   Cut" : "Cycle " + (c + 1), accent);
                for (int p = 0; p < 5; p++)
                {
                    int y = 258 + 23 * p;
                    if (c == 0) GUI.Label(new Rect(20, y, 111, 21), learningNames[p], label);
                    var market = batch.Markets[c * 5 + p];
                    if (c == learningCycle && p == learningPolicy) Fill(new Rect(x - 4, y, 63, 21), Strip);
                    GUI.Label(new Rect(x, y, 66, 21), market.History.Count == 8 ? market.Book.Eaten.ToString() : "-", value);
                }
            }
            for (int c = 0; c < 4; c++)
            {
                if (Click(16 + 101 * c, 94, "Cycle " + (c + 1), 382)) learningCycle = c;
            }
            Fill(new Rect(16 + learningCycle * 101, 411, 94, 3), Gold);
            for (int p = 0; p < 5; p++)
            {
                if (Click(16 + 80 * p, 77, learningNames[p], 423)) learningPolicy = p;
            }
            Fill(new Rect(16 + learningPolicy * 80, 452, 77, 3), Gold);
            var selected = batch.Markets[learningCycle * 5 + learningPolicy];
            Section(467, "CYCLE " + (learningCycle + 1) + "    /    " + learningNames[learningPolicy].ToUpperInvariant());
            if (selected.History.Count == 8) LearningDetails(selected);
            else Row(495, "Reading", "No completed cycle yet");
            GUI.Label(new Rect(16, 804, 398, 99),
                "Fresh and Memory use AI orders. Fill 2 and Fill 3 order back to a target. Shared uses Fill 2 with one price for both shops. Store HHI measures sales concentration, from 5000 for equal sales to 10000 at one shop.", prose);
            Fill(new Rect(16, 907, 4, 43), Gold);
            GUI.Label(new Rect(26, 907, 388, 52),
                "Simulated accounts only. Each market balances 200 credits and 32 rations. Browsing makes no calls.", prose);
        }

        private void LearningDetails(FirmMarket market)
        {
            int empty = 0, orders = 0;
            foreach (var day in market.History)
                foreach (var s in day.Shops)
                {
                    if (s.Opening + s.Received == 0) empty++;
                    orders += s.Ordered;
                }
            Row(494, "Met / missed", market.Book.Eaten + " / " + market.Book.Unmet + " meals");
            Row(518, "Price paid", market.UnitPrice + " per ration sold");
            Row(542, "Empty starts", empty + " / 16 store-days");
            Row(566, "Orders / filled", orders + " / " + (28 - market.Book.Stock(2)) + " rations");
            Row(590, "Store sales", "North " + market.Volume(0) + " / South " + market.Volume(1));
            Row(614, "Store HHI", market.Concentration);
            Row(638, "Prior cycles", market.Policy == "memory" ? (market.Cycle - 1) + " recalled" : "None");
            Section(671, "HOUSEHOLDS    /    MEALS AND CLOSING CASH");
            for (int i = 0; i < 4; i++)
                Row(702 + 22 * i, "Home " + (i + 1), HouseholdTotal(market, i));
        }
    }
}
