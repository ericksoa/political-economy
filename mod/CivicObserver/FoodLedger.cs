using System;
using System.Collections.Generic;

namespace CivicObserver
{
    // One kind of ration. Each merchant owns its stock and till. A household
    // has one purse and pantry across merchants. All balances are experimental.
    // The caller supplies evidence of handoff separately from checkout or a visit.
    internal sealed class FoodLedger
    {
        // The origination fee increases the claim, never the cash disbursed.
        internal const int LoanPrincipal = 8, LoanDue = LoanPrincipal + 1;

        internal sealed class Receipt
        {
            internal readonly string EventId, OrderId, Kind;
            internal readonly int Home, Seller, Buyer, Units, Credits, Loss, Shortfall, Aid, Fee, ProtectedCash;
            // A household recipient is never a merchant index, even for a gift of food.
            internal readonly int Recipient;
            // Only Season receipts split the merchant debit between a public transfer
            // and a purchase outside this ledger. Credits is the external cost alone.
            internal readonly int TreasuryTopup;

            // A delivery from escrow does not debit the household a second time.
            internal int HouseholdPaid
            {
                get { return Kind == "Reserve" || Kind == "Levy" || Kind == "Repay" ||
                    Kind == "Default" || Kind == "SponsoredSale" || Kind == "Gift" ||
                    Kind == "Bill" ? Credits - Aid : 0; }
            }

            internal Receipt(string eventId, string orderId, string kind, int home,
                int units, int credits, int loss = 0, int shortfall = 0)
                : this(eventId, orderId, kind, home, units, credits, loss, shortfall, kind == "Eat" ? -1 : 0)
            {
            }

            internal Receipt(string eventId, string orderId, string kind, int home,
                int units, int credits, int loss, int shortfall, int seller)
                : this(eventId, orderId, kind, home, units, credits, loss, shortfall, seller, -1)
            {
            }

            internal Receipt(string eventId, string orderId, string kind, int home,
                int units, int credits, int loss, int shortfall, int seller, int buyer, int aid = 0,
                int fee = 0, int protectedCash = 0, int recipient = -1, int treasuryTopup = 0)
            {
                EventId = eventId;
                OrderId = orderId;
                Kind = kind;
                Home = home;
                Seller = seller;
                Buyer = buyer;
                Units = units;
                Credits = credits;
                Aid = aid;
                Loss = loss;
                Shortfall = shortfall;
                Fee = fee;
                ProtectedCash = protectedCash;
                Recipient = recipient;
                TreasuryTopup = treasuryTopup;
            }
        }

        private sealed class Order
        {
            internal int Home, Seller, Quantity, Price, Held, Delivered, Returned, Loss;
            internal int? Aid; // Null for orders settled through escrow, zero for an unaided immediate sale.
            internal bool Dispatched;
            internal int Remainder { get { return Quantity - Delivered; } }
            internal bool Failed { get { return Returned > 0 || Loss > 0; } }

            internal Receipt Entry(string eventId, string orderId, string kind, int units, int credits, int loss = 0)
            {
                return new Receipt(eventId, orderId, kind, Home, units, credits, loss, 0, Seller, -1, Aid.GetValueOrDefault());
            }
        }

        private readonly Dictionary<string, Order> orders = new Dictionary<string, Order>(StringComparer.Ordinal);
        private readonly HashSet<string> events = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Receipt> journal = new List<Receipt>();
        private readonly int openingUnits, openingTreasury, openingBank;
        private readonly int[] openingTill, openingStock, till, stock;
        private readonly int[] openingCash, cash, pantry, taxed, aidReceived, wages, dividends;
        private readonly int[] openingDebt, borrowed, fees, repaid, writtenOff;
        private readonly bool variableLoans;
        private int batches;
        private bool paidOperatingFee;
        private int bridgeBorrower = -1, bridgeCreditor = -1;

        internal int SellerCash { get; private set; }
        internal int Treasury { get; private set; }
        internal int Bank { get; private set; }
        internal int BridgePrincipal { get; private set; }
        internal int BridgeRepaid { get; private set; }
        internal int BridgeLoss { get; private set; }
        internal int BridgeDue { get { return BridgePrincipal == 0 ? 0 : BridgePrincipal + 1 - BridgeRepaid - BridgeLoss; } }
        internal int Unlocked { get; private set; }
        internal int Inputs { get; private set; }
        internal long ExternalPurchases { get; private set; }
        internal int Available { get; private set; }
        internal int Reserved { get; private set; }
        internal int Transit { get; private set; }
        internal int Escrow { get; private set; }
        internal int Lost { get; private set; }
        internal int Eaten { get; private set; }
        internal int Unmet { get; private set; }
        internal int Refunded { get; private set; }
        internal int OrderCount { get { return orders.Count; } }
        internal IList<Receipt> Journal { get; private set; }
        internal int Cash(int home) { return cash[home]; }
        internal int Taxed(int home) { return taxed[home]; }
        internal int Aid(int home) { return aidReceived[home]; }
        internal int Wages(int home) { return wages[home]; }
        internal int Dividend(int home) { return dividends[home]; }
        internal int Borrowed(int home) { return borrowed[home]; }
        internal int Repaid(int home) { return repaid[home]; }
        internal int WrittenOff(int home) { return writtenOff[home]; }
        internal int Owed(int home)
        {
            return borrowed[home] != 0 ? borrowed[home] + fees[home] : openingDebt[home] - repaid[home] - writtenOff[home];
        }
        internal int Pantry(int home) { return pantry[home]; }
        internal int Stock(int seller) { return stock[seller]; }
        internal int Till(int seller) { return till[seller]; }

        internal int Held(string orderId)
        {
            Order order;
            return orderId != null && orders.TryGetValue(orderId, out order) ? order.Held : 0;
        }

        internal FoodLedger(int merchantCash, int merchantStock, params int[] householdCash)
            : this(new[] { merchantCash }, new[] { merchantStock }, householdCash)
        {
        }

