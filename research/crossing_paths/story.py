"""Turn a verified run into private, person-filterable in-game scenes."""
import argparse
from pathlib import Path
from month import load_cast
from models import digest, require
from verify_month import parse, verify

HEADER = "session day durationMs chapter speaker listener line consequence".split()


def write_story(data,cast,target,visits=None):
    require(len(data["days"]) in (30,60) and digest(cast)==data["roster"],"cast mismatch")
    session = cast[0]["session"]
    lines = ["\t".join(HEADER)]
    trips = ["session\tevent\tday\thost\tguest\tcue"]
    names = [""]+[r["name"].split()[0] for r in cast]
    def add(day,title,speaker,listener,line,detail=""):
        ms = max(3600,1600+len(line.split())*330+len(detail.split())*175)
        require(1<=day<=len(data["days"]) and 0<len(title)<=80 and 0<len(line)<=240 and len(detail)<=120,
                "invalid cue size")
        fields = list(map(str,[session,day,ms,title,speaker,listener,line,detail]))
        require(all(s.isprintable() or s=="" for s in fields),"unsafe control in scene")
        lines.append("\t".join(fields))

    add(1,"Crossing Paths",0,0,"Twenty neighbors. Two buildings. Thirty evenings.",
        "A fictional month with residents from this Cities II save.")
    add(1,"Two choices for the city",0,0,
        "On day three the neighbors vote. Keep the last bus or use its budget for supper discounts?",
        "Their messages are generated. The ledger records what they actually did.")
    for i in range(1,21):
        p = data["people"][str(i)]
        add(1,"Meet the neighbors",i,0,f"{names[i]} hopes to {p['goal']}.",
            f"Starts with {data['opening'][i-1]} credits. Weekly rent {p['rent']}.")
    for e in data["events"]:
        k,i,j,day = (e[x] for x in ("kind","actor","other","day"))
        if k=="renew":
            add(day,"A new month",0,0,"The night bus keeps running. The same twenty neighbors carry their bills, favors and plans into day 31.",
                "A new 360-credit bus contract. No reset of household cash.")
        elif k=="message":
            add(day,"Between neighbors",i,j,e["text"],"Private message / AI dialogue")
        elif k=="decision" and e["topic"] in ("vote","review"):
            what = "the night bus" if e["choice"]=="bus" else "meal discounts"
            add(day,"A binding vote" if day==3 else ("One month later" if day==30 else "Two months later"),i,0,
                f"{names[i]} voted for {what}.","Recorded ballot" if day==3 else "Nonbinding review")
        elif k in ("ballot","review"):
            title = "The decision" if day==3 else "Would they vote the same way?"
            law = "The last bus runs." if e["law"]=="bus" else "The meal fund opens."
            add(day,title,0,0,f"{e['bus']} for the bus. {e['meals']} for meal discounts.",
                law if day==3 else "The second vote changes no payments.")
        elif k=="exchange":
            a,b = names[e["payer"]],names[e["target"]]
            text = dict(ask="a dinner",offer="a dinner",give="four credits",ride="four credits",
                        invite="an evening together")[e["topic"]]
            if e["accepted"]:
                line = (a+" and "+b+" made time for a project." if e["topic"]=="invite"
                        else a+" gave "+b+" "+text+".")
            else:
                line = (names[j]+" declined the proposal for "+text+"." if e["feasible"]
                        else "The budget could not cover "+text+".")
            add(day,"What happened",i,j,line,"Recorded outcome")
            if day>30 and e["accepted"] and e["topic"] in ("invite","offer","give") and (
                    cast[i-1]["home"]!=cast[j-1]["home"]):
                # A separate enactment rule maps an invitation to the host's building
                # and a voluntary gift to its recipient. Export alone cannot move anyone.
                host,guest = (i,j) if e["topic"]=="invite" else (j,i)
                trips.append("\t".join(map(str,[session,e["id"],day,host,guest,len(lines)-1])))
        elif k=="evening":
            shift = {"home":"took the evening off","break":"rested after six shifts",
                     "meet":"worked on a project with "+names[j],
                     "work":f"worked late for {e['pay']} credits and spent {e['fare']} on travel"}[e["shift"]]
            dinner = {"buy":"bought supper","shared":"had a shared meal","skip":"skipped supper",
                      "unaffordable":"could not afford supper","sold out":"found the store sold out"}[e["supper"]]
            add(day,"Evening ledger",i,j,f"{names[i]} {shift} and {dinner}.",
                f"Cash {e['wallet']} / bills due {e['arrears']} / missed meals so far {e['missed']}")
        elif k=="courtyard":
            add(day,"In the courtyard",0,0,f"{len(e['guests'])} neighbors chose to join the last supper of the month.")
        elif k=="plate":
            add(day,"One more place",i,j,f"{names[i]} bought dinner for {names[j]}.","Six credits paid.")
    require(len(lines)<=10001,"timeline too large")
    with target.open("x",encoding="utf8",newline="") as f:
        f.write("\n".join(lines)+"\n")
    if visits:
        with visits.open("x",encoding="utf8",newline="") as stream:
            stream.write("\n".join(trips)+"\n")
        print(len(trips)-1,"eligible cross-building scenes")
    print(len(lines)-1,"cues",sum(int(s.split("\t")[2]) for s in lines[1:])/1000,"seconds")


if __name__=="__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--roster",required=True,type=Path)
    parser.add_argument("--month",required=True,type=Path)
    parser.add_argument("--tape",required=True,type=Path)
    parser.add_argument("--out",required=True,type=Path)
    parser.add_argument("--base",type=Path)
    parser.add_argument("--base-tape",type=Path)
    parser.add_argument("--visits",type=Path)
    args = parser.parse_args()
    data = parse(args.month.read_text(encoding="utf8"))
    cast = load_cast(args.roster)
    tape = [parse(line) for line in args.tape.read_text(encoding="utf8").splitlines()]
    if args.base or args.base_tape:
        from verify_continuation import verify_continuation
        require(args.base and args.base_tape,"need both source files")
        base = parse(args.base.read_text(encoding="utf8"))
        source = [parse(line) for line in args.base_tape.read_text(encoding="utf8").splitlines()]
        verify_continuation(base,source,data,tape,cast)
    else:
        require(not args.visits,"native offers require a verified continuation")
        verify(data,tape,cast,30)
    write_story(data,cast,args.out,args.visits)
