using UnityEngine;

namespace CivicObserver
{
    public sealed partial class ObserverPanel
    {
        private void DrawFood(SupplyStudy study)
        {
            var food = study.Food;
            Section(174, "GAME EVIDENCE    /    SHOPPING TRIPS");
            if (food == null)
            {
                ReceiptNote(201, "Cohort", study.Cohort);
                ReceiptNote(233, "Progress", study.Progress);
                ReceiptNote(265, "Pairing", study.Pairing);
                ReceiptNote(297, "Quality", study.Quality);
                GUI.Label(new Rect(16, 335, 398, 23), Trace.Complete ?
                    "No paired checkout recorded" : "No paired checkout yet", value);
                GUI.Label(new Rect(16, 362, 398, 36),
                    "The simulation starts when another household buys the same item at the same shop after a visit.", prose);
                FoodRules(409);
                return;
            }

            ReceiptNote(201, "Visit", study.Control.Status);
            ReceiptNote(233, "Deny", study.Treatment.Status);
            Fill(new Rect(16, 265, 4, 21), Gold);
            GUI.Label(new Rect(26, 265, 388, 21), "SIMULATED FOOD    /    SEPARATE FROM GAME ACCOUNTS", accent);
            SupplyHeading(292, "HOUSEHOLDS");
            GUI.Label(new Rect(21, 314, 176, 20), "Order", label);
            GUI.Label(new Rect(21, 334, 176, 20), "Cash (credits)", label);
            GUI.Label(new Rect(21, 354, 176, 20), "Pantry (rations)", label);
            GUI.Label(new Rect(21, 374, 176, 20), "Eaten", label);
            GUI.Label(new Rect(21, 394, 176, 20), "Shortfall", label);
            FoodBuyer(food, 0, 200);
            FoodBuyer(food, 1, 307);

            var book = food.Book;
            Section(418, "SELLER AND ORDERS    /    SIMULATED");
            Row(442, "Stock", book.Available + " available   /   " + book.Reserved + " reserved   /   " +
                book.Transit + " in transit");
            Row(463, "Credits", book.SellerCash + " seller   /   " + book.Escrow + " escrow   /   " +
                book.Refunded + " refunded");
            // Refunds are already back in household cash. Missed meals consume no stock.
            int credits = book.Cash(0) + book.Cash(1) + book.SellerCash + book.Escrow;
            int rations = book.Available + book.Reserved + book.Transit + book.Lost +
                book.Pantry(0) + book.Pantry(1) + book.Eaten;
            bool balanced = food.Healthy && credits == 24 && rations == 8;
            Fill(new Rect(16, 487, 398, 21), Strip);
            if (!balanced) Fill(new Rect(16, 487, 4, 21), Gold);
            GUI.Label(new Rect(24, 487, 124, 21), balanced ? "Balanced" : "Check failed", balanced ? accent : value);
            GUI.Label(new Rect(148, 487, 266, 21), rations + " / 8 rations       " + credits + " / 24 credits", value);

            // Two orders, one delivery, one possible return and refund, six meals.
            Section(511, "SIMULATED JOURNAL    /    " + book.Journal.Count + " EVENTS");
            FoodEntry(536, "Frame", null);
            for (int i = 0; i < book.Journal.Count; ++i)
            {
                int y = 556 + 20 * i;
                if (i % 2 == 0) Fill(new Rect(16, y, 398, 20), Strip);
                FoodEntry(y, food.FrameAt(i).ToString(), book.Journal[i]);
            }
            FoodRules(822);
        }

        private void FoodBuyer(FoodShadow food, int buyer, int x)
        {
            var book = food.Book;
            int eaten = 0, shortfall = 0;
            for (int i = 0; i < book.Journal.Count; ++i)
            {
                var entry = book.Journal[i];
                if (entry.Home != buyer || entry.Kind != "Eat") continue;
                eaten += entry.Units;
                shortfall += entry.Shortfall;
            }
            GUI.Label(new Rect(x, 314, 104, 20), food.Outcome(buyer), value);
            GUI.Label(new Rect(x, 334, 104, 20), book.Cash(buyer).ToString(), value);
            GUI.Label(new Rect(x, 354, 104, 20), book.Pantry(buyer).ToString(), value);
            GUI.Label(new Rect(x, 374, 104, 20), eaten.ToString(), value);
            GUI.Label(new Rect(x, 394, 104, 20), shortfall.ToString(), value);
        }

        private void FoodEntry(int y, string frame, FoodLedger.Receipt entry)
        {
            bool header = entry == null;
            var style = header ? accent : value;
            GUI.Label(new Rect(21, y, 86, 20), frame, header ? accent : small);
            GUI.Label(new Rect(107, y, 50, 20), header ? "Home" : entry.Home == 0 ? "Visit" : "Deny", style);
            GUI.Label(new Rect(157, y, 72, 20), header ? "Event" : entry.Kind, style);
            GUI.Label(new Rect(229, y, 58, 20), header ? "Rations" : entry.Units.ToString(), style);
            GUI.Label(new Rect(287, y, 60, 20), header ? "Credits" : entry.Credits.ToString(), style);
            GUI.Label(new Rect(347, y, 67, 20), header ? "Shortfall" : entry.Shortfall.ToString(), style);
        }

        private void FoodRules(int y)
        {
            Section(y, "SIMULATION RULES    /    ASSUMPTIONS");
            GUI.Label(new Rect(16, y + 25, 398, 18), "Shop starts with 8 rations and 0 credits. Each home has 12 credits.", small);
            GUI.Label(new Rect(16, y + 43, 398, 18), "Each checkout reserves 3 rations for 6 credits in escrow.", small);
            GUI.Label(new Rect(16, y + 61, 398, 18), "A visit counts as delivery and pays the seller.", small);
            GUI.Label(new Rect(16, y + 79, 398, 18), "A failed restricted route returns all food and refunds the buyer.", small);
            GUI.Label(new Rect(16, y + 97, 398, 18), "Unresolved orders stay in transit with funds held in escrow.", small);
            GUI.Label(new Rect(16, y + 115, 398, 18), "Each home tries to eat 1 ration hourly for 3 game hours.", small);
        }
    }
}
