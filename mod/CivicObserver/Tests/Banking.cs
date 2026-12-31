using System.IO;

namespace CivicObserver
{
    internal static class BankingRunner
    {
        private static int Main(string[] args)
        {
            return CreditRunner.Export(args, true);
        }
    }
}
