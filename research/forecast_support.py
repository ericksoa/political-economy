"""Exploratory routing and benchmarks. No new model calls or changes to primary scoring."""
import argparse
from collections import Counter
from itertools import product

from forecast_results import BLOCKS, DISPLAYS, choices, d, index, preferred, require, score


def routed(panel,quote_support,contract_support):
    require(quote_support in d.SUPPORT and contract_support in d.SUPPORT,"bad aid label")
    # Contract prompts omit the check fee and quote. Only the observed outcome
    # links the two decisions. Replace the raw row for the selected stage only.
    out = {}
    for t in panel:
        if t.support=="raw":
            source = quote_support if t.stage=="quote" else contract_support
            out[t] = panel[t._replace(support=source)]
    return out


def alternatives(panel):
    for quote,contract in product(d.SUPPORT,repeat=2):
        yield f"{quote} check / {contract} contract",routed(panel,quote,contract)
    # For either process, compare with a supplier that never checks and follows
    # the forecast it would obtain by treating reliability as fixed.
    fixed = {}
    for t in panel:
        if t.support=="raw":
            fixed[t] = "skip" if t.stage=="quote" else preferred(d.benchmark("fixed",t.history).p_base)
    yield "assume fixed / no check",fixed


def stability(panel,p,s):
    """Do the same 24 presentations respond to the failure's date?"""
    result = Counter()
    for b,o in product(BLOCKS,DISPLAYS):
        old,new = (choices(panel,b,p,h,o,s,10)[1] for h in ("FPPPP","PPPPF"))
        result[old+"_"+new] += 1
    return result


def tests():
    panel = index(d.decode_calls(d.synthetic(),True))
    # Make only the synthetic raw questions default to taking three and never buying.
    for t in panel:
        if t.support=="raw":
            panel[t] = "skip" if t.stage=="quote" else "sure"
    base = score(panel,"fixed","raw",10)
    oracle = score(panel,"fixed","optimal",10)
    trials = [score(policy,"fixed","raw",10) for _,policy in alternatives(panel)]
    require(trials[0]==base and trials[3]==oracle,"marginal recovery")
    require(trials[1]["checks"]==0 and trials[1]["supplier"]==oracle["no_check_net"],
            "leak from contract to quote")
    require(trials[2]["checks"]==oracle["checks"] and trials[2]["supplier"]==3000-oracle["fee"],
            "unbilled or misrouted check")
    require(trials[4]["supplier"]==oracle["no_check_net"],"fixed reference")
    require(stability(panel,"fixed","aided")["risk_risk"]==24 and
            stability(panel,"switch","aided")["risk_sure"]==24,"endpoint count")
    print("Isolated stage substitutions, benchmark and date contrasts checked")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--test",action="store_true")
    if p.parse_args().test:
        tests()
    else:
        panel = index(d.recorded()[0])
        for process in d.PROCESSES:
            for support in d.SUPPORT:
                print("Oldest to newest failure",process,support,dict(stability(panel,process,support)))
        for label,policy in alternatives(panel):
            for process,price in product(d.PROCESSES,d.PRICES):
                v = score(policy,process,"raw",price)
                print(label,process,price,{k:round(float(v[k]),4)
                      for k in ("supplier","checks","meals","quote_loss","contract_loss")})
