using System;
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

        private static void Bind(string name,string original,string current)
        {
            string text = File.ReadAllText(Master(name),Utf8);
            using (var reader = new StringReader(text)) MonthStory.Parse(reader,original);
            var lines = new StringBuilder(MonthStory.Header).AppendLine();
            using (var reader = new StringReader(text))
            {
                reader.ReadLine();
                string line;
                while ((line=reader.ReadLine())!=null)
                    lines.Append(current).AppendLine(line.Substring(original.Length));
            }
            using (var reader = new StringReader(lines.ToString())) MonthStory.Parse(reader,current);
            Write(name,lines.ToString());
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
                foreach (var name in new[]{"month.tsv","film.tsv"})
                    using (var input=new StreamReader(Master(name),Utf8))
                        Console.WriteLine("{0}  {1} scenes",name,MonthStory.Parse(input,old).Count);
                if (test) return 0;
                if (Process.GetProcessesByName("Cities2").Length!=1)
                    throw new IOException("First open Civic Observer Lab, disable autosave and pause.");
                Directory.CreateDirectory(root);
                foreach (var name in new[]{"cast.tsv","roster.tsv","export.request","command.request",
                    "export.status","command.status","position.status"}) Guard(Live(name));
                if (File.Exists(Live("export.request")) || File.Exists(Live("command.request")))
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
                Bind("month.tsv",old,current);
                Bind("film.tsv",old,current);
                Write("command.request",current+" OPEN month");
                Wait("command.request");
                if (!File.ReadAllText(Live("command.status"),Utf8).StartsWith("OK "+current+" ",StringComparison.Ordinal))
                    throw new IOException("The viewer did not open. Check command.status.");
                Console.WriteLine("Ready in Civic Observer. Choose Film cut or a resident.");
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
