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
            const string d = "one\t31\t1500\tThe next morning\t1\t20\tBack again\t";
            const string e = "one\t60\t2000\tShared supper\t3\t20\tOne more place\t";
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
            check(s.LastDay==30 && s.FirstDayOf(2)==0 && !s.Jump(31,0,203),
                "original timeline has no second month");
            s = MonthStory.Parse(new StringReader(prefix+a+"\n"+b+"\n"+c+"\n"+d+"\n"+e),"one");
            check(s.CurrentMonth==1 && s.LastDay==60 && s.FirstDayOf(2)==31 &&
                s.HasDay(31) && s.HasDay(60) && !s.HasDay(32), "two-month day index");
            s.Jump(30,0,204);
            s.Play(true,204);
            s.Tick(205.5);
            check(s.Current.Day==31 && s.CurrentMonth==2 && s.Within==0 && s.Playing,
                "continuous playback into month two");
            s.Play(false,206);
            check(s.Select(3,206) && s.FirstDayOf(2)==60 && !s.HasDay(31) &&
                s.Current.Day==60 && s.Jump(1,0,207) && s.CurrentMonth==1,
                "resident paging indexes only appearances in that month");
            check(s.Select(0,208) && s.Jump(60,0,208) && s.Current.Listener==20 &&
                s.Jump(31,0,209) && s.Current.Row==4 && s.Nearby(-1).Day==30,
                "ensemble paging recovers absolute days and original cue rows");
            s = MonthStory.Parse(new StringReader(prefix+d+"\n"+e),"one");
            check(s.FirstDayOf(1)==0 && s.FirstDayOf(2)==31 && s.CurrentMonth==2 && s.Current.Day==31,
                "a second film can open on day 31");
            foreach (var invalid in new[] { "", a + "\n\n", c + "\n" + b, a.Replace("one\t1", "old\t1"),
                e + "\n" + c, e.Replace("\t60\t","\t61\t"), d.Replace("\t31\t","\t0\t"),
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
