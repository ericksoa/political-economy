"""Check Census R2026Q4 row keys and status flags only. See docs/qwi-coverage.md."""

import argparse
from collections import defaultdict
import csv
import gzip
import hashlib
from pathlib import Path


SOURCES = {
    "wa": ("53033", "66d8ae44af9cca2456dc13f25a9e5fadf8e57c080d69f6149d7d3ef433ac7421"),
    "ca": ("06037", "35ad1886fc3b25fb1a0cb0836ff1ff516f1b4f040d87cfd9d1604f1bdb204a68"),
}
FILTERS = {
    "periodicity": "Q", "seasonadj": "U", "geo_level": "C",
    "ind_level": "S", "industry": "31-33", "ownercode": "A05",
    "sex": "0", "agegrp": "A00",
}
MEASURES = ("EmpTotal", "HirA", "Sep", "EmpS", "EarnS")
FLAGS = tuple("s" + field for field in MEASURES)
ACCEPT = {"1", "6", "10"}
KNOWN = ACCEPT | {"-2", "-1", "5", "7", "9", "11", "12"}


def quarters(county):
    # Skip the two boundary quarters. California has no calibration rows.
    for year in range(2019 if county == "53033" else 2023, 2025):
        for quarter in range(1, 3 if year == 2022 else 5):
            yield str(year), str(quarter)


def scan(stream, county):
    rows = csv.reader(stream, strict=True)
    header = next(rows, [])
    select = dict(FILTERS, geography=county)
    required = (*select, "year", "quarter", *MEASURES, *FLAGS)
    if any(header.count(name) != 1 for name in required):
        raise ValueError("Missing or ambiguous QWI columns")
    # Check measure names in the header. Never reference their data columns.
    filters = [(header.index(name), value) for name, value in select.items()]
    year, quarter = header.index("year"), header.index("quarter")
    statuses = [header.index(name) for name in FLAGS]
    target = set(quarters(county))
    found = defaultdict(list)
    count = 0
    for count, row in enumerate(rows, 1):
        if len(row) != len(header):
            raise ValueError(f"Incorrect column count at data row {count}")
        key = row[year], row[quarter]
        if key not in target or any(row[i] != value for i, value in filters):
            continue
        flags = [row[i].strip() for i in statuses]
        found[key].append(tuple(flag if flag in KNOWN else "unknown" for flag in flags))
    return count, found


def check(path, county, expected):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    print(path.name, path.stat().st_size, "bytes", digest.hexdigest())
    if digest.hexdigest() != expected:
        raise ValueError("Archive differs from the recorded R2026Q4 download")
    with gzip.open(path, "rt", encoding="utf-8-sig", newline="") as stream:
        count, found = scan(stream, county)
    print(count, "data rows")
    print("county quarter matches", *FLAGS)
    complete = True
    for key in quarters(county):
        matches = found.get(key, [])
        print(county, "Q".join(key), len(matches), *[" ".join(flags) for flags in matches])
        if len(matches) != 1 or not ACCEPT.issuperset(matches[0]):
            complete = False
    return complete


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="Directory with both original .csv.gz files")
    directory = parser.parse_args().directory
    success = True
    for state, (county, digest) in SOURCES.items():
        archive = directory / f"qwi_{state}_sa_f_gc_ns_op_u.csv.gz"
        if not check(archive, county, digest):
            success = False
    raise SystemExit(0 if success else 1)
