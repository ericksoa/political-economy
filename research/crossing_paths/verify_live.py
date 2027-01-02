"""Reconstruct live trip and four-credit gift evidence from private lab files."""
import argparse
import csv
import json
import math
from pathlib import Path
import re

from verify_month import check, parse
from verify_continuation import verify_continuation


def rows(path):
    with path.open(encoding="utf-8-sig",newline="") as f:
        return list(csv.DictReader(f,delimiter="\t",quoting=csv.QUOTE_NONE,strict=True))


def trip(lines,meta,guest,host):
    goal = host["home"]
    origin = guest["home"]
    check(lines[0]==meta,"wrong native trip participants")
    data = list(csv.DictReader(lines[1:],delimiter="\t",strict=True))
    check(len(data)>=4 and all(None not in r and None not in r.values() for r in data),"bad trip fields")
    first,last = data[0],data[-1]
    start = int(first["frame"])
    check(first["phase"]=="Armed" and first["guestAt"]==origin and first["hostAt"]==goal
          and first["avatar"]=="-" and first["purpose"]=="None","unmatched deployment")
    seen,actors,positions,priorities = {},set(),[],set()
    prior = start
    for i,r in enumerate(data):
        frame = int(r["frame"])
        check(prior<=frame<=start+16384,"frame order")
        prior = frame
        check(r["purpose"] in ("None","Leisure","Relaxing") and "Failed" not in r["path"],
              "diverted purpose or failure")
        entry = r["entries_target_purpose_data_resource_priority"]
        if r["queue"]=="1":
            fields = entry.split("/")
            check(len(fields)==5 and fields[:4]==[goal,"Leisure","0","NoResource"]
                  and 0<=int(fields[4])<=255 and "cleared" not in seen,"different queued trip")
            priorities.add(int(fields[4]))
            check(i or int(fields[4])==128,"initial trip priority")
        else:
            check(i and r["queue"]=="0" and entry=="-","missing or competing queue")
            seen.setdefault("cleared",frame)
        aims = {r[k] for k in ("personGoal","avatarGoal","vehicleGoal")}-{"-"}
        check(aims<={goal,host["household"]},"another destination")
        if goal in aims:
            seen.setdefault("target",frame)
        if r["guestAt"]=="-":
            seen.setdefault("departure",frame)
        elif r["guestAt"]==goal:
            check(i==len(data)-1 and r["arrived"]=="True","arrival marker or terminal row missing")
            seen["arrival"] = frame
        else:
            check(r["guestAt"]==origin and "departure" not in seen,"wrong building")
        if r["avatar"]!="-":
            actors.add(r["avatar"])
        if r["visible"]=="True" and r["guestAt"]=="-":
            check(r["avatar"]!="-" and r["purpose"]=="Leisure" and goal in aims,"unlinked motion")
            point = float(r["x"]),float(r["z"])
            check(all(map(math.isfinite,point)),"invalid coordinates")
            positions.append(point)
            seen.setdefault("visible",frame)
    check(len(actors)==1 and len(positions)>1 and len(seen)==5,"incomplete path")
    check(seen["target"]<=seen["departure"]<=seen["visible"]<seen["arrival"]
          and seen["cleared"]<=seen["departure"],"out of order")
    moved = max(math.dist(positions[0],p) for p in positions)
    check(moved>=2,"no displacement")
    return dict(frames={k:v-start for k,v in seen.items()},start=start,positions=len(positions),
                displacement=round(moved,2),priorities=sorted(priorities),both_at_site=last["hostAt"]==goal)


def gift(lines,item,guest,host):
    check(len(lines)==4 and lines[0].split()=="frame event day cue donor to floor beforeDonor beforeTo".split()
          and lines[2].split()==["afterDonor","afterTo"],"bad gift rows")
    p = lines[1].split("\t")
    check(len(p)==9 and p[1:6]==[item["event"],item["day"],item["cue"],
                                  guest["household"],host["household"]],"wrong payment identity")
    floor,a,b = map(int,p[6:])
    c,d = map(int,lines[3].split("\t"))
    check(c==a-4 and d==b+4 and c>=floor>=100 and b>=0 and d<=2147483647,"unbalanced payment")
    return dict(start=int(p[0]),debit=a-c,credit=d-b,floor=floor)


