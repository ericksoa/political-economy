"""Rebuild the two dated question grids as a static, accessible figure."""
import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

from recency_results import TARGET, cube, design, matrix, require


def chart(grids):
    totals = tuple(sum(map(sum,g)) for g in grids)
    require(len(grids)==2 and all(len(g)==5 and all(len(row)==5 for row in g) for g in grids),
            "expected two complete grids")
    root = ET.Element("svg",xmlns="http://www.w3.org/2000/svg",width="1140",height="672",
                      viewBox="0 0 1140 672",role="img",
                      **{"aria-labelledby":"title desc"})
    ET.SubElement(root,"title",id="title").text = "Four payments, one failure"
    ET.SubElement(root,"desc",id="desc").text = (
        "Counts out of 192 for each failure date and list position. Failure dates run from "
        "day 18 through day 22 in rows. Columns run from first through last. "
        + " ".join(label+" "+" / ".join(", ".join(map(str,row)) for row in g)+"."
                   for label,g in zip(("Guaranteed sales","Purchases of evidence"),grids)))

    def box(x,y,w,h,fill,r=0):
        ET.SubElement(root,"rect",x=str(x),y=str(y),width=str(w),height=str(h),rx=str(r),fill=fill)

    def text(x,y,value,size=20,weight=400,anchor="start",color="#173341"):
        node = ET.SubElement(root,"text",x=str(x),y=str(y),fill=color,
                             **{"text-anchor":anchor,"font-size":str(size),"font-weight":str(weight),
                                "font-family":"Arial, Helvetica, sans-serif"})
        node.text = str(value)

    def cell(x,y,n,w=76,h=57):
        require(type(n) is int and 0<=n<=192,"invalid cell count")
        fill = "#"+"".join(f"{round(a+(b-a)*n/192):02x}" for a,b in
                            zip((231,239,235),(0,83,79)))
        box(x,y,w,h,fill,5)

    box(0,0,1140,672,"#fbfaf5",18)
    text(42,55,"Four payments, one failure",36,700)
    text(42,92,"Each cell counts 192 decisions across the same eight shop pairs and 24 ways to list the payments.",21)
    box(42,117,1056,2,"#d5ded8")
    for i,(title,g) in enumerate(zip(("Take the guaranteed sale","Buy another receipt"),grids)):
        x = 42+i*552
        text(x,164,title,26,700)
        text(x,196,f"{totals[i]:,} of 4,800 choices",19,400,color="#41646b")
        text(x+318,238,"Position in the list",19,700,"middle")
        text(x,270,"Failure",18,700)
        for j,s in enumerate(("First","2","3","4","Last")):
            text(x+156+j*80,270,s,18,700,"middle")
        for y,row in enumerate(g):
            top = 286+y*61
            text(x,top+35,f"Day {18+y}",20,700)
            for j,n in enumerate(row):
                cell(x+118+j*80,top,n)
                text(x+156+j*80,top+37,n,23,700,"middle","#ffffff" if n>=135 else "#092431")
    text(42,636,"Day 18 is oldest. Day 22 is newest. Today is day 23.",18,400,color="#41646b")
    text(702,636,"0",18,700,"end")
    for j in range(9):
        cell(715+34*j,617,j*24,32,22)
    text(1033,636,"192",18,700)
    ET.indent(root)
    return ET.tostring(root,encoding="unicode")+"\n"


def render():
    _,calls = design.recorded()
    require(all(r["status"]=="ok" for r in calls),"incomplete study")
    return chart([matrix(cube(calls,k)) for k in TARGET])


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--output",type=Path)
    args = p.parse_args()
    if args.test:
        source = chart([[[0]*5 for _ in range(5)],[[192]*5 for _ in range(5)]])
        require("4,800 of 4,800" in source and "0 of 4,800" in source,"count labels")
        ET.fromstring(source)
        print("Full and empty cells and XML checked")
    elif args.output:
        with args.output.open("x",encoding="utf8") as stream:
            stream.write(render())
    else:
        saved = design.HERE.parent/"docs/studies/recency.svg"
        require(saved.read_text(encoding="utf8")==render(),"published chart drift")
        print("Both matrices verified against the original decisions")
