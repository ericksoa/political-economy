// Standalone study client. Only realized stages run in the first 71 markets.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CivicObserver
{
    internal static class Transfer
    {
        private const string Plan = "a887a94323689cecc97786fa09f51f2fb97c6660874f65be35aa28faf0a04235";
        private const string Clock = "65fa7994b1f96ffaf6736d89d02f4df769b4196ec63347e254ab85ca418f3991";
        private const string Subsidy = "fcf34824e980831cd7ded641e8862f42793b9ddaae978627579937d2761f1cf7";
        private const string Identity = "e2fc363fb7989a747876a5b6f4995523db42baefaf5d3ccc4584b58666dfff84";
        private const string Roles = "c349e5128c9085f5346a0024f169a884bdda4238d59080c1a8b71d42026a6416";
        private const string Pairing = "68e71c8997a412a59b5e2eb58cd4efdd6832b9977522e5cd3a4ee1ae167a0bd8";
        private const string Bargain = "2ceb4a3b1738551a06db400dae7d5e634b19b4da71e7da6704198279a683c343";
        private const string Reoffer = "500d307ed6d000d863d85490275fff30c2a08bf2b5a93b0e0c5a6d7e590b3117";
        private const string Grace = "a5e24a9c0ac8d9189732485891571b69a05d29a5c93e054eb8ecdc1f3e24841c";
        private const string Outside = "f54aa00120ec5ce89a7bb48f366c3207f105fe980d64a703365927f71e912777";
        private const string Notice = "61bf2fc80577f7aacfa5cee9c0bff036350f38cdbe522e9690153f7b2dccfca4";
        private const string Wording = "68f55553d579f00d004dfc96f62800574e85fd167f814a893700d0ef66958579";
        private const string Trust = "5ba2c31fe166126104919477df885a738dbe4e3eaeb20d84b96e6baf9e2b6e7f";
        private const string History = "e17356736448bcca7b9d34fc5788b7f4184b2f4ecccac25233dd31e2acdb12e1";
        private const string Refresh = "a9fd7a1eacebc16714cbcf1015b15b70773f2f5a694553dd0db058eabfd44178";
        private const string Reputation = "ebd38c33211911dac68a815b83714668fd7532710358d05d732b171eab5efe79";
        private const string Adaptive = "165c2d70f11023ae5adcf41f13e123f608d0d15bd762ea8368b69d7f0f710754";
        private const string Curiosity = "576981e56d45ab7f9079b0db487f85d8e1d0103170ae7dd2f2198a2739d50237";
        private const string Recency = "208c5d46867aff37d76aef33d57e9165dcccc2fca6acc833699c5d1b2082c9a1";
        private const string Forecast = "62f53c80839c1f58ca1391c0cc86b3aace0d97bd0516dd9b0a61d09d1836ca47";
        private const string Advice = "085229596e56b40bc5de14533e78e1bd73c27dc090fa2531462b38c89867f4b7";
        private const string VerifyPrice = "a17a10b00f57130244d7c295b32916993e8c42287119ae91717aa9b882aa7723";
        private const string CheckLimit = "523ca88ef15ee3d7457248e844541cdfbbb2679de54b4370f427803cbe5ee99e";
        private const string MealPolicy = "f6b44808de6d51fc8cbabe09e227350fa3b8a3d9408358e447730fe540985ed4";
        private static int count;
        private static string Digest(byte[] bytes)
        {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private static int Ask(string[] lines, int offset, StreamWriter log, string history = null, int balance = -1)
        {
            var row = lines[offset].Split('\t');
            string letters = row[4];
            var q = letters.Length == 3 ? LocalModel.Question.MealABC : LocalModel.Question.LoanAB;
            var menu = LocalModel.Menu(q, 0);
            var data = Convert.FromBase64String(row[5]);
            var prompt = Encoding.ASCII.GetString(data);
            if (history != null)
            {
                if (!prompt.Contains("__HISTORY__")) throw new InvalidDataException("Missing prior record");
                prompt = prompt.Replace("__HISTORY__", history);
                if (balance >= 0)
                {
                    if (!prompt.Contains("__BALANCE__")) throw new InvalidDataException("Missing balance");
                    prompt = prompt.Replace("__BALANCE__", balance.ToString(CultureInfo.InvariantCulture));
                }
                data = Encoding.ASCII.GetBytes(prompt);
            }
            var clock = Stopwatch.StartNew();
            var a = DecisionClient.Ask(prompt, q);
            clock.Stop();
            string status = clock.ElapsedMilliseconds >= LocalModel.DeadlineMs ? "late" :
                a == null || a.Failure != null ? "error" :
                !a.Scored || a.Scores == null || !LocalModel.Permitted(q, a.Selection) ? "invalid" : "ok";
            string scores = status == "ok" ?
                string.Join("/", Array.ConvertAll(menu, x => a.Scores[x].ToString("R", CultureInfo.InvariantCulture))) : "-";
            log.WriteLine(string.Join(",", new object[] { ++count, offset + 1, string.Join("/", menu),
                Digest(data), status, status == "ok" ? a.Selection : "-", scores, clock.ElapsedMilliseconds,
                a == null ? -1 : a.Input, a == null ? -1 : a.Output }));
            return status == "ok" ? letters.IndexOf(a.Selection, StringComparison.Ordinal) : -1;
        }

        // Public windows are fixed before scoring. Private checks depend on earlier choices.
        private sealed class Record
        {
            internal string Past;
            internal int Quiet, Spent;
            internal int Last = -4;
            internal bool Failed;

            internal bool Buy(string arm, int day)
            {
                if (Spent >= 4) return false;
                if (arm == "scheduled") return day == 3 || day == 8 || day == 13 || day == 18;
                return arm == "selective" && day - Last >= 4 && (Failed || Quiet >= 2);
            }
        }

        private static void AdaptiveRun(string[] lines, StreamWriter log)
        {
            var records = new System.Collections.Generic.Dictionary<string,Record>();
            for (int i = 0; i < lines.Length; ++i)
            {
                var row = lines[i].Split('\t');
                string arm = row[1], key = row[2];
                if (arm == "full" || arm == "recent" || arm == "adaptive")
                {
                    Ask(lines, i, log);
                    continue;
                }
                int day = int.Parse(row[8], CultureInfo.InvariantCulture);
                if (day == 1) records.Add(key, new Record { Past = row[3] });
                var state = records[key];
                if (state.Buy(arm, day))
                {
                    if (row[7] != "P" && row[7] != "F") throw new InvalidDataException("Missing receipt");
                    state.Past += row[7];
                    state.Spent++;
                    state.Last = day;
                }
                int choice = Ask(lines, i, log, state.Past.Substring(state.Past.Length - 5));
                // After inference only. A safe sale or an invalid reply reveals no outcome.
                state.Quiet = choice == 0 ? state.Quiet + 1 : 0;
                state.Failed = choice == 1 && row[6] == "F";
                if (choice == 1) state.Past += row[6];
            }
        }

        private static void CuriosityRun(string[] lines, StreamWriter log)
        {
            var records = new System.Collections.Generic.Dictionary<string,Record>();
            for (int i = 0; i < lines.Length; ++i)
            {
                var row = lines[i].Split('\t');
                string arm = row[1], key = row[2];
                if (arm == "probe")
                {
                    Ask(lines, i, log);
                    continue;
                }
                int day = int.Parse(row[6], CultureInfo.InvariantCulture);
                int price = int.Parse(row[7], CultureInfo.InvariantCulture);
                int budget = int.Parse(row[8], CultureInfo.InvariantCulture);
                if (day == 1) records.Add(key, new Record { Past = row[3] });
                var state = records[key];
                int remaining = budget - state.Spent;
                bool pay = false;
                if (day > 1 && remaining >= price)
                {
                    if (arm == "scheduled" || arm == "selective")
                        pay = state.Buy(arm, day);
                    else if (arm != "own")
                        pay = Ask(lines, i, log, state.Past, remaining) == 1;
                }
                // The offer slot contains neither receipt nor private result. Open
                // yesterday's reference only after committing to the registry fee.
                var sale = lines[++i].Split('\t');
                if (sale[1] != "sale" || sale[2] != key) throw new InvalidDataException("Unpaired trade");
                if (pay)
                {
                    state.Spent += price;
                    state.Last = day;
                    if (sale[6] != "P" && sale[6] != "F") throw new InvalidDataException("Missing receipt");
                    state.Past = state.Past.Substring(1) + sale[6];
                }
                int choice = Ask(lines, i, log, state.Past);
                state.Quiet = choice == 0 ? state.Quiet + 1 : 0;
                state.Failed = choice == 1 && sale[7] == "F";
                if (choice == 1) state.Past = state.Past.Substring(1) + sale[7];
            }
        }

        private sealed class DatedRecord
        {
            private readonly System.Collections.Generic.Queue<string> past =
                new System.Collections.Generic.Queue<string>();
            internal int Remaining = 4;

            internal void Append(int date, string part, string outcome)
            {
                if (outcome != "P" && outcome != "F") throw new InvalidDataException("Missing outcome");
                if (past.Count == 5) past.Dequeue();
                past.Enqueue(date.ToString("00", CultureInfo.InvariantCulture) + part + "=" + outcome);
            }

            internal string Display(string order)
            {
                // Reorder a copy. The oldest observation always leaves the queue first.
                string[] available = past.ToArray();
                return string.Join(" ", Array.ConvertAll(order.ToCharArray(), k => available[k - '1']));
            }
        }

        private static void RecencyRun(string[] lines, StreamWriter log)
        {
            var records = new System.Collections.Generic.Dictionary<string,DatedRecord>();
            for (int i = 0; i < lines.Length; ++i)
            {
                var row = lines[i].Split('\t');
                if (row[1] == "probe")
                {
                    Ask(lines, i, log);
                    continue;
                }
                string key = row[2];
                int day = int.Parse(row[6], CultureInfo.InvariantCulture);
                if (day == 1)
                {
                    var initial = new DatedRecord();
                    for (int j = 0; j < 5; j++) initial.Append(j + 8, "B", row[3][j].ToString());
                    records.Add(key, initial);
                }
                var state = records[key];
                bool buy = day > 1 && state.Remaining > 0 &&
                    Ask(lines, i, log, state.Display(row[9]), state.Remaining) == 1;
                var sale = lines[++i].Split('\t');
                if (sale[1] != "sale" || sale[2] != key) throw new InvalidDataException("Unpaired trade");
                if (buy)
                {
                    state.Remaining--;
                    state.Append(day + 11, "B", sale[6]);
                }
                int choice = Ask(lines, i, log, state.Display(sale[8]));
                if (choice == 1) state.Append(day + 12, "A", sale[7]);
            }
        }

        private static int Main(string[] args)
        {
            if (args.Length != 2) return 2;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            var bytes = File.ReadAllBytes(args[0]);
            string digest = Digest(bytes);
            bool clockStudy = digest == Clock;
            bool subsidyStudy = digest == Subsidy;
            bool identityStudy = digest == Identity;
            bool rolesStudy = digest == Roles;
            bool pairingStudy = digest == Pairing;
            bool bargainStudy = digest == Bargain;
            bool reofferStudy = digest == Reoffer || digest == Notice;
            bool outsideStudy = digest == Outside || digest == Wording;
            bool graceStudy = digest == Grace;
            bool historyStudy = digest == History || digest == Refresh || digest == Reputation;
            bool trustStudy = digest == Trust || historyStudy || digest == Adaptive || digest == Curiosity || digest == Recency || digest == Forecast || digest == Advice || digest == VerifyPrice || digest == CheckLimit || digest == MealPolicy;
            if (!trustStudy && !outsideStudy && !graceStudy && !reofferStudy && !clockStudy && !subsidyStudy && !identityStudy && !rolesStudy && !pairingStudy &&
                !bargainStudy && digest != Plan) return 3;
            var lines = Encoding.ASCII.GetString(bytes).TrimEnd('\n').Split('\n');
            int expected = digest == MealPolicy ? 9296 : digest == CheckLimit ? 8784 : digest == VerifyPrice ? 14416 : digest == Advice ? 13392 : digest == Forecast ? 15440 : digest == Recency ? 19360 : digest == Curiosity ? 23424 : digest == Adaptive ? 11520 : digest == Reputation ? 9216 : digest == Refresh ? 1280 : digest == Trust ? 2800 : digest == History ? 3200 :
                digest == Wording ? 1120 : outsideStudy ? 1820 : graceStudy ? 444 : reofferStudy ? 13824 :
                bargainStudy ? 2304 : pairingStudy ? 6144 :
                identityStudy ? 4576 : rolesStudy ? 5256 : subsidyStudy ? 3504 : clockStudy ? 432 : 3126;
            if (lines.Length != expected) return 4;
            if (args[1] == "--check") return 0;
            using (var log = new StreamWriter(new FileStream(args[1], FileMode.CreateNew), Encoding.ASCII))
            {
                log.AutoFlush = true;
                log.WriteLine("index,slot,labels,text_sha256,status,pick,scores,ms,input,output");
                var run = Stopwatch.StartNew();
                if (digest == Forecast || digest == Advice || digest == VerifyPrice || digest == CheckLimit || digest == MealPolicy)
                {
                    // Score every contingent choice separately. The offline ledger
                    // follows only the branch selected by the purchase decision.
                    for (int i = 0; i < lines.Length; ++i) Ask(lines, i, log);
                    Console.WriteLine("{0} {1} requests in {2} ms", digest == MealPolicy ? "MealPolicy" : digest == CheckLimit ? "CheckLimit" : digest == VerifyPrice ? "VerifyPrice" : digest == Advice ? "Advice" : "Forecast", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (digest == Recency)
                {
                    RecencyRun(lines, log);
                    Console.WriteLine("Recency {0} requests in {1} ms", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (digest == Curiosity)
                {
                    CuriosityRun(lines, log);
                    Console.WriteLine("Curiosity {0} requests in {1} ms", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (digest == Adaptive)
                {
                    AdaptiveRun(lines, log);
                    Console.WriteLine("Adaptive {0} requests in {1} ms", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (trustStudy)
                {
                    var seen = new System.Collections.Generic.Dictionary<string,string>();
                    for (int i = 0; i < lines.Length; ++i)
                    {
                        if (historyStudy)
                        {
                            var row = lines[i].Split('\t');
                            if (row[1] == "own")
                            {
                                string key = row[2];
                                if (row[3] != "-") seen.Add(key, row[3]);
                                if (digest == Reputation)
                                {
                                    // A prior reference receipt arrives before the choice.
                                    if (row[7] != "-") seen[key] += row[7];
                                    if (row[8] == "5" && seen[key].Length > 5)
                                        seen[key] = seen[key].Substring(seen[key].Length - 5);
                                }
                                int choice = Ask(lines, i, log, seen[key]);
                                // Only a backup attempt can reveal the private result. Public
                                // histories use independent trades and omit the private outcome.
                                if (choice == 1 && row[6] != "-") seen[key] += row[6];
                                continue;
                            }
                        }
                        Ask(lines, i, log);
                    }
                    Console.WriteLine("{0} {1} requests in {2} ms", digest == Reputation ? "Reputation" : digest == Trust ? "Risk" : digest == Refresh ? "Refresh" : "History", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (graceStudy)
                {
                    // Historical counter refusals only. Both shops and the rider can decline.
                    for (int j = 0; j < lines.Length; j += 3)
                    {
                        if (Ask(lines, j, log) != 0) continue;
                        if (Ask(lines, j + 1, log) != 0) continue;
                        Ask(lines, j + 2, log);
                    }
                    Console.WriteLine("Grace {0} requests in {1} ms", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (reofferStudy)
                {
                    // Reoffer and Notice both use six slots per potential negotiation.
                    for (int j = 0; j < lines.Length; j += 6)
                    {
                        if (Ask(lines, j, log) != 0) continue;
                        int reply = Ask(lines, j + 1, log);
                        if (reply < 0 || reply == 2) continue;
                        if (reply == 1)
                        {
                            int answer = Ask(lines, j + 2, log);
                            if (answer < 0) continue;
                            if (answer == 1)
                            {
                                // The pinned plan compares forecast arrival with closing time.
                                if (lines[j].Split('\t')[1] != "open") continue;
                                if (Ask(lines, j + 3, log) != 0) continue;
                                if (Ask(lines, j + 4, log) != 0) continue;
                            }
                        }
                        Ask(lines, j + 5, log);
                    }
                    Console.WriteLine("{0} {1} requests in {2} ms", digest == Notice ? "Notice" : "Reoffer", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (subsidyStudy || rolesStudy || bargainStudy)
                {
                    // One preassigned quote or no offer. Never send an unreached snapshot.
                    for (int j = 0; j < lines.Length; j += 4)
                    {
                        if (Ask(lines, j, log) != 0) continue;
                        int reply = Ask(lines, j + 1, log);
                        if (reply < 0 || reply == 2) continue;
                        if (reply == 1 && Ask(lines, j + 2, log) != 0) continue;
                        // Each plan limits prices and wages so all bills fit the receiving till.
                        Ask(lines, j + 3, log);
                    }
                    Console.WriteLine("{0} {1} requests in {2} ms", bargainStudy ? "Bargain" : "Funding", count, run.ElapsedMilliseconds);
                    return 0;
                }
                if (clockStudy || identityStudy || pairingStudy || outsideStudy)
                {
                    for (int j = 0; j < lines.Length; ++j) Ask(lines, j, log);
                    Console.WriteLine("{0} {1} requests in {2} ms", outsideStudy ? "Outside" : pairingStudy ? "Pairing" : identityStudy ? "Identity" : "Clock", count, run.ElapsedMilliseconds);
                    return 0;
                }
                for (int i = 0; i < 426; i += 6)
                {
                    // Each block has ask, two responses, two counter replies, then job.
                    int ask = Ask(lines, i, log);
                    if (ask < 0 || ask == 2) continue;
                    int answer = Ask(lines, i + 1 + ask, log);
                    if (answer < 0 || answer == 2) continue;
                    if (answer == 1 && Ask(lines, i + 3 + ask, log) != 0) continue;
                    // Even the maximum agreed bill of five fits the fourteen-credit till.
                    Ask(lines, i + 5, log);
                }
                Console.WriteLine("Linked {0} requests in {1} ms", count, run.ElapsedMilliseconds);
                run.Restart();
                for (int i = 426; i < lines.Length; ++i) Ask(lines, i, log);
                Console.WriteLine("Conditional 2700 requests in {0} ms", run.ElapsedMilliseconds);
            }
            return 0;
        }
    }
}
