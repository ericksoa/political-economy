using System.Collections.Generic;
using UnityEngine;

namespace CivicObserver
{
    // Playback draws from the immutable cast and local recording only. UI actions
    // are queued for the next ResidentSystem update, never executed by OnGUI.
    public sealed partial class ObserverPanel
    {
        internal MonthSession Month;
        internal string NativeVisit { get; set; }
        private readonly Dictionary<int, GUIStyle> monthFonts = new Dictionary<int, GUIStyle>();
        private static readonly Color Night = new Color(.029f, .097f, .124f, .94f);
        private static readonly Color Ivory = new Color(1f, .967f, .884f);
        private static readonly Color Honey = new Color(1f, .782f, .405f);
        private static readonly Color Surf = new Color(.54f, .94f, .82f);

        private GUIStyle MonthFont(int pt, bool bold, bool centered, bool wrap)
        {
            int key = pt + (bold ? 100 : 0) + (centered ? 200 : 0) + (wrap ? 400 : 0);
            GUIStyle style;
            if (!monthFonts.TryGetValue(key, out style))
            {
                style = Text(pt, Color.white, bold);
                if (centered) style.alignment = TextAnchor.MiddleCenter;
                style.wordWrap = wrap;
                monthFonts.Add(key, style);
            }
            return style;
        }

        private void Caption(float x, float y, float width, float height, string words, int size,
            Color color, bool bold = false, bool centered = false, bool wrap = false)
        {
            if (string.IsNullOrEmpty(words)) return;
            var text = new GUIContent(words);
            var style = MonthFont(size, bold, centered, wrap);
            while (size > 14 && (wrap ? style.CalcHeight(text, width) > height : style.CalcSize(text).x > width))
                style = MonthFont(--size, bold, centered, wrap);
            var old = GUI.color;
            GUI.color = color;
            GUI.Label(new Rect(x, y, width, height), text, style);
            GUI.color = old;
        }

        private void MonthButton(float x, float y, float width, string words, string command,
            bool selected = false, float height = 35)
        {
            var rect = new Rect(x, y, width, height);
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, selected ? Surf : (hover ? new Color(.12f,.42f,.43f) : Strip));
            Caption(x+6, y, width-12, height, words, 17, selected ? Night : Ivory, true, true);
            if (GUI.Button(rect, GUIContent.none, empty)) Month.UserCommand = command;
        }

        private static string ClockAt(int milliseconds)
        {
            return (milliseconds / 60000).ToString("00") + ":" + (milliseconds / 1000 % 60).ToString("00");
        }

        private string Who(int slot) { return slot == 0 ? "Narrator" : Month.Roster.Names[slot-1]; }