        private static int Total(int[] amounts, string parameter)
        {
            int total = 0;
            foreach (int amount in amounts)
            {
                if (amount < 0 || amount > int.MaxValue - total) throw new ArgumentOutOfRangeException(parameter);
                total += amount;
            }
            return total;
        }

        internal FoodLedger(int[] merchantCash, int[] merchantStock, params int[] householdCash)
            : this(merchantCash, merchantStock, householdCash, 0, 0,
                householdCash == null ? null : new int[householdCash.Length])
        {
        }

        internal FoodLedger(int[] merchantCash, int[] merchantStock, int[] householdCash,
            int openingTreasury, int bankCash, int[] inheritedDebt)
            : this(merchantCash, merchantStock, householdCash, openingTreasury, bankCash, inheritedDebt, false)
        {
        }

        internal FoodLedger(int[] merchantCash, int[] merchantStock, int[] householdCash,
            int openingTreasury, int bankCash, int[] inheritedDebt, bool variableLoans)
        {
            if (merchantCash == null || merchantCash.Length == 0)
                throw new ArgumentException("Supply at least one merchant.", "merchantCash");
            if (merchantStock == null || merchantStock.Length != merchantCash.Length)
                throw new ArgumentException("Supply stock for each merchant.", "merchantStock");
            SellerCash = Total(merchantCash, "merchantCash");
            openingUnits = Available = Total(merchantStock, "merchantStock");
            if (householdCash == null || householdCash.Length == 0)
                throw new ArgumentException("Supply at least one household.", "householdCash");
            foreach (int amount in householdCash)
                if (amount < 0) throw new ArgumentOutOfRangeException("householdCash");
            if (openingTreasury < 0) throw new ArgumentOutOfRangeException("openingTreasury");
            if (bankCash < 0) throw new ArgumentOutOfRangeException("bankCash");
            if (inheritedDebt == null || inheritedDebt.Length != householdCash.Length)
                throw new ArgumentException("Supply debt for each household.", "inheritedDebt");
            foreach (int amount in inheritedDebt)
                if (amount < 0 || amount > LoanDue || (!variableLoans && amount != 0 && amount != LoanDue))
                    throw new ArgumentOutOfRangeException("inheritedDebt");
            this.variableLoans = variableLoans;
            this.openingTreasury = Treasury = openingTreasury;
            openingBank = Bank = bankCash;
            openingDebt = (int[])inheritedDebt.Clone();
            borrowed = new int[householdCash.Length];
            fees = new int[householdCash.Length];
            repaid = new int[householdCash.Length];
            writtenOff = new int[householdCash.Length];
            openingTill = (int[])merchantCash.Clone();
            openingStock = (int[])merchantStock.Clone();
            till = (int[])openingTill.Clone();
            stock = (int[])openingStock.Clone();
            openingCash = (int[])householdCash.Clone();
            cash = (int[])openingCash.Clone();
            pantry = new int[cash.Length];
            taxed = new int[cash.Length];
            aidReceived = new int[cash.Length];
            wages = new int[cash.Length];
            dividends = new int[cash.Length];
            Journal = journal.AsReadOnly();
        }

        private bool Fresh(string eventId)
        {
            return !string.IsNullOrWhiteSpace(eventId) && !events.Contains(eventId);
        }

        private bool Find(string eventId, string orderId, out Order order)
        {
            order = null;
            return Fresh(eventId) && orderId != null && orders.TryGetValue(orderId, out order);
        }

        private bool Record(Receipt receipt)
        {
            events.Add(receipt.EventId);
            journal.Add(receipt);
            return true;
        }

        // An immediate wholesale handoff exchanges free stock for till credits.
        // Both merchant totals stay fixed. Household orders and escrow are separate.
        internal bool Restock(string eventId, int source, int buyer, int quantity, int price)
        {
            if (!Fresh(eventId) || source < 0 || source >= stock.Length ||
                buyer < 0 || buyer >= stock.Length || source == buyer ||
                quantity <= 0 || price <= 0 || quantity > stock[source]) return false;
            long cost = (long)quantity * price;
            if (cost > till[buyer] || cost > int.MaxValue - till[source] ||
                quantity > int.MaxValue - stock[buyer]) return false;
            int paid = (int)cost;
            checked
            {
                stock[source] -= quantity;
                stock[buyer] += quantity;
                till[buyer] -= paid;
                till[source] += paid;
            }
            return Record(new Receipt(eventId, null, "Restock", -1, quantity, paid, 0, 0, source, buyer));
        }

        // One external input costs one credit and becomes one prepared ration.
        // Bound all units introduced this term so returns still fit after purchases.
        internal bool BuyInputs(string eventId, int buyer, int supplier, int units)
        {
            if (!Fresh(eventId) || buyer < 0 || buyer >= till.Length || supplier < 0 || supplier >= till.Length ||
                buyer == supplier || units <= 0 || units > till[buyer] ||
                units > int.MaxValue - openingUnits - Inputs) return false;
            till[buyer] -= units;
            till[supplier] += units;
            stock[buyer] += units;
            Available += units;
            Inputs += units;
            return Record(new Receipt(eventId, null, "Inputs", -1, units, units, 0, 0, supplier, buyer));
        }

        private static bool ValidBatch(int output, int cost)
        {
            return (output == 8 && (cost == 8 || cost == 32)) || (output == 16 && cost == 8);
        }

        private bool CanPaySupplier(string eventId, int buyer, int supplier, int cost)
        {
            return Fresh(eventId) && buyer >= 0 && buyer < till.Length && supplier >= 0 &&
                supplier < till.Length && buyer != supplier && cost > 0 && cost <= till[buyer];
        }

        // The caller enforces the outstanding claim and its deadlines. No goods change hands.
        internal bool PayInvoice(string eventId, int buyer, int creditor, int amount)
        {
            if (!CanPaySupplier(eventId, buyer, creditor, amount)) return false;
            till[buyer] -= amount;
            till[creditor] += amount;
            return Record(new Receipt(eventId, null, "Invoice", -1, 0, amount, 0, 0, creditor, buyer));
        }

