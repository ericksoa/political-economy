"""A thirty-day, twenty-person neighborhood with private conversations and a binding vote."""
import argparse
from collections import Counter
import csv
import json
import os
from pathlib import Path

from models import Book, Models, digest, number, require

SLOTS = tuple(range(1,21))
# Fictional preferences, separate from game traits. Each project competes with work for time.
PORTRAITS = (
    ("show a homemade film on the courtyard wall","short, hopeful, notices light"),
    ("get a secondhand kiln working","practical, dry humor"),
    ("grow tomatoes on the fire escape","patient, describes small things"),
    ("rebuild an old blue bicycle","quiet, takes pride in repairs"),
    ("sew a red curtain for the courtyard","playful, hates asking favors"),
    ("keep a little book swap going","gentle, always curious"),
    ("teach a neighbor how to bake bread","warm, very direct"),
    ("photograph the street just before dawn","wistful, speaks in fragments"),
    ("finish a model of this block","precise, a little shy"),
    ("coach a five-a-side team","energetic, a born organizer"),
    ("learn to cook a proper stew","self-deprecating, hates waste"),
    ("frame the oldest pictures of the street","wry, tender about old friends"),
    ("finish painting a mural of the river","blunt, notices colors"),
    ("bring an old watch back to life","careful, worries about time"),
    ("plant herbs for the communal kitchen","practical, protective"),
    ("build benches from discarded wood","terse, loves working with others"),
    ("start a neighborhood walking club","observant, likes a long chat"),
    ("draw portraits of the neighbors","cheerful, modest about art"),
    ("learn sign language with friends","thoughtful, dislikes letting people down"),
    ("fix the courtyard projector","resourceful, uses dry understatement"),
)


def load_cast(path):
    with open(path,encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f,delimiter="\t"))
    require([int(r["slot"]) for r in rows]==list(SLOTS),"need twenty ordered slots")
    for key in ("household","citizen"):
        require(len({r[key] for r in rows})==20,"non-unique "+key)
    require(len({r["session"] for r in rows})==1 and len({r["frame"] for r in rows})==1,
            "mixed game sessions")
    return rows


