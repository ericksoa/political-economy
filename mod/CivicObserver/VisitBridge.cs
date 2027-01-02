using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Game.Citizens;
using Game.Common;
using Game.Companies;
using Game.Economy;
using Game.Pathfind;
using Game.UI;
using Unity.Entities;
using CurrentVehicle = Game.Creatures.CurrentVehicle;
using Transform = Game.Objects.Transform;
using Target = Game.Common.Target;

namespace CivicObserver
{
    // Lab only. Exactly one accepted invitation, no standing automation.
    // No existing route, travel purpose, location or activity is replaced. GIFT is separate.
    internal sealed class VisitBridge
    {
        private readonly HashSet<int> applied = new HashSet<int>();
        private MonthRoster roster;
        private VisitPlan plan;
        private VisitEvidence evidence;
        private float nextPoll;
        private string file, lastState, previous;
        private uint lastPoint;
        private int serial;
        private Entity avatarSeen;
        internal string Caption { get; private set; }
        internal bool Sampling { get { return evidence != null && !evidence.Done; } }

        internal void Reset()
        {
            applied.Clear();
            roster = null;
            plan = null;
            evidence = null;
            Caption = file = lastState = previous = null;
            nextPoll = 0;
        }

        private static string PathOf(string fileName) { return MonthRoster.FileName(fileName); }

        private static void Write(string name, string value, bool append)
        {
            string path = PathOf(name);
            if (File.Exists(path) && !MonthRoster.Regular(path)) throw new InvalidDataException("Unexpected link.");
            if (append) File.AppendAllText(path, value + Environment.NewLine, MonthRoster.Utf8);
            else File.WriteAllText(path, value, MonthRoster.Utf8);
        }

