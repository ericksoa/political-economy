using System;
using System.Collections.Generic;
using System.Globalization;
using Query = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal sealed class FirmRequest
    {
        internal readonly int Day, Actor, Rotation;
        internal readonly string Stage, Prompt;
        internal readonly Query Question;
        private readonly string snapshot;
        internal readonly string State;
        internal string Option(int index) { return actions[index]; }
        private readonly string[] actions;
        internal bool Balanced;
        internal Func<bool> StillValid;
        internal string[] Labels { get { return LocalModel.Menu(Question, Rotation); } }
        internal string Pick;
        internal int Call;

        internal FirmRequest(int day, string stage, int actor, int rotation, Query q, string state,
            params string[] descriptions)
        {
            Day = day;
            Actor = actor;
            Stage = stage;
            Rotation = rotation;
            Question = q;
            string[] labels = LocalModel.Options(q);
            if (descriptions.Length != labels.Length) throw new ArgumentException("Missing action terms");
            State = state;
            snapshot = "Day " + day + " of 8. " + state + " Choose one action.";
            actions = descriptions;
            Prompt = Render(rotation);
        }

        internal string Render(int order)
        {
            string body = snapshot;
            string[] labels = LocalModel.Options(Question);
            foreach (string label in LocalModel.Menu(Question, order))
                body += " " + label + " " + actions[Array.IndexOf(labels, label)] + ".";
            return body;
        }

        internal string Key { get { return Stage + "|" + Actor + "|" + Question + "|" + Prompt; } }
        internal ModelAnswer Ask() { return Balanced ? QualityStudy.Score(this) : DecisionClient.Ask(Prompt, Question, Rotation); }
    }

    internal sealed class FirmDay
    {
        internal sealed class Store
        {
            internal int Price, Forecast, Ordered, Received, Opening, Stock, Sold, Wanted, Cash, Revenue;
        }
        internal sealed class Home
        {
            internal string First, Retry = "-", Seller = "none", Loan = "-";
            internal int Spent, Ate, Cash, Aid, Debt, Borrowed;
        }
        internal readonly Store[] Shops = { new Store(), new Store() };
        internal readonly Home[] Homes = { new Home(), new Home(), new Home(), new Home() };
        internal int Day, Cap, Warehouse, Wholesale, Treasury, Bank;
        internal int Sales { get { return Shops[0].Sold + Shops[1].Sold; } }
        internal int Revenue { get { return Shops[0].Revenue + Shops[1].Revenue; } }
        internal int Arrivals { get { return Shops[0].Received + Shops[1].Received; } }
        internal string Paid
        {
            get { return Sales == 0 ? "no sales" :
                (Revenue / (double)Sales).ToString("0.00", CultureInfo.InvariantCulture); }
        }
    }

    // Two independent shops. Only the loading dock knows the supply schedule.
    // Each yield is an information boundary, before the next economic action.
    internal sealed partial class FirmMarket
    {
        internal const int Days = 8;
        private const int Dock = 2, Cost = 3;
        private readonly int rotation;
        internal readonly bool Shock;
        internal FoodLedger Book { get; private set; }
        internal readonly List<FirmDay> History = new List<FirmDay>();
        private readonly int[] missed = new int[4];

        internal FirmMarket(bool shock, int menu)
        {
            Book = new FoodLedger(new[] { 12, 12, 0 }, new[] { 2, 2, 28 }, endowments);
            Policy = "reset";
            Shock = shock;
            rotation = menu;
        }

        private void Post(bool posted)
        {
            if (!posted || !Book.Audit()) throw new InvalidOperationException("Unbalanced market event");
        }

        // A capacity is a ceiling. Unfilled orders expire, and nothing is
        // charged until a ration changes hands. Alternate the first shop.
        private void Receive(FirmDay day, FirmDay last)
        {
            int[] target = new int[2];
            for (int i = 0; i < 2; ++i)
            {
                day.Shops[i].Opening = Book.Stock(i);
                int rate = WholesaleRate(i);
                target[i] = last != null ? last.Shops[i].Ordered :
                    Refills != null ? Refills[i].Requested : day.Cap == 0 || rate == 0 ? 0 :
                    Math.Min(Book.Till(i) / rate, Math.Max(0, 2 - Book.Stock(i)));
                if (Trade != null) Trade.Shops[i].Requested += target[i];
                if (Work != null) target[i] = Math.Min(target[i], Work.Firms[i].Capacity);
            }
            int next = day.Day % 2;
            for (int slot = 0; slot < day.Cap && Book.Stock(Dock) > 0; ++slot)
            {
                if (target[next] == 0) next = 1 - next;
                if (target[next] == 0) break;
                Post(Book.Restock("load." + day.Day + "." + slot, Dock, next, 1, WholesaleRate(next)));
                if (Trade != null) Trade.Deliver(next, Mill);
                day.Shops[next].Received++;
                target[next]--;
                next = 1 - next;
            }
        }

        internal FirmRequest Price(FirmDay day, FirmDay last, int i, int available, int cash)
        {
            string state = "Run a food shop competing for four households, each buying at most one ration daily. " +
                "Earn profit and avoid unsold stock." + ShopTerms(i, " Replacement cost is 3.") + " You have " + available +
                " rations and " + cash + " credits. ";
            if (last == null) state += (Memory[i].Length == 0 ? "No sales history." : "First day of a fresh cycle.") +
                " The two stores sell identical goods.";
            else
            {
                var own = last.Shops[i];
                state += "Yesterday you priced at " + own.Price + ", received " + own.Wanted +
                    " first choices and sold " + own.Sold + ". Your rival quoted " + last.Shops[1-i].Price +
                    ". " + (own.Forecast == 0 ? "" : "You expected demand of " + own.Forecast + " for today. ") +
                    "You ordered " + own.Ordered +
                    " and received " + day.Shops[i].Received + " today. No visibility into the rival's new price.";
            }
            if (Work != null) state += " Daily intake limit " + Work.Firms[i].Capacity +
                ". Wages already paid " + Work.Firms[i].Payroll + ".";
            return new FirmRequest(day.Day, "price", i, rotation, Query.FirmPrice, state + BillNote(i) + ProgramTerms + Recall(i),
                "posts 4 credits per ration", "posts 6 credits per ration", "posts 8 credits per ration");
        }

        private string Offer(FirmDay day, int shop, int home)
        {
            if (Fiscal) return "buys one ration for " + (day.Shops[shop].Price - Discount(home)) +
                " from your wallet (" + day.Shops[shop].Price + " posted), " + Book.Stock(shop) + " on hand";
            return "buys one ration at " + day.Shops[shop].Price + " credits with " + Book.Stock(shop) + " on hand";
        }

        private FirmRequest Shop(FirmDay day, int home, bool retry, bool credit = false)
        {
            int buyingPower = Book.Cash(home) + Discount(home) + (credit ? FoodLedger.LoanPrincipal : 0);
            bool north = Book.Stock(0) > 0 && buyingPower >= day.Shops[0].Price;
            bool south = Book.Stock(1) > 0 && buyingPower >= day.Shops[1].Price;
            if (!north && !south) return null;
            string state = "Your household needs one meal today. You have " + Book.Cash(home) +
                " credits, no food and no further income for " + (9 - day.Day) +
                " days including today. Prior missed meals " + missed[home] + ". " +
                (retry ? "Your first store sold out. You paid nothing. " : "Other shoppers compete for stock. ") +
                "A ration from either store covers today's meal. Budget for later days.";
            if (Fiscal) state += " Policy " + Policy + ". Tax already paid " + Book.Taxed(home) +
                ". Your food discount is " + Discount(home) + " per ration.";
            if (Work != null)
                state += " Earned " + Book.Wages(home) + " this term. No guaranteed future pay.";
            if (Plant != null && Book.Dividend(home) > 0)
                state += " Dividend received " + Book.Dividend(home) + ".";
            if (credit && Work != null)
                state += " Choosing a store borrows 8 and buys the meal. You owe 9 at the next opening. " +
                    "If you cannot repay, the bank takes available cash, writes off the rest and blocks borrowing then.";
            else if (credit)
                state += " Your cash cannot cover a meal. Choosing a store borrows 8 now, buys one ration " +
                    "and obliges you to repay 9 from next term's income. Waiting avoids the loan.";
            else if (Book.Owed(home) > 0)
                state += " You owe " + Book.Owed(home) + " next term.";
            string stage = credit ? "loan" : retry ? "retry" : "shop";
            const string wait = "saves cash and misses today's meal";
            return north && south ?
                new FirmRequest(day.Day, stage, home, rotation, swap ? Query.SwappedStores : Query.BothStores, state, Offer(day, 0, home), Offer(day, 1, home), wait) :
                new FirmRequest(day.Day, stage, home, rotation, north != swap ? Query.NorthOnly : Query.SouthOnly, state,
                    Offer(day, north ? 0 : 1, home), wait);
        }

        private string Constraint()
        {
            return Book.Stock(0) + Book.Stock(1) == 0 ? "empty" : "budget";
        }

        private bool Sell(FirmDay day, int home, string choice)
        {
            if (choice != "north" && choice != "south") return true;
            int shop = choice == "north" ? 0 : 1;
            if (Book.Stock(shop) == 0) return false;
            var h = day.Homes[home];
            var s = day.Shops[shop];
            string id = day.Day + "." + home;
            if (Fiscal)
            {
                h.Aid = Discount(home);
                Post(Book.SponsoredSale(id + ".sale", id, home, s.Price, shop, h.Aid));
            }
            else
            {
                Post(Book.Reserve(id + ".reserve", id, home, 1, s.Price, shop));
                Post(Book.Dispatch(id + ".dispatch", id));
                Post(Book.Deliver(id + ".deliver", id, 1));
            }
            h.Seller = choice;
            h.Spent = s.Price - h.Aid;
            s.Sold++;
            s.Revenue += s.Price;
            return true;
        }

        private string Trading(FirmDay day, int shop)
        {
            var s = day.Shops[shop];
            return "You run a food shop competing for four shoppers a day. Today you priced at " + s.Price +
                ", your rival at " + day.Shops[1-shop].Price + ". You had " + s.Wanted +
                " first choices, sold " + s.Sold + " and have " + s.Stock + " left. Cash " + s.Cash +
                ". Today's shipment was " + s.Received + ".";
        }

        internal IEnumerable<FirmRequest> Run()
        {
            if (Wealth) OpenBooks();
            if (Election != null && Election.Elected)
                foreach (var ballot in Elect()) yield return ballot;
            LoadExperience();
            if (Fiscal)
            {
                if (Election == null)
                    foreach (var ballot in PollBefore()) yield return ballot;
                if (Trade != null)
                    foreach (var agreement in AgreeRates()) yield return agreement;
                if (Invoices != null)
                    foreach (var payment in InvoiceDecision()) yield return payment;
                if (Work != null)
                    foreach (var decision in Hiring()) yield return decision;
                if (Plant != null)
                    foreach (var decision in Produce()) yield return decision;
                if (Persistent) SettleLoans();
                Fund();
            }
            FirmDay last = null;
            for (int t = 1; t <= Days; t++)
            {
                var day = new FirmDay { Day = t, Cap = t == 1 ? (Persistent && TermNumber > 1 ? 4 : 0) : Shock && (t == 4 || t == 5) ? 1 : 4 };
                if (t == 1 && Trade != null && RefillStudy.Includes(Election.Path))
                    foreach (var opening in OpeningOrders()) yield return opening;
                Receive(day, last);
                if (t == 1 && Refills != null) CheckOpening(day);
                if (Work != null) AllocateTickets(t);
                for (int i = 0; i < (Policy == "joint" ? 1 : 2); ++i)
                {
                    var price = Policy == "joint" ? JointPrice(day, last) :
                        Price(day, last, i, Book.Stock(i), Book.Till(i));
                    yield return price;
                    day.Shops[i].Price = price.Pick == "four" ? 4 : price.Pick == "six" ? 6 : 8;
                    if (Policy == "joint") day.Shops[1].Price = day.Shops[0].Price;
                }
                // Poll against the same shelf. Clear first choices before any retry.
                for (int h = 0; h < 4; ++h)
                {
                    var ask = Shop(day, h, false);
                    if (ask != null) yield return ask;
                    var choice = ask == null ? Constraint() : Physical(ask.Pick);
                    day.Homes[h].First = choice;
                    if (choice == "north" || choice == "south") day.Shops[choice == "north" ? 0 : 1].Wanted++;
                }
                var retry = new List<int>();
                for (int k = 0; k < 4; ++k)
                {
                    int h = (t - 1 + priorityOffset + k) % 4;
                    if (!Sell(day, h, day.Homes[h].First)) retry.Add(h);
                }
                foreach (int h in retry)
                {
                    var ask = Shop(day, h, true);
                    if (ask != null) yield return ask;
                    var choice = ask == null ? Constraint() : Physical(ask.Pick);
                    day.Homes[h].Retry = choice;
                    if (!Sell(day, h, choice)) throw new InvalidOperationException("Stale retry");
                }
                if (CreditEnabled)
                    foreach (var loan in OfferLoans(day)) yield return loan;
                for (int h = 0; h < 4; ++h)
                {
                    var buyer = day.Homes[h];
                    buyer.Debt = Book.Owed(h);
                    buyer.Cash = Book.Cash(h);
                    buyer.Ate = Book.Pantry(h);
                    Post(Book.Eat("meal." + t + "." + h, h, 1));
                    missed[h] += 1 - buyer.Ate;
                }
                if (Bridge != null)
                {
                    foreach (var q in Bridge.Close(Invoices, Book, TermNumber, Election.Path, t, rotation, WholesaleRate(0)))
                        yield return q;
                }
                else if (Invoices != null) Invoices.Collect(Book, t);
                for (int i = 0; i < 2; ++i)
                {
                    var shop = day.Shops[i];
                    shop.Stock = Book.Stock(i);
                    shop.Cash = Book.Till(i);
                    if (t == Days) continue;
                    if (Target > 0)
                    {
                        shop.Ordered = Math.Min(shop.Cash / Cost, Math.Max(0, Target - shop.Stock));
                        continue;
                    }
                    var forecast = new FirmRequest(t, "forecast", i, rotation, Query.Demand,
                        Trading(day, i) + ShopTerms(i, "") + ProgramTerms + Recall(i) + " Forecast tomorrow's first choices at your store for your order.",
                        "expects one or fewer", "expects two", "expects three or more");
                    yield return forecast;
                    shop.Forecast = forecast.Pick == "one" ? 1 : forecast.Pick == "two" ? 2 : 3;
                    int rate = WholesaleRate(i);
                    if (rate == 0 || (i == 0 && Invoices != null && Invoices.Suspended)) continue;
                    int max = Math.Min(4, Math.Min(shop.Cash / rate, 6 - shop.Stock));
                    if (max == 0) continue;
                    string state = Trading(day, i) + ProgramTerms + Recall(i) +
                        (Work == null ? "" : " Intake limit " + Work.Firms[i].Capacity + " per day.") + " Your demand forecast is " + shop.Forecast +
                        " for tomorrow. Each incoming ration costs " + rate + " credits. Unsold stock carries over but has no final value. " +
                        "Maximize profit. You compete for deliveries. Only delivered units are paid for." + CreditNotice(i);
                    string standard = "orders " + Math.Min(2, max) + " for tomorrow";
                    var order = max > 2 ?
                        new FirmRequest(t, "order", i, rotation, Query.Restock, state, "orders nothing", standard,
                            "orders " + max + " for tomorrow") :
                        new FirmRequest(t, "order", i, rotation, Query.SmallRestock, state, "orders nothing", standard);
                    yield return order;
                    shop.Ordered = order.Pick == "none" ? 0 : order.Pick == "regular" ? Math.Min(2, max) : max;
                }
                day.Warehouse = Book.Stock(Dock);
                day.Wholesale = Book.Till(Dock);
                day.Treasury = Book.Treasury;
                day.Bank = Book.Bank;
                if (!Book.Audit() || Book.Escrow != 0 || Book.Reserved != 0 || Book.Transit != 0 ||
                    Book.Eaten + Book.Unmet != t * 4 || Book.Eaten + Book.Available != ExpectedStock ||
                    Book.Cash(0) + Book.Cash(1) + Book.Cash(2) + Book.Cash(3) + Book.SellerCash + Book.Treasury + Book.Bank != ExpectedCash)
                    throw new InvalidOperationException("Daily accounts do not reconcile");
                History.Add(day);
                last = day;
            }
            if (Plant != null) CheckWarehouse();
            CheckInvoice();
            if (Fiscal && Election == null)
                foreach (var ballot in PollAfter()) yield return ballot;
        }
    }
}
