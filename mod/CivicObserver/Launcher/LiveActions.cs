// Build from mod/CivicObserver with the Windows Framework compiler:
// csc /nologo /langversion:5 /warnaserror+ /out:LiveActions.exe MonthStory.cs VisitPlan.cs Launcher\LiveActions.cs
// --test uses temporary fixtures. --list asks the paused mod for eligibility only.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CivicObserver
{
    internal static class LiveActions
    {
        private const string Header = "session\tframe\tevent\tday\thost\tguest\tcue\treadiness\thostAt\tguestAt\thostHome\tguestHome\thostActivity\tguestActivity";
        private const string RosterHeader = "session\tframe\tslot\tname\tcitizen\thousehold\tmembers\twork\temployer\temployerName\tworkplace\tworkplaceName\thome\taddress\tcash\tincome\trent\tgoods\tuse";
        private static readonly Encoding Utf8 = new UTF8Encoding(false,true);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static string root, session;
        private static bool sent;

        private sealed class Offer
        {
            internal VisitPlan Plan;
            internal string Action, Summary, Identity;
        }

        private static void Require(bool ok, string why)
        {
            if (!ok) throw new InvalidDataException(why);
        }

        private static string Local(string file)
        {
            string path = Path.Combine(root,file);
            foreach (var p in new[] {Path.GetDirectoryName(root),root,path})
                if (File.Exists(p) || Directory.Exists(p))
                    Require((File.GetAttributes(p) & FileAttributes.ReparsePoint)==0,"Unexpected file link.");
            return path;
        }

        private static string Read(string file, int limit=1048576)
        {
            string path = Local(file);
            Require(File.Exists(path) && new FileInfo(path).Length<=limit,
                "Missing or oversized "+file+". Open the full timeline in the paused lab first.");
            return File.ReadAllText(path,Utf8);
        }

        private static string[] Lines(string text)
        {
            return text.TrimEnd('\r','\n').Replace("\r\n","\n").Split('\n');
        }

        private static bool Entity(string field)
        {
            int id,version;
            var parts=field.Split('.');
            return parts.Length==2 && parts[0].StartsWith("#",StringComparison.Ordinal) &&
                int.TryParse(parts[0].Substring(1),NumberStyles.None,Inv,out id) && id>0 &&
                int.TryParse(parts[1],NumberStyles.None,Inv,out version) && version>0;
        }

        private static bool Clean(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length>256) return false;
            foreach (char c in text)
                if (char.IsControl(c) || char.GetUnicodeCategory(c)==UnicodeCategory.Format) return false;
            return true;
        }

        private static Dictionary<int,Offer> Eligible(string options, string frame)
        {
            var table = Lines(Read("roster.tsv",65536));
            Require(table.Length==21 && table[0]==RosterHeader,
                "Unexpected roster.");
            string[][] cast = new string[21][];
            string[] names = new string[20];
            var ids = new HashSet<string>();
            for (int i=1;i<=20;i++)
            {
                var f=table[i].Split('\t');
                Require(f.Length==19 && f[0]==session && f[2]==i.ToString(Inv) && Clean(f[3]) && Clean(f[13]) &&
                    Entity(f[4]) && Entity(f[5]) && Entity(f[12]) && ids.Add(f[4]) && ids.Add(f[5]),"Roster changed.");
                cast[i]=f;
                names[i-1]=f[3];
            }
            var plans = new Dictionary<int,VisitPlan>();
            foreach (var p in VisitPlan.Parse(new StringReader(Read("visits.tsv",65536)),session))
                plans.Add(p.Event,p);
            var story = MonthStory.Parse(new StringReader(Read("month.tsv",16777216)),session);
            var choices = new Dictionary<int,Offer>();
            var seen = new HashSet<int>();
            var rows = Lines(options);
            Require(rows.Length<=501 && rows[0]==Header,"Unexpected options file.");
            for (int n=1;n<rows.Length;n++)
            {
                int id;
                var f = rows[n].Split('\t');
                if (f.Length<3 || !int.TryParse(f[2],NumberStyles.None,Inv,out id)) continue;
                if (!seen.Add(id)) { choices.Remove(id); continue; }
                VisitPlan p;
                if (f.Length!=14 || !plans.TryGetValue(id,out p) || f[0]!=session || f[1]!=frame ||
                    f[2]!=id.ToString(Inv) || f[3]!=p.Day.ToString(Inv) || f[4]!=p.Host.ToString(Inv) ||
                    f[5]!=p.Guest.ToString(Inv) || f[6]!=p.Cue.ToString(Inv) ||
                    !story.Jump(0,p.Cue,0)) continue;
                string[] h=cast[p.Host],g=cast[p.Guest];
                string kind=p.Kind(story.Current,names);
                if (kind==null || h[12]==g[12] || f[10]!=h[12] || f[11]!=g[12] ||
                    (f[8]!="-" && !Entity(f[8])) || (f[9]!="-" && !Entity(f[9])) ||
                    !Clean(f[12]) || !Clean(f[13])) continue;
                bool gift=kind=="give";
                if (gift ? f[7]!="Gift ready" : (f[7]!="Ready" || f[8]!=h[12] || f[9]!=g[12])) continue;
                string detail=gift
                    ? "Transfer 4 game cash from "+g[3]+"'s household to "+h[3]+"'s household."
                    : "Request a trip for "+g[3]+" to "+h[3]+"'s building, "+h[13]+". No food or money moves.";
                choices[id]=new Offer { Plan=p,Action=(gift ? "GIFT " : "GO ")+f[2],
                    Summary="Day "+p.Day+" | "+detail,
                    Identity=rows[n]+"\n"+table[p.Host]+"\n"+table[p.Guest]+"\n"+story.Current.Line };
            }
            return choices;
        }

        private static void Position(VisitPlan p)
        {
            string[] f=Read("position.status",4096).Trim().Split(' ');
            Require(f.Length>=10 && f[0]==session && f[1]=="PAUSED" && f[2]=="month",
                "Pause the lab city and the full timeline. Leave autosave off.");
            if (p!=null) Require(f[5]==p.Day.ToString(Inv) && f[6]==p.Cue.ToString(Inv) && f[8]=="0",
                "The selected cue changed. No action sent.");
        }

        private static string Exchange(string channel,string command,bool action=false)
        {
            string request=Local(channel+".request"), status=Local(channel+".status");
            string tmp=Local(Guid.NewGuid().ToString("N")+".tmp");
            DateTime before=File.GetLastWriteTimeUtc(status);
            Require(!File.Exists(Local("command.request")) && !File.Exists(Local("visit.request")) &&
                !File.Exists(Local("export.request")),"A request is already pending.");
            try
            {
                using (var fs=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    byte[] text=Utf8.GetBytes(session+" "+command);
                    fs.Write(text,0,text.Length);
                }
                File.Move(tmp,request);
                if (action) sent=true;
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
            for(int n=0;n<120;n++)
            {
                Thread.Sleep(100);
                if (File.Exists(request) || !File.Exists(status) || File.GetLastWriteTimeUtc(status)<=before) continue;
                string response;
                try { response=Read(channel+".status",8192).Trim(); }
                catch (IOException) { continue; }
                if (response.Length==0) continue;
                Require(response.StartsWith("OK "+session+" ",StringComparison.Ordinal),
                    "The mod declined the request or changed sessions. Check "+channel+".status.");
                return response.Substring(4+session.Length);
            }
            throw new IOException("No fresh acknowledgement. Check the game and "+channel+".status.");
        }

        private static Dictionary<int,Offer> Refresh()
        {
            Position(null);
            string file=Local("visit-options.tsv");
            DateTime before=File.GetLastWriteTimeUtc(file);
            string response=Exchange("visit","LIST");
            Match m=Regex.Match(response,@"^([0-9]+) eligible at ([0-9]+)$");
            uint frame;
            Require(m.Success && uint.TryParse(m.Groups[2].Value,NumberStyles.None,Inv,out frame) &&
                    File.GetLastWriteTimeUtc(file)>before,"No fresh eligibility list.");
            return Eligible(Read("visit-options.tsv"),m.Groups[2].Value);
        }

        private static void Run(bool listOnly)
        {
            session=Read("position.status",4096).Split(' ')[0];
            Guid token;
            Require(Guid.TryParseExact(session,"N",out token),"Open the full timeline first.");
            Console.WriteLine("Civic Observer Lab | Live actions");
            if (!listOnly)
            {
                Console.WriteLine("Pause the city and Full timeline. Keep autosave off.");
                Console.Write("Type LIST to check eligible events, or press Enter to quit. ");
                if (Console.ReadLine()!="LIST") return;
            }
            var offers=Refresh();
            foreach (var item in offers) Console.WriteLine("{0}  {1}",item.Key,item.Value.Summary);
            if (offers.Count==0) { Console.WriteLine("No eligible live actions at this frame."); return; }
            if (listOnly) return;
            Console.Write("Event number to preview, or Enter to quit. ");
            int id;
            Offer selected;
            if (!int.TryParse(Console.ReadLine(),NumberStyles.None,Inv,out id) || !offers.TryGetValue(id,out selected)) return;
            VisitPlan p=selected.Plan;
            foreach (var command in new[]{"PERSON 0","CUE "+p.Cue,"CAMERA "+p.Guest})
                Require(Exchange("command",command).StartsWith("PAUSED month ",StringComparison.Ordinal),"Pause playback first.");
            Position(p);
            Console.WriteLine(selected.Summary);
            Console.WriteLine("This changes the live lab city. Exit without saving.");
            Console.Write("Type exactly {0} to confirm. Anything else cancels. ",selected.Action);
            if (Console.ReadLine()!=selected.Action) { Console.WriteLine("Canceled. No live action requested."); return; }
            Offer current;
            Require(Refresh().TryGetValue(id,out current) && current.Identity==selected.Identity &&
                current.Action==selected.Action,"Eligibility changed. No action sent.");
            Position(p);
            string note=Exchange("visit",selected.Action,true);
            Require(note.StartsWith("event "+id+" at ",StringComparison.Ordinal),"Unexpected response.");
            Console.WriteLine(note);
            Console.WriteLine(selected.Action.StartsWith("GO ",StringComparison.Ordinal) ?
                "Return to the game. Resume only the city to observe the trip. Leave the story paused." :
                "Return to the game and inspect the transfer. Leave the city paused.");
            Console.WriteLine("Hide the controls to see the live result. Quit without saving.");
        }

        private static int Main(string[] args)
        {
            bool interactive=args.Length==0;
            try
            {
                if (args.Length==1 && args[0]=="--test") { Test(); return 0; }
                if (!interactive && (args.Length!=1 || args[0]!="--list")) return 2;
                if (interactive) Require(!Console.IsInputRedirected,"Use an interactive console or --list.");
                root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CivicObserver","CrossingPaths");
                Run(!interactive);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                if (sent) Console.Error.WriteLine("Request already submitted. Check the trace before doing anything else.");
                return 1;
            }
            finally
            {
                if (interactive && !Console.IsInputRedirected)
                {
                    Console.Write("Press Enter to close. ");
                    Console.ReadLine();
                }
            }
        }

        private static void Test()
        {
            session=Guid.NewGuid().ToString("N");
            root=Path.Combine(Path.GetTempPath(),"CivicFixture-"+session);
            Directory.CreateDirectory(root);
            try
            {
                var roster = new StringBuilder(RosterHeader).AppendLine();
                for (int i=1;i<=20;i++)
                    roster.AppendFormat(Inv,"{0}\t12\t{1}\tP{1}\t#{1}.1\t#{2}.1\t1\trole\t\t\t\t\t#{3}.1\tSite {3}\t0\t0\t0\t0\t0\n",session,i,i+20,i==1 ? 41 : 42);
                File.WriteAllText(Local("roster.tsv"),roster.ToString(),Utf8);
                File.WriteAllText(Local("visits.tsv"),VisitPlan.Header+"\n"+session+"\t3\t31\t1\t2\t1\n"+
                    session+"\t4\t32\t2\t1\t2\n",Utf8);
                File.WriteAllText(Local("month.tsv"),MonthStory.Header+"\n"+session+
                    "\t31\t4000\tWhat happened\t1\t2\tP1 and P2 made time for a project.\tRecorded outcome\n"+
                    session+"\t32\t5000\tWhat happened\t1\t2\tP1 gave P2 four credits.\tRecorded outcome\n",Utf8);
                string first=session+"\t15\t3\t31\t1\t2\t1\tReady\t#41.1\t#42.1\t#41.1\t#42.1\tNone\tNone\n";
                string second=session+"\t15\t4\t32\t2\t1\t2\tGift ready\t-\t-\t#42.1\t#41.1\tNone\tNone\n";
                string prefix=Header+"\n";
                var ok=Eligible(prefix+first+second,"15");
                Require(ok.Count==2 && ok[3].Action=="GO 3" && ok[4].Action=="GIFT 4","wrong action");
                foreach (var s in new[]{first+first,first.Replace("Ready","Gift ready"),first.Replace("15\t3","16\t3"),
                    second.Replace("Gift ready","Ready"),first.Replace(session,"old"),first.Replace("#41.1","#49.1"),
                    second.Replace("32\t2","32\t3"),first.Replace("31\t1","31\tx"),"malformed"})
                    Require(Eligible(prefix+s,"15").Count==0,"accepted bad option");
                Require(!File.Exists(Local("visit.request")) && !File.Exists(Local("command.request")),"unexpected request");
                Console.WriteLine("Live action picker fixture checks passed.");
            }
            finally { Directory.Delete(root,true); }
        }
    }
}