        private bool BridgeParties(int borrower, int creditor)
        {
            return (borrower == 0 || borrower == 1) && creditor == 2 && creditor < till.Length;
        }

        // The bank pays the warehouse directly. Only the claim includes the fee.
        internal bool FundBridge(string eventId, int borrower, int creditor, int principal)
        {
            if (!Fresh(eventId) || BridgePrincipal != 0 || !BridgeParties(borrower, creditor) ||
                principal < 1 || principal > 48 || principal > Bank || principal > int.MaxValue - SellerCash) return false;
            Bank -= principal;
            till[creditor] += principal;
            SellerCash += principal;
            bridgeBorrower = borrower;
            bridgeCreditor = creditor;
            BridgePrincipal = principal;
            return Record(new Receipt(eventId, null, "BridgeFund", -1, 0, principal, 0, 0, creditor, borrower));
        }

        // The study chooses whether the bank collects before or after release.
        // Both receipts identify the same parties. Recovery goes only to the bank.
        internal bool ResolveBridge(string eventId, int borrower)
        {
            int due = BridgeDue;
            if (!Fresh(eventId) || due == 0 || borrower != bridgeBorrower) return false;
            int collected = Math.Min(till[borrower], due);
            if (collected > int.MaxValue - Bank) return false;
            till[borrower] -= collected;
            SellerCash -= collected;
            Bank += collected;
            BridgeRepaid = collected;
            BridgeLoss = due - collected;
            return Record(new Receipt(eventId, null, "BridgeResolve", -1, 0, collected, 0, BridgeLoss,
                bridgeCreditor, borrower));
        }

        // The reserve is already included in SellerCash. Only its location changes.
        internal bool ReleaseSavings(string eventId)
        {
            if (!Fresh(eventId) || Unlocked != 0 || till.Length <= 4 || till[4] <= 0 ||
                till[4] > int.MaxValue - till[0]) return false;
            Unlocked = till[4];
            till[4] = 0;
            till[0] += Unlocked;
            return Record(new Receipt(eventId, null, "ReleaseSavings", -1, 0, Unlocked, 0, 0, 0, 4));
        }

        // Each batch converts eight external inputs. Only finished rations enter food stocks.
        internal bool ProcessBatch(string eventId, int buyer, int supplier, int output, int cost)
        {
            if (!ValidBatch(output, cost) || !CanPaySupplier(eventId, buyer, supplier, cost) ||
                output > int.MaxValue - openingUnits - Inputs) return false;
            till[buyer] -= cost;
            till[supplier] += cost;
            stock[buyer] += output;
            Available += output;
            Inputs += output;
            batches++;
            return Record(new Receipt(eventId, null, "Batch", -1, output, cost, 0, 0, supplier, buyer));
        }

        // The first paid hire enables a single operating fee for the term.
        internal bool PayOperatingFee(string eventId, int buyer, int supplier, int cost)
        {
            if (paidOperatingFee || cost != 8 || !CanPaySupplier(eventId, buyer, supplier, cost) ||
                !journal.Exists(r => r.Kind == "Wage" && r.Seller == buyer)) return false;
            till[buyer] -= cost;
            till[supplier] += cost;
            paidOperatingFee = true;
            return Record(new Receipt(eventId, null, "OperatingFee", -1, 0, cost, 0, 0, supplier, buyer));
        }

        private bool CanOrder(string eventId, string orderId, int home, int quantity, int price, int seller)
        {
            return Fresh(eventId) && !string.IsNullOrWhiteSpace(orderId) && !orders.ContainsKey(orderId) &&
                home >= 0 && home < cash.Length && quantity > 0 && price > 0 &&
                seller >= 0 && seller < stock.Length && quantity <= stock[seller];
        }

        internal bool Levy(string eventId, int home, int amount)
        {
            if (!Fresh(eventId) || home < 0 || home >= cash.Length || amount <= 0 ||
                amount > cash[home] || amount > int.MaxValue - Treasury ||
                amount > int.MaxValue - taxed[home]) return false;
            checked
            {
                cash[home] -= amount;
                taxed[home] += amount;
                Treasury += amount;
            }
            return Record(new Receipt(eventId, null, "Levy", home, 0, amount, 0, 0, -1));
        }

        internal bool PayWage(string eventId, int seller, int home, int amount)
        {
            return PayHousehold(eventId, seller, home, amount, false);
        }

        private bool Neighbors(string eventId, int source, int recipient)
        {
            return Fresh(eventId) && source >= 0 && source < cash.Length &&
                recipient >= 0 && recipient < cash.Length && source != recipient;
        }

        internal bool Give(string eventId, int source, int recipient, int amount)
        {
            if (!Neighbors(eventId, source, recipient) || amount <= 0 || amount > cash[source] ||
                amount > int.MaxValue - cash[recipient]) return false;
            cash[source] -= amount;
            cash[recipient] += amount;
            return Record(new Receipt(eventId, null, "Gift", source, 0, amount, 0, 0, -1, -1,
                recipient: recipient));
        }

        internal bool Share(string eventId, int source, int recipient)
        {
            if (!Neighbors(eventId, source, recipient) || pantry[source] < 1 ||
                pantry[recipient] == int.MaxValue) return false;
            pantry[source]--;
            pantry[recipient]++;
            return Record(new Receipt(eventId, null, "Share", source, 1, 0, 0, 0, -1, -1,
                recipient: recipient));
        }

        // The same firm supplies household services and the public bus. Neither moves food.
        internal bool PayBill(string eventId, int home, int seller, int amount)
        {
            if (!Fresh(eventId) || home < 0 || home >= cash.Length || seller < 0 || seller >= till.Length ||
                amount <= 0 || amount > cash[home] || amount > int.MaxValue - SellerCash) return false;
            cash[home] -= amount;
            till[seller] += amount;
            SellerCash += amount;
            return Record(new Receipt(eventId, null, "Bill", home, 0, amount, 0, 0, seller));
        }