        private void Cinema(MonthStory story)
        {
            var cue = story.Current;
            // Preserve a generous view of the actual city between two inset captions.
            Fill(new Rect(48, 40, 774, 109), Night);
            Fill(new Rect(48, 40, 5, 109), Surf);
            string period = story.LastDay > MonthStory.DaysPerMonth ? "MONTH " + story.CurrentMonth + "    /    " : "";
            Caption(75, 51, 714, 29, period + "DAY " + cue.Day.ToString("00") + "    /    RECORDED STORY",
                18, Surf, true);
            Caption(75, 79, 716, 61, cue.Chapter, 32, Ivory, true, false, true);

            if (!string.IsNullOrEmpty(cue.Consequence))
            {
                Fill(new Rect(938, 40, 614, 109), Night);
                Fill(new Rect(938, 40, 5, 109), Honey);
                Caption(966, 52, 560, 85, cue.Consequence, 24, Ivory, false, false, true);
            }
            if (!string.IsNullOrEmpty(Month.Shot) && !Month.Controls)
            {
                float w = Mathf.Min(720, MonthFont(17, true, false, false).CalcSize(new GUIContent(Month.Shot)).x + 34);
                Fill(new Rect(48, 154, w, 34), Night);
                Caption(62, 154, w-28, 34, Month.Shot, 17, Pale, true);
            }
            if (!string.IsNullOrEmpty(NativeVisit) && !Month.Controls)
            {
                Fill(new Rect(48,196,1120,72),Night);
                Fill(new Rect(48,196,5,72),Honey);
                Caption(70,199,1080,66,NativeVisit,22,Honey,true,false,true);
            }

            // Width and height depend on the actual line. Do not clip a long quote
            // to a fixed number of characters or convert it into a model rationale.
            const float width = 1380;
            var size = 43;
            var words = new GUIContent(cue.Line);
            var style = MonthFont(size, false, true, true);
            while (size > 25 && style.CalcHeight(words, width) > 166)
                style = MonthFont(--size, false, true, true);
            float height = Mathf.Clamp(style.CalcHeight(words, width)+6, 62, 166);
            float top = 852 - height - 83;
            Fill(new Rect(75, top+3, 1450, height+84), new Color(0,0,0,.24f));
            Fill(new Rect(75, top, 1450, height+83), Night);
            Fill(new Rect(75, top, 5, height+83), cue.Speaker == 0 ? Honey : Surf);
            string line = Who(cue.Speaker);
            if (cue.Listener != 0 && cue.Listener != cue.Speaker) line += "    to    " + Who(cue.Listener);
            Caption(110, top+12, width, 39, line, 25, cue.Speaker == 0 ? Honey : Surf, true, true);
            Caption(110, top+56, width, height, cue.Line, size, Ivory, false, true, true);
        }

