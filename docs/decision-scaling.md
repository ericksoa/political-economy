# How much inference does a city need?

**Research proposal.** Can five million individually represented residents respond to a shock without losing the differences between them? The first test is whether a smaller model can make a job choice faster while remaining more sensitive to wages and effort than to the order of the offers. Five million is a capacity target. The [live production pilot](production.md) involved 30 residents from 20 households.

## Measured starting point

The [frozen comparison](studies/2026-12-30-decision.md) used 480 paired inputs. On one RTX 5090, Decision returned valid choices at 31.45 per wall second including startup, versus 5.88 for Mini. Decision’s labor pay response exceeded its order response. Its effort response failed the predeclared screen. This rules out treating score imitation alone as a training target. See [measurements and limitations](studies/2026-12-30-decision-results.md).

In the [separate queue study](studies/2026-12-30-scale.md) 1,000 distinct synthetic checkout requests took 27.86 seconds, about 35.9 per second. The p95 queue wait reached 26.4 seconds despite 28.3 ms p95 service. Under the illustrative five-million demand below, that single serial path would have to avoid over 97% of fresh calls or increase measured capacity to keep pace. This is a workload gap, not a GPU-count recommendation. There is no measured GB300 scaling factor.

In the [separate plan-reuse trace](decision-live.md#separate-exploratory-startup-and-plan-reuse-checks), the existing same-person freshness check avoided 80 of 180 requests with identical scores. That is a result for a designed sequence of repeated inputs. Measure the hit rate again during a hiring shock and report stale-plan rejection by subgroup before forecasting savings.

Asking two independent arithmetic questions about one household together cut measured request time from 669 to 409 ms across 16 cases, with identical labels and no reported token savings. Recheck every answer distribution and decision outcome before enabling this for resident choices. Keep cross-person requests isolated. No serving change or training run is implied by this measurement.

## Start with one worker

Imagine a worker who accepted a job yesterday. The next morning, following that plan costs no new model call. A pay cut, a move, a competing offer or an expiring contract can make the choice worth revisiting. A model can score the available options before anyone speaks. A conversation with a union organizer might change what the worker knows and trigger a new choice.

Test four ways of spending computation on this sequence.

| Work | Proposed method | Failure to look for |
| --- | --- | --- |
| Continue an existing plan | Reuse only for the same actor, information, options and policy version, within an explicit expiry. Keep scheduled reviews. | A missed shock or indefinitely stale job |
| Choose among feasible actions | Score legal options with Nemotron 3.5 Decision or a smaller trained model. Keep individual circumstances and memory. | Identical choices despite different constraints, or a preference that follows the first label |
| Deliberate or communicate | Generate language for negotiation, persuasion or an unfamiliar situation. Pass only information the recipient could learn. | A conversation reveals hidden facts or silently changes a contract |
| Apply an action | Recheck identity, eligibility and resources. Reconcile both accounts and the relevant goods or obligations. | A late answer, duplicate payment or unfunded promise |

An actor’s history, opportunities and access to inference must be the same whether a viewer follows them or someone else. Compare the same shocks with different camera selections. Track changes in invitations, inference allocation, missed deadlines and outcomes against the variation in repeated unchanged runs.

## Which decisions deserve more computation?

The [deliberation study](deliberation.md) varies the information a resident sees separately from the work a model spends on a fresh answer. It also tests plan reuse and a population with different habits. A fast scorer can be a useful reference even if the runtime has no verifiable effort control. Comparing two different models cannot isolate the cost or benefit of thinking longer.

In the [first household pilot](studies/2027-01-01-effort-results.md), the same Qwen3 checkpoint took a median 156 ms per call at the lower limit and 509 ms at the higher limit across all displays and repeats. Its longer budget delivered fewer fully repaid meals in all four display groups. The separate Decision scorer took a median 27 ms and improved when shown price plus fee. Test menu sensitivity on new cases before translating these isolated costs into an allocation rule.

Measure the fraction of opportunities that need a fresh answer, the work per answer and the cost of deciding when to reconsider. Compare selective reasoning with randomly spending the same extra compute. Keep the same residents in the denominator through shortages, moves and timeouts. A lower average cost can conceal an entire district’s missed deadlines.

## Post-training program

The [Mini audit](studies/2026-12-30-results.md) found that reversing two clauses reversed all 12 job rankings. A smaller model that copies this behavior perfectly would be a poor economic model. Keep the [matched Decision comparison](studies/2026-12-30-decision.md) intact. Once its results are inspected, retire those cases from confirmatory use.

### 1. Build independent evidence for learning and evaluation

For each example, keep the facts available at decision time, feasible options and their meanings, choice, source, sampling weight and any later observed outcome. Exclude future outcomes from inputs. Distinguish observed human choices, experimental rules, synthetic probes and model scores. A scripted eligibility rule can verify legality. It cannot tell us whether a worker wanted a job. Use only examples with appropriate rights and documented provenance.

Split by household and firm, then reserve later periods, places and unfamiliar shocks for testing. Keep paraphrases, reordered offers and alternate futures of one example in the same split. Use separate training, model-selection, probability-calibration and untouched test sets. Record the exact splits before training. [Quarterly labor flows](labor-validation.md) can test aggregate predictions where coverage permits. They cannot label an individual negotiation or vote.

### 2. Compare one optimization at a time

| Experiment | What changes | What to measure |
| --- | --- | --- |
| Baselines | Compare unchanged Decision 8B, Mini, a simple rule and a fitted probabilistic choice model on the same information. | Quality and cost by task, including invalid or late decisions |
| Low-rank adaptation (LoRA) | Start from the BF16 Decision checkpoint. Train a small set of additional weights on job choices. Pair economic contrasts with randomized offer order, labels and neutral paraphrases. | Whether pay and workload effects survive rewording and transfer to new employers |
| Distillation | Train a smaller model on the teacher’s full option scores. Compare observed labels alone, teacher scores alone and a weighted mixture where labels exist. Tune weights on validation cases only. | Cost per valid choice, teacher agreement and independent predictive accuracy, reported separately |
| Specialization | Compare a shared student model against separate models for frequent choices. Start with labor and checkout. Extend to housing, voting, investment and social interactions only where the evidence supports it. | Include routing, model changes, memory pressure and lost batching opportunities in the cost |
| Quantization | Compare each promising model with its lower-precision export on identical inputs. Test NVFP4 where supported. Check label mapping and scores after export. | Probability drift, changed actions and peak memory alongside throughput |
| Selective use of a larger model | Compare running the smaller model alone, routing hard cases to the larger one and using the larger model throughout. Keep a random audit sample of apparently easy cases. | Error versus the fraction escalated, including confident mistakes and the cost of both calls |

LoRA can reduce **training** cost. A merged adapter still uses the base model at inference. Distillation, shorter inputs, quantization and skipping redundant work are separate candidates for reducing the cost of running the city. Record training time and GPU hours. Divide training cost by the measured saving per applied decision to estimate how many decisions would recover it. If the saving is zero or negative, there is no break-even point.

Use the [NeMo AutoModel Decision recipe](https://docs.nvidia.com/nemo/automodel/recipes-e2e-examples/nemotron-3-5-decision) as a starting point. Confirm the training environment, peak memory, supported export and local serving path with a small round trip first. NVIDIA’s [NVFP4 model card](https://huggingface.co/nvidia/NVIDIA-Nemotron-3.5-Decision-8B-NVFP4) distinguishes the training checkpoint from the inference export. Record the actual runtime and precision for every result.

### 3. Check behavior before increasing throughput

For the first labor study, hold the local offer fixed. Independently raise the other job’s wage, increase its effort and reverse its presentation. Compare the signed change in the share choosing that job with the reversal rate under presentation changes and identical repeats. Check acceptance separately from ranking. Include refusals and cases where only one offer remains.

Where observed choices exist, evaluate probability calibration with Brier score or log loss and reliability plots. Compare maximum-score choice and seeded sampling separately. A model score does not establish the frequency of human behavior. Where labels are missing, report sensitivity and uncertainty only.

Before opening a new test set, specify the main outcome, meaningful effect, tolerable degradation, subgroup checks and repeat budget. Retain difficult cases such as severe shortages, unemployment and rare refusals. Check both individual choices and downstream wages, purchases, defaults and votes across matched runs. Keep the simpler model if extra computation brings no demonstrable benefit. Reject a faster version if it erases a material response, changes the policy conclusion beyond the declared margin or breaks accounting.

## Measure what actually scales

Start with the [serial checkout study](studies/2026-12-30-scale.md). Then compare fresh calls, event-triggered reuse, batching independent requests and grouping independent questions about one state. Do not combine private information across residents. A counteroffer must wait for the employer’s offer. Test lunchtime peaks, simultaneous elections and layoffs alongside ordinary traffic.

| Stage | Population and setting | Evidence to advance |
| --- | --- | --- |
| Replay | 20, 100, 500 and 1,000 synthetic household requests | Identify the first missed deadline and the cause. Measure startup, queue time and valid replies separately. |
| Individual simulation | 1,000 → 10,000 → 100,000 distinct residents | Verify histories, coverage by group, settlement and response to shocks under repeated runs. Count model calls per applied choice. |
| Metropolitan simulation | 1 million → 5 million distinct residents | Measure sustained progress, peak memory, failure recovery, congestion and the cost of repeated policy comparisons. Report where scaling stops. |
| Game integration at each feasible size | Measure native residents, active travelers and people visible at once separately. | Compare game only, observation and active control. Measure frame times and simulated time per real hour. Document any population represented outside the game. |

**Illustrative demand.** At one simulated day per real hour, five million people making one fresh model choice each require about 1,389 choices per second on average. Ten choices each require about 13,889. For one choice each, four equally loaded GPUs would need about 347 choices per second apiece before retries, peaks, language generation or coordination costs. These are workload calculations. No GPU count or native Cities II population has been demonstrated at that scale.

Count eligible opportunities, plans reused, fresh questions, model requests, valid replies, actions applied on time and verified settlements separately. A request can contain several questions. A decision can require several calls. Report median and 95th-percentile delay from eligibility, unsent work, retries, GPU seconds per applied decision and total cost per simulated day. Compare one and multiple GPUs only after identifying whether inference, game simulation, pathfinding or coordination limits progress.

For each stage preserve the model and dataset revisions, seeds, run order, hardware, timing, failed cases and accounting checks. Link the evidence to the [research milestones](work.md) and the [population definitions](city-and-scale.md#what-five-million-means). Publish only material cleared for sharing.
