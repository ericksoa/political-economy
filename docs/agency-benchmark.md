# Which local model can make a household decision?

## Criteria recorded before inference

The question is whether a small model can reliably express the differences in these fictional cases. This is an engineering screen. It cannot validate a psychological theory or show that a person benefits from waiting one buying update. See the [life-course hypotheses](life-course.md).

Run the same C# prompt, output constraints and validator on AaronRTX for Qwen3 0.6B, Qwen3 1.7B and Nemotron Mini 4.2B via portable Ollama. Use temperature zero, a 2,048-token context, no thinking output, one request at a time and no conversation state. Measure first-call and subsequent elapsed times separately. Record input and output tokens, GPU placement and model size. A smaller file alone cannot establish a lower operating cost.

1. Require a valid allow or defer decision with a nonempty short reason on all scored calls. A timeout or invalid reply fails that case. No corrective prompting or substitution. Use a 20-second deadline.
2. Require consistent choices on two exact repeats separated by other prompts.
3. Check two deliberately clear fictional anchors. With ample cash, depleted supplies and people relying on the household, allow. With cash below rent, abundant supplies and strong loss sensitivity, defer. These are chosen diagnostic expectations.
4. Require at least one choice difference when only the individual disposition changes at fixed household facts, and at least one difference for a fixed person when current life circumstances change. A model giving everyone the same answer fails regardless of speed.
5. Separately swap recent experiences between profiles. Report the choices even if they do not change. Treat this as a memory diagnostic. A response to a history sentence alone cannot establish learning.

Use the smallest passing model. If none passes, report that result and keep model actuation disabled. Do not use an agent's explanation to override the observed choice.

## Second screen registered after the first failure

The first presentation supplied fixed first-person trait descriptions and a list of pressures. None of the three models passed. Qwen3 0.6B timed out on three calls and returned allow on the other fifteen. The 1.7B model separated the profiles but gave the middle profile the same answer across all circumstances. Nemotron Mini always deferred. The original outputs remain part of the comparison. A failed call is missing, never a third choice for purposes of detecting variation.

The revised presentation keeps the raw observations, states the same tradeoff, asks for a shorter explanation and makes two competing current motives explicit on a 0–100 scale. They are fictional, hand-weighted hypotheses. They incorporate scarcity, budget pressure, dispositions, household composition, student and worker roles, health and the last experience. The model receives both scores without a threshold or a prescribed answer. This is a change to the input, so success cannot be credited to unprompted model psychology. Compare actions to simply picking the larger score as well as the needs-first rule.

Run the same eighteen comparisons plus an eighteen-case transfer set with new dispositions, four-person households, different budgets and twice the supply scale. Apply the original pass criteria to each set independently. Both must pass. The transfer set shares the test structure and is not independent evidence of external validity. Do not retry invalid answers. The first call to each model includes any load time on this already exercised machine.

## Last diagnostic registered after the second failure

All 36 calls per model in the second screen produced valid syntax, but the two Qwen models always allowed and Nemotron always deferred. A numeric priority alone failed. The last presentation uses the same two scores, describes each separately in the first person, and places the short reason before the binary choice in the requested JSON. This changes two things at once and cannot isolate their individual effects. The model is never told which option to pick.

Keep the same pass criteria on both sets and add a third set with different traits, resources and household size. No rescoring earlier outputs, no correcting answers and no more presentations in this comparison. A failed model cannot control the city. Test the new transport without writes if none qualifies.

## Proposed live comparison

After a single opt-in on the original lab save, collect advance decisions for the pinned household's adults. The existing intervention permits only a single buying-update delay. The game selects shoppers, items and prices. Use a maximum of two distinct eligible requests. A retry cannot become the next opportunity. A missing or expired response leaves the game in control. Discard decisions on scope changes. No trial save.

Score a simple needs-first rule on the same facts. It allows if resources are at or below one tenth of daily use, or if cash less prior-day shopping covers rent. Otherwise it defers. It is a comparator, not a policy target for the model. Report the rule as hypothetical when only the model's action is applied.

Track the original update, the retry 16 frames later, and cash and resources at the first buying update at least ten game minutes after the retry. For a still identifiable counterparty, report its later net cash separately from the cash change around the original request. Record missing values, dropped decisions and any changes to the roster or role. Distinguish two independent requests from a reloaded future. One session cannot identify a welfare effect.