        internal bool FundBus(string eventId, int seller, int amount)
        {
            if (!Fresh(eventId) || seller < 0 || seller >= till.Length || amount <= 0 ||
                amount > Treasury || amount > int.MaxValue - SellerCash) return false;
            Treasury -= amount;
            till[seller] += amount;
            SellerCash += amount;
            return Record(new Receipt(eventId, null, "Bus", -1, 0, amount, 0, 0, seller));
        }

        // Start the next month without resetting household balances, food, debts,
        // cumulative receipts or unspent city money. Both debits settle atomically.
        internal bool BeginSeason(string eventId, int buyer, int topup, int units, int cost)
        {
            if (!Fresh(eventId) || buyer < 0 || buyer >= till.Length || topup < 0 || units <= 0 || cost <= 0 ||
                (long)topup + cost > till[buyer] || topup > int.MaxValue - Treasury ||
                units > int.MaxValue - openingUnits - Inputs) return false;
            till[buyer] -= topup + cost;
            SellerCash -= topup + cost;
            Treasury += topup;
            ExternalPurchases += cost;
            Inputs += units;
            Available += units;
            stock[buyer] += units;
            return Record(new Receipt(eventId, null, "Season", -1, units, cost, 0, 0, -1, buyer,
                treasuryTopup: topup));
        }

        internal bool PayDividend(string eventId, int seller, int home, int amount)
        {
            return PayHousehold(eventId, seller, home, amount, true);
        }

        private bool PayHousehold(string eventId, int seller, int home, int amount, bool dividend)
        {
            if (!Fresh(eventId) || seller < 0 || seller >= till.Length || home < 0 || home >= cash.Length ||
                amount <= 0 || amount > till[seller] || amount > int.MaxValue - cash[home] ||
                (dividend ? dividends[home] != 0 : amount > int.MaxValue - wages[home])) return false;
            till[seller] -= amount;
            SellerCash -= amount;
            cash[home] += amount;
            if (dividend) dividends[home] = amount;
            else wages[home] += amount;
            return Record(new Receipt(eventId, null, dividend ? "Dividend" : "Wage", home, 0, amount, 0, 0, seller));
        }

        // Like wholesale, the receipt names the payee as Seller. No rations move.
        internal bool BuyMachine(string eventId, int seller, int vendor, int cost)
        {
            if (!Fresh(eventId) || seller < 0 || seller >= till.Length || vendor < 0 || vendor >= till.Length ||
                seller == vendor || cost <= 0 || cost > till[seller] || cost > int.MaxValue - till[vendor]) return false;
            till[seller] -= cost;
            till[vendor] += cost;
            return Record(new Receipt(eventId, null, "Machine", -1, 0, cost, 0, 0, vendor, seller));
        }

        internal bool Borrow(string eventId, int home)
        {
            return Advance(eventId, home, LoanPrincipal, LoanDue - LoanPrincipal);
        }

        internal bool Borrow(string eventId, int home, int principal, int fee)
        {
            return variableLoans && Advance(eventId, home, principal, fee);
        }

        private bool ValidLoan(int principal, int fee)
        {
            return variableLoans ? principal >= 1 && principal <= LoanPrincipal && (fee == 0 || fee == 1) :
                principal == LoanPrincipal && fee == LoanDue - LoanPrincipal;
        }

        private bool Advance(string eventId, int home, int principal, int fee)
        {
            if (!Fresh(eventId) || home < 0 || home >= cash.Length || Owed(home) != 0 || writtenOff[home] != 0 ||
                !ValidLoan(principal, fee) || Bank < principal || cash[home] > int.MaxValue - principal) return false;
            Bank -= principal;
            cash[home] += principal;
            borrowed[home] = principal;
            fees[home] = fee;
            return Record(new Receipt(eventId, null, "Borrow", home, 0, principal, 0, 0, -1, -1, fee: fee));
        }

        // Only an opening claim is due. A new loan stays outstanding until the next term.
        internal bool Repay(string eventId, int home)
        {
            return SettleDebt(eventId, home, false);
        }

        // At maturity collect only free cash. A write-off cancels the remaining claim.
        internal bool ResolveDebt(string eventId, int home)
        {
            return SettleDebt(eventId, home, true);
        }

        internal bool ResolveDebt(string eventId, int home, int protectedCash)
        {
            return variableLoans && (protectedCash == 0 || protectedCash == 8) &&
                SettleDebt(eventId, home, true, protectedCash);
        }

        private bool SettleDebt(string eventId, int home, bool allowDefault, int protectedCash = 0)
        {
            if (!Fresh(eventId) || home < 0 || home >= cash.Length || openingDebt[home] == 0 ||
                repaid[home] != 0 || writtenOff[home] != 0) return false;
            int paid = Math.Min(Math.Max(0, cash[home] - protectedCash), openingDebt[home]);
            int shortfall = openingDebt[home] - paid;
            if ((!allowDefault && shortfall != 0) || paid > int.MaxValue - Bank) return false;
            cash[home] -= paid;
            Bank += paid;
            repaid[home] = paid;
            writtenOff[home] = shortfall;
            return Record(new Receipt(eventId, null, shortfall == 0 ? "Repay" : "Default", home,
                0, paid, 0, shortfall, -1, -1, protectedCash: protectedCash));
        }

