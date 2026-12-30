using System;
using System.Globalization;
using System.Threading;

namespace CivicObserver
{
    // Print exactly the journal the observer would display for these four
    // game frames. No Cities II assemblies, save, screen capture or model.
    internal static class FoodReplay
    {
        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            uint first, visit, second, at;
            if (args.Length != 5 || !uint.TryParse(args[0], out first) || !uint.TryParse(args[1], out visit) ||
                !uint.TryParse(args[2], out second) || !uint.TryParse(args[3], out at) ||
                visit < first || visit - first > 32768 || second <= visit || second > uint.MaxValue - 32768 ||
                at < second || at - second > 32768 ||
                (args[4] != "visit" && args[4] != "failure" && args[4] != "unknown"))
            {
                Console.Error.WriteLine("Use firstCheckout visit secondCheckout secondEvent visit|failure|unknown");
                return 2;
            }
            var shadow = new FoodShadow(first, visit, second);
            shadow.Advance(at, args[4] == "visit" ? FoodShadow.Signal.Visit :
                args[4] == "failure" ? FoodShadow.Signal.RestrictedFailure : FoodShadow.Signal.Unresolved);
            shadow.Advance(second + 32768, FoodShadow.Signal.None);
            var b = shadow.Book;
            if (!shadow.Healthy || !b.Audit()) return 1;
            Console.WriteLine("frame,event,home,order,kind,units,credits,loss,shortfall");
            for (int i = 0; i < b.Journal.Count; i++)
            {
                var r = b.Journal[i];
                Console.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7},{8}",
                    shadow.FrameAt(i), r.EventId, r.Home, r.OrderId, r.Kind, r.Units, r.Credits, r.Loss, r.Shortfall);
            }
            return 0;
        }
    }
}