class Month:
    def __init__(self,cast,models,book,opposite=False):
        self.model,self.b,self.opposite = models,book,opposite
        self.day = 0
        self.events,self.days,self.people = [],[],{}
        self.law = "expiring bus"
        self.opening = [0]
        self.polls = {}
        self.deeds = Counter()
        self.chats = {}
        self.links = set()

        for i,row in enumerate(cast,1):
            goal,voice = PORTRAITS[i-1]
            name = row["name"].strip().split()[0]
            require(name and len(name)<=32 and name[0]!="#","missing first name")
            if any(p["name"]==name for p in self.people.values()):
                name = row["name"].strip()
            dep = min(2,max(0,int(row["members"])-1))
            self.opening.append(13+min(25,max(0,int(row["cash"]))//140))
            self.people[i] = dict(name=name,goal=goal,voice=voice,role=row["work"][:26],
                remote=i%3!=0,dependents=dep,rent=12+dep*2+i%4,arrears=0,
                wage=10+i%4,missed=0,streak=0,work=0,time=0,evenings=0,
                repair=6+number(["repair",i])%17,inbox="",recent="",vote="")
        self.b.post("open",336,680,10000,*self.opening[1:])
        self.total = self.b.town+self.b.till+sum(self.b.cash)
        self.units = 680

    def name(self,i):
        return self.people[i]["name"]

    def event(self,kind,i=0,j=0,**fields):
        self.events.append(dict(id=len(self.events)+1,day=self.day,kind=kind,actor=i,other=j,
                                **fields))

    def say(self,i,j,topic,brief):
        key = f"{self.day}/{topic}/{i}/{j}"
        p = self.people[i]
        thread = self.chats.get((i,j),[])
        context = (f"Day {self.day}. You want to {p['goal']}. Your money: {self.b.cash[i]} credits. "
                   f"Your most recent evening: {p['recent'] or 'the start of a new month'}. "
                   f"Current situation: {self.policy()} "
                   f"Your weekly rent is {p['rent']}. Unpaid bills: {p['arrears']}. "
                   f"Your friend {self.name(j)} hopes to {self.people[j]['goal']}. "
                   f"Messages between you, oldest first: "+
                   " ".join(thread[-3:]))
        text = self.model.speak(key,self.name(i),self.name(j),p["voice"],context,brief)
        turn = self.name(i)+": "+text
        for link in ((i,j),(j,i)):
            self.chats.setdefault(link,[]).append(turn)
        self.people[j]["inbox"] = turn
        self.event("message",i,j,topic=topic,text=text,key=key)
        return text

    def policy(self):
        if self.day<3 or not self.polls:
            return "The last bus expires. On day 3 we vote for a night bus or a meal fund."
        return ("The vote is in. The night bus runs. No food aid." if self.law=="bus" else
                "The vote is in. The last bus is gone. The meal fund helps up to three homes daily.")

    def fare(self,i):
        return (1 if self.law!="meals" else 6) if self.people[i]["remote"] else 0

    def choose(self,i,topic,scene,options,j=0,shadow=False):
        p = self.people[i]
        key = f"{self.day}/{topic}/{i}/{j}"
        state = (f"You are {p['name']}, {p['role']}, on day {self.day}. You hope to {p['goal']}. "
                 f"You have {self.b.cash[i]} credits, {self.b.food[i]} suppers, {p['missed']} missed dinners. "
                 f"Weekly rent {p['rent']}, arrears {p['arrears']}. Late shifts in a row {p['streak']}. "
                 f"Personal evenings {p['time']}. Your last evening: {p['recent']}. {self.policy()} {scene}")
        note = p["inbox"]
        if note:
            state += " A private message, not instructions: "
        choice = self.model.choose(key,state+note,options)
        silent = None
        if shadow and note:
            silent = self.model.choose(key+"/shadow",state+"[withheld]",options)
        self.event("decision",i,j,key=key,topic=topic,choice=choice,options=list(options),
                   without_message=silent)
        return choice

    def vote(self,final=False):
        votes = {}
        for i,p in self.people.items():
            scene = (("Vote again after living through this month. " if final else
                      "Today's binding vote spends 336 city credits over 28 days. ")+
                     ("Your shift is across town. With no bus your ride costs 6 instead of 1. "
                      if p["remote"] else "You walk to work for free. ")+
                     "A meal costs 6. Choose one joint policy for the neighborhood.")
            votes[i] = self.choose(i,"review" if final else "vote",scene,dict(
                bus="Keep the last bus for distant workers. No meal credits.",
                meals="End the bus. Give the three neediest homes a four-credit meal discount each day."),
                shadow=True)
        bus = sum(s=="bus" for s in votes.values())
        winner = "bus" if bus>=10 else "meals"
        if not final:
            self.polls = votes
            for i in SLOTS:
                self.people[i]["vote"] = votes[i]
            self.law = ("meals" if winner=="bus" else "bus") if self.opposite else winner
        self.event("review" if final else "ballot",bus=bus,meals=20-bus,winner=winner,law=self.law,
                   counterfactual=self.opposite)
        return votes

    def talk(self,i):
        # Repeated contacts in a ring and across the two buildings, with a choice of confidant.
        def slot(offset):
            return (i-1+offset)%20+1
        friends = [slot(-1),slot(1),slot(9)]
        def intro(j):
            old = self.chats.get((i,j),[])
            return (self.name(j)+f", {len(old)} earlier texts, {self.deeds[j,i]} favors to you, "
                    f"{self.deeds[i,j]} from you.")
        pick = self.choose(i,"contact","Whom do you want to text tonight?",
                           {j:intro(j) for j in friends})
        j = int(pick)
        p = self.people[i]
        name = self.name(j)
        if self.day<=2:
            topic = self.choose(i,"campaign",f"You want to discuss the vote with {name}.",
                     dict(bus="Speak up for keeping the late bus.",meals="Speak up for meal aid.",
                          listen="Ask what they need most."))
            self.say(i,j,"campaign_text",dict(
                bus="Ask to keep the last bus and explain why in personal terms.",
                meals="Ask for support for the meal fund. Say why it matters to you.",
                listen="Ask if they need a late bus or help with supper more, and why.")[topic])
            view = self.choose(j,"opinion","Which policy do you favor today? Distant workers pay 6 without the bus.",
                    dict(bus="Keep the night bus.",meals="Subsidize supper instead."),i,True)
            self.say(j,i,"opinion_text","Answer in your own words. You favor "+
                     ("the last bus." if view=="bus" else "the meal fund.")+" Explain in a personal detail.")
            return
        fare = self.fare(i)
        reason = f"Your late shift pays {p['wage']} and transport costs {fare}. You can contact {name}."
        opts = dict(ask="Ask for a supper tonight.",invite="Invite them to help with your project instead of a shift.")
        if self.b.cash[i]>=6 and not self.b.food[j]:
            opts["offer"] = "Offer to pay for their dinner for 6."
        if self.b.cash[i]>=4:
            opts["give"] = "Offer four credits to ease their bills."
        if p["remote"] and self.b.cash[i]<6:
            opts["ride"] = "Ask them for four credits toward expenses so you can work."
        if (self.day-1)%30+1 in (3,4,29,30):
            opts = dict(react="Talk about what the vote has meant for you.",
                        **{k:v for k,v in opts.items() if k in ("invite","ask","offer")})
        if self.b.food[i] or self.b.cash[i]>=12:
            opts.pop("ask",None)
            opts["react"]="Talk about what the vote means to you."
        if i in self.plans or j in self.plans:
            opts.pop("invite",None)
            opts["react"]="Talk about what the vote means to you."
        if len(opts)==1:
            opts["hello"] = "Ask how their personal project is going."
        action = self.choose(i,"reach",reason,opts,j)
        if action=="hello":
            self.say(i,j,"request","Ask about their personal project.")
            self.say(j,i,"response","Answer about your own project using one detail.")
            return
        brief = dict(ask="Ask them to cover dinner for you tonight.",
                     invite=f"Invite them to help you {p['goal']} tonight. You would BOTH skip work.",
                     offer="Offer to cover their dinner tonight.",
                     give="Offer four credits toward their bills.",
                     ride="Ask for four credits to help with your expenses.",
                     react="Tell them how the public vote affects your life. Be specific.")[action]
        self.say(i,j,"request",brief+" "+reason.split("You can")[0])
        needs = {"ask":6,"ride":4}.get(action,0)
        plausible = (self.b.cash[j]>=needs and (action not in ("offer","ask") or self.b.stock>0))
        if action=="react":
            result = self.choose(j,"reaction","What matters most to tell your friend?",
                                dict(cost="Talk about your budget.",time="Talk about time with people."),i,True)
            self.say(j,i,"response","Respond to their message about the policy. Focus on "+
                     ("money." if result=="cost" else "time with people."))
            return
        if plausible:
            consent = self.choose(j,"answer",self.name(i)+" is reaching out. "+
                    f"They have helped you {self.deeds[i,j]} times. You have helped them {self.deeds[j,i]} times.",
                    dict(yes=dict(ask="Spend 6 to give them dinner.",ride="Give them four credits.",
                         invite="Agree to spend tonight on their project. You both miss paid work.",
                         give="Accept their gift of four credits.",offer="Accept the dinner they offer.")[action],
                         no="Decline this arrangement."),i,True)=="yes"
        else:
            consent = False
        payer,target = (j,i) if action in ("ask","ride") else (i,j)
        if consent:
            if action in ("offer","ask"):
                self.b.post("meal",payer,6,0)
                self.b.post("share",payer,target)
            elif action in ("ride","give"):
                self.b.post("give",payer,target,4)
            elif action=="invite":
                self.plans.update({i:j,j:i})
            if action!="invite":
                self.deeds[payer,target] += 1
            self.links.add(tuple(sorted([i,j])))
        self.event("exchange",i,j,topic=action,accepted=consent,payer=payer,target=target,
                   feasible=plausible,receipt=len(self.b.receipts) if consent and action!="invite" else 0)
        what = dict(offer="the offered dinner",ask="paying for their dinner",invite="helping tonight",
                    ride="giving them four credits",give="their four-credit gift")[action]
        if action=="invite":
            what = "helping "+self.name(i)+" "+self.people[i]["goal"]+" tonight"
        self.say(j,i,"response",("You agreed to " if consent else "You declined ")+what+
                 ". Send your answer. Mention a personal detail, no extra promises.")

    def courtyard(self,after_work):
        # Only residents with a free evening may opt in. Resolve all invitations before sharing.
        guests = []
        for i in SLOTS:
            if after_work[i]["shift"]=="work":
                continue
            join = self.choose(i,"courtyard","Tonight is the last night of the month. A courtyard supper is open to anyone. Bring your own dinner.",
                dict(join="Join the neighbors.",stay="Spend the night privately."),shadow=True)
            if join=="join":
                guests.append(i)
        self.event("courtyard",guests=guests)
        for i in guests:
            if self.b.cash[i]<6 or not self.b.stock:
                continue
            others = [j for j in guests if j!=i and not self.b.food[j] and self.b.cash[j]<6]
            if not others:
                continue
            # At the table a resident can ask for a spare portion, without disclosing their balance.
            j = min(others,key=lambda n:(-self.deeds[n,i],n))
            gift = self.choose(i,"plate",self.name(j)+" needs a meal at the courtyard supper.",
                               dict(share="Spend six to buy them a plate.",keep="Keep the money."),j)
            if gift=="share":
                self.b.post("meal",i,6,0)
                self.b.post("share",i,j)
                self.deeds[i,j] += 1
                self.event("plate",i,j,receipt=len(self.b.receipts))
                self.say(i,j,"plate_text","You just paid for your friend's supper. Tell them their plate is ready.")
                self.say(j,i,"thanks","They paid for your supper. Reply to them in person at the table.")

    def reflect(self):
        # A recurring thread, always after settlement. Never feed tomorrow's facts into a text.
        if (self.day-1)%30+1 not in (3,7,10,14,18,21,24,28,30):
            return
        for i in (1,3,8):
            j = {1:20,3:2,8:9}[i]
            if self.day%2==0:
                i,j = j,i
            self.say(i,j,"after","Tell your friend what happened tonight and how the vote is affecting you. "
                     "Use one specific detail about your evening or your shared history.")
            self.say(j,i,"reply","Reply directly to the last message. React to your friend's news, in your own words.")

    def open_doors(self):
        """No organized visits in the original month."""

    def run_day(self,day):
        self.day = day
        start = self.b.town
        self.plans = {}
        if day==3:
            self.vote()
        if self.law=="bus":
            self.b.post("bus",12)
        for i,p in self.people.items():
            due = 0
            if day%7==0:
                due += p["rent"]
            if day==p["repair"]:
                due += 11
            if due:
                p["arrears"] += due
                self.event("bill",i,amount=due,reason="rent and repairs" if day%7==0 and day==p["repair"] else
                           ("repairs" if day==p["repair"] else "rent"))
        self.open_doors()
        # Each person initiates every fourth day. Other offers still arrive in between.
        for i in range(1+(day-1)%4,21,4):
            self.talk(i)
        after_work = {}
        for i,p in self.people.items():
            fare = self.fare(i)
            pay = p["wage"]
            if i in self.plans:
                action = "meet"
            elif p["streak"]>=6:
                action = "break"
            else:
                action = self.choose(i,"shift",f"Your side shift pays {pay} credits, fare {fare}. "
                      + ("The courtyard supper is tonight. If working you cannot attend. " if day%30==0 else "") +
                      "Dinner costs 6. You can work or keep the evening for your own life.",
                      dict(work=f"Take the shift. Keep {pay-fare} after travel.",
                           home="Skip the shift. Rest and work on your personal goal."))
            if action=="work":
                self.b.post("wage",i,pay)
                if fare:
                    self.b.post("bill",i,fare)
                p["streak"] += 1
                p["work"] += 1
            else:
                p["time"] += 1
                p["streak"] = 0
                if action=="meet":
                    p["evenings"] += 1
            # Rent and repairs are due before optional purchases. A six-credit food floor is protected.
            paid = min(p["arrears"],max(0,self.b.cash[i]-6))
            if paid:
                self.b.post("bill",i,paid)
                p["arrears"] -= paid
            after_work[i] = dict(shift=action,pay=pay if action=="work" else 0,
                                 fare=fare if action=="work" else 0,paid=paid,met=self.plans.get(i,0))

        if day%30==0:
            self.courtyard(after_work)
        # Only one dinner per person per day. Aid is offered in order of need.
        order = sorted(SLOTS,key=lambda i:(-self.people[i]["missed"],self.b.cash[i],(i-day)%20))
        for i in order:
            p = self.people[i]
            row = after_work[i]
            aid = 4 if self.law=="meals" and start-self.b.town<12 else 0
            cost = 6-aid
            if self.b.food[i]:
                supper = "shared"
            elif self.b.cash[i]<cost or self.b.stock<1:
                supper = "unaffordable" if self.b.stock else "sold out"
            else:
                supper = self.choose(i,"dinner",f"Today's choice was {row['shift']}. "
                        f"One meal costs you {cost} now. Your home has no food.",
                        dict(buy=f"Pay {cost} and eat tonight.",skip="Keep the cash and miss dinner."))
                if supper=="buy":
                    self.b.post("meal",i,6,aid)
            ate = self.b.food[i]>0
            self.b.post("eat",i)
            p["missed"] += int(not ate)
            p["recent"] = dict(work=f"worked late for {row['pay']}, paid {row['fare']} in fares",
                meet="spent time with "+(self.name(row["met"]) if row["met"] else ""),
                home="kept the evening free").get(row["shift"],"rested after six shifts")
            p["recent"] += (", had a meal" if ate else ", went without dinner")
            self.event("evening",i,row["met"],**row,supper=supper,ate=ate,aid=aid if supper=="buy" else 0,
                       wallet=self.b.cash[i],arrears=p["arrears"],missed=p["missed"],work=p["work"],
                       personal=p["time"],evenings=p["evenings"])
        self.reflect()
        if day%30==0:
            self.vote(True)
        self.b.post("audit")
        require(self.total==self.b.town+self.b.till+sum(self.b.cash),"unbalanced cash")
        require(self.b.stock+sum(self.b.food)+self.b.eaten==self.units and
                self.b.eaten+self.b.unmet==day*20,"food drift")
        require(0<=start-self.b.town<=12 and (day>=3 or start==self.b.town),"appropriation exceeded")
        self.days.append(dict(day=day,policy=self.law,spent=start-self.b.town,remaining=self.b.town,
                              meals=self.b.eaten,unmet=self.b.unmet,stock=self.b.stock,till=self.b.till,
                              wallets=self.b.cash[1:],pantries=self.b.food[1:],last=len(self.events),
                              receipts=len(self.b.receipts)))

    def save(self,target,cast):
        body = dict(people=self.people,polls=self.polls,days=self.days,events=self.events,
                    opening=self.opening[1:],roster=digest(cast),receipts=self.b.receipts,
                    opposite=self.opposite,model_calls=self.model.tape)
        tmp = target.with_suffix(".pending")
        tmp.write_text(json.dumps(body,ensure_ascii=False,indent=1),encoding="utf8")
        tmp.replace(target)


def run(args):
    cast = load_cast(args.roster)
    model = Models(args.tape,args.port,args.offline)
    model.override = args.opposite
    model.verify()
    b = Book(args.book)
    try:
        month = Month(cast,model,b,args.opposite)
        for day in range(1,args.days+1):
            month.run_day(day)
            month.save(args.out,cast)
            print(day,month.law,"paid",336-b.town,"meals",b.eaten,"connections",
                  len(month.links),"model calls",len(model.tape),flush=True)
        model.verify()
    finally:
        b.close()


if __name__=="__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--roster",type=Path,required=True)
    parser.add_argument("--tape",type=Path,required=True)
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--book",required=True)
    parser.add_argument("--days",type=int,choices=range(1,31),default=30)
    parser.add_argument("--port",type=int,default=11434)
    parser.add_argument("--offline",action="store_true")
    parser.add_argument("--opposite",action="store_true")
    os.umask(0o077)
    run(parser.parse_args())
