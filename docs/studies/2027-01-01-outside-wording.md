# Does saying nothing produce the same answer as saying no?

**Exploratory supplier check · 1 January 2027 UTC.** The [notice comparison](2027-01-01-outside.md) showed 112 fewer dinners when only the supplier learned about the renewal path in the primary setting. Its comparison sentence said a refusal ended these talks. This is different from omitting all information about renewal. Freeze this new [wording check](../../research/notice_wording.py) before scoring. Keep the original results unchanged.

## Which decision is held fixed?

Give the supplier the very same one-credit counteroffer in **every** format, regardless of whether that counter arose in a particular negotiation. Ask only for accept or refuse. No buyer, courier or customer acts and no money changes hands. Include all eight contracts where a renewal could arrive by closing, six orientations and four input presentations. These are 192 named questions per version. For the role-only sensitivity remove duplicate copies of each prompt, leaving eight contracts × four presentations = 32 questions per version.

| Version | Description |
| --- | --- |
| Final | Reuse “A refused counter ends these talks.” |
| Silent | Delete only that sentence. |
| Forbidden | Explicitly state that the seller is not allowed to repeat the original offer, while describing what that offer would allow. |
| Allowed | Remove only the word “not” from Forbidden. |
| Announced | Reuse the full voluntary renewal clause from the earlier notice test. |

The main diagnostic compares refusals with Announced versus Silent for named shops. If the increase disappears or reverses, the earlier difference may rely on explicit finality. Compare Final with Silent to measure the deletion effect. Compare Allowed with Forbidden to test sensitivity to the permission itself. If refusal changes little on the one-word contrast but differs under equivalent formulations, do not characterize the effect as robust recognition of a strategic opportunity. The hypothetical new offer remains mentioned in both members of the one-word comparison. Do not pool these replies with completed negotiations.

## Replay

Shuffle the five versions inside each block and the order of the blocks with seed 20270117. Verify each reply against the exact prompt, maximum score, choice mapping and 20-second deadline. Report failures without retries, conditional counts, matched changes, scores on previously reached questions and cost. Use the same [pinned model and runtime](2027-01-01-outside.md#execution-and-replay) in a fresh session. The cases have already been studied and this diagnostic is exploratory.

`python3 -B research/notice_wording.py --test --prepare wording.tsv` produces 1,120 unique questions with SHA-256 `68f55553d579f00d004dfc96f62800574e85fd167f814a893700d0ef66958579`. The [runner](../../mod/CivicObserver/Tests/Transfer.cmd) takes that schedule and `--check` or a fresh output path. With the two earlier studies' exports present, import once using `python3 -B research/notice_wording.py --ingest wording-replies.csv`. Run `python3 -B research/notice_wording.py` for the offline report.
