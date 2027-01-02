using System;
using System.Collections.Generic;
using System.IO;

namespace CivicObserver
{
    // Only accepted invitations and outbound gifts are eligible. Playback never executes a row.
    internal sealed class VisitPlan
    {
        internal const string Header = "session\tevent\tday\thost\tguest\tcue";
        internal int Event, Day, Host, Guest, Cue;

        internal static List<VisitPlan> Parse(TextReader input, string session)
        {
            if (string.IsNullOrWhiteSpace(session) || input.ReadLine() != Header)
                throw new InvalidDataException("Wrong visit header or session.");
            var rows = new List<VisitPlan>();
            string line;
            int day = 31, ev = 0, cue = 0;
            while ((line = input.ReadLine()) != null)
            {
                var f = line.Split('\t');
                if (rows.Count >= 500 || f.Length != 6 || f[0] != session)
                    throw new InvalidDataException("Wrong visit session, length or fields.");
                int eventId = MonthStory.Number(f[1], 1, int.MaxValue);
                day = MonthStory.Number(f[2], day, 60);
                int host = MonthStory.Number(f[3], 1, MonthStory.People);
                int guest = MonthStory.Number(f[4], 1, MonthStory.People);
                int row = MonthStory.Number(f[5], 1, 10000);
                if (eventId <= ev || row <= cue || host == guest)
                    throw new InvalidDataException("Duplicate, reordered or self-directed visit.");
                rows.Add(new VisitPlan { Event = eventId, Day = day, Host = host, Guest = guest, Cue = row });
                ev = eventId;
                cue = row;
            }
            return rows;
        }

        internal string Kind(MonthStory.Cue scene, string[] names)
        {
            if (scene == null || scene.Day != Day || scene.Row != Cue || scene.Chapter != "What happened" ||
                scene.Consequence != "Recorded outcome" || string.IsNullOrWhiteSpace(scene.Line)) return null;
            string host = names == null ? null : names[Host-1].Split(' ')[0];
            string guest = names == null ? null : names[Guest-1].Split(' ')[0];
            const string project = " made time for a project.";
            if (scene.Speaker == Host && scene.Listener == Guest &&
                scene.Line.EndsWith(project, StringComparison.Ordinal) &&
                (names == null || scene.Line == host+" and "+guest+project)) return "invite";
            if (scene.Speaker != Guest || scene.Listener != Host) return null;
            foreach (string suffix in new[] { " a dinner.", " four credits." })
                if (scene.Line.EndsWith(suffix,StringComparison.Ordinal) &&
                    scene.Line.IndexOf(" gave ",StringComparison.Ordinal) > 0 &&
                    (names == null || scene.Line == guest+" gave "+host+suffix))
                    return suffix == " a dinner." ? "offer" : "give";
            return null;
        }

        internal bool Match(MonthStory.Cue scene) { return Kind(scene,null) != null; }
    }
}
