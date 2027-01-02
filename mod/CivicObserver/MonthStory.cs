using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CivicObserver
{
    // Recorded cues and playback are independent of ECS, the simulation clock and inference.
    internal sealed class MonthStory
    {
        internal const string Header = "session\tday\tdurationMs\tchapter\tspeaker\tlistener\tline\tconsequence";
        internal const int People = 20;
        internal const int DaysPerMonth = 30, MaxDay = 2 * DaysPerMonth;
        internal sealed class Cue
        {
            internal int Row, Day, Duration, Speaker, Listener;
            internal string Chapter, Line, Consequence;
        }

        private readonly List<Cue> cues = new List<Cue>();
        private readonly List<int> track = new List<int>(), starts = new List<int>();
        // One-based positions on this resident's track. Zero denotes a day without a scene.
        private readonly int[] first = new int[MaxDay + 1];
        private int index, offset;
        private double started;
        internal int Total { get; private set; }
        internal int Elapsed { get; private set; }
        internal int Person { get; private set; }
        internal bool Playing { get; private set; }
        internal Cue Current { get { return cues[track[index]]; } }
        internal int Count { get { return track.Count; } }
        internal int Position { get { return index + 1; } }
        internal bool Finished { get { return Elapsed == Total; } }
        internal int Within { get { return Elapsed - starts[index]; } }
        internal int CurrentMonth { get { return 1 + (Current.Day - 1) / DaysPerMonth; } }
        internal int LastDay { get { return cues[cues.Count-1].Day; } }

        internal static int Number(string s, int low, int high)
        {
            int n;
            if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) ||
                n < low || n > high) throw new InvalidDataException("Number outside replay range.");
            return n;
        }

        private static string Field(string s, int limit, bool required)
        {
            if (s.Length > limit || (required && string.IsNullOrWhiteSpace(s)))
                throw new InvalidDataException("Missing or oversized text.");
            foreach (char ch in s)
                if (char.IsControl(ch) || ch == '\u2028' || ch == '\u2029' ||
                    (ch >= '\u202a' && ch <= '\u202e') || (ch >= '\u2066' && ch <= '\u2069'))
                    throw new InvalidDataException("Control character in cue.");
            return s.Trim();
        }

        internal static MonthStory Parse(TextReader input, string session)
        {
            if (string.IsNullOrWhiteSpace(session) || input.ReadLine() != Header)
                throw new InvalidDataException("Wrong replay header.");
            var story = new MonthStory();
            int day = 1;
            string line;
            while ((line = input.ReadLine()) != null)
            {
                int row = story.cues.Count + 1;
                var f = line.Split('\t');
                if (f.Length != 8 || f[0] != session || row > 10000)
                    throw new InvalidDataException("Wrong session, fields or length at cue " + row + ".");
                try
                {
                    day = Number(f[1], day, MaxDay);
                    story.cues.Add(new Cue {
                        Row = row, Day = day, Duration = Number(f[2], 1000, 60000),
                        Chapter = Field(f[3], 80, true), Speaker = Number(f[4], 0, People),
                        Listener = Number(f[5], 0, People), Line = Field(f[6], 240, true),
                        Consequence = Field(f[7], 120, false)
                    });
                }
                catch (InvalidDataException ex) { throw new InvalidDataException("Cue " + row + ". " + ex.Message); }
            }
            if (story.cues.Count == 0) throw new InvalidDataException("No scenes.");
            story.Select(0, 0);
            return story;
        }

        // Rebuild the timeline when following one person. Keep the current cue
        // where possible and otherwise take their next appearance.
        internal bool Select(int slot, double now)
        {
            if (slot < 0 || slot > People) return false;
            int row = Count == 0 ? 1 : Current.Row;
            if (slot != 0 && !cues.Exists(c => c.Speaker == slot || c.Listener == slot)) return false;
            track.Clear();
            starts.Clear();
            Array.Clear(first, 0, first.Length);
            Person = slot;
            Total = 0;
            int target = -1;
            for (int i = 0; i < cues.Count; ++i)
            {
                var c = cues[i];
                if (slot != 0 && c.Speaker != slot && c.Listener != slot) continue;
                if (target < 0 && c.Row >= row) target = Total;
                track.Add(i);
                starts.Add(Total);
                if (first[c.Day] == 0) first[c.Day] = track.Count;
                Total += c.Duration;
            }
            Seek(Math.Max(0, target), now);
            return true;
        }

        internal void Seek(int ms, double now)
        {
            Elapsed = offset = Math.Max(0, Math.Min(ms, Total));
            started = now;
            int pos = starts.BinarySearch(Elapsed);
            index = pos < 0 ? ~pos - 1 : pos;
            if (Finished) Playing = false;
        }

        internal void Tick(double now)
        {
            if (!Playing) return;
            Elapsed = offset + (int)Math.Min(Total - offset, Math.Max(0, now - started) * 1000);
            while (index + 1 < Count && Elapsed >= starts[index + 1]) index++;
            if (Finished) Playing = false;
        }

        internal void Play(bool play, double now)
        {
            Tick(now);
            Seek(play && Finished ? 0 : Elapsed, now);
            Playing = play;
        }

        internal bool Jump(int day, int row, double now)
        {
            if (row == 0)
            {
                if (!HasDay(day)) return false;
                Seek(starts[first[day]-1], now);
                return true;
            }
            for (int i = 0; i < Count; ++i)
            {
                var cue = cues[track[i]];
                if (day == cue.Day || row == cue.Row) { Seek(starts[i], now); return true; }
            }
            return false;
        }

        internal Cue Nearby(int delta)
        {
            int n = index + delta;
            return n < 0 || n >= Count ? null : cues[track[n]];
        }

        internal bool HasDay(int day) { return day >= 1 && day <= MaxDay && first[day] != 0; }

        internal int FirstDayOf(int month)
        {
            if (month < 1 || month > MaxDay / DaysPerMonth) return 0;
            for (int day = (month-1)*DaysPerMonth+1; day <= month*DaysPerMonth; day++)
                if (HasDay(day)) return day;
            return 0;
        }

        internal void Step(int delta, double now)
        {
            Seek(starts[Math.Max(0, Math.Min(Count - 1, index + delta))], now);
        }
    }
}
