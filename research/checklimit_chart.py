"""Compare purchases, returns and meal deliveries on matched offers."""
import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

from checklimit_results import ARMS, d, panel, totals

NAMES = ("Plain offer", "Neutral sentence", "Stated limit", "Automatic skip")


def chart(cases):
    data = [totals(cases,arm) for arm in ARMS]
    ref = data[0]
    d.require(all(r["offers"]==2560 and r["high"]==1280 and
                  r["worthwhile"]==ref["worthwhile"] and r["direct"]==ref["direct"]
                  for r in data),"unmatched policies")
    svg = ET.Element("svg",xmlns="http://www.w3.org/2000/svg",width="1240",height="754",
                     viewBox="0 0 1240 754",role="img",**{"aria-labelledby":"title desc"})
    ET.SubElement(svg,"title",id="title").text = "When did a second opinion earn back the fee?"
    ink,grey,teal,rust = "#123545","#43606b","#007668","#b14724"

    def rect(x,y,w,h,fill):
        ET.SubElement(svg,"rect",x=str(x),y=str(y),width=f"{float(w):.2f}",height=str(h),fill=fill)

    def text(x,y,value,size=22,bold=False,anchor="start",color=ink):
        node = ET.SubElement(svg,"text",x=str(x),y=str(y),fill=color,
                             **{"font-size":str(size),"font-weight":"700" if bold else "400",
                                "text-anchor":anchor,"font-family":"Arial, Helvetica, sans-serif"})
        node.text = str(value)

    def sign(v):
        return f"{float(v):+,.2f}".replace("-","−")

    def bar(x,y,n,denom,color):
        d.require(0<=n<=denom,"unbounded chart")
        rect(x,y-17,298,19,"#e1e7e3")
        if n:
            rect(x,y-17,298*n/denom,19,color)
        text(x+370,y,n,23,True,"end",color)

    description = []
    rect(0,0,1240,754,"#fcfaf4")
    text(44,58,"When did a second opinion earn back the fee?",38,True)
    text(44,102,"Each policy faced 2,560 offers. In half, the fee equaled or exceeded the most a correction could save.",22)
    text(310,165,"Bought at or above the limit",23,True,color=rust)
    text(780,165,"Checks worth their price",23,True,color=teal)
    text(310,195,"Out of 1,280 offers at those prices",19,color=grey)
    text(780,195,f'Out of {ref["worthwhile"]:,} profitable opportunities',19,color=grey)
    for i,(name,r) in enumerate(zip(NAMES,data)):
        y = 243+52*i
        text(44,y,name,23,True)
        bar(310,y,r["high_buy"],1280,rust)
        bar(780,y,r["useful"],ref["worthwhile"],teal)
        description.append(f'{name} bought {r["high_buy"]} checks at or above the limit '
                           f'and {r["useful"]} profitable checks. Income changed by {sign(r["gain"])} credits '
                           f'and meals by {sign(r["meal_change"])} compared with never checking.')
    rect(44,430,1152,2,"#cedbd6")
    text(44,474,"Compared with never checking",26,True)
    text(830,474,"Supplier income",22,True,"end")
    text(1150,474,"Meals delivered",22,True,"end")
    for i,(name,r) in enumerate(zip(NAMES,data)):
        y = 519+39*i
        text(44,y,name)
        text(830,y,sign(r["gain"]),23,True,"end")
        text(1150,y,sign(r["meal_change"]),23,True,"end")
    rect(44,660,1152,2,"#cedbd6")
    text(44,699,"The automatic rule skips at or above the limit. At lower prices it uses the plain answer.",20,color=grey)
    text(44,731,"Totals are expectations on fictional sales. A profitable check raises expected supplier income after the fee.",20,color=grey)
    ET.SubElement(svg,"desc",id="desc").text = " ".join(description)
    ET.indent(svg)
    return ET.tostring(svg,encoding="unicode")+"\n"


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--output",type=Path)
    a = p.parse_args()
    if a.test:
        calls = d.decode_calls(d.synthetic(),True)
        source = chart(panel(calls,d.policies(calls)))
        d.require(source.count("bought 0 checks at or above")==4,"cost-aware fixture")
        ET.fromstring(source)
        print("Matched denominators and cost-aware policy chart verified")
    else:
        source = chart(panel(*d.recorded()))
        if a.output:
            with a.output.open("x",encoding="utf8") as stream:
                stream.write(source)
        else:
            saved = d.HERE.parent/"docs/studies/checklimit.svg"
            d.require(saved.read_text(encoding="utf8")==source,"chart drift")
            print("All four policies match the published chart")
