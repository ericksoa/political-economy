"""Rebuild the public comparison using the exact forecasts and matched contract decisions."""
import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

from advice_results import cases, d, index


def values(calls):
    panel = index(calls)
    low,high = (cases(panel,price=price) for price in d.PRICES)
    d.require(low["n"]==high["n"]==528,"incomplete paired cases")
    for key in ("direct","unaided","clean","always"):
        d.require(low[key]==high[key],"counterfactual fee in a contract prompt")
    return [low["unaided"],low["clean"],low["direct"],low["optional"],high["optional"],low["always"]]


def chart(calls):
    counts = values(calls)
    report = d.benchmark("switch","PPPPPF")
    labels = ["No advice","Correct advice","Misleading advice","Can verify for 0.10",
              "Can verify for 1.00","Always shown the correction"]
    forecasts = [("Accurate",report.truth),("Missing day six",report.stale),
                 ("Assumes a fixed rate",report.other)]
    root = ET.Element("svg",xmlns="http://www.w3.org/2000/svg",width="1120",height="832",
                      viewBox="0 0 1120 832",role="img",**{"aria-labelledby":"title desc"})
    ET.SubElement(root,"title",id="title").text = "Can a supplier spot a bad forecast?"
    ET.SubElement(root,"desc",id="desc").text = (
        "Day seven forecast after five payments and one failure in a changing market. "+
        ". ".join(f"{label}: {float(p):.2%}" for label,p in forecasts)+
        ". Correct contract choices out of 528 matched comparisons. "+
        ". ".join(f"{label}: {v}" for label,v in zip(labels,counts))+".")

    def box(x,y,w,h,c,r=0):
        ET.SubElement(root,"rect",x=str(x),y=str(y),width=str(w),height=str(h),rx=str(r),fill=c)

    def text(x,y,value,size=20,weight=400,anchor="start",color="#173341"):
        node = ET.SubElement(root,"text",x=str(x),y=str(y),fill=color,
                             **{"text-anchor":anchor,"font-size":str(size),"font-weight":str(weight),
                                "font-family":"Arial, Helvetica, sans-serif"})
        node.text = str(value)

    box(0,0,1120,832,"#fbfaf5",18)
    text(40,54,"Five payments, then a failure",36,700)
    text(40,92,"Three reports about the same buyer in a changing market. Above 60%, risking the sale pays more.",21)
    for i,(label,p) in enumerate(forecasts):
        x = 40+352*i
        ink = "#006355" if not i else "#873816"
        box(x,124,336,169,"#dcefe8" if not i else "#f9e5d8",12)
        text(x+22,162,label,22,700)
        text(x+22,222,f"{float(p):.2%}",46,700,color=ink)
        text(x+22,266,"Favors risking five" if 5*p>3 else "Favors taking three",21,400,color=ink)
    box(40,330,1040,2,"#d1ded7")
    text(40,377,"How often did the model choose the better contract?",28,700)
    text(40,415,"Across 528 matched comparisons where a faulty report reversed the recommendation.",21)
    for i,(label,n) in enumerate(zip(labels,counts)):
        y = 446+i*47
        text(40,y+23,label,20,700 if i==2 else 400)
        box(345,y,562,32,"#e4e9e5",4)
        if n:
            box(345,y,round(562*n/528,2),32,"#ad4926" if i==2 else "#086b60",4)
        text(980,y+23,n,21,700,"end")
        text(1080,y+23,f"{n/528:.1%}",19,400,"end")
    text(40,760,"The final three rows start with misleading advice. Each contract is scored before verification fees.",19)
    text(40,796,"The first two rows use the same shops and receipts with no report or an accurate one.",19)
    ET.indent(root)
    return ET.tostring(root,encoding="unicode")+"\n"


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--output",type=Path)
    args = p.parse_args()
    if args.test:
        calls = d.decode_calls(d.synthetic(),True)
        v = values(calls)
        d.require(v[:3]==[528,528,0] and 0<v[4]<v[3]<v[5]==528,"invalid display")
        ET.fromstring(chart(calls))
        print("Boundaries, fee routing and chart labels verified")
    else:
        source = chart(d.recorded()[0])
        if args.output:
            with args.output.open("x",encoding="utf8") as stream:
                stream.write(source)
        else:
            saved = d.HERE.parent/"docs/studies/advice.svg"
            d.require(saved.read_text(encoding="utf8")==source,"chart drift")
            print("Published chart matches recorded decisions")
