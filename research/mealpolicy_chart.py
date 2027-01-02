"""Draw the four matched comparisons from the stored local model choices."""
import argparse
from math import ceil
from pathlib import Path
from xml.etree import ElementTree as ET

from mealpolicy_results import SETS, d, report

NAMES = {"none":"No subsidy","check":"Forecast checks","bonus":"Delivery bonus"}
PANELS = [("primary","credits","First eight markets"),("held","credits","Next eight markets"),
          ("primary","hundredths","First eight in hundredths"),("held","hundredths","Next eight in hundredths")]


def signed(value):
    if 0<abs(value)<0.005:
        return f"{float(value):+.2g}".replace("-","−")
    return ("0.00" if value==0 else f"{float(value):+.2f}").replace("-","−")


def chart(data):
    root = ET.Element("svg",xmlns="http://www.w3.org/2000/svg",width="1280",height="842",
                      viewBox="0 0 1280 842",role="img",**{"aria-labelledby":"title desc"})
    ET.SubElement(root,"title",id="title").text = "Which subsidy delivered more meals?"
    ink,muted,teal,blue = "#103644","#48626e","#007567","#3b579a"

    def box(x,y,w,h,color):
        ET.SubElement(root,"rect",x=str(x),y=str(y),width=str(w),height=str(h),fill=color)

    def txt(x,y,value,size=21,bold=False,anchor="start",color=ink):
        node = ET.SubElement(root,"text",x=str(x),y=str(y),fill=color,
                             **{"font-size":str(size),"font-weight":"700" if bold else "400",
                                "text-anchor":anchor,"font-family":"Arial, Helvetica, sans-serif"})
        node.text = str(value)

    def quantities():
        for tag,unit,label in PANELS:
            result = data[tag][unit]["expected"]
            d.require(result["budget"]==96,"unequal budgets")
            for a in ("check","bonus"):
                change = result["contrasts"]["none_"+a]
                yield label,a,change["meals"],result["arms"][a]["spent"]

    lines = list(quantities())
    limit = max(1,ceil(max(abs(float(x)) for _,_,x,_ in lines)))
    left = 549 if all(v>=0 for _,_,v,_ in lines) else 738
    box(0,0,1280,842,"#faf9f3")
    txt(44,60,"Which subsidy delivered more meals?",39,True)
    txt(44,103,"Expected change from no subsidy across 256 orders. Each group of eight markets had 96 credits available.",22)
    txt(44,156,"Same households and queue",21,True)
    txt(738,156,"Change in meals",21,True,"middle")
    txt(1214,156,"Credits spent",21,True,"end")
    ticks = ("0",f"+{limit/2:g}",f"+{limit}") if left==549 else (f"−{limit}","0",f"+{limit}")
    for x,label in zip((549,738,927),ticks):
        txt(x,189,label,18,False,"middle",muted)
    desc = []
    for i,(panel,a,delta,spent) in enumerate(lines):
        pos = i//2
        top = 202+pos*111
        color = teal if a=="bonus" else blue
        if i%2==0:
            if pos%2==0:
                box(34,top,1212,109,"#edf2f0")
            txt(51,top+61,panel,20,True)
            for x in (549,738,927):
                box(x,top,1,109,"#839b9d" if x==left else "#cfdbd9")
        y = top+39+(i%2)*44
        txt(329,y,NAMES[a],21,True,color=color)
        end = left+(927-left)*float(delta)/limit
        if delta:
            box(min(end,left),y-17,abs(end-left),20,color)
        txt(1040,y,signed(delta),23,True,"end",color)
        txt(1214,y,f"{float(spent):.2f}",22,False,"end")
        desc.append(f"{panel}, {NAMES[a]}, {signed(delta)} meals, {float(spent):.2f} credits spent.")
    box(44,671,1192,2,"#c6d4d4")
    txt(44,717,"Who got the money?",25,True)
    txt(44,755,"A check pays the verifier one credit. A delivery bonus pays the supplier one credit only if the meal arrives.",21)
    txt(44,797,"Rows in hundredths repeat the offers in different units. Each family paid eight credits on delivery.",20,color=muted)
    ET.SubElement(root,"desc",id="desc").text = " ".join(desc)
    ET.indent(root)
    return ET.tostring(root,encoding="unicode")+"\n"


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--output",type=Path)
    a = p.parse_args()
    if a.test:
        calls = d.decode_calls(d.synthetic(),True)
        source = chart(report(calls,d.ledger(calls)))
        ET.fromstring(source)
        d.require(source.count("0.00 meals, 96.00 credits spent")==4,"fixture drift")
        print("Four budgets and no-change cases verified")
    else:
        source = chart(report(*d.recorded()))
        if a.output:
            with a.output.open("x",encoding="utf8") as stream:
                stream.write(source)
        else:
            path = d.HERE.parent/"docs/studies/mealpolicy.svg"
            d.require(path.read_text(encoding="utf8")==source,"chart drift")
            print("All eight spending and meal changes agree")
