using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Citizens;
using Game.UI;
using Unity.Collections;
using Unity.Entities;
using Lease = Game.Buildings.PropertyRenter;
using Renter = Game.Buildings.Renter;
using Transform = Game.Objects.Transform;

namespace CivicObserver
{
    // Only a fresh, paused lab snapshot can bind a recording to this world.
    // Prior exports supply display names and site labels, never entity handles.
    internal sealed class MonthRoster
    {
        internal const int Count = MonthStory.People;
        internal readonly string Session = Guid.NewGuid().ToString("N");
        internal readonly Entity[] People = new Entity[Count], Families = new Entity[Count], Homes = new Entity[Count];
        internal readonly string[] Names = new string[Count], Addresses = new string[Count];
        internal static readonly string DirectoryName = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CivicObserver", "CrossingPaths");
        internal static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private const string Header = "session\tframe\tslot\tname\tcitizen\thousehold\tmembers\twork\temployer\temployerName\tworkplace\tworkplaceName\thome\taddress\tcash\tincome\trent\tgoods\tuse";
        private readonly StringBuilder evidence = new StringBuilder("stage\tcitizen\tpersonLabel\tfamily\tfamilyLabel\tleaseSite\tsiteLabel\thomeKey\r\n");

        internal static string FileName(string leaf) { return Path.Combine(DirectoryName, leaf); }
        internal static bool Regular(string path)
        {
            return Path.IsPathRooted(DirectoryName) && File.Exists(path) &&
                (File.GetAttributes(Path.GetDirectoryName(DirectoryName)) & FileAttributes.ReparsePoint) == 0 &&
                (File.GetAttributes(DirectoryName) & FileAttributes.ReparsePoint) == 0 &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
        }

        private static string Name(NameSystem names, Entity entity)
        {
            if (entity == Entity.Null) return "";
            var raw = names.GetRenderedLabelName(entity);
            return string.IsNullOrWhiteSpace(raw) ? "" : raw.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ').Trim();
        }

        private static string Person(NameSystem names, Entity person, Entity family)
        {
            string first = Name(names, person), label = Name(names, family);
            if (first.Length == 0 || first.IndexOf(' ') >= 0) return first;
            if (label.StartsWith("The ", StringComparison.Ordinal) && label.EndsWith(" Family", StringComparison.Ordinal) &&
                label.Length > 11) return first + " " + label.Substring(4, label.Length - 11);
            return first;
        }

        private static string Site(EntityManager em, NameSystem names, Entity site)
        {
            if (site == Entity.Null) return "";
            string label = Name(names, site);
            if (!em.HasComponent<Transform>(site)) return label;
            var pos = ComponentReads.Read<Transform>(em, site).m_Position;
            // Building labels may be prefab names, not the street shown by the native panel.
            return string.Format(CultureInfo.InvariantCulture, "{0} [X {1:F2}, Z {2:F2}]", label, pos.x, pos.z);
        }

        private static Entity Home(EntityManager em, ResidentReader reader, Entity family)
        {
            if (!reader.Valid(family) || !em.HasComponent<Household>(family) ||
                !em.HasBuffer<HouseholdCitizen>(family) || !em.HasComponent<Lease>(family)) return Entity.Null;
            var site = ComponentReads.Read<Lease>(em, family).m_Property;
            return reader.Valid(site) && em.HasBuffer<Renter>(site) ? site : Entity.Null;
        }

        private void Note(string stage, EntityManager em, ResidentReader reader, NameSystem names, Entity person)
        {
            if (evidence.Length > 32000) return;
            var family = reader.Family(person);
            var site = Home(em, reader, family);
            evidence.AppendLine(string.Join("\t", new[] { stage, ResidentReader.Id(person),
                reader.IsCitizen(person) ? Name(names, person) : "not a citizen", ResidentReader.Id(family),
                Name(names, family), ResidentReader.Id(site), Name(names, site), Site(em, names, site) }));
        }

        private sealed class Resident
        {
            internal Entity Person, Family, Site;
            internal HouseholdFacts Facts;
        }

        // One eligible adult per distinct, verified lease. No council is created.
        private static List<Resident> Enroll(EntityManager em, ResidentReader reader, Entity site,
            Entity preferred, uint frame, bool allAdults)
        {
            var result = new List<Resident>();
            var members = new Membership<Entity>();
            foreach (var family in ComponentReads.Renters(em, site))
            {
                if (Home(em, reader, family) != site) continue;
                var people = ComponentReads.People(em, family);
                var session = HouseholdSession.Create(em, reader, family, people, LabChoice.HouseholdModel, frame);
                if (session == null || !members.Add(family, people)) continue;
                session.Neighborhood = true;
                session.Refresh(em, reader, frame, false);
                if (session.Finished) continue;
                var first = Array.Find(session.Adults, a => a.Person == preferred) ?? session.Adults[0];
                foreach (var adult in session.Adults)
                {
                    if (!allAdults && adult != first) continue;
                    var candidate = new Resident { Person = adult.Person, Family = family, Site = site, Facts = adult.Facts };
                    if (adult.Person == preferred) result.Insert(0, candidate);
                    else result.Add(candidate);
                }
            }
            return result;
        }

