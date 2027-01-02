"""Copy exactly the original model calls up to and including the first ballot."""
import argparse
import os
from pathlib import Path

from verify_month import check, parse, verify


def copy_votes(month, source, destination):
    data = parse(month.read_text(encoding="utf8"))
    raw = source.read_bytes().splitlines(keepends=True)
    tape = [parse(line.decode("utf8")) for line in raw]
    verify(data,tape)
    check(not data["opposite"],"expected original branch")
    n = next(i for i,r in enumerate(tape) if r["id"].startswith("3/contact/"))
    check(sum(r["id"].startswith("3/vote/") and not r["id"].endswith("/shadow")
              for r in tape[:n])==20,"incomplete vote")
    with destination.open("xb") as f:
        f.writelines(raw[:n])
    print(n,"calls shared through the vote")


if __name__=="__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("month",type=Path)
    p.add_argument("tape",type=Path)
    p.add_argument("out",type=Path)
    a = p.parse_args()
    os.umask(0o077)
    copy_votes(a.month,a.tape,a.out)
