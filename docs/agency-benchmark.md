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

## Proposed live comparison

After a single opt-in on the original lab save, collect advance decisions for the pinned household's adults. The existing intervention permits only a single buying-update delay. The game selects shoppers, items and prices. Use a maximum of two distinct eligible requests. A retry cannot become the next opportunity. A missing or expired response leaves the game in control. Discard decisions on scope changes. No trial save.

Score a simple needs-first rule on the same facts. It allows if resources are at or below one tenth of daily use, or if cash less prior-day shopping covers rent. Otherwise it defers. It is a comparator, not a policy target for the model. Report the rule as hypothetical when only the model's action is applied.

Track the original update, the retry 16 frames later, and cash and resources at the first buying update at least ten game minutes after the retry. For a still identifiable counterparty, report its later net cash separately from the cash change around the original request. Record missing values, dropped decisions and any changes to the roster or role. Distinguish two independent requests from a reloaded future. One session cannot identify a welfare effect.