        private void MonthControls(MonthStory story)
        {
            const float top = 173;
            Fill(new Rect(48, top, 1504, 410), Night);
            Caption(72, top+13, 410, 28, "FOLLOW A RESIDENT", 16, Surf, true);
            if (story.LastDay <= MonthStory.DaysPerMonth)
                Caption(635, top+13, 436, 28, "BROWSE THE MONTH", 16, Surf, true);
            else
                for (int month = 1; month <= MonthStory.MaxDay / MonthStory.DaysPerMonth; month++)
                {
                    float left = 635 + (month-1)*220;
                    string label = "Month "+month+"    /    Days "+((month-1)*MonthStory.DaysPerMonth+1)+
                        "–"+month*MonthStory.DaysPerMonth;
                    if (story.FirstDayOf(month) != 0)
                        MonthButton(left,top+9,216,label,"MONTH "+month,story.CurrentMonth==month,30);
                    else
                        Caption(left,top+9,216,30,label,16,GrayMonth(),false,true);
                }
            Caption(1100, top+13, 415, 28, "CITY CAMERA", 16, Surf, true);
            MonthButton(448, top+9, 155, "All residents", "PERSON 0", story.Person == 0, 30);
            for (int slot = 1; slot <= MonthRoster.Count; ++slot)
                MonthButton(72 + ((slot-1)/10)*268, top+48 + 35*((slot-1)%10), 262, Who(slot),
                    "PERSON " + slot, story.Person == slot, 31);
            for (int cell = 0; cell < MonthStory.DaysPerMonth; ++cell)
            {
                int day = (story.CurrentMonth-1)*MonthStory.DaysPerMonth+cell+1;
                float x = 635 + cell%10*44, y = top+48+cell/10*38;
                if (story.HasDay(day))
                    MonthButton(x,y,40,day.ToString(),"DAY "+day,story.Current.Day == day,34);
                else Caption(x,y,40,34,day.ToString(),16,GrayMonth(),false,true);
            }
            for (int delta = -1; delta <= 1; ++delta)
            {
                var c = story.Nearby(delta);
                if (c == null) continue;
                float y = top+175+(delta+1)*45;
                MonthButton(635,y,435,"Day "+c.Day+"   /   "+Who(c.Speaker)+"   /   "+c.Chapter,
                    "CUE "+c.Row,delta==0,39);
            }
            int speaker = story.Person != 0 ? story.Person : story.Current.Speaker;
            if (speaker == 0) speaker = story.Current.Listener;
            if (speaker != 0)
            {
                MonthButton(1100,top+48,421,"Find " + Who(speaker),"CAMERA "+speaker);
                MonthButton(1100,top+89,421,"Home of "+Who(speaker),"HOME "+speaker);
            }
            MonthButton(1100,top+130,206,"Follow speaker","CAMERA AUTO");
            MonthButton(1314,top+130,207,"Release camera","CAMERA 0");
            Caption(1100,top+172,421,44,Month.Shot ?? "Free city camera",18,Pale,false,false,true);
            if (Month.SecondFilm)
            {
                MonthButton(1100,top+222,173,"Full timeline","OPEN month",Month.Cut=="month");
                MonthButton(1281,top+222,116,"Film 1","OPEN film",Month.Cut=="film");
                MonthButton(1405,top+222,116,"Film 2","OPEN film2",Month.Cut=="film2");
            }
            else
            {
                MonthButton(1100,top+222,206,"Full timeline","OPEN month",Month.Cut=="month");
                MonthButton(1314,top+222,207,"Film cut","OPEN film",Month.Cut=="film");
            }
            Caption(1100,top+264,420,47,Month.Error ?? "Ctrl + F8 toggles these controls.",17,
                Month.Error == null ? Pale : Honey,false,false,true);

            string timer = ClockAt(story.Elapsed)+" / "+ClockAt(story.Total);
            Caption(635,top+307,435,32,"Scene "+story.Position+" of "+story.Count+"       "+timer,18,Ivory,true);
            Fill(new Rect(635,top+340,886,4),Strip);
            Fill(new Rect(635,top+340,886f*story.Elapsed/story.Total,4),Surf);
            MonthButton(635,top+354,115,"Previous","PREV");
            MonthButton(757,top+354,124,story.Playing ? "Pause" : (story.Finished ? "Replay" : "Play"),
                story.Playing ? "PAUSE" : "PLAY",true);
            MonthButton(888,top+354,111,"Next","NEXT");
            MonthButton(1006,top+354,153,"Start over","SEEK 0");
            MonthButton(1166,top+354,160,"Hide controls","HIDE");
            MonthButton(1333,top+354,188,"Exit replay","END");
        }

        private static Color GrayMonth() { return new Color(.49f,.62f,.65f); }

        private bool DrawMonth()
        {
            if (Month == null || Month.Roster == null) return false;
            bool open = Month.Viewing;
            float scale = Mathf.Min(Screen.width/1600f, Screen.height/900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.depth = -120;
            GUI.color = Color.white;
            GUI.BeginGroup(new Rect((Screen.width/scale-1600)/2f,(Screen.height/scale-900)/2f,1600,900));
            try
            {
                var ev = Event.current;
                if (ev.type == EventType.KeyDown && ev.control && ev.keyCode == KeyCode.F8)
                {
                    Month.UserCommand = open ? (Month.Controls ? "HIDE" : "SHOW") : "OPEN month";
                    ev.Use();
                }
                if (!open)
                {
                    if (!folded)
                    {
                        MonthButton(42,156,174,"Open timeline","OPEN month");
                        MonthButton(223,156,138,Month.SecondFilm ? "Film 1" : "Film cut","OPEN film");
                        if (Month.SecondFilm) MonthButton(368,156,138,"Film 2","OPEN film2");
                        if (Month.Error != null)
                        {
                            Fill(new Rect(42,194,562,41),Night);
                            Caption(54,194,538,41,Month.Error,17,Honey,true);
                        }
                    }
                    return false;
                }
                Cinema(Month.Story);
                if (Month.Controls) MonthControls(Month.Story);
                return true;
            }
            finally { GUI.EndGroup(); }
        }
    }
}