def inspect(root,path,source,roster,plans,cues):
    m = re.fullmatch(r'(gift|visit)-([a-f0-9]{32})-(\d+)(?:-\d+)?\.tsv',path.name)
    check(m,"trace filename")
    kind,session,num=m.groups()
    cast=rows(root/f"cast-{session}.tsv")
    check(len(cast)==len(roster)==20 and len({r["household"] for r in cast})==20
          and len({r["citizen"] for r in cast})==20,"not twenty distinct identities")
    for a,b in zip(cast,roster):
        check(a["session"]==session and all(a[k]==b[k] for k in ("slot","name","members","address")),
              "unmatched cast")
    item,=[p for p in plans if p["event"]==num]
    e=source["events"][int(num)-1]
    check(e["kind"]=="exchange" and e["accepted"] and e["feasible"] and str(e["id"])==num
          and e["topic"] in ("give","invite","offer") and (e["topic"]=="give")== (kind=="gift")
          and str(e["day"])==item["day"] and 31<=e["day"]<=60,"not an accepted event")
    h,g = (e["actor"],e["other"]) if e["topic"]=="invite" else (e["other"],e["actor"])
    host,guest=cast[h-1],cast[g-1]
    check(item["host"]==str(h) and item["guest"]==str(g) and guest["home"]!=host["home"]
          and item["session"]==roster[0]["session"],"wrong sites or roles")
    cue=cues[int(item["cue"])-1]
    a,b=[cast[e[k]-1]["name"].split()[0] for k in ("actor","other")]
    line={"give":f"{a} gave {b} four credits.","offer":f"{a} gave {b} a dinner.",
          "invite":f"{a} and {b} made time for a project."}[e["topic"]]
    check(cue["session"]==item["session"] and cue["day"]==item["day"] and cue["line"]==line
          and cue["speaker"]==str(e["actor"]) and cue["listener"]==str(e["other"])
          and cue["chapter"]=="What happened" and cue["consequence"]=="Recorded outcome","cue mismatch")
    lines=path.read_text(encoding="utf-8-sig").splitlines()
    meta=(f'# GO event {num} day {item["day"]} cue {item["cue"]} guest {g} {guest["citizen"]} '
          f'from {guest["home"]} host {h} {host["citizen"]} to {host["home"]}')
    result=gift(lines,item,guest,host) if kind=="gift" else trip(lines,meta,guest,host)
    check(result["start"]>=int(guest["frame"]),"before roster")
    return dict(event=int(num),kind=kind,day=e["day"],guest=g,host=h,**result)


def audit(root,paths,test):
    root = root.resolve()
    roster=rows(root.parent/"roster.tsv")
    data=parse((root/"extended.json").read_text(encoding="utf8"))
    base=parse((root.parent/"month.json").read_text(encoding="utf8"))
    def tape(p):
        return [parse(s) for s in p.read_text(encoding="utf8").splitlines()]
    verify_continuation(base,tape(root.parent/"tape.jsonl"),data,tape(root/"extended.jsonl"),roster)
    plans,cues=rows(root/"visits.tsv"),rows(root/"month.tsv")
    out=[]
    used=set()
    rejected=0
    for path in paths:
        record=inspect(root,path,data,roster,plans,cues)
        key=(path.name.split("-")[1],record["event"])
        check(key not in used,"duplicate event within live session")
        used.add(key)
        out.append(record)
        if test:
            # Leave all prose, success flags and observations unrelated to the
            # damaged field intact. They cannot substitute for the missing proof.
            def corrupt(original,mode):
                raw=original.splitlines()
                if record["kind"]=="gift":
                    row,field=((1,4),(3,0),(3,1),(1,6))[mode]
                    values=raw[row].split("\t")
                    values[field]=("-" if mode==0 else str(int(values[field])+int(1e6)))
                    raw[row]="\t".join(values)
                else:
                    header=raw[1].split("\t")
                    field=("entries_target_purpose_data_resource_priority","visible","arrived","guestAt")[mode]
                    for i in range(2,len(raw)):
                        if mode==0 and i!=2 or mode>=2 and i!=len(raw)-1:
                            continue
                        values=raw[i].split("\t")
                        values[header.index(field)]="False" if mode in (1,2) else "-"
                        raw[i]="\t".join(values)
                return "\n".join(raw)
            for mode in range(4):
                class Tamper:
                    name=path.name
                    def read_text(self,encoding):
                        return corrupt(path.read_text(encoding=encoding),mode)
                try:
                    inspect(root,Tamper(),data,roster,plans,cues)
                except (ValueError,IndexError,KeyError):
                    rejected+=1
                else:
                    raise AssertionError("corrupt trace accepted")
    print(json.dumps(dict(records=out,rejected=rejected),indent=2))


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dir",type=Path,required=True)
    parser.add_argument("--test",action="store_true")
    parser.add_argument("traces",nargs="+",type=Path)
    args=parser.parse_args()
    audit(args.dir,args.traces,args.test)