        private List<Resident> Select(EntityManager em, ResidentReader reader, NameSystem names, Entity pin, uint frame)
        {
            var sites = new HashSet<Entity>();
            var anchors = new List<Entity>();
            if (reader.IsCitizen(pin)) Note("pin", em, reader, names, pin);
            // Find living tenants, not entities that happen to reuse a historical ID.
            var query = em.CreateEntityQuery(ComponentType.ReadOnly<Household>());
            try
            {
                var families = query.ToEntityArray(Allocator.Temp);
                try
                {
                    for (int i = 0; i < families.Length; ++i)
                    {
                        Entity family = families[i];
                        var site = Home(em, reader, family);
                        if (site == Entity.Null) continue;
                        sites.Add(site);
                        foreach (var person in ComponentReads.People(em, family))
                        {
                            if (!reader.IsCitizen(person) || reader.Family(person) != family) continue;
                            var label = Name(names, person);
                            if (label != "Todd" && label != "Todd Martin") continue;
                            Note("candidate", em, reader, names, person);
                            if (Person(names, person, family) == "Todd Martin" ||
                                (label == "Todd" && (Name(names, site) == "312 Ashridge Street" ||
                                (site.Index == 376160 && site.Version == 1))))
                                anchors.Add(person);
                        }
                    }
                }
                finally { families.Dispose(); }
            }
            finally { query.Dispose(); }
            var cast = FileName("cast.tsv");
            if (File.Exists(cast)) return Rebind(cast, em, reader, names, sites, frame);
            anchors.Sort(delegate(Entity a, Entity b) {
                int aa = Priority(em, reader, names, a, pin), bb = Priority(em, reader, names, b, pin);
                return aa != bb ? aa.CompareTo(bb) : a.Index.CompareTo(b.Index);
            });
            foreach (var anchor in anchors)
            {
                var site = Home(em, reader, reader.Family(anchor));
                var first = Enroll(em, reader, site, anchor, frame, false);
                if (first.Count == 0 || first[0].Person != anchor) continue;
                foreach (var second in NearbyHomes.Find(em, reader, site))
                {
                    var seats = Pair(first, Enroll(em, reader, second, Entity.Null, frame, false));
                    if (seats != null) return seats;
                }
            }
            // Explicit lab fallback. Select any two real buildings with capacity,
            // retaining only their actual residents and labels.
            var ordered = new List<Entity>(sites);
            ordered.Sort((a,b) => a.Index.CompareTo(b.Index));
            var groups = new List<List<Resident>>();
            foreach (var site in ordered)
            {
                if (ComponentReads.Renters(em, site).Length < 8) continue;
                var group = Enroll(em, reader, site, Entity.Null, frame, false);
                if (group.Count < 8) continue;
                Note("fallback", em, reader, names, group[0].Person);
                foreach (var first in groups)
                {
                    var seats = Pair(first, group);
                    if (seats != null) return seats;
                }
                groups.Add(group);
            }
            throw new InvalidDataException("No eligible pair. Sites " + sites.Count + ", anchors " + anchors.Count + ".");
        }

        private static int Priority(EntityManager em, ResidentReader reader, NameSystem names, Entity person, Entity pin)
        {
            if (person == pin) return 0;
            var site = Home(em, reader, reader.Family(person));
            if (Name(names, site) == "312 Ashridge Street") return 1;
            if (site.Index == 376160 && site.Version == 1) return 2;
            if (person.Index == 351756 && person.Version == 1) return 3;
            return 4;
        }

        private static List<Resident> Pair(List<Resident> a, List<Resident> b)
        {
            int first = Math.Min(12, a.Count);
            if (first < 8 || b.Count < Count - first) return null;
            var seats = a.GetRange(0, first);
            seats.AddRange(b.GetRange(0, Count - first));
            return seats;
        }

        private List<Resident> Rebind(string path, EntityManager em, ResidentReader reader, NameSystem names,
            HashSet<Entity> sites, uint frame)
        {
            if (!Regular(path) || new FileInfo(path).Length > 65536) throw new InvalidDataException("Bad cast file.");
            var rows = File.ReadAllLines(path, Utf8);
            if (rows.Length != Count + 1 || rows[0] != Header) throw new InvalidDataException("Bad cast header or count.");
            var families = new HashSet<Entity>();
            var seats = new List<Resident>();
            var homes = new HashSet<string>();
            string session = null;
            var entries = new List<string[]>();
            for (int i = 0; i < Count; i++)
            {
                var fields = rows[i + 1].Split('\t');
                if (fields.Length != 19 || fields[2] != (i+1).ToString(CultureInfo.InvariantCulture) ||
                    string.IsNullOrWhiteSpace(fields[3]) || string.IsNullOrWhiteSpace(fields[13]) ||
                    fields[0].Length != 32 || (session != null && fields[0] != session))
                    throw new InvalidDataException("Invalid prior cast at slot " + (i+1) + ".");
                session = fields[0];
                homes.Add(fields[13]);
                entries.Add(fields);
            }
            if (homes.Count != 2) throw new InvalidDataException("Cast must match two lab buildings.");
            var available = new List<Resident>();
            foreach (var site in sites)
                if (homes.Contains(Site(em, names, site))) available.AddRange(Enroll(em, reader, site, Entity.Null, frame, true));
            foreach (var candidate in available) Note("relink", em, reader, names, candidate.Person);
            foreach (var fields in entries)
            {
                var same = available.FindAll(r => Site(em, names, r.Site) == fields[13] &&
                    Person(names, r.Person, r.Family) == fields[3] &&
                    r.Facts.People.ToString(CultureInfo.InvariantCulture) == fields[6]);
                if (same.Count != 1 || !families.Add(same[0].Family))
                    throw new InvalidDataException("Absent or ambiguous cast slot " + fields[2] + ".");
                seats.Add(same[0]);
            }
            return seats;
        }

