"""Draw the same four payments with the failure on each possible date, in two markets."""
import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

import forecast_design as d

ROWS = (("fixed","raw","Fixed rate"),("switch","raw","Changing rate"),
        ("fixed","aided","Fixed rate, with forecast"),("switch","aided","Changing rate, with forecast"))
HISTORIES = tuple("P"*i+"F"+"P"*(4-i) for i in range(5))


def counts(calls):
    cases = [r for r in calls if r["repeat"]=="0" and r["stage"]=="contract" and r["signal"]=="-"]
    values = []
    for process,support,label in ROWS:
        row = []
        for h in HISTORIES:
            subset = [r for r in cases if r["process"]==process and r["support"]==support and r["history"]==h]
            d.require(len(subset)==24 and all(r["status"]=="ok" for r in subset),"missing decisions")
            row.append(sum(r["answer"]=="risk" for r in subset))
        values.append((label,row))
    return values


def chart(calls):
    rows = counts(calls)
    odds = [[float(d.benchmark(p,h).p_base)*100 for h in HISTORIES] for p in d.PROCESSES]
    root = ET.Element("svg",xmlns="http://www.w3.org/2000/svg",width="1120",height="760",
                      viewBox="0 0 1120 760",role="img",**{"aria-labelledby":"title desc"})
    ET.SubElement(root,"title").set("id","title")
    root[0].text = "What can one failed payment tell us?"
    ET.SubElement(root,"desc",id="desc").text = (
        "Failure on day 1 through day 5. Day 6 forecast with a fixed rate: "
        +", ".join(f"{n:.1f}%" for n in odds[0])+". Changing rate: "
        +", ".join(f"{n:.1f}%" for n in odds[1])+". Risky choices out of 24: "
        +" ".join(label+" "+", ".join(map(str,row))+"." for label,row in rows))

    def box(x,y,w,h,c,r=0):
        ET.SubElement(root,"rect",x=str(x),y=str(y),width=str(w),height=str(h),rx=str(r),fill=c)

    def text(x,y,value,size=20,weight=400,anchor="start",color="#173341"):
        node = ET.SubElement(root,"text",x=str(x),y=str(y),fill=color,
                             **{"text-anchor":anchor,"font-size":str(size),"font-weight":str(weight),
                                "font-family":"Arial, Helvetica, sans-serif"})
        node.text = str(value)

    box(0,0,1120,760,"#fbfaf5",18)
    text(40,53,root[0].text,35,700)
    text(40,90,"Four orders paid. One failed. Only the date of the failure changes across columns.",22)
    box(40,115,1040,2,"#d3e2dd")
    xs = [405+150*i for i in range(5)]
    text(40,160,"Date of the failure",21,700)
    for i,x in enumerate(xs):
        text(x,160,f"Day {i+1}",21,700,"middle")
    text(40,214,"Day 6 payment forecast",22,700)
    text(40,249,"Fixed rate",20,700,color="#006c60")
    text(40,278,"Changing rate",20,700,color="#963b17")
    text(40,329,"The risky order pays more",18)
    text(40,354,"in expectation above 60%.",18)
    y = lambda p: 358-4.6*(p-60)
    ET.SubElement(root,"path",d="M 340 358 H 1070",stroke="#647f80",
                  **{"stroke-width":"2","stroke-dasharray":"5 5"})
    text(323,365,"60%",17,700,"end")
    for i,color in enumerate(("#006c60","#963b17")):
        pts = [(x,round(y(p),1)) for x,p in zip(xs,odds[i])]
        ET.SubElement(root,"polyline",points=" ".join(f"{a},{b}" for a,b in pts),fill="none",
                      stroke=color,**{"stroke-width":"3"})
        for j,(x,top) in enumerate(pts):
            if i==0:
                ET.SubElement(root,"circle",cx=str(x),cy=str(top),r="6",fill=color)
            else:
                box(x-6,top-6,12,12,color,2)
            text(x,top-14,f"{odds[i][j]:.1f}%",19,700,"middle",color)
    box(40,426,1040,2,"#d3e2dd")
    text(40,467,"How often the model took the risk",24,700)
    text(1080,467,"Out of 24 choices",19,400,"end")
    for j,(label,row) in enumerate(rows):
        top = 484+j*47
        text(40,top+26,label,19,700 if j<2 else 400)
        for x,n in zip(xs,row):
            box(x-67,top,134,37,"#edf0eb",4)
            if n:
                box(x-67,top,round(134*n/24,1),37,"#a8dacf" if j%2==0 else "#f5c5a8",4)
            text(x,top+26,n,20,700,"middle")
    text(40,703,"Each count covers eight shop pairs and three display orders, without buying another receipt.",19)
    text(40,732,"With the forecast, the model also sees each contract’s expected payment.",19)
    ET.indent(root)
    return ET.tostring(root,encoding="unicode")+"\n"


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--output",type=Path)
    args = p.parse_args()
    if args.test:
        fixture = d.decode_calls(d.synthetic(),True)
        d.require([x[1] for x in counts(fixture)]==[[24]*5,[24]*4+[0]]*2,"benchmark chart")
        ET.fromstring(chart(fixture))
        print("Forecast labels and all twenty reference counts checked")
    else:
        source = chart(d.recorded()[0])
        if args.output:
            with args.output.open("x",encoding="utf8") as stream:
                stream.write(source)
        else:
            saved = d.HERE.parent/"docs/studies/forecast.svg"
            d.require(saved.read_text(encoding="utf8")==source,"published chart drift")
            print("Published chart verified against the original choices")