        private static void Status(string text)
        {
            try { Write("visit.status", text, false); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static Entity Building(EntityManager em, Entity actor)
        {
            return em.HasComponent<CurrentBuilding>(actor) ?
                ComponentReads.Read<CurrentBuilding>(em, actor).m_CurrentBuilding : Entity.Null;
        }

        private static Entity Transport(EntityManager em, Entity actor)
        {
            return em.HasComponent<CurrentTransport>(actor) ?
                ComponentReads.Read<CurrentTransport>(em, actor).m_CurrentTransport : Entity.Null;
        }

        private static Purpose PurposeOf(EntityManager em, Entity actor)
        {
            return em.HasComponent<TravelPurpose>(actor) ?
                ComponentReads.Read<TravelPurpose>(em, actor).m_Purpose : Purpose.None;
        }

        private static Entity Goal(EntityManager em, Entity actor)
        {
            return actor != Entity.Null && em.HasComponent<Target>(actor) ?
                ComponentReads.Read<Target>(em, actor).m_Target : Entity.Null;
        }

        private static string Id(Entity e) { return e == Entity.Null ? "-" : ResidentReader.Id(e); }

        private bool Pair(EntityManager em, ResidentReader reader, NameSystem names, VisitPlan p)
        {
            int g = p.Guest-1, h = p.Host-1;
            return roster.Matches(g, em, reader, names) && roster.Matches(h, em, reader, names) &&
                roster.Homes[g] != roster.Homes[h] && roster.Families[g] != roster.Families[h] &&
                roster.People[g] != roster.People[h];
        }

        private string Readiness(EntityManager em, ResidentReader reader, NameSystem names, VisitPlan p)
        {
            if (applied.Contains(p.Event)) return "Already applied";
            if (!Pair(em, reader, names, p)) return "Unverified pair or same home";
            int g = p.Guest-1, h = p.Host-1;
            Entity guest = roster.People[g], host = roster.People[h];
            if (Building(em, host) != roster.Homes[h] || Transport(em, host) != Entity.Null) return "Host away";
            if (Building(em, guest) != roster.Homes[g] || Transport(em, guest) != Entity.Null) return "Guest away";
            if (em.HasComponent<Game.Agents.MovingAway>(roster.Families[g]) ||
                em.HasComponent<Game.Agents.MovingAway>(roster.Families[h])) return "Moving";
            if (em.HasComponent<HealthProblem>(guest) || em.HasComponent<HealthProblem>(host)) return "Health event";
            if (em.HasComponent<AttendingMeeting>(guest) || em.HasComponent<AttendingMeeting>(host)) return "In meeting";
            if (em.HasComponent<ResourceBuyer>(guest) || em.HasComponent<Leisure>(guest) ||
                em.HasComponent<PathInformation>(guest) || Goal(em, guest) != Entity.Null) return "Other guest request";
            if (em.HasComponent<TravelPurpose>(guest)) return "Guest activity " + PurposeOf(em,guest);
            if (em.HasComponent<TravelPurpose>(host)) return "Host activity " + PurposeOf(em,host);
            if (!em.HasBuffer<TripNeeded>(guest) || !em.HasBuffer<TripNeeded>(host)) return "No trip queue";
            if (ComponentReads.Elements<TripNeeded>(em,guest).Length != 0 ||
                ComponentReads.Elements<TripNeeded>(em,host).Length != 0) return "Trip pending";
            return "Ready";
        }

        // The game's C# 5 build cannot express unmanaged constraints.
        // Resolve just the public TripNeeded buffer accessor and its two list operations.
        private static class Requests
        {
            private static readonly MethodInfo Get = Bind();
            private static readonly MethodInfo Add = Get.ReturnType.GetMethod("Add", new[] { typeof(TripNeeded) });
            private static readonly MethodInfo Remove = Get.ReturnType.GetMethod("RemoveAt", new[] { typeof(int) });

            private static MethodInfo Bind()
            {
                foreach (var m in typeof(EntityManager).GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (m.Name != "GetBuffer" || !m.IsGenericMethodDefinition || m.GetGenericArguments().Length != 1) continue;
                    var args = m.GetParameters();
                    if (args.Length == 2 && args[0].ParameterType == typeof(Entity) && args[1].ParameterType == typeof(bool))
                        return m.MakeGenericMethod(typeof(TripNeeded));
                }
                throw new MissingMethodException("Trip queue accessor unavailable");
            }

            private static TripNeeded Entry(Entity target)
            {
                return new TripNeeded { m_TargetAgent = target, m_Purpose = Purpose.Leisure,
                    m_Resource = Resource.NoResource, m_Data = 0, m_Priority = TripPriority.kDefault };
            }

            internal static bool Exact(TripNeeded t, Entity target)
            {
                var wanted = Entry(target);
                return t.m_TargetAgent == wanted.m_TargetAgent && t.m_Purpose == wanted.m_Purpose &&
                    t.m_Resource == wanted.m_Resource && t.m_Data == wanted.m_Data && t.m_Priority == wanted.m_Priority;
            }

            internal static void Queue(EntityManager em, Entity actor, Entity target, bool cancel)
            {
                if (Add == null || Remove == null) throw new MissingMethodException("Trip queue operations unavailable");
                var queue = ComponentReads.Elements<TripNeeded>(em, actor);
                if (cancel ? queue.Length != 1 || !Exact(queue[0],target) : queue.Length != 0)
                    throw new InvalidDataException("Trip queue changed.");
                object buffer = Get.Invoke(em, new object[] { actor, false });
                if (cancel) Remove.Invoke(buffer, new object[] { 0 });
                else Add.Invoke(buffer, new object[] { Entry(target) });
                queue = ComponentReads.Elements<TripNeeded>(em, actor);
                if (cancel ? queue.Length != 0 : queue.Length != 1 || !Exact(queue[0],target))
                    throw new InvalidDataException("Trip queue readback failed.");
            }
        }

        private string Title
        {
            get { return (evidence.Watch ? "Control" : "Live trip to host building") + " / " + roster.Names[plan.Guest-1] +
                " to " + roster.Names[plan.Host-1] + " / " + evidence.State; }
        }

        private void Report(uint frame)
        {
            if (lastState == evidence.State) return;
            lastState = evidence.State;
            Caption = Title;
            Status("OK " + roster.Session + " event " + plan.Event + " at " + frame + " " + Title +
                   " / moved " + evidence.Moved + " / target " + evidence.Targeted +
                   " / conflict " + evidence.Conflicted + " / atBuilding " + evidence.Destination +
                   " / arrival " + evidence.Verified + " / host " + evidence.Together + " / " + file);
        }

        private void Sample(EntityManager em, ResidentReader reader, uint frame, string phase)
        {
            int g = plan.Guest-1, h = plan.Host-1;
            Entity guest = roster.People[g], host = roster.People[h], dest = roster.Homes[h];
            if (!reader.IsCitizen(guest) || !reader.IsCitizen(host) || !reader.Valid(dest) ||
                reader.Family(guest) != roster.Families[g] || reader.Family(host) != roster.Families[h])
            {
                evidence.Stop("Lost identity");
                Report(frame);
                return;
            }
            var queue = ComponentReads.Elements<TripNeeded>(em, guest);
            bool queued = queue.Length == 1 && Requests.Exact(queue[0],dest);
            Entity site = Building(em,guest), hostSite = Building(em,host);
            Entity avatar = Transport(em,guest);
            if (!reader.Valid(avatar) || reader.Resolve(avatar) != guest) avatar = Entity.Null;
            Entity vehicle = Entity.Null;
            if (avatar != Entity.Null && em.HasComponent<CurrentVehicle>(avatar))
            {
                var candidate = ComponentReads.Read<CurrentVehicle>(em,avatar).m_Vehicle;
                if (reader.Valid(candidate)) vehicle = candidate;
            }
            Entity body = vehicle == Entity.Null ? avatar : vehicle;
            bool visible = body != Entity.Null && !em.HasComponent<Game.Objects.Unspawned>(body)
                && em.HasComponent<Transform>(body);
            Entity aim = Goal(em,guest), avatarAim = Goal(em,avatar), vehicleAim = Goal(em,vehicle);
            Purpose purpose = PurposeOf(em,guest);
            bool targetMatches = (aim == dest || avatarAim == dest || vehicleAim == dest ||
                                  aim == roster.Families[h] || avatarAim == roster.Families[h]);
            var first = queue.Length==0 ? default(TripNeeded) : queue[0];
            string shape = VisitEvidence.Classify(queue.Length, queued,
                first.m_TargetAgent==dest || first.m_TargetAgent==roster.Families[h],
                first.m_Purpose==Purpose.Leisure, first.m_Resource==Resource.NoResource);
            var items = new StringBuilder();
            foreach (var t in queue)
            {
                if (items.Length>0) items.Append(" | ");
                items.AppendFormat(CultureInfo.InvariantCulture,"{0}/{1}/{2}/{3}/{4}",
                    Id(t.m_TargetAgent),t.m_Purpose,t.m_Data,t.m_Resource,t.m_Priority);
            }
            string conflict = (shape!="empty" && shape!="exact" && shape!="same trip / metadata changed") ?
                                 "queue "+shape :
                purpose!=Purpose.None && purpose!=Purpose.Leisure && purpose!=Purpose.Relaxing ? "changed purpose" :
                aim!=Entity.Null && aim!=dest && aim!=roster.Families[h] ? "different person goal" :
                avatarSeen!=Entity.Null && avatar!=Entity.Null && avatar!=avatarSeen ? "different avatar" : "-";
            bool other = conflict!="-";
            if (avatar != Entity.Null && avatarSeen == Entity.Null) avatarSeen = avatar;
            var path = avatar != Entity.Null && em.HasComponent<PathOwner>(avatar)
                ? ComponentReads.Read<PathOwner>(em,avatar).m_State : (PathFlags)0;
            bool failure = purpose == Purpose.PathFailed || (path & PathFlags.Failed)!=0;
            bool marker = em.HasComponent<Arrived>(guest) && ComponentReads.Enabled<Arrived>(em,guest);
            double x=0,z=0;
            if (visible)
            {
                var pos = ComponentReads.Read<Transform>(em,body).m_Position;
                x=pos.x; z=pos.z;
            }
            evidence.Sample(frame, queue.Length!=0, site==roster.Homes[g], site==dest,
                hostSite==dest && Transport(em,host)==Entity.Null, targetMatches, visible, other, failure, visible, x, z);
            string row = string.Join("\t", new[] { evidence.State, queue.Length.ToString(), queued.ToString(),
                purpose.ToString(), Id(site), Id(hostSite), Id(avatar), Id(vehicle), Id(aim), Id(avatarAim),
                Id(vehicleAim), path.ToString(), marker.ToString(), visible.ToString(),
                items.Length==0 ? "-" : items.ToString(),shape,conflict,targetMatches.ToString(),
                evidence.Conflicted.ToString(),evidence.QueueGone.ToString(),evidence.Left.ToString(),
                evidence.Moved.ToString(),evidence.Targeted.ToString(),evidence.Verified.ToString(),
                evidence.Together.ToString() });
            if (row != previous || (visible && frame - lastPoint >= 16))
            {
                Write(file, frame+"\t"+phase+"\t"+row+"\t"+(visible ? x.ToString("F2", CultureInfo.InvariantCulture) : "-")
                    +"\t"+(visible ? z.ToString("F2",CultureInfo.InvariantCulture) : "-"),true);
                previous = row;
                lastPoint = frame;
            }
            Report(frame);
        }

        private void Stop(uint frame, string reason)
        {
            if (!Sampling) return;
            evidence.Stop(reason);
            Report(frame);
        }

        // The main thread and update phase callbacks both observe. No gameplay
        // changes occur here. A stale session never sends a replacement trip.
        internal void Observe(World world, MonthSession month, uint frame, string phase)
        {
            if (!Sampling) return;
            try
            {
                if (!month.Viewing || roster != month.Roster || !LabChoice.ManualLab(world) ||
                    frame < evidence.Last || !plan.Match(month.Story.Current) || month.Story.Playing)
                {
                    Stop(frame,"Observation stopped / no trip canceled");
                    return;
                }
                var em = world.EntityManager;
                var names = world.GetExistingSystemManaged<NameSystem>();
                var reader = new ResidentReader(em,names);
                if (names == null || !Pair(em,reader,names,plan)) { Stop(frame,"Lost link"); return; }
                Sample(em,reader,frame,phase);
            }
            catch (Exception ex)
            {
                Stop(frame,"Observation failed / "+ex.GetBaseException().GetType().Name);
            }
        }

        private List<VisitPlan> Plans()
        {
            string path = PathOf("visits.tsv");
            if (!MonthRoster.Regular(path) || new FileInfo(path).Length > 65536)
                throw new InvalidDataException("Missing or oversized visits.tsv.");
            using (var input = new StreamReader(path,MonthRoster.Utf8,false))
                return VisitPlan.Parse(input,roster.Session);
        }

        private void List(World world, ResidentReader reader, NameSystem names, uint frame)
        {
            var em = world.EntityManager;
            MonthStory story;
            string movie=PathOf("month.tsv");
            if (!MonthRoster.Regular(movie) || new FileInfo(movie).Length>16777216) throw new InvalidDataException("No month file.");
            using (var stream=new StreamReader(movie,MonthRoster.Utf8,true))
                story=MonthStory.Parse(stream,roster.Session);
            var text = new StringBuilder("session\tframe\tevent\tday\thost\tguest\tcue\treadiness\thostAt\tguestAt\thostHome\tguestHome\thostActivity\tguestActivity\n");
            int ready = 0;
            foreach (var p in Plans())
            {
                string kind=story.Jump(0,p.Cue,0) ? p.Kind(story.Current,roster.Names) : null;
                string reason;
                if (kind==null) reason="Cue mismatch";
                else if (kind!="give") reason = Readiness(em,reader,names,p);
                else
                {
                    try { GiftFloor(em,reader,names,p); reason="Gift ready"; }
                    catch (InvalidDataException ex) { reason=ex.Message; }
                }
                if (reason=="Ready" || reason=="Gift ready") ready++;
                int g=p.Guest-1, h=p.Host-1;
                var guest=roster.People[g];
                var host=roster.People[h];
                text.AppendFormat(CultureInfo.InvariantCulture,
                    "{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}\n",
                    roster.Session,frame,p.Event,p.Day,p.Host,p.Guest,p.Cue,reason,
                    reader.IsCitizen(host) ? Id(Building(em,host)) : "-",
                    reader.IsCitizen(guest) ? Id(Building(em,guest)) : "-",
                    Id(roster.Homes[h]),Id(roster.Homes[g]),
                    reader.IsCitizen(host) ? PurposeOf(em,host).ToString() : "-",
                    reader.IsCitizen(guest) ? PurposeOf(em,guest).ToString() : "-");
            }
            Write("visit-options.tsv",text.ToString(),false);
            Status("OK "+roster.Session+" "+ready+" eligible at "+frame);
        }

        private int Money(EntityManager em, int i)
        {
            var current = ComponentReads.ObservedAmount(em,roster.Families[i],Resource.Money);
            if (!current.HasValue || current.Value<0) throw new InvalidDataException("No unique funded account.");
            return current.Value;
        }

        private int GiftFloor(EntityManager em, ResidentReader reader, NameSystem names, VisitPlan p)
        {
            if (applied.Contains(p.Event) || !Pair(em,reader,names,p))
                throw new InvalidDataException("Already used or unmatched gift.");
            int from=p.Guest-1, to=p.Host-1;
            foreach (int i in new[] { from,to })
            {
                if (em.HasComponent<Game.Agents.MovingAway>(roster.Families[i]) ||
                    em.HasComponent<ResourceBuyer>(roster.Families[i]) ||
                    em.HasComponent<HealthProblem>(roster.People[i]))
                    throw new InvalidDataException("Household unavailable.");
                foreach (var member in ComponentReads.People(em,roster.Families[i]))
                    if (!reader.IsCitizen(member) || em.HasComponent<ResourceBuyer>(member))
                        throw new InvalidDataException("Member unavailable or shopping.");
            }
            int rent=ComponentReads.Read<Game.Buildings.PropertyRenter>(em,roster.Families[from]).m_Rent;
            long shopping=ComponentReads.Read<Household>(em,roster.Families[from]).m_ShoppedValueLastDay;
            long floor=100L+Math.Max(0,rent)+Math.Max(0,shopping);
            if (Money(em,from)-4L<floor || Money(em,to)>int.MaxValue-4)
                throw new InvalidDataException("Cash reserve or account limit.");
            return (int)floor;
        }

        private void Gift(World world, ResidentReader reader, NameSystem names, VisitPlan p, uint frame)
        {
            var em=world.EntityManager;
            int from=p.Guest-1, to=p.Host-1;
            int floor=GiftFloor(em,reader,names,p);
            int debit=Money(em,from), credit=Money(em,to);
            string record="gift-"+roster.Session+"-"+p.Event+".tsv";
            if (File.Exists(PathOf(record))) throw new InvalidDataException("Gift trace exists.");
            Write(record,"frame\tevent\tday\tcue\tdonor\tto\tfloor\tbeforeDonor\tbeforeTo\n"+
                frame+"\t"+p.Event+"\t"+p.Day+"\t"+p.Cue+"\t"+Id(roster.Families[from])+"\t"+
                Id(roster.Families[to])+"\t"+floor+"\t"+debit+"\t"+credit,false);
            if (!LabChoice.ManualLab(world) || Money(em,from)!=debit || Money(em,to)!=credit)
                throw new InvalidDataException("Lab or balances changed.");
            applied.Add(p.Event);
            string error;
            bool paid=BalancedTransfer.Try(from,to,4,floor,
                i=>Money(em,i), (i,v)=>ComponentReads.SetMoney(em,roster.Families[i],v),out error);
            if (!paid)
            {
                Caption="Transfer stopped / "+error;
                Write(record,Caption,true);
                throw new InvalidDataException(error);
            }
            int afterFrom=Money(em,from), afterTo=Money(em,to);
            if (afterFrom!=debit-4 || afterTo!=credit+4)
                throw new InvalidDataException("Gift readback unresolved. Reload without saving.");
            Caption="Live household cash / "+roster.Names[from]+" "+debit+" to "+afterFrom+
                " / "+roster.Names[to]+" "+credit+" to "+afterTo;
            Write(record,"\nafterDonor\tafterTo\n"+afterFrom+"\t"+afterTo,true);
            Status("OK "+roster.Session+" event "+p.Event+" at "+frame+" "+Caption+" / "+record);
        }

        private void Command(World world, MonthSession month, uint frame, bool paused)
        {
            string path = PathOf("visit.request");
            if (!MonthRoster.Regular(path)) return;
            if (new FileInfo(path).Length>128) throw new InvalidDataException("Oversized visit request.");
            var fields = File.ReadAllText(path,MonthRoster.Utf8).Trim().Split(' ');
            File.Delete(path);
            if (fields.Length<2 || fields[0]!=roster.Session) throw new InvalidDataException("Wrong visit session.");
            if (!paused || month.Story.Playing || month.Cut!="month")
                throw new InvalidDataException("Pause the lab city and the full month first.");
            string op=fields[1];
            var em=world.EntityManager;
            var names=world.GetExistingSystemManaged<NameSystem>();
            if (names==null) throw new InvalidDataException("Missing name service.");
            var reader=new ResidentReader(em,names);
            if (fields.Length==2 && op=="END")
            {
                if (Sampling && !evidence.Watch) throw new InvalidDataException("Still observing an applied trip.");
                Stop(frame,"Control ended");
                evidence=null; plan=null; Caption=null;
                Status("OK "+roster.Session+" closed");
                return;
            }
            if (fields.Length==2 && op=="CANCEL")
            {
                if (!Sampling || evidence.Watch || evidence.Start!=frame || evidence.QueueGone ||
                    !Pair(em,reader,names,plan) || Building(em,roster.People[plan.Guest-1])!=roster.Homes[plan.Guest-1])
                    throw new InvalidDataException("Can only cancel our untouched queue entry before advancing.");
                Requests.Queue(em,roster.People[plan.Guest-1],roster.Homes[plan.Host-1],true);
                Stop(frame,"Canceled before simulation advanced");
                Write(file,frame+"\tCanceled before simulation advanced",true);
                return;
            }
            if (Sampling) throw new InvalidDataException("A visit observation is in progress.");
            if (fields.Length==2 && op=="LIST") { List(world,reader,names,frame); return; }
            if (fields.Length!=3 || (op!="GO" && op!="WATCH" && op!="GIFT"))
                throw new InvalidDataException("Expected LIST, WATCH event, GO event, GIFT event, CANCEL or END.");
            int id=MonthStory.Number(fields[2],1,int.MaxValue);
            VisitPlan selected=Plans().Find(x => x.Event==id);
            string kind=selected==null ? null : selected.Kind(month.Story.Current,roster.Names);
            if (kind==null || (op=="GIFT")!=(kind=="give"))
                throw new InvalidDataException("Select the exact accepted transfer or visit cue.");
            if (kind=="give") { Gift(world,reader,names,selected,frame); return; }
            string reason=Readiness(em,reader,names,selected);
            if (reason!="Ready") throw new InvalidDataException(reason);
            Entity actor=roster.People[selected.Guest-1], site=roster.Homes[selected.Host-1];
            file="visit-"+roster.Session+"-"+id+"-"+(++serial)+".tsv";
            if (File.Exists(PathOf(file))) throw new InvalidDataException("Trace already exists.");
            Write(file,"# "+op+" event "+id+" day "+selected.Day+" cue "+selected.Cue+
                  " guest "+selected.Guest+" "+Id(actor)+" from "+Id(roster.Homes[selected.Guest-1])+
                  " host "+selected.Host+" "+Id(roster.People[selected.Host-1])+" to "+Id(site)+
                  "\nframe\tphase\tstate\tqueue\texact\tpurpose\tguestAt\thostAt\tavatar\tvehicle\tpersonGoal\tavatarGoal\tvehicleGoal\tpath\tarrived\tvisible"+
                  "\tentries_target_purpose_data_resource_priority\tqueueClass\tconflictNow\ttargetNow\tconflicted\tqueueCleared"+
                  "\tdeparted\tmoved\ttargetSeen\tverified\tcoPresent\tx\tz\n",false);
            plan=selected;
            lastState=previous=null;
            avatarSeen=Entity.Null;
            if (op=="GO")
            {
                if (!LabChoice.ManualLab(world)) throw new InvalidDataException("Lost lab gate.");
                applied.Add(id); // no blind retry, even on an inconclusive readback
                Requests.Queue(em,actor,site,false);
            }
            evidence=new VisitEvidence(frame,op=="WATCH");
            Sample(em,reader,frame,"Armed");
        }

        internal void Tick(World world, MonthSession month, uint frame, float now, bool paused, bool idle)
        {
            if (!idle || !month.Viewing || month.Roster==null || !LabChoice.ManualLab(world))
            {
                Stop(frame,"Viewer closed / no trip canceled");
                Caption=null;
                return;
            }
            if (roster!=month.Roster)
            {
                Stop(frame,"Roster changed");
                evidence=null; plan=null; Caption=null;
                roster=month.Roster;
            }
            if (Sampling && paused) Observe(world,month,frame,"Paused");
            if (now<nextPoll) return;
            nextPoll=now+0.2f;
            try { Command(world,month,frame,paused); }
            catch (Exception ex)
            {
                string why=ex is InvalidDataException ? ex.Message : ex.GetBaseException().GetType().Name;
                Status("ERROR "+roster.Session+" "+why);
            }
        }
    }
}