        // A guaranteed handoff in the simulated market. Both payers settle
        // together, leaving a completed order and no claim on escrow.
        internal bool SponsoredSale(string eventId, string orderId, int home, int price, int seller, int aid)
        {
            if (!CanOrder(eventId, orderId, home, 1, price, seller) || aid < 0 || aid > price ||
                aid > Treasury || aid > int.MaxValue - aidReceived[home] ||
                price - aid > cash[home] || price > int.MaxValue - SellerCash) return false;
            var order = new Order { Home = home, Seller = seller, Quantity = 1, Price = price,
                Dispatched = true, Delivered = 1, Aid = aid };
            orders.Add(orderId, order);
            checked
            {
                stock[seller]--;
                Available--;
                pantry[home]++;
                cash[home] -= price - aid;
                Treasury -= aid;
                aidReceived[home] += aid;
                till[seller] += price;
                SellerCash += price;
            }
            return Record(order.Entry(eventId, orderId, "SponsoredSale", 1, price));
        }

        internal bool Reserve(string eventId, string orderId, int home, int quantity, int price)
        {
            return Reserve(eventId, orderId, home, quantity, price, 0);
        }

        internal bool Reserve(string eventId, string orderId, int home, int quantity, int price, int seller)
        {
            if (!CanOrder(eventId, orderId, home, quantity, price, seller)) return false;
            long cost = (long)quantity * price;
            if (cost > cash[home] || cost > int.MaxValue - Escrow) return false;
            int held = (int)cost;
            var order = new Order { Home = home, Seller = seller, Quantity = quantity, Price = price, Held = held };
            orders.Add(orderId, order);
            checked
            {
                stock[seller] -= quantity;
                Available -= quantity;
                Reserved += quantity;
                cash[home] -= held;
                Escrow += held;
            }
            return Record(order.Entry(eventId, orderId, "Reserve", quantity, held));
        }

        internal bool Dispatch(string eventId, string orderId)
        {
            Order order;
            if (!Find(eventId, orderId, out order) || order.Dispatched || order.Failed) return false;
            order.Dispatched = true;
            checked
            {
                Reserved -= order.Quantity;
                Transit += order.Quantity;
            }
            return Record(order.Entry(eventId, orderId, "Dispatch", order.Quantity, 0));
        }

        internal bool Deliver(string eventId, string orderId, int quantity)
        {
            Order order;
            if (!Find(eventId, orderId, out order) || !order.Dispatched || order.Failed ||
                quantity <= 0 || quantity > order.Remainder) return false;
            // A partial payment is bounded by the original reservation.
            int paid = checked(quantity * order.Price);
            if (paid > int.MaxValue - SellerCash) return false;
            checked
            {
                Transit -= quantity;
                order.Delivered += quantity;
                pantry[order.Home] += quantity;
                order.Held -= paid;
                Escrow -= paid;
                till[order.Seller] += paid;
                SellerCash += paid;
            }
            return Record(order.Entry(eventId, orderId, "Deliver", quantity, paid));
        }

        internal bool Fail(string eventId, string orderId, int lost)
        {
            Order order;
            if (!Find(eventId, orderId, out order) || order.Failed || order.Remainder == 0 ||
                lost < 0 || lost > order.Remainder || (!order.Dispatched && lost != 0)) return false;
            int units = order.Remainder;
            checked
            {
                if (order.Dispatched) Transit -= units;
                else Reserved -= units;
                order.Returned = units - lost;
                order.Loss = lost;
                stock[order.Seller] += order.Returned;
                Available += order.Returned;
                Lost += lost;
            }
            // The failed portion remains in escrow until a separate refund posts.
            return Record(order.Entry(eventId, orderId, "Fail", units, 0, lost));
        }

        internal bool Refund(string eventId, string orderId)
        {
            Order order;
            if (!Find(eventId, orderId, out order) || !order.Failed || order.Held == 0 ||
                order.Held > int.MaxValue - Refunded || order.Held > int.MaxValue - cash[order.Home]) return false;
            int amount = order.Held;
            checked
            {
                order.Held = 0;
                Escrow -= amount;
                cash[order.Home] += amount;
                Refunded += amount;
            }
            return Record(order.Entry(eventId, orderId, "Refund", 0, amount));
        }

        internal bool Eat(string eventId, int home, int demand)
        {
            if (!Fresh(eventId) || home < 0 || home >= cash.Length || demand <= 0) return false;
            int units = Math.Min(pantry[home], demand);
            int shortfall = demand - units;
            if (shortfall > int.MaxValue - Unmet) return false;
            checked
            {
                pantry[home] -= units;
                Eaten += units;
                Unmet += shortfall;
            }
            return Record(new Receipt(eventId, null, "Eat", home, units, 0, 0, shortfall));
        }

        internal bool Audit()
        {
            return Audit(journal);
        }

        private static bool Transfer(string kind)
        {
            return kind == "Gift" || kind == "Share" || kind == "Bill" || kind == "Bus";
        }

