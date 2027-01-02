"""Continue the elected Crossing Paths cohort through day 60 without resetting history."""
import argparse
import json
import os
from pathlib import Path
from models import Book, Models, digest, number, require
from month import Month, SLOTS, load_cast
from verify_month import verify, parse


class Neighbors(Month):
    def resume(self,source,cast):
        """Replay the original calls only. Reconstruct inboxes, threads, favors and balances."""
        self.model.offline = True
        for day in range(1,31):
            self.run_day(day)
        state = dict(people=self.people,polls=self.polls,days=self.days,events=self.events,
                     opening=self.opening[1:],roster=digest(cast),receipts=self.b.receipts,
                     opposite=False,model_calls=self.model.tape)
        require(json.loads(json.dumps(state))==source,"the original month did not replay exactly")
        require(self.law=="bus" and self.b.town==0 and self.events[-1]["kind"]=="review",
                "this continuation is for the elected bus branch only")
        first = cast[0]["home"]
        self.a = [i for i in SLOTS if cast[i-1]["home"]==first]
        self.bldg = [i for i in SLOTS if cast[i-1]["home"]!=first]
        require(len({r["home"] for r in cast})==2 and min(len(self.a),len(self.bldg))>=8,
                "requires two buildings and at least eight homes in each")
        for i,p in self.people.items():
            p["repair"] = 36+number(["repair",2,i])%17

    def open_doors(self):
        if self.day<=30:
            return
        if self.day==31:
            self.event("renew",law=self.law,topup=360,units=600,cost=1200,receipt=self.first_receipt)
        # Two disjoint cross-building introductions per night. Neither person has to agree.
        for k in range(2*(self.day-31),2*(self.day-31)+2):
            x = self.a[k%len(self.a)]
            y = self.bldg[(k+k//len(self.a))%len(self.bldg)]
            i,j = (x,y) if (k//2)%2==0 else (y,x)
            require(i not in self.plans and j not in self.plans,"duplicate appointment")
            goal = self.people[i]["goal"]
            ties = f"You exchanged {len(self.chats.get((i,j),[]))} texts. They helped you {self.deeds[j,i]} times."
            ask = self.choose(i,"host",f"You could invite {self.name(j)} over tonight to help you {goal}. "
                    f"If both agree you give up the paid shift. {ties}",
                    dict(invite="Invite this neighbor over to work together on your project.",
                         pass_up="Keep the evening open for work or other plans."),j)
            if ask!="invite":
                continue
            self.say(i,j,"knock",f"Invite your neighbor to your place this evening to help you {goal}. "
                     "Ask directly. You would both give up a shift.")
            answer = self.choose(j,"visit",f"{self.name(i)} invites you to their home to help them {goal}. "
                         f"You exchanged {len(self.chats[i,j])} texts. They helped you {self.deeds[i,j]} times.",
                         dict(yes="Accept and go to their home tonight instead of working.",
                              no="Decline. Keep other plans or work."),i,True)
            consent = answer=="yes"
            if consent:
                self.plans.update({i:j,j:i})
                self.links.add(tuple(sorted([i,j])))
            self.event("exchange",i,j,topic="invite",accepted=consent,payer=i,target=j,feasible=True,receipt=0)
            self.say(j,i,"door_reply",("You accepted" if consent else "You declined")+
                     f" the invitation to their home to help them {goal}. Tell them your answer directly.")

    def advance(self,day):
        if day==31:
            self.b.post("season",360,600,1200)
            self.first_receipt = len(self.b.receipts)
            self.total -= 1200
            self.units += 600
        self.run_day(day)


def run(args):
    cast = load_cast(args.roster)
    source = parse(args.base.read_text(encoding="utf8"))
    raw = args.base_tape.read_bytes()
    base_calls = [parse(line.decode("utf8")) for line in raw.splitlines()]
    require(not source["opposite"] and raw.endswith(b"\n"),"need elected original record")
    verify(source,base_calls,cast)
    require(args.out.resolve() not in {p.resolve() for p in
            (args.base,args.base_tape,args.roster,args.tape)},"output would overwrite evidence")
    require(args.tape.resolve()!=args.base_tape.resolve(),"never append to original tape")
    if not args.tape.exists():
        require(not args.offline,"missing replay tape")
        with args.tape.open("xb") as f:
            f.write(raw)
    require(args.tape.read_bytes().startswith(raw),"original tape prefix differs")
    model = Models(args.tape,args.port,offline=True)
    book = Book(args.book)
    try:
        month = Neighbors(cast,model,book)
        month.resume(source,cast)
        model.offline = args.offline
        model.verify()
        print("Matched original day 30, ledger, people and all model calls.",flush=True)
        for day in range(31,args.days+1):
            month.advance(day)
            month.save(args.out,cast)
            print(day,book.town,book.eaten,len(month.links),len(model.tape),flush=True)
        model.verify()
        require(list(model.saved)==model.tape,"trailing or reordered calls")
    finally:
        book.close()


if __name__=="__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for label in ("base","base-tape","roster","tape","out"):
        parser.add_argument("--"+label,type=Path,required=True)
    parser.add_argument("--days",type=int,choices=range(31,61),default=60)
    parser.add_argument("--book",required=True)
    parser.add_argument("--port",type=int,default=11434)
    parser.add_argument("--offline",action="store_true")
    os.umask(0o077)
    run(parser.parse_args())
