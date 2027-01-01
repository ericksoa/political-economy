using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CivicObserver
{
    // A separate production-scorer reference. No effort assignment is made here.
    internal static class EffortReference
    {
        private static int Main(string[] args)
        {
            bool allocation = args.Length == 3 && args[2] == "--allocation";
            bool order = allocation || (args.Length == 3 && args[2] == "--order");
            if (args.Length != 2 && !order) return 2;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            var lines = File.ReadAllLines(args[0], Encoding.ASCII);
            if (lines.Length != (allocation ? 504 : order ? 5232 : 120)) return 2;
            var q = order ? LocalModel.Question.MealABC : LocalModel.Question.BothStores;
            using (var sha = SHA256.Create())
            using (var log = new StreamWriter(new FileStream(args[1], FileMode.CreateNew), Encoding.ASCII))
            {
                log.AutoFlush = true;
                log.WriteLine("index,menu,text_sha256,status,pick,scores,ms,input,output");
                var run = Stopwatch.StartNew();
                for (int i=0; i<lines.Length; i++)
                {
                    var f = lines[i].Split('\t');
                    if (f.Length != 3 || f[0] != (i+1).ToString() || (allocation && f[1] != "0") ||
                        (order ? !System.Text.RegularExpressions.Regex.IsMatch(f[1], "^[0-5]$") :
                        f[1] != "0" && f[1] != "3")) return 3;
                    int rotation = int.Parse(f[1]);
                    var bytes = Convert.FromBase64String(f[2]);
                    var hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                    var menu = LocalModel.Menu(q, rotation);
                    var message = Encoding.UTF8.GetString(bytes);
                    var clock = Stopwatch.StartNew();
                    var a = DecisionClient.Ask(message, q, rotation);
                    clock.Stop();
                    string status = clock.ElapsedMilliseconds >= LocalModel.DeadlineMs ? "late" :
                        a == null || a.Failure != null ? "error" :
                        !a.Scored || a.Scores == null || !LocalModel.Permitted(q,a.Selection) ? "invalid" : "ok";
                    string scores = status == "ok" ?
                        string.Join("/",Array.ConvertAll(menu,x => a.Scores[x].ToString("R",CultureInfo.InvariantCulture))) : "-";
                    log.WriteLine(string.Join(",",new object[] { i+1,string.Join("/",menu),hash,status,
                        status == "ok" ? a.Selection : "-",scores,clock.ElapsedMilliseconds,
                        a == null ? -1 : a.Input, a == null ? -1 : a.Output }));
                }
                Console.WriteLine("Reference completed {0} calls in {1} ms",lines.Length,run.ElapsedMilliseconds);
            }
            return 0;
        }
    }
}
