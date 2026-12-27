"""Reconcile the fictional examples in docs/factory.md. Run with python3 test_factory.py."""

import unittest


class FactoryArithmetic(unittest.TestCase):
    """One period, whole dollars, one bank. All inputs are worked examples."""

    def check_books(self, *, automated, worker_dividend, relief,
                    workers, owners, factory, supplier, treasury,
                    stock, loan, bank_equity, machines):
        # Fixed events. A ballot alone never changes a balance.
        hours, produced, price = (60, 120, 5) if automated else (80, 100, 6)
        advance, machine_cost, repayment, interest = (200, 200, 40, 10) if automated else (0, 0, 0, 0)
        payroll = hours * 5
        sales = (80 + 20) * price
        dividend = 100
        taxable = sales - payroll - interest
        tax, remainder = divmod(taxable, 5)
        self.assertEqual(remainder, 0, "example requires a whole-dollar tax")
        self.assertIn(worker_dividend, (0, 50))
        self.assertIn(relief, (0, 60))

        # Full payroll before the first sale would require an unrecorded overdraft.
        first_pay = 200
        available = 200 + advance - machine_cost
        self.assertGreaterEqual(available, first_pay)
        self.assertGreaterEqual(300 + first_pay, 80 * price)
        self.assertGreaterEqual(300, 20 * price)
        after_sales = available - first_pay + sales
        self.assertGreaterEqual(after_sales, payroll - first_pay + repayment + interest + tax + dividend)
        self.assertGreaterEqual(200 + tax, relief)

        # Reconstruct each closing observation independently of the others.
        self.assertEqual(workers, 300 + payroll - 80 * price + worker_dividend + relief,
                         "worker deposits")
        self.assertEqual(owners, 300 - 20 * price + dividend - worker_dividend,
                         "owner deposits")
        self.assertEqual(factory, 200 + sales - payroll - interest - tax - dividend
                         + advance - machine_cost - repayment, "factory deposits")
        self.assertEqual(supplier, machine_cost, "machine seller deposits")
        self.assertEqual(treasury, 200 + tax - relief, "public budget")
        self.assertEqual(stock, 10 + produced - 80 - 20, "unsold goods")
        self.assertEqual(machines, (1, 0) if automated else (0, 1),
                         "machines at factory and seller")
        self.assertEqual(loan, advance - repayment, "principal outstanding")
        self.assertEqual(bank_equity, interest, "bank earnings")

        # Customer deposits are bank liabilities. Reserves never leave this bank.
        deposits = workers + owners + factory + supplier + treasury
        self.assertEqual(deposits - 1000, advance - repayment - interest,
                         "change in deposits")
        self.assertEqual(1000 + loan, deposits + bank_equity, "bank balance sheet")

    def test_baseline(self):
        self.check_books(automated=False, worker_dividend=0, relief=0,
                         workers=220, owners=280, factory=260, supplier=0, treasury=240,
                         stock=10, loan=0, bank_equity=0, machines=(0, 1))

    def test_automation(self):
        self.check_books(automated=True, worker_dividend=0, relief=0,
                         workers=200, owners=300, factory=212, supplier=200, treasury=238,
                         stock=30, loan=160, bank_equity=10, machines=(1, 0))

    def test_worker_dividend(self):
        self.check_books(automated=True, worker_dividend=50, relief=0,
                         workers=250, owners=250, factory=212, supplier=200, treasury=238,
                         stock=30, loan=160, bank_equity=10, machines=(1, 0))

    def test_paid_relief(self):
        self.check_books(automated=True, worker_dividend=0, relief=60,
                         workers=260, owners=300, factory=212, supplier=200, treasury=178,
                         stock=30, loan=160, bank_equity=10, machines=(1, 0))

    def test_reject_wrong_recipient_even_when_totals_balance(self):
        with self.assertRaisesRegex(AssertionError, "worker deposits"):
            self.check_books(automated=True, worker_dividend=50, relief=0,
                             workers=200, owners=300, factory=212, supplier=200, treasury=238,
                             stock=30, loan=160, bank_equity=10, machines=(1, 0))

    def test_reject_treating_all_output_as_sold(self):
        with self.assertRaisesRegex(AssertionError, "unsold goods"):
            self.check_books(automated=True, worker_dividend=0, relief=0,
                             workers=200, owners=300, factory=212, supplier=200, treasury=238,
                             stock=10, loan=160, bank_equity=10, machines=(1, 0))

    def test_reject_interest_subtracted_from_principal(self):
        with self.assertRaisesRegex(AssertionError, "principal outstanding"):
            self.check_books(automated=True, worker_dividend=0, relief=0,
                             workers=200, owners=300, factory=212, supplier=200, treasury=238,
                             stock=30, loan=150, bank_equity=10, machines=(1, 0))

    def test_reject_payment_without_treasury_debit(self):
        with self.assertRaisesRegex(AssertionError, "public budget"):
            self.check_books(automated=True, worker_dividend=0, relief=60,
                             workers=260, owners=300, factory=212, supplier=200, treasury=238,
                             stock=30, loan=160, bank_equity=10, machines=(1, 0))


if __name__ == "__main__":
    unittest.main(verbosity=2)
