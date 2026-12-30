using System;
using System.Collections.Generic;

namespace CivicObserver
{
    // One merchant, one kind of ration. All balances here are experimental.
    // The caller supplies evidence of handoff separately from checkout or a visit.
    internal sealed class FoodLedger
    {
        internal sealed class Receipt
        {
            internal readonly string EventId, OrderId, Kind;
            internal readonly int Home, Units, Credits, Loss, Shortfall;

            internal Receipt(string eventId, string orderId, string kind, int home,
                int units, int credits, int loss = 0, int shortfall = 0)
            {
                EventId = eventId;
                OrderId = orderId;
                Kind = kind;
                Home = home;
                Units = units;
                Credits = credits;
                Loss = loss;
                Shortfall = shortfall;
            }
        }

        private sealed class Order
        {
            internal int Home, Quantity, Price, Held, Delivered, Returned, Loss;
            internal bool Dispatched;
            internal int Remainder { get { return Quantity - Delivered; } }
            internal bool Failed { get { return Returned > 0 || Loss > 0; } }
        }

        private readonly Dictionary<string, Order> orders = new Dictionary<string, Order>(StringComparer.Ordinal);
        private readonly HashSet<string> events = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Receipt> journal = new List<Receipt>();
        private readonly int openingSeller, openingStock;
        private readonly int[] openingCash, cash, pantry;

        internal int SellerCash { get; private set; }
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
        internal int Pantry(int home) { return pantry[home]; }

        internal FoodLedger(int merchantCash, int merchantStock, params int[] householdCash)
        {
            if (merchantCash < 0) throw new ArgumentOutOfRangeException("merchantCash");
            if (merchantStock < 0) throw new ArgumentOutOfRangeException("merchantStock");
            if (householdCash == null || householdCash.Length == 0)
                throw new ArgumentException("Supply at least one household.", "householdCash");
            foreach (int amount in householdCash)
                if (amount < 0) throw new ArgumentOutOfRangeException("householdCash");
            openingSeller = SellerCash = merchantCash;
            openingStock = Available = merchantStock;
            openingCash = (int[])householdCash.Clone();
            cash = (int[])openingCash.Clone();
            pantry = new int[cash.Length];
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

        internal bool Reserve(string eventId, string orderId, int home, int quantity, int price)
        {
            if (!Fresh(eventId) || string.IsNullOrWhiteSpace(orderId) || orders.ContainsKey(orderId) ||
                home < 0 || home >= cash.Length || quantity <= 0 || price <= 0 || quantity > Available)
                return false;
            long cost = (long)quantity * price;
            if (cost > cash[home] || cost > int.MaxValue - Escrow) return false;
            int held = (int)cost;
            orders.Add(orderId, new Order { Home = home, Quantity = quantity, Price = price, Held = held });
            checked
            {
                Available -= quantity;
                Reserved += quantity;
                cash[home] -= held;
                Escrow += held;
            }
            return Record(new Receipt(eventId, orderId, "Reserve", home, quantity, held));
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
            return Record(new Receipt(eventId, orderId, "Dispatch", order.Home, order.Quantity, 0));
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
                SellerCash += paid;
            }
            return Record(new Receipt(eventId, orderId, "Deliver", order.Home, quantity, paid));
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
                Available += order.Returned;
                Lost += lost;
            }
            // The failed portion remains in escrow until a separate refund posts.
            return Record(new Receipt(eventId, orderId, "Fail", order.Home, units, 0, lost));
        }

        internal bool Refund(string eventId, string orderId)
        {
            Order order;
            if (!Find(eventId, orderId, out order) || !order.Failed || order.Held == 0 ||
                order.Held > int.MaxValue - Refunded) return false;
            int amount = order.Held;
            checked
            {
                order.Held = 0;
                Escrow -= amount;
                cash[order.Home] += amount;
                Refunded += amount;
            }
            return Record(new Receipt(eventId, orderId, "Refund", order.Home, 0, amount));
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
            // Reconstruct each payer's net expense and each pantry separately.
            // Refunds and returns may turn over the same credits and stock many times.
            long[] expense = new long[cash.Length], food = new long[cash.Length];
            long reserved = 0, transit = 0, lost = 0, held = 0, sales = 0, refunds = 0;
            foreach (Order order in orders.Values)
            {
                int rest = order.Remainder;
                if (rest < 0 || order.Delivered < 0 || order.Held < 0 ||
                    (!order.Dispatched && (order.Delivered != 0 || order.Loss != 0))) return false;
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
                sales += paid;
                expense[order.Home] += paid + order.Held;
                food[order.Home] += order.Delivered;
            }
            long eaten = 0, unmet = 0;
            foreach (Receipt receipt in journal)
            {
                if (receipt.Kind != "Eat") continue;
                food[receipt.Home] -= receipt.Units;
                eaten += receipt.Units;
                unmet += receipt.Shortfall;
            }
            long units = (long)Available + Reserved + Transit + Lost + Eaten;
            for (int home = 0; home < cash.Length; home++)
            {
                if (cash[home] < 0 || cash[home] + expense[home] != openingCash[home] ||
                    pantry[home] < 0 || pantry[home] != food[home]) return false;
                units += pantry[home];
            }
            return Available >= 0 && units == openingStock && reserved == Reserved &&
                transit == Transit && lost == Lost && eaten == Eaten && unmet == Unmet &&
                held == Escrow && openingSeller + sales == SellerCash && refunds == Refunded;
        }
    }
}
