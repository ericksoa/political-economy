# Census coverage for the proposed labor test

**Checked 2026-12-30 UTC.** Each of the 30 county-quarters in the [proposed labor benchmark](labor-validation.md) has exactly one matching row. All 150 [Census status flags](https://lehd.ces.census.gov/data/schema/V4.14.0/label_flags.csv) were `1` (OK). This checks feasibility for two candidate counties. The choice of jurisdiction remains open under [issue 4](https://github.com/ericksoa/political-economy/issues/4).

| Proposed use | Workplace county | Inclusive quarters | Unique rows | Flags marked OK |
|---|---|---|---:|---:|
| Calibration | King, WA `53033` | 2019 Q1–2022 Q2 | 14/14 | 70/70 |
| Later period | King, WA `53033` | 2023 Q1–2024 Q4 | 8/8 | 40/40 |
| Geographic transfer | Los Angeles, CA `06037` | 2023 Q1–2024 Q4 | 8/8 | 40/40 |

The check matches unadjusted quarterly private manufacturing jobs across all sex and age groups combined, using the [proposed filters](labor-validation.md#reproduce-the-extract). It excludes 2022 Q3 and Q4 and uses Los Angeles only for the transfer period. The checker verifies the five indicator names in the header. It parses each CSV row but selects only row keys and `sEmpTotal`, `sHirA`, `sSep`, `sEmpS` and `sEarnS` for coverage. The proposal accepts flags 1, 6 and 10.

No indicator values were inspected, fitted or scored. A passing flag cannot establish positive denominators or eliminate disclosure noise. Before opening outcomes, freeze the [validation plan](validation.md), including the matching rules for simulated jobs and the treatment of missing values and zero denominators.

## Reproduce the check

Download the two original US Census Bureau Quarterly Workforce Indicators archives outside the repository. The hashes cover compressed bytes. Row counts exclude the header and precede filtering.

| R2026Q4 archive | Bytes | Data rows | SHA-256 |
|---|---:|---:|---|
| [qwi_wa_sa_f_gc_ns_op_u.csv.gz](https://lehd.ces.census.gov/data/qwi/R2026Q4/wa/qwi_wa_sa_f_gc_ns_op_u.csv.gz) | 129,241,666 | 3,048,462 | `66d8ae44af9cca2456dc13f25a9e5fadf8e57c080d69f6149d7d3ef433ac7421` |
| [qwi_ca_sa_f_gc_ns_op_u.csv.gz](https://lehd.ces.census.gov/data/qwi/R2026Q4/ca/qwi_ca_sa_f_gc_ns_op_u.csv.gz) | 218,127,644 | 4,401,918 | `35ad1886fc3b25fb1a0cb0836ff1ff516f1b4f040d87cfd9d1604f1bdb204a68` |

The all-firm records in the [Washington](https://lehd.ces.census.gov/data/qwi/R2026Q4/wa/version_qwi.txt) and [California](https://lehd.ces.census.gov/data/qwi/R2026Q4/ca/version_qwi.txt) version files identify the source builds.

```text
QWI_F WA 53 1990:1-2026:1 V4.14.0 R2026Q4 qwipu_wa_20261112_1640
QWI_F CA 06 1991:3-2026:1 V4.14.0 R2026Q4 qwipu_ca_20261105_1355
```

From the repository root run the [standard-library checker](../research/qwi_coverage.py) with Python 3.

```sh
python3 -B research/qwi_coverage.py /path/to/archive-directory
```

It prints one line per planned quarter with the match count and five flags. It exits unsuccessfully for a changed archive, malformed schema, missing or duplicate target row, or any flag outside the accepted set. A revised release requires a separate check.