        // A supplied receipt sequence must independently reconcile the same books.
        internal bool Audit(IList<Receipt> receipts)
        {
            if (receipts == null || receipts.Count != journal.Count) return false;
            // Reconstruct both sides of each order, including stock still out for delivery.
            // Refunds and returns may turn over the same credits and stock many times.
            long[] expense = new long[cash.Length], food = new long[cash.Length];
            long[] levies = new long[cash.Length], benefits = new long[cash.Length], payroll = new long[cash.Length];
            int[] advances = new int[cash.Length], charges = new int[cash.Length];
            int[] repayments = new int[cash.Length], defaults = new int[cash.Length];
            int[] wallets = (int[])openingCash.Clone(), payouts = new int[cash.Length];
            int[] onHand = new int[cash.Length];
            int[] tills = (int[])openingTill.Clone();
            int[] shelves = (int[])openingStock.Clone();
            int inputs = 0, batchCount = 0, unlocked = 0;
            int borrower = -1, creditor = -1, principal = 0, due = 0, recovered = 0, loss = 0;
            bool fee = false;
            var hired = new bool[till.Length];
            int merchants = Total(openingTill, "openingTill");
            long[] netCredits = new long[till.Length], drawn = new long[stock.Length];
            var immediate = new HashSet<string>(StringComparer.Ordinal);
            long reserved = 0, transit = 0, lost = 0, held = 0, refunds = 0;
            foreach (var pair in orders)
            {
                Order order = pair.Value;
                int rest = order.Remainder;
                if (rest < 0 || order.Delivered < 0 || order.Held < 0 ||
                    (!order.Dispatched && (order.Delivered != 0 || order.Loss != 0))) return false;
                if (order.Aid.HasValue)
                {
                    if (order.Quantity != 1 || order.Delivered != 1 || order.Failed ||
                        order.Price <= 0 || order.Aid.Value < 0 || order.Aid.Value > order.Price) return false;
                    immediate.Add(pair.Key);
                }
                if (order.Failed)
                {
                    if (order.Returned + (long)order.Loss != rest) return false;
                    lost += order.Loss;
                    if (order.Held == 0) refunds += (long)rest * order.Price;
                }
                else if (order.Dispatched) transit += rest;
                else reserved += rest;

                if (!(order.Failed && order.Held == 0) && order.Held != (long)rest * order.Price)
                    return false;
                long paid = (long)order.Delivered * order.Price;
                held += order.Held;
                netCredits[order.Seller] += paid;
                drawn[order.Seller] += order.Quantity - order.Returned;
                expense[order.Home] += paid + order.Held - order.Aid.GetValueOrDefault();
                food[order.Home] += order.Delivered;
            }
            // Replay in posting order. Later receipts cannot finance earlier payments.
            long eaten = 0, unmet = 0, treasury = openingTreasury, bank = openingBank;
            long externalPurchases = 0;
            var pending = new HashSet<string>(events, StringComparer.Ordinal);
            for (int i = 0; i < receipts.Count; i++)
            {
                var receipt = receipts[i];
                if (receipt == null || !pending.Remove(receipt.EventId) || receipt.Units < 0 ||
                    receipt.Credits < 0 || receipt.Aid < 0 || receipt.Aid > receipt.Credits ||
                    (receipt.Kind != "Borrow" && receipt.Fee != 0) ||
                    (receipt.Kind != "Repay" && receipt.Kind != "Default" && receipt.ProtectedCash != 0) ||
                    (receipt.Kind != "SponsoredSale" && receipt.Aid != 0)) return false;
                // An ending till cannot distinguish an early invoice from a later one.
                // Match each installment to its original posting before replaying cash.
                var posted = journal[i];
                if (receipt.Kind != "Gift" && receipt.Kind != "Share" && receipt.Recipient != -1) return false;
                if (receipt.Kind == "Season" || posted.Kind == "Season")
                {
                    int merchant = receipt.Buyer;
                    int topup = receipt.TreasuryTopup;
                    if (receipt.Kind != posted.Kind || receipt.EventId != posted.EventId ||
                        receipt.Credits != posted.Credits || topup != posted.TreasuryTopup ||
                        receipt.Units != posted.Units || merchant != posted.Buyer ||
                        merchant < 0 || merchant >= tills.Length || receipt.Seller != -1 ||
                        receipt.Home != -1 || receipt.OrderId != null || receipt.Loss != 0 ||
                        receipt.Shortfall != 0 || receipt.Units <= 0 || receipt.Credits <= 0 ||
                        topup < 0 || treasury + topup > int.MaxValue ||
                        receipt.Units > int.MaxValue - openingUnits - inputs ||
                        (long)topup + receipt.Credits > tills[merchant]) return false;
                    int debit = topup + receipt.Credits;
                    merchants -= debit;
                    tills[merchant] -= debit;
                    netCredits[merchant] -= debit;
                    treasury += topup;
                    externalPurchases += receipt.Credits;
                    inputs += receipt.Units;
                    shelves[merchant] += receipt.Units;
                    drawn[merchant] -= receipt.Units;
                    continue;
                }
                if (receipt.TreasuryTopup != 0) return false;
                if (Transfer(receipt.Kind) || Transfer(posted.Kind))
                {
                    if (receipt.Kind != posted.Kind || receipt.EventId != posted.EventId ||
                        receipt.Home != posted.Home || receipt.Recipient != posted.Recipient ||
                        receipt.Seller != posted.Seller || receipt.Credits != posted.Credits ||
                        receipt.Units != posted.Units || receipt.Buyer != -1 || receipt.OrderId != null ||
                        receipt.Loss != 0 || receipt.Shortfall != 0) return false;
                    int from = receipt.Home, to = receipt.Recipient, amount = receipt.Credits;
                    if (receipt.Kind != "Bus" && (from < 0 || from >= cash.Length)) return false;
                    if (receipt.Kind == "Share" || receipt.Kind == "Gift")
                    {
                        if (to < 0 || to >= cash.Length || from == to || receipt.Seller != -1) return false;
                        if (receipt.Kind == "Share")
                        {
                            if (receipt.Units != 1 || amount != 0 || onHand[from] < 1 ||
                                onHand[to] == int.MaxValue) return false;
                            onHand[from]--;
                            onHand[to]++;
                            food[from]--;
                            food[to]++;
                        }
                        else
                        {
                            if (receipt.Units != 0 || amount <= 0 || amount > wallets[from] ||
                                amount > int.MaxValue - wallets[to]) return false;
                            wallets[from] -= amount;
                            wallets[to] += amount;
                            expense[from] += amount;
                            expense[to] -= amount;
                        }
                    }
                    else
                    {
                        int payee = receipt.Seller;
                        if (payee < 0 || payee >= till.Length || receipt.Units != 0 || amount <= 0 ||
                            amount > int.MaxValue - merchants) return false;
                        if (receipt.Kind == "Bus")
                        {
                            if (from != -1 || amount > treasury) return false;
                            treasury -= amount;
                        }
                        else
                        {
                            if (amount > wallets[from]) return false;
                            wallets[from] -= amount;
                            expense[from] += amount;
                        }
                        merchants += amount;
                        tills[payee] += amount;
                        netCredits[payee] += amount;
                    }
                    continue;
                }
                if ((receipt.Kind == "Invoice" || posted.Kind == "Invoice") &&
                    (receipt.Kind != posted.Kind || receipt.EventId != posted.EventId ||
                     receipt.Buyer != posted.Buyer || receipt.Seller != posted.Seller ||
                     receipt.Credits != posted.Credits || receipt.Units != 0)) return false;
                if (receipt.Kind == "BridgeFund" || receipt.Kind == "BridgeResolve")
                {
                    if (receipt.Kind != posted.Kind || receipt.EventId != posted.EventId || receipt.Home != -1 ||
                        receipt.OrderId != null || receipt.Units != 0 || receipt.Loss != 0) return false;
                    if (receipt.Kind == "BridgeFund")
                    {
                        borrower = receipt.Buyer;
                        creditor = receipt.Seller;
                        if (principal != 0 || !BridgeParties(borrower, creditor) || receipt.Shortfall != 0 ||
                            receipt.Credits < 1 || receipt.Credits > 48 || receipt.Credits > bank ||
                            receipt.Credits > int.MaxValue - merchants) return false;
                        principal = receipt.Credits;
                        due = principal + 1;
                        bank -= principal;
                        merchants += principal;
                        tills[creditor] += principal;
                        netCredits[creditor] += principal;
                    }
                    else
                    {
                        if (due == 0 || receipt.Buyer != borrower || receipt.Seller != creditor) return false;
                        recovered = Math.Min(tills[borrower], due);
                        loss = due - recovered;
                        if (receipt.Credits != recovered || receipt.Shortfall != loss ||
                            bank > int.MaxValue - recovered) return false;
                        due = 0;
                        bank += recovered;
                        merchants -= recovered;
                        tills[borrower] -= recovered;
                        netCredits[borrower] -= recovered;
                    }
                    continue;
                }
                if (receipt.Kind == "Restock" || receipt.Kind == "Machine" || receipt.Kind == "Inputs" ||
                    receipt.Kind == "Batch" || receipt.Kind == "OperatingFee" || receipt.Kind == "Invoice" ||
                    receipt.Kind == "ReleaseSavings")
                {
                    int source = receipt.Seller, buyer = receipt.Buyer;
                    if (source < 0 || source >= stock.Length || buyer < 0 || buyer >= stock.Length ||
                        source == buyer || receipt.Home != -1 || receipt.OrderId != null ||
                        receipt.Credits <= 0 || receipt.Credits > tills[buyer] ||
                        receipt.Loss != 0 || receipt.Shortfall != 0) return false;
                    if (receipt.Kind == "ReleaseSavings")
                    {
                        if (unlocked != 0 || source != 0 || buyer != 4 || receipt.Units != 0 ||
                            receipt.Credits != tills[4] || receipt.Credits > int.MaxValue - tills[0] ||
                            posted.Kind != receipt.Kind || posted.EventId != receipt.EventId) return false;
                        unlocked = receipt.Credits;
                    }
                    else if (receipt.Kind == "Inputs" || receipt.Kind == "Batch")
                    {
                        if (receipt.Kind == "Batch")
                        {
                            if (!ValidBatch(receipt.Units, receipt.Credits)) return false;
                            batchCount++;
                        }
                        else if (receipt.Units != receipt.Credits) return false;
                        if (receipt.Units > int.MaxValue - openingUnits - inputs) return false;
                        inputs += receipt.Units;
                    }
                    else if (receipt.Kind == "OperatingFee")
                    {
                        if (fee || !hired[buyer] || receipt.Units != 0 || receipt.Credits != 8) return false;
                        fee = true;
                    }
                    else if (receipt.Kind == "Restock")
                    {
                        if (receipt.Units <= 0 || receipt.Credits % receipt.Units != 0 ||
                            receipt.Units > shelves[source]) return false;
                        shelves[source] -= receipt.Units;
                        drawn[source] += receipt.Units;
                    }
                    else if (receipt.Units != 0) return false;
                    tills[source] += receipt.Credits;
                    tills[buyer] -= receipt.Credits;
                    netCredits[source] += receipt.Credits;
                    netCredits[buyer] -= receipt.Credits;
                    if (receipt.Units > int.MaxValue - shelves[buyer]) return false;
                    shelves[buyer] += receipt.Units;
                    drawn[buyer] -= receipt.Units;
                    continue;
                }
                if (receipt.Buyer != -1 || receipt.Home < 0 || receipt.Home >= cash.Length) return false;
                int home = receipt.Home;
                int before = wallets[home];
                long wallet = (long)before - receipt.HouseholdPaid;
                if (receipt.Kind == "Refund" || receipt.Kind == "Borrow" ||
                    receipt.Kind == "Wage" || receipt.Kind == "Dividend") wallet += receipt.Credits;
                if (wallet < 0 || wallet > int.MaxValue) return false;
                wallets[home] = (int)wallet;
                if (receipt.Kind == "Wage" || receipt.Kind == "Dividend")
                {
                    int seller = receipt.Seller;
                    if (seller < 0 || seller >= till.Length || receipt.OrderId != null || receipt.Units != 0 ||
                        receipt.Credits <= 0 || receipt.Credits > tills[seller] ||
                        receipt.Loss != 0 || receipt.Shortfall != 0) return false;
                    tills[seller] -= receipt.Credits;
                    merchants -= receipt.Credits;
                    netCredits[seller] -= receipt.Credits;
                    if (receipt.Kind == "Wage")
                    {
                        payroll[home] += receipt.Credits;
                        hired[seller] = true;
                    }
                    else
                    {
                        if (payouts[home] != 0) return false;
                        payouts[home] = receipt.Credits;
                    }
                    continue;
                }
                if (receipt.Kind == "Levy" || receipt.Kind == "Borrow" || receipt.Kind == "Repay" || receipt.Kind == "Default")
                {
                    if (receipt.Seller != -1 || receipt.OrderId != null || receipt.Units != 0 || receipt.Loss != 0) return false;
                    if (receipt.Kind == "Levy")
                    {
                        if (receipt.Credits <= 0 || receipt.Shortfall != 0) return false;
                        levies[home] += receipt.Credits;
                        treasury += receipt.Credits;
                        if (treasury > int.MaxValue) return false;
                    }
                    else if (receipt.Kind != posted.Kind || receipt.EventId != posted.EventId ||
                        home != posted.Home || receipt.ProtectedCash != posted.ProtectedCash) return false;
                    else if (receipt.Kind == "Borrow")
                    {
                        if (!ValidLoan(receipt.Credits, receipt.Fee) || receipt.Shortfall != 0 ||
                            advances[home] != 0 || defaults[home] != 0 ||
                            repayments[home] != openingDebt[home] || bank < receipt.Credits) return false;
                        advances[home] = receipt.Credits;
                        charges[home] = receipt.Fee;
                        bank -= receipt.Credits;
                    }
                    else
                    {
                        int keep = receipt.ProtectedCash;
                        if ((keep != 0 && (!variableLoans || keep != 8)) || openingDebt[home] == 0 ||
                            repayments[home] != 0 || defaults[home] != 0 || advances[home] != 0) return false;
                        int collected = Math.Min(openingDebt[home], Math.Max(0, before - keep));
                        int unpaid = openingDebt[home] - collected;
                        if (receipt.Credits != collected || receipt.Shortfall != unpaid ||
                            (receipt.Kind == "Default") != (unpaid > 0)) return false;
                        repayments[home] = collected;
                        defaults[home] = unpaid;
                        bank += collected;
                        if (bank > int.MaxValue) return false;
                    }
                    continue;
                }
                if (receipt.Kind != "Eat")
                {
                    Order order;
                    if (receipt.OrderId == null || !orders.TryGetValue(receipt.OrderId, out order) ||
                        order.Seller != receipt.Seller || order.Home != receipt.Home ||
                        order.Aid.HasValue != (receipt.Kind == "SponsoredSale")) return false;
                    if (receipt.Kind == "Reserve" || receipt.Kind == "SponsoredSale")
                    {
                        if (receipt.Units != order.Quantity || receipt.Units > shelves[order.Seller]) return false;
                        shelves[order.Seller] -= receipt.Units;
                    }
                    else if (receipt.Kind == "Fail")
                    {
                        if (!order.Failed || receipt.Units != order.Remainder || receipt.Loss != order.Loss ||
                            order.Returned > int.MaxValue - shelves[order.Seller]) return false;
                        shelves[order.Seller] += order.Returned;
                    }
                    else if (receipt.Kind != "Dispatch" && receipt.Kind != "Deliver" && receipt.Kind != "Refund") return false;
                    if (receipt.Kind == "Deliver" || receipt.Kind == "SponsoredSale")
                    {
                        if (receipt.Credits <= 0 || receipt.Credits != (long)receipt.Units * order.Price ||
                            receipt.Credits > int.MaxValue - merchants ||
                            receipt.Units > int.MaxValue - onHand[home]) return false;
                        onHand[home] += receipt.Units;
                        tills[order.Seller] += receipt.Credits;
                        merchants += receipt.Credits;
                    }
                    if (order.Aid.HasValue)
                    {
                        if (!immediate.Remove(receipt.OrderId) || receipt.Units != 1 || receipt.Credits != order.Price ||
                            receipt.Aid != order.Aid.Value || receipt.Aid > treasury ||
                            receipt.Loss != 0 || receipt.Shortfall != 0) return false;
                        benefits[receipt.Home] += receipt.Aid;
                        treasury -= receipt.Aid;
                    }
                    continue;
                }
                if (receipt.Seller != -1 || receipt.Units > onHand[home]) return false;
                onHand[home] -= receipt.Units;
                food[receipt.Home] -= receipt.Units;
                eaten += receipt.Units;
                unmet += receipt.Shortfall;
            }
            long units = (long)Available + Reserved + Transit + Lost + Eaten;
            for (int home = 0; home < cash.Length; home++)
            {
                if (taxed[home] != levies[home] || aidReceived[home] != benefits[home] ||
                    wages[home] != payroll[home] || dividends[home] != payouts[home] || writtenOff[home] != defaults[home] ||
                    borrowed[home] != advances[home] || fees[home] != charges[home] || repaid[home] != repayments[home] ||
                    Owed(home) != openingDebt[home] - repayments[home] - defaults[home] + advances[home] + charges[home] ||
                    cash[home] != wallets[home] || cash[home] + expense[home] + levies[home] +
                        repayments[home] != (long)openingCash[home] + advances[home] + payroll[home] + payouts[home] ||
                    pantry[home] < 0 || pantry[home] != food[home] || pantry[home] != onHand[home]) return false;
                units += pantry[home];
            }
            long available = 0, sellerCash = 0;
            for (int seller = 0; seller < stock.Length; seller++)
            {
                if (stock[seller] < 0 || stock[seller] != shelves[seller] || stock[seller] + drawn[seller] != openingStock[seller] ||
                    till[seller] < 0 || till[seller] != tills[seller] ||
                    till[seller] != openingTill[seller] + netCredits[seller]) return false;
                available += stock[seller];
                sellerCash += till[seller];
            }
            return pending.Count == 0 && immediate.Count == 0 && treasury == Treasury && bank == Bank &&
                borrower == bridgeBorrower && creditor == bridgeCreditor && principal == BridgePrincipal &&
                due == BridgeDue && recovered == BridgeRepaid && loss == BridgeLoss && unlocked == Unlocked &&
                fee == paidOperatingFee && batchCount == batches && inputs == Inputs &&
                externalPurchases == ExternalPurchases &&
                available == Available && units == openingUnits + inputs && reserved == Reserved &&
                transit == Transit && lost == Lost && eaten == Eaten && unmet == Unmet &&
                held == Escrow && sellerCash == SellerCash && refunds == Refunded;
        }
    }
}
