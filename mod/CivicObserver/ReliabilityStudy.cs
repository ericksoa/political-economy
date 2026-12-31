using System;

namespace CivicObserver
{
    // Eight versions of the ordinary-cost Talk market. Only descriptions
    // and the explicitly marked term-two response interventions may differ.
    internal static class ReliabilityStudy
    {
        internal static readonly string[] Paths = {
            "pilot", "buyer", "seller", "both", "oldno", "oldyes", "newno", "newyes"
        };
        internal static bool Includes(string path) { return Array.IndexOf(Paths, path) >= 0; }
        internal static FirmBatch Create(int run) { return JobsStudy.Create(run, Paths); }

        internal static bool OldBuyer(string path)
        {
            return path == "pilot" || path == "seller" || path == "oldno" || path == "oldyes";
        }

        internal static bool OldSeller(string path)
        {
            return path == "pilot" || path == "buyer" || path == "oldno" || path == "oldyes";
        }

        // Called only after an eligible, valid model reply. Never create a
        // counter or rescue a missing answer. The request retains the raw pick.
        internal static string Applied(string path, int term, string proposed)
        {
            if (term == 2)
            {
                if (path == "oldno" || path == "newno") return "decline";
                if (path == "oldyes" || path == "newyes") return "match";
            }
            return proposed;
        }
    }
}