        private string Capture(EntityManager em, ResidentReader reader, NameSystem names, Entity pin, uint frame)
        {
            var seats = Select(em, reader, names, pin, frame);
            var text = new StringBuilder(Header).AppendLine();
            var unique = new HashSet<Entity>();
            for (int i = 0; i < Count; ++i)
            {
                var seat = seats[i];
                var person = People[i] = seat.Person;
                Families[i] = seat.Family;
                Homes[i] = seat.Site;
                Names[i] = Person(names, person, seat.Family);
                Addresses[i] = Site(em, names, seat.Site);
                Note("slot " + (i+1), em, reader, names, person);
                if (!unique.Add(seat.Family) || Names[i].Length == 0 || Addresses[i].Length == 0 || !Matches(i, em, reader, names))
                    throw new InvalidDataException("Unverified delegate or site at slot " + (i + 1) + ".");
                var employer = Entity.Null;
                var workplace = Entity.Null;
                string work = em.HasComponent<Student>(person) ? "student" : "no worker record";
                if (em.HasComponent<Worker>(person))
                {
                    var worker = ComponentReads.Read<Worker>(em, person);
                    work = "worker " + worker.m_Shift;
                    if (reader.Valid(worker.m_Workplace))
                    {
                        employer = worker.m_Workplace;
                        var site = em.HasComponent<Lease>(employer) ? ComponentReads.Read<Lease>(em, employer).m_Property : employer;
                        if (reader.Valid(site)) workplace = site;
                    }
                }
                var facts = seat.Facts;
                text.AppendFormat(CultureInfo.InvariantCulture,
                    "{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}\t{14}\t{15}\t{16}\t{17}\t{18}",
                    Session, frame, i + 1, Names[i], ResidentReader.Id(person), ResidentReader.Id(seat.Family), facts.People,
                    work, employer == Entity.Null ? "" : ResidentReader.Id(employer), Name(names, employer),
                    workplace == Entity.Null ? "" : ResidentReader.Id(workplace), Site(em, names, workplace),
                    ResidentReader.Id(seat.Site), Addresses[i], facts.Cash, facts.Income, facts.Rent, facts.Goods, facts.DailyUse);
                text.AppendLine();
            }
            return text.ToString();
        }

        internal bool Matches(int i, EntityManager em, ResidentReader reader, NameSystem names)
        {
            if (i < 0 || i >= Count || !reader.IsCitizen(People[i]) || !reader.Valid(Homes[i]) ||
                reader.Family(People[i]) != Families[i] || Home(em, reader, Families[i]) != Homes[i]) return false;
            return Array.IndexOf(ComponentReads.People(em, Families[i]), People[i]) >= 0 &&
                Person(names, People[i], Families[i]) == Names[i] && Site(em, names, Homes[i]) == Addresses[i];
        }

        internal static MonthRoster Export(EntityManager em, NameSystem names, Entity pin, uint frame)
        {
            string request = FileName("export.request"), target = FileName("roster.tsv");
            if (!Regular(request) || new FileInfo(request).Length > 64 || File.ReadAllText(request, Utf8).Trim() != "EXPORT")
                return null;
            File.Delete(request);
            string status = FileName("export.status");
            if (File.Exists(status) && !Regular(status)) return null;
            var roster = new MonthRoster();
            try
            {
                if (File.Exists(target)) throw new InvalidDataException("Move the existing roster.tsv before re-exporting.");
                string text = roster.Capture(em, new ResidentReader(em, names), names, pin, frame);
                var pending = FileName(roster.Session + ".tmp");
                File.WriteAllText(pending, text, Utf8);
                File.Move(pending, target);
                File.WriteAllText(status, "OK " + roster.Session + " " + frame + " 20", Utf8);
                return roster;
            }
            catch (Exception ex)
            {
                File.WriteAllText(status, "ERROR " + ex.GetBaseException().GetType().Name +
                    (ex is InvalidDataException ? " " + ex.Message : ""), Utf8);
                return null;
            }
            finally
            {
                File.WriteAllText(FileName("identity-" + roster.Session + ".tsv"), roster.evidence.ToString(), Utf8);
            }
        }
    }
}
