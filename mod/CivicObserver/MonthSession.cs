using System;
using System.Globalization;
using System.IO;
using Game.UI;
using Unity.Entities;

namespace CivicObserver
{
    // File and camera operations run in ResidentSystem, never in a drawing callback.
    internal sealed class MonthSession
    {
        private readonly MonthCamera camera = new MonthCamera();
        private float nextPoll, nextPosition;
        private int reportedCue;
        internal MonthRoster Roster { get; private set; }
        internal MonthStory Story { get; private set; }
        internal bool Viewing { get { return Story != null; } }
        internal bool Controls { get; private set; }
        internal string Cut { get; private set; }
        internal string Shot { get { return camera.Shot; } }
        internal string Error { get; private set; }
        internal string UserCommand;

        internal void Clear()
        {
            try { camera.Release(); }
            catch (Exception) { /* The original world may already be gone. */ }
            Story = null;
            Roster = null;
            Cut = Error = UserCommand = null;
            Controls = false;
            nextPoll = nextPosition = 0;
            reportedCue = 0;
        }

        private static void Status(string name, string text)
        {
            try
            {
                string path = MonthRoster.FileName(name);
                if (File.Exists(path) && !MonthRoster.Regular(path)) return;
                File.WriteAllText(path, text, MonthRoster.Utf8);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private string Position()
        {
            string session = Roster.Session;
            if (Story == null) return session + " CLOSED";
            return string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6} {7} {8} {9} {10}",
                session, Story.Finished ? "FINISHED" : Story.Playing ? "PLAYING" : "PAUSED", Cut,
                Story.Elapsed, Story.Total, Story.Current.Day, Story.Current.Row, Story.Current.Speaker,
                Story.Person, Controls ? "SHOW" : "HIDE", Shot ?? "Free");
        }

        private void Open(string name, bool play, double now, World world, ResidentReader reader, NameSystem names)
        {
            if (name != "film" && name != "month") throw new InvalidDataException("Unknown recording.");
            string path = MonthRoster.FileName(name + ".tsv");
            if (!MonthRoster.Regular(path) || new FileInfo(path).Length > 16777216)
                throw new InvalidDataException("Missing or oversized recording.");
            MonthStory next;
            using (var input = new StreamReader(path, MonthRoster.Utf8, false))
            {
                // Accept a single UTF-8 BOM from a Windows text editor.
                if (input.Peek() == 0xfeff) input.Read();
                next = MonthStory.Parse(input, Roster.Session);
            }
            for (int i = 0; i < MonthRoster.Count; i++)
                if (!Roster.Matches(i, world.EntityManager, reader, names))
                    throw new InvalidDataException("Cast link changed. Re-export from the original lab.");
            camera.Release();
            Story = next;
            Cut = name;
            Controls = !play;
            Story.Play(play, now);
        }

        private void Execute(string text, double now, World world, ResidentReader reader, NameSystem names)
        {
            var command = text.Trim().Split(new[]{' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
            if (command.Length == 2 && (command[0] == "OPEN" || command[0] == "START"))
            {
                Open(command[1], command[0] == "START", now, world, reader, names);
                return;
            }
            if (!Viewing || command.Length == 0) throw new InvalidDataException("Open a recording first.");
            if (command.Length == 1)
            {
                switch (command[0])
                {
                    case "END": camera.Release(); Story = null; Cut = null; Controls = false; return;
                    case "PLAY": Story.Play(true, now); return;
                    case "PAUSE": Story.Play(false, now); return;
                    case "PREV": Story.Step(-1, now); return;
                    case "NEXT": Story.Step(1, now); return;
                    case "SHOW": Controls = true; return;
                    case "HIDE": Controls = false; return;
                    case "STATUS": return;
                }
            }
            if (command.Length == 2)
            {
                switch (command[0])
                {
                    case "SEEK": Story.Seek(MonthStory.Number(command[1], 0, Story.Total), now); return;
                    case "DAY":
                        if (!Story.Jump(MonthStory.Number(command[1], 1, 30), 0, now))
                            throw new InvalidDataException("No scene on this day in the selected track.");
                        return;
                    case "CUE":
                        if (!Story.Jump(0, MonthStory.Number(command[1], 1, 10000), now))
                            throw new InvalidDataException("Cue outside the selected track.");
                        return;
                    case "PERSON":
                        if (!Story.Select(MonthStory.Number(command[1], 0, MonthRoster.Count), now))
                            throw new InvalidDataException("No scene for this resident in this cut.");
                        return;
                    case "CAMERA":
                    case "HOME":
                        camera.Request(command[1] == "AUTO" ? -1 :
                            MonthStory.Number(command[1], 0, MonthRoster.Count), command[0] == "HOME");
                        return;
                }
            }
            throw new InvalidDataException("Unknown playback command.");
        }

        private string Receive()
        {
            if (UserCommand != null)
            {
                var result = UserCommand;
                UserCommand = null;
                return result;
            }
            var path = MonthRoster.FileName("command.request");
            if (!MonthRoster.Regular(path)) return null;
            if (new FileInfo(path).Length > 200) throw new InvalidDataException("Oversized command.");
            var request = File.ReadAllText(path, MonthRoster.Utf8).Trim();
            File.Delete(path);
            var space = request.IndexOfAny(new[]{' ', '\t'});
            if (space < 1 || request.Substring(0, space) != Roster.Session)
                throw new InvalidDataException("Wrong session.");
            return request.Substring(space + 1);
        }

        internal void Tick(World world, Entity pin, uint frame, float now, bool paused, bool idle)
        {
            bool poll = now >= nextPoll || UserCommand != null;
            if (!Viewing && !poll) return;
            if (poll) nextPoll = now + (Roster == null ? 0.5f : 0.1f);
            if (Roster == null && (!paused || !File.Exists(MonthRoster.FileName("export.request")))) return;
            if (!idle || !LabChoice.ManualLab(world))
            {
                if (Roster != null) Clear();
                return;
            }
            var names = world.GetExistingSystemManaged<NameSystem>();
            if (names == null) { Clear(); return; }
            if (paused && !Viewing && poll && File.Exists(MonthRoster.FileName("export.request")))
            {
                var fresh = MonthRoster.Export(world.EntityManager, names, pin, frame);
                if (fresh != null)
                {
                    Roster = fresh;
                    Status("position.status", Position());
                }
            }
            if (Roster == null) return;
            if (Viewing) Story.Tick(now);
            bool received = false;
            if (poll)
            {
                try
                {
                    string request = Receive();
                    if (request != null)
                    {
                        Execute(request, now, world, new ResidentReader(world.EntityManager, names), names);
                        Error = null;
                        received = true;
                    }
                }
                catch (Exception ex)
                {
                    Error = ex is InvalidDataException ? ex.Message : "File unavailable / " + ex.GetType().Name;
                    Status("command.status", "ERROR " + Error);
                }
            }
            if (Viewing && camera.Requested != 0)
            {
                try
                {
                    camera.Refresh(world, Roster, new ResidentReader(world.EntityManager, names), names,
                        Story.Current.Speaker, now);
                }
                catch (Exception ex)
                {
                    camera.Release();
                    Error = "Camera unavailable / " + ex.GetType().Name;
                    Status("command.status", "ERROR " + Error);
                    received = false;
                }
            }
            if (received) Status("command.status", "OK " + Position());
            if (received || (Viewing && (reportedCue != Story.Current.Row || now >= nextPosition)))
            {
                reportedCue = Viewing ? Story.Current.Row : 0;
                nextPosition = now + 0.5f;
                Status("position.status", Position());
            }
        }
    }
}
