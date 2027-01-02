using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace CivicObserver
{
    // Local convenience launcher for an existing recording. No game input, networking or startup hook.
    internal static class MonthReplay
    {
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private static string root, source;
        private static string Live(string f) { return Path.Combine(root, f); }
        private static string Master(string f) { return Path.Combine(source, f); }

        private static void Guard(string path)
        {
            if ((File.Exists(path) || Directory.Exists(path)) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unexpected link.");
        }

        private static void Write(string name, string data)
        {
            string target = Live(name), tmp = Live(Guid.NewGuid().ToString("N")+".tmp");
            Guard(target);
            File.WriteAllText(tmp,data,Utf8);
            if (File.Exists(target)) File.Replace(tmp,target,null);
            else File.Move(tmp,target);
        }

        private static string[] Cast(string path)
        {
            Guard(path);
            string[] lines = File.ReadAllLines(path,Utf8);
            if (lines.Length != 21) throw new IOException("Expected twenty people.");
            return lines;
        }

        private static string Token(string[] lines)
        {
            string key = lines[1].Split('\t')[0];
            Guid id;
            if (!Guid.TryParseExact(key,"N",out id)) throw new IOException("Bad session.");
            return key;
        }

        private static string Bind(string text,string original,string current)
        {
            var lines = new StringBuilder();
            using (var reader = new StringReader(text))
            {
                lines.AppendLine(reader.ReadLine());
                string line;
                while ((line=reader.ReadLine())!=null)
                {
                    if (!line.StartsWith(original+"\t",StringComparison.Ordinal))
                        throw new InvalidDataException("Wrong recording session.");
                    lines.Append(current).AppendLine(line.Substring(original.Length));
                }
            }
            return lines.ToString();
        }

        // Read only known recordings. No request files or native visit commands
        // can travel with this package.
        private static Dictionary<string,string> ReadPackage()
        {
            var files = new Dictionary<string,string>();
            foreach (string name in new[] { "month.tsv", "film.tsv", "film2.tsv", "visits.tsv" })
            {
                var path = Master(name);
                Guard(path);
                if ((name=="film2.tsv" || name=="visits.tsv") && !File.Exists(path)) continue;
                if (new FileInfo(path).Length > 16777216) throw new InvalidDataException("Oversized recording.");
                files.Add(name,File.ReadAllText(path,Utf8));
            }
            return files;
        }

        private static bool Validate(Dictionary<string,string> files,string[] cast,string token,bool report)
        {
            var sites = new string[MonthStory.People+1];
            for (int i=1; i<cast.Length; i++)
            {
                var f = cast[i].Split('\t');
                if (f.Length!=19 || f[0]!=token || f[2]!=i.ToString() || string.IsNullOrWhiteSpace(f[13]))
                    throw new InvalidDataException("Invalid cast slot.");
                sites[i] = f[13];
            }
            MonthStory all;
            using (var reader = new StringReader(files["month.tsv"])) all = MonthStory.Parse(reader,token);
            if (report) Console.WriteLine("month.tsv  {0} scenes",all.Count);
            foreach (string name in new[] { "film.tsv", "film2.tsv" })
            {
                if (!files.ContainsKey(name)) continue;
                MonthStory film;
                using (var reader = new StringReader(files[name])) film = MonthStory.Parse(reader,token);
                if (film.LastDay > all.LastDay)
                    throw new InvalidDataException("Film exceeds available timeline.");
                if (report) Console.WriteLine("{0}  {1} scenes",name,film.Count);
            }
            if (files.ContainsKey("visits.tsv"))
            {
                List<VisitPlan> visits;
                using (var reader = new StringReader(files["visits.tsv"])) visits = VisitPlan.Parse(reader,token);
                foreach (var v in visits)
                {
                    if (sites[v.Host]==sites[v.Guest] || !all.Jump(0,v.Cue,0) || !v.Match(all.Current))
                        throw new InvalidDataException("Visit and recorded invitation differ.");
                }
                if (report) Console.WriteLine("visits.tsv  {0} matched invitations",visits.Count);
            }
            return all.FirstDayOf(2)!=0;
        }

        private static void Wait(string file)
        {
            for (int i=0; i<200; ++i) {
                if (!File.Exists(Live(file))) { Thread.Sleep(700); return; }
                Thread.Sleep(100);
            }
            throw new IOException("No reply. Check the lab city, pause, autosave and active experiments.");
        }

        private static int Main(string[] args)
        {
            try
            {
                bool test = args.Length==1 && args[0]=="--check";
                if (args.Length!=0 && !test) return 2;
                source = AppDomain.CurrentDomain.BaseDirectory;
                root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "CivicObserver", "CrossingPaths");
                Guard(Path.GetDirectoryName(root));
                Guard(root);
                string[] saved = Cast(Master("cast.tsv"));
                string old = Token(saved);
                var files = ReadPackage();
                bool continued = Validate(files,saved,old,true);
                if (test) return 0;
                if (Process.GetProcessesByName("Cities2").Length!=1)
                    throw new IOException("First open Civic Observer Lab, disable autosave and pause.");
                Directory.CreateDirectory(root);
                foreach (var name in new[]{"cast.tsv","roster.tsv","export.request","command.request",
                    "export.status","command.status","position.status"}) Guard(Live(name));
                if (File.Exists(Live("export.request")) || File.Exists(Live("command.request")) ||
                    File.Exists(Live("visit.request")))
                    throw new IOException("Another request is pending.");
                if (File.Exists(Live("cast.tsv")) && File.ReadAllText(Live("cast.tsv"),Utf8)!=File.ReadAllText(Master("cast.tsv"),Utf8))
                    throw new IOException("A different cast is active. Preserve it before switching.");
                Write("cast.tsv",File.ReadAllText(Master("cast.tsv"),Utf8));
                if (File.Exists(Live("roster.tsv")))
                    File.Move(Live("roster.tsv"),Live("previous-"+Guid.NewGuid().ToString("N")+".tsv"));
                Console.WriteLine("Checking the twenty household links. Leave the game paused.");
                Write("export.request","EXPORT");
                Wait("export.request");
                if (!File.Exists(Live("roster.tsv"))) throw new IOException("Cast not matched. Check export.status.");
                string[] fresh = Cast(Live("roster.tsv"));
                string current = Token(fresh);
                if (current==old) throw new IOException("No fresh lab roster.");
                for (int i=1;i<21;i++)
                {
                    string[] a = saved[i].Split('\t'), b = fresh[i].Split('\t');
                    if (a.Length!=19 || b.Length!=19 || a[0]!=old || b[0]!=current ||
                        a[2]!=b[2] || a[3]!=b[3] || a[6]!=b[6] || a[13]!=b[13])
                        throw new IOException("A resident link changed.");
                }
                var rebound = new Dictionary<string,string>();
                foreach (var entry in files) rebound.Add(entry.Key,Bind(entry.Value,old,current));
                Validate(rebound,fresh,current,false);
                foreach (var entry in rebound) Write(entry.Key,entry.Value);
                Write("command.request",current+" OPEN month");
                Wait("command.request");
                if (!File.ReadAllText(Live("command.status"),Utf8).StartsWith("OK "+current+" ",StringComparison.Ordinal))
                    throw new IOException("The viewer did not open. Check command.status.");
                if (continued)
                {
                    Write("command.request",current+" MONTH 2");
                    Wait("command.request");
                    string[] status = File.ReadAllText(Live("command.status"),Utf8).Split(' ');
                    if (status.Length<8 || status[0]!="OK" || status[1]!=current || status[3]!="month" ||
                        MonthStory.Number(status[6],1,MonthStory.MaxDay)<=MonthStory.DaysPerMonth)
                        throw new IOException("Could not open the second month. Check command.status.");
                }
                Console.WriteLine("Ready in Civic Observer. Choose a day, a film or a resident.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                if (!Console.IsInputRedirected) { Console.WriteLine("Press Enter to close."); Console.ReadLine(); }
                return 1;
            }
        }
    }
}
