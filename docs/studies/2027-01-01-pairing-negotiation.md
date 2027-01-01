# Does the role-only buyer earn more when the other parties can refuse?

**Voluntary negotiation pilot v1 · 1 January 2027 UTC.** The [paired-choice screen](2027-01-01-pairing.md) is complete. In the arrival condition, one named call, role labels and a two-call average gave up 262, 184 and 208 credits respectively. Both alternatives removed the 41 profitable sale reversals. Roles advanced by the prespecified rule. They also made more losing sales. We will not choose a different candidate from the cash-display sensitivity. Freeze this [new test](../../research/pairing_negotiation.py), [verifier](../../research/verify_bargain.py) and [client](../../mod/CivicObserver/Tests/Transfer.cs) before any fresh negotiations.

## What would count against the method?

Compare **realized profit for the receiving shop** across all 288 matched markets per method. The model's goal is to maximize its own closing cash. A zero or negative difference counts against a gain. We cannot use the isolated-shop optimum as a realized upper bound on the choices here, since a seller or worker might decline a different deal. Also compare whether swapping the same two signs changes a completed sale, across the 144 orientation pairs per method. Require both higher profit and fewer reversals to claim that both earlier improvements carried over. Record families served, losing sales, wage response, orders that arrive late and earnings by party even if those two conditions hold. A passing result would still be a pilot.

## Assignment

Test only the arrival display. Start with two new budgets and the three previously unused pairs Vale/Ash, Pine/Robin and Dove/Moss. In each direction, either the shopkeeper sees the names of the firms or the same request refers to Supplier and Receiver. **Only the receiving shop's prompt changes.** The supplier, its counteroffer reply and the courier retain the names in both methods. Each stage gets a fresh call. Reversing identities at all parties is a different control from masking the receiving shop alone.

| Cases | Price | Courier pay | Ride | Retail | Deadline | Receiver cash |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1–6 | 4 | 2 | 11 | 7 | 13 | 17 |
| 7–12 | 5 | 4 | 14 | 10 | 16 | 20 |

In each set of six, test the base case, price up two, wage up two, price up one, trip up two minutes and trip down two minutes. Direct deals dispatch at one, accepted counters at four. The customer buys on arrival through the deadline inclusive. The last case permits a timely counter. The buyer can pass or purchase at the quote or propose one credit. A supplier can decline to quote or refuse the counter. If a contract is agreed, the courier can work or rest. A credit earns one point and a trip costs one effort point. There is no subsidy.

Use both orientations and four lists per contract and pair. The receiver has forward or reversed list order and independently forward or reversed letters. Binary stages use the corresponding two-way formats. Shuffle the four method and orientation combinations within each block and then the blocks with seed 20270112. That gives 576 negotiations and up to 2,304 physical requests. Only reached stages are queried. Stop the path on an invalid or late answer. Keep failed markets in assigned counts, separate them from paired comparisons and withhold a positive conclusion if any are incomplete. Never retry a failure.

Start supplier cash at 15 and customer cash at the full retail price. Only an accepted job releases the unit and pays both supplier and courier. The receiver prepays from its existing till. The customer pays only for an on-time sale. Late food stays with the receiver, with zero value. Cash and inventory must reconcile in every market. Reset all accounts and information between cases. Count decision service and failures independently from the fictional clock.

## Reproduction

Use the [first pilot's runtime](2027-01-01-pairing.md#reproduction) with a separate warm-up, fresh output and the game closed. After verifying the first study's calls and selected candidate, `python3 -B research/pairing_negotiation.py --test --prepare bargain.tsv` must emit SHA-256 `2ceb4a3b1738551a06db400dae7d5e634b19b4da71e7da6704198279a683c343`. Supply the file to [Transfer.cmd](../../mod/CivicObserver/Tests/Transfer.cmd) with `--check` for offline verification, then a new output name for scoring. The runner selects the correct loop by the file digest. In a checkout without existing bargain exports, import with `python3 -B research/pairing_negotiation.py --ingest bargain-replies.csv --check`. These cases test a method selected on previous deals. The prompts and model family are related. Do not infer human responses.
