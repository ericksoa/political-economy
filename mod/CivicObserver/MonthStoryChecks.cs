using System;
using System.IO;

namespace CivicObserver
{
    internal static class MonthStoryChecks
    {
        internal static void Run(Action<bool, string> check)
        {
            const string a = "one\t1\t1000\tDay one\t1\t2\tBefore work\t";
            const string b = "one\t1\t2000\tA vote\t3\t0\tMake it count\tThree votes";
            const string c = "one\t30\t1500\tThe result\t20\t1\tAt last\tOne meal";
            string prefix = MonthStory.Header + "\n";
            var s = MonthStory.Parse(new StringReader(prefix + a + "\r\n" + b + "\n" + c), "one");
            check(!s.Playing && s.Count == 3 && s.Total == 4500 && s.Current.Row == 1, "month starts paused");
            s.Play(true, 10);
            s.Tick(11);
            check(s.Current.Row == 2 && s.Within == 0, "cue switches on its exact boundary");
            s.Play(false, 11.5);
            s.Tick(122);
            check(s.Elapsed == 1500, "paused month stays fixed");
            check(s.Select(1, 123) && s.Count == 2 && s.Current.Row == 3 && s.Total == 2500,
                "person filter keeps listener roles and chronology");
            check(!s.Select(19, 123) && s.Person == 1 && s.Current.Row == 3, "absent person preserves track");
            check(!s.Jump(2, 0, 123) && s.Jump(1, 0, 123), "explicit day navigation");
            s.Play(true, 124);
            s.Tick(200);
            check(s.Finished && !s.Playing && s.Current.Speaker == 20, "month holds its last scene");
            s.Play(true, 201);
            check(s.Current.Row == 1 && s.Playing, "replay starts from beginning");
            s.Select(0, 202);
            check(s.Jump(0, 2, 202) && s.Nearby(-1).Row == 1 && s.Nearby(1).Row == 3, "ensemble restoration");
            foreach (var invalid in new[] { "", a + "\n\n", c + "\n" + b, a.Replace("one\t1", "old\t1"),
                a.Replace("1000", "999"), c.Replace("\t20\t", "\t21\t"), a + "\textra",
                a.Replace("Before work", new string('x', 241)), a.Replace("work", "\u202e") })
            {
                bool caught = false;
                try { MonthStory.Parse(new StringReader(prefix + invalid), "one"); }
                catch (InvalidDataException) { caught = true; }
                check(caught, "invalid recording rejected");
            }
        }
    }
}
