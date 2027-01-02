"""Static figure of purchases at all six prices with the same axes for each presentation."""
import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

from verifyprice_results import curves, demand, panel, d


def rows(g):
    return [[demand(curves(g,(unit,scale,frame)))["counts"] for frame in d.FRAMES]
            for scale in d.SCALES for unit in d.UNITS]


def chart(data):
    d.require(len(data)==4 and all(len(pair)==2 for pair in data) and
              all(len(a)==6 and all(0<=v<=256 for v in a) for pair in data for a in pair),"grid drift")
    root = ET.Element("svg",xmlns="http://www.w3.org/2000/svg",width="1260",height="964",
                      viewBox="0 0 1260 964",role="img",**{"aria-labelledby":"title desc"})
    ET.SubElement(root,"title",id="title").text = "Who pays to check a forecast?"
    heads = ["Credits","Hundredths of a credit","Credits, all amounts ×10","Hundredths, all amounts ×10"]
    ET.SubElement(root,"desc",id="desc").text = (
        "Number of purchases in 256 offers at each base fee of 0, 0.10, 0.50, 1, 1.50 and 2. "+
        " ".join(title+". Fee alone: "+", ".join(map(str,a))+". Fee with net payouts: "+
                 ", ".join(map(str,b))+"." for title,(a,b) in zip(heads,data)))

    def box(x,y,w,h,c):
        ET.SubElement(root,"rect",x=str(x),y=str(y),width=str(w),height=str(h),fill=c)

    def txt(x,y,value,size=20,weight=400,anchor="start",color="#142f3d"):
        node = ET.SubElement(root,"text",x=str(x),y=str(y),fill=color,
                             **{"text-anchor":anchor,"font-size":str(size),"font-weight":str(weight),
                                "font-family":"Arial, Helvetica, sans-serif"})
        node.text = str(value)

    colors = ("#007064","#bd5426")
    box(0,0,1260,964,"#fbfaf5")
    txt(40,55,"Who pays to check a forecast?",37,700)
    txt(40,98,"Purchases out of 256 matched offers at each fee. The calculator is equally accurate at every price.",23)
    for x,word,col in zip((40,356),("Fee alone","Fee plus the amount kept after payment"),colors):
        box(x,128,21,21,col)
        txt(x+34,146,word,22,700,color=col)
    for i,(title,series) in enumerate(zip(heads,data)):
        x = 40+(i%2)*607
        top = 189+(i//2)*338
        txt(x,top+21,title,25,700)
        zero = top+270
        for v in (0,128,256):
            y = zero-200*v/256
            box(x+45,y,526,1.6,"#a8baba")
            txt(x+38,y+6,v,17,400,"end","#536c75")
        for col,fee in enumerate(d.PRICES):
            center = x+88+col*87
            for j,values in enumerate(series):
                v = values[col]
                height = 200*v/256
                cm = center-18+j*36
                box(cm-16,zero-height,32,height,colors[j])
                box(cm-17,zero-height-25,34,21,"#fbfaf5")
                txt(cm,zero-height-7,v,18,700,"middle")
            txt(center,zero+30,f"{fee/100:.2f}",19,400,"middle")
    box(40,861,1175,2,"#ced7d4")
    txt(40,898,"Fees below each pair are in base credits. The bottom row multiplies every payment and fee by ten.",20)
    txt(40,933,"At 1.50 or 2.00, even perfectly correcting the worst mistake in this test costs more than it can save.",20)
    ET.indent(root)
    return ET.tostring(root,encoding="unicode")+"\n"


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    p.add_argument("--output",type=Path)
    args = p.parse_args()
    if args.test:
        grid = rows(panel(d.decode_calls(d.synthetic(),True)))
        d.require(grid==[[[128,120,72,8,0,0]]*2]*4,"cost gate")
        ET.fromstring(chart(grid))
        print("All eight fee series and chart structure checked")
    else:
        source = chart(rows(panel(d.recorded()[0])))
        if args.output:
            with args.output.open("x",encoding="utf8") as stream:
                stream.write(source)
        else:
            saved = d.HERE.parent/"docs/studies/verifyprice.svg"
            d.require(saved.read_text(encoding="utf8")==source,"chart drift")
            print("Published chart matches all 48 counts")
