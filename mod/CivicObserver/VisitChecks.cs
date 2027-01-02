using System;
using System.IO;

namespace CivicObserver
{
    internal static class VisitChecks
    {
        private static VisitEvidence Route(bool watch, bool moved, bool target, bool together)
        {
            var v = new VisitEvidence(20, watch);
            v.Sample(21,false,true,false,true,false,false,false,false,false,0,0);
            v.Sample(22,false,false,false,true,target,true,false,false,true,10,30);
            v.Sample(23,false,false,false,true,target,true,false,false,true,moved ? 14 : 11,30);
            v.Sample(24,false,false,true,together,false,false,false,false,false,0,0);
            return v;
        }

        internal static void Run(Action<bool,string> check)
        {
            const string row = "live\t3012\t31\t1\t17\t2";
            var plan = VisitPlan.Parse(new StringReader(VisitPlan.Header+"\n"+row),"live")[0];
            var cue = new MonthStory.Cue { Row=2,Day=31,Speaker=1,Listener=17,
                Chapter="What happened",Consequence="Recorded outcome",Line="A and B made time for a project." };
            check(plan.Match(cue),"accepted invitation matches the full month cue");
            cue.Speaker=17; cue.Listener=1;
            check(!plan.Match(cue),"reversed invitation is ineligible");
            var names = new string[20]; names[0]="Ann Fox"; names[16]="Ben Oak";
            cue.Line="Ben gave Ann a dinner.";
            check(plan.Kind(cue,names)=="offer","outbound dinner is a trip");
            cue.Line="Ben gave Ann four credits.";
            check(plan.Kind(cue,names)=="give","cash is separate from movement");
            cue.Line="Ann gave Ben four credits.";
            check(plan.Kind(cue,names)==null,"wrong payer line");
            cue.Line="Ben gave Ann five credits.";
            check(plan.Kind(cue,names)==null,"wrong gift amount");
            cue.Speaker=1; cue.Listener=17; cue.Line="B declined.";
            check(!plan.Match(cue),"decline is ineligible");
            foreach (var damaged in new[] {row+"\n"+row, row.Replace("live","old"), row+"\textra",
                row.Replace("31\t","30\t"),row.Replace("\t17\t","\t1\t"),row.Replace("\t17\t","\t21\t"),
                row+"\n"+row.Replace("3012","3013"),row+"\n"+row.Replace("3012","2") })
            {
                bool failed = false;
                try { VisitPlan.Parse(new StringReader(VisitPlan.Header+"\n"+damaged),"live"); }
                catch (InvalidDataException) { failed=true; }
                check(failed,"reject malformed or ambiguous invitation");
            }
            var v = Route(false,true,true,true);
            check(v.Verified && v.Together && v.Arrival==24 && v.Departure==22,"observed physical route");
            v = Route(false,true,true,false);
            check(v.Verified && !v.Together,"arrival separate from co-presence");
            check(!Route(false,false,true,true).Verified,"stationary avatar not evidence of movement");
            check(!Route(false,true,false,true).Verified,"missing target linkage");
            check(!Route(true,true,true,true).Verified,"watch never credited to the intervention");
            v = new VisitEvidence(10,false);
            v.Sample(12,false,false,true,true,true,true,false,false,true,1,1);
            check(v.Destination && !v.Verified,"destination without linked journey");
            v = new VisitEvidence(10,false);
            v.Sample(12,false,false,false,true,true,true,true,false,true,1,1);
            v.Sample(13,false,false,true,true,true,true,false,false,true,30,1);
            check(v.Conflicted && v.Destination && v.Together && !v.Verified,"passive readback after diversion");
            check(VisitEvidence.Classify(1,false,true,true,true)=="same trip / metadata changed",
                "metadata change alone does not introduce a different trip");
            check(VisitEvidence.Classify(1,false,false,true,true)=="different target" &&
                VisitEvidence.Classify(2,true,true,true,true)=="multiple" &&
                VisitEvidence.Classify(1,false,true,false,true)=="different purpose" &&
                VisitEvidence.Classify(1,false,true,true,false)=="different resource",
                "competing requests remain distinct");
            v = new VisitEvidence(10,false);
            v.Sample(11,true,true,false,true,true,false,false,false,false,0,0);
            v.Sample(12,true,true,false,true,true,false,false,false,false,0,0);
            check(!v.QueueGone && v.Targeted && !v.Left,"rewritten pending request not counted as consumption");
            v.Sample(13,false,false,false,true,true,true,false,false,true,0,0);
            v.Sample(14,false,false,false,true,true,true,false,false,true,4,0);
            v.Sample(15,false,false,true,true,false,false,false,false,false,0,0);
            check(v.Verified && v.Together,"tracked target and motion after metadata update");
            v = new VisitEvidence(10,false);
            v.Sample(12,false,false,false,true,true,true,false,true,true,1,1);
            check(v.Failed && !v.Verified && v.Done,"path failure");
            v = new VisitEvidence(10,false);
            v.Sample(12,false,true,false,true,false,false,false,false,false,0,0);
            check(v.QueueGone && !v.Left && !v.Verified,"queue clearing not a visit");
        }
    }
}
