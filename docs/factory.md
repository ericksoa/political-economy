# Who gets the gains from a new machine?

A factory installs one machine. Its output per paid hour rises by 60%. Who can afford more goods? Who gets the dividends? If the town votes for relief, who pays?

This is a hand-worked test with fictional whole dollars. Each column starts from the same balances. We stipulate quantities, prices and payments so an observer can follow the money. None of these numbers estimates a real effect or commits the project to a theory of wages, taxation or voting.

## Opening position and timing

Worker households and outside owners each hold $300 at one bank. The factory and the treasury each hold $200. The equipment seller has one machine and no deposit. Deposits total $1,000. The bank starts with $1,000 in reserves, zero loans and zero equity. Its zero equity simplifies the arithmetic and would be unsuitable for studying bank solvency. The factory has ten unsold units and enough nonfinancial assets to operate in either case.

1. In the automation branches, the bank creates a $200 loan and deposits $200 into the factory's account. The factory pays the seller $200 for the machine. One machine changes hands. The deposit moves to the seller and the debt stays with the factory.
2. The factory produces and pays $200 of payroll. Worker households now have $500 and buy 80 units. Outside owners buy 20. The factory pays the remaining wages from sales receipts. Paying the full payroll before any sale would require an extra $200 in B or $100 in the other cases. No overdraft, imports, losses, returns or other purchases occur.
3. The factory pays the bank $40 of principal and $10 of interest if it borrowed. It pays a toy levy of one fifth of sales less wages and interest, then distributes $100. This levy leaves inventory valuation and depreciation out of its base. It does not measure economic profit.
4. In the relief branch alone, a proposal goes to a vote after the market closes. The treasury pays $60 to workers only after authorization and payment. No voter changes any earlier transaction.

## Four runs that fit on paper

| Quantity during the period | B · Baseline | A · Automation | D · Worker dividend | R · Paid relief |
|---|---:|---:|---:|---:|
| Paid hours at $5 | 80 | 60 | 60 | 60 |
| Physical output | 100 | 120 | 120 | 120 |
| Units sold | 100 | 100 | 100 | 100 |
| Price per unit | $6 | $5 | $5 | $5 |
| Sales receipts | $600 | $500 | $500 | $500 |
| Payroll | $400 | $300 | $300 | $300 |
| Levy | $40 | $38 | $38 | $38 |
| Dividend to workers / outside owners | $0 / $100 | $0 / $100 | $50 / $50 | $0 / $100 |
| Relief paid | $0 | $0 | $0 | $60 |

The automation comparison changes several inputs together. **A minus B** measures the accounting consequences of that bundle. **D minus A** moves half the dividend to workers while keeping total dividends fixed. This isolates a distributional right, leaving acquisition costs, voting rights and governance unspecified. **R minus A** holds ownership constant and spends past public savings. D and R are separate branches.

| Closing observation | B | A | D | R |
|---|---:|---:|---:|---:|
| Worker deposits | $220 | $200 | $250 | $260 |
| Outside owner deposits | $280 | $300 | $250 | $300 |
| Factory deposits | $260 | $212 | $212 | $212 |
| Equipment seller deposits | $0 | $200 | $200 | $200 |
| Treasury deposits | $240 | $238 | $238 | $178 |
| **Total deposits** | **$1,000** | **$1,150** | **$1,150** | **$1,150** |
| Loan outstanding | $0 | $160 | $160 | $160 |
| Bank equity | $0 | $10 | $10 | $10 |
| Unsold units | 10 | 30 | 30 | 30 |
| Machines at factory / seller | 0 / 1 | 1 / 0 | 1 / 0 | 1 / 0 |

## Reconcile branch A

- **Labor.** Output per paid hour rises from 100/80 = 1.25 to 120/60 = 2. The payroll falls by $100. The workers save $80 on the same basket. Their closing balance is $20 lower than in B. Hours alone cannot distinguish shorter shifts from layoffs.
- **Purchasing power.** Dividing workers’ closing cash by the posted price gives 40 units in A ($200 / $5) and about 36.7 in B ($220 / $6). This one-good index rises as cash falls. Actual stock limits additional purchases to at most 30 and 10 units respectively. Housing expenses and future employment would also matter for any welfare claim.
- **Factory cash.** The levy is ($500 − $300 − $10) / 5 = $38. Closing cash is $200 + $200 − $200 + $500 − $300 − $40 − $10 − $38 − $100 = $212. The principal repayment reduces debt. The machine remains an asset.
- **Goods.** Opening inventory of 10 plus 120 produced less 100 sold leaves 30. Counting production as sales invents 20 sales this period.
- **Bank.** Net deposits increase by $200 − $40 − $10 = $150. Loan repayment extinguishes $40 of principal. Interest increases bank equity by $10. Closing assets of $1,000 + $160 exactly match $1,150 in deposit liabilities plus $10 in equity. The [Bank of England explanation of deposit creation](https://www.bankofengland.co.uk/quarterly-bulletin/2014/q1/money-creation-in-the-modern-economy) gives the institutional context. Interbank payments and defaults would require additional accounting.
- **Public funds.** In R the treasury closes at $200 + $38 − $60 = $178. Its deficit is $22, financed by drawing down deposits. Borrowing another $22 would count the funding twice if the close stayed $178 and nothing else changed.

## From a vote to an observable consequence

For a paper exercise, imagine 12 eligible residents, nine ballots cast, five yes and four no. Turnout is 75%. A simple majority of ballots cast passes the proposal. A majority of all eligible residents fails it. Neither voting rule has been selected for the simulator.

With a passing vote but delayed payment, workers still have $200 and the treasury $238 at the observation time. Only settlement produces R. A portal that shows $260 at the announcement would move the payment backward in time. A credible political experiment could record both expectations at announcement and actual spending after payment.

If workers spend 80 cents and owners 30 cents of the next dollar, D implies $50 × (0.80 − 0.30) = $25 more planned spending than A. Equal propensities give zero. Scarce inventory or a price increase can break the link between plans and consumption. These are hypotheses for a later period. Neither amount enters this period's books.

## Check the arithmetic

From the repository root, run `python3 -B test_factory.py`. The [eight standard-library tests](../test_factory.py) cover four closing positions and four deliberately corrupted copies. They catch a dividend credited to the wrong group, missing inventory, an interest payment treated as principal and relief paid without a treasury debit. The election and future spending examples above remain paper exercises. The checks neither launch the game nor deploy agents.

The example omits a complete valuation of productive capital, changes in asset prices, defaults, other cities and the rest of the household basket. A full balance sheet or a national-income estimate cannot be inferred from these cash flows.
