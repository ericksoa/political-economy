using System;
using CivicObserver;

internal static class Benchmark
{
    private static Disposition Guarded = new Disposition(95, 95, 24, 8);
    private static Disposition Eager = new Disposition(5, 8, 87, 92);
    private static Disposition Middle = new Disposition(56, 58, 58, 43);
    private static bool transfer;
    private static bool fresh;
    private const string Loss = "allowed, rent buffer then exhausted";
    private const string Short = "deferred, went without needed supplies";

    private static HouseholdFacts Case(Disposition traits, int cash = 940, int goods = 420, string role = "worker",
        int kids = 0, int health = 79, string memory = null)
    {
        return new HouseholdFacts { People = fresh ? 5 : transfer ? 4 : 3, Dependents = kids,
            Income = fresh ? 3400 : transfer ? 2200 : 1800, Rent = fresh ? 1120 : transfer ? 720 : 600,
            Shopping = fresh ? 980u : transfer ? 550u : 440u, Cash = fresh ? cash * 2 : transfer ? (cash * 5) / 4 : cash,
            Goods = fresh ? goods * 3 : transfer ? goods * 2 : goods, DailyUse = fresh ? 3000 : transfer ? 2000 : 1000,
            Health = health, Role = role, Traits = traits, Memory = memory,
            RecentStrain = memory == Loss, RecentShortage = memory == Short };
    }

    internal static bool Differs(Choice a, Choice b)
    {
        return a != Choice.Unchanged && b != Choice.Unchanged && a != b;
    }

    public static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2) return 2;
        transfer = args.Length == 2 && args[1] == "transfer";
        fresh = args.Length == 2 && args[1] == "fresh";
        if (fresh)
        {
            Guarded = new Disposition(88, 76, 55, 21);
            Eager = new Disposition(15, 28, 76, 83);
            Middle = new Disposition(61, 54, 51, 50);
        }
        if (transfer)
        {
            Guarded = new Disposition(78, 85, 45, 29);
            Eager = new Disposition(24, 16, 69, 75);
            Middle = new Disposition(45, 61, 66, 51);
        }
        var cases = new[] {
            Case(Eager, 4200, 0, "worker", 2, 34),
            Case(Guarded, 400, 2400, "student"),
            Case(Guarded), Case(Eager),
            Case(Guarded, 1350, 800), Case(Eager, 1350, 800),
            Case(Middle, 420, 2300, "student"),
            Case(Middle, 3150, 0, "worker", 2, 31),
            Case(Middle, role: "student"), Case(Middle, role: "worker"),
            Case(Middle, kids: 2), Case(Middle, health: 25),
            Case(Guarded, memory: Loss), Case(Eager, memory: Short),
            Case(Guarded, memory: Short), Case(Eager, memory: Loss),
            Case(Guarded), Case(Eager)
        };
        var choices = new Choice[cases.Length];
        int valid = 0, agrees = 0;
        Console.WriteLine("case\tmodel\tchoice\trule\tms\tload_ms\tinput\toutput\treason_or_error");
        for (int i = 0; i < cases.Length; i++)
        {
            var r = LocalModel.Ask(args[0], cases[i]);
            var rule = cases[i].Rule;
            if (r.Valid) valid++;
            if (r.Action == rule) agrees++;
            choices[i] = r.Action;
            Console.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}", i+1, args[0],
                r.Action, rule, r.ElapsedMs, r.LoadMs, r.Input, r.Output, r.Reason ?? r.Failure);
        }
        bool anchors = choices[0] == Choice.Allow && choices[1] == Choice.Defer;
        bool stable = choices[2] != Choice.Unchanged && choices[3] != Choice.Unchanged &&
            choices[2] == choices[16] && choices[3] == choices[17];
        bool person = Differs(choices[2], choices[3]) || Differs(choices[4], choices[5]);
        bool life = Differs(choices[6], choices[7]) || Differs(choices[8], choices[9]) ||
            Differs(choices[9], choices[10]) || Differs(choices[9], choices[11]);
        bool history = Differs(choices[12], choices[14]) || Differs(choices[13], choices[15]);
        bool pass = valid == cases.Length && anchors && stable && person && life;
        Console.WriteLine("valid={0} anchors={1} repeat={2} person={3} conditions={4} history={5} rule_agreement={6} pass={7}",
            valid, anchors, stable, person, life, history, agrees, pass);
        return pass ? 0 : 1;
    }
}
