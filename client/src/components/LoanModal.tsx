import React, { useEffect, useState } from 'react';
import { AlertCircle, Landmark, X } from 'lucide-react';
import { formatCompactMoney, formatMoney, formatPercent } from '../lib/format';
import { LOAN_TERM_MONTHS, monthlyLoanPayment } from '../lib/gameConfig';

const LOAN_AMOUNTS = [25_000, 50_000, 100_000, 250_000, 500_000, 1_000_000, 2_500_000];

interface LoanModalProps {
  onClose: () => void;
  onTakeLoan: (principal: number) => void;
  isTakingLoan: boolean;
  availableCredit: number;
  loanSlotsLeft: number;
  annualRate: number;
}

/** Render only while open, so the default amount is picked from the current credit limit. */
export const LoanModal: React.FC<LoanModalProps> = ({
  onClose,
  onTakeLoan,
  isTakingLoan,
  availableCredit,
  loanSlotsLeft,
  annualRate,
}) => {
  const affordable = LOAN_AMOUNTS.filter((amount) => amount <= availableCredit);
  const [selectedAmount, setSelectedAmount] = useState<number | null>(
    affordable.length > 0 ? affordable[Math.min(affordable.length - 1, 2)] : null,
  );

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [onClose]);

  const blockedReason =
    loanSlotsLeft <= 0
      ? 'You already have the maximum number of loans. Repay one by advancing cycles first.'
      : affordable.length === 0
        ? `Your remaining credit is ${formatMoney(availableCredit)}. Grow your net worth to borrow more.`
        : null;

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-sm"
      onClick={(event) => event.target === event.currentTarget && onClose()}
    >
      <div
        className="relative w-full max-w-md bg-slate-900 border border-slate-800 rounded-3xl p-6 shadow-2xl"
        role="dialog"
        aria-modal="true"
        aria-labelledby="loan-title"
      >
        <div className="flex justify-between items-center mb-4">
          <div className="flex items-center gap-2">
            <div className="p-2 bg-blue-500/10 border border-blue-500/20 rounded-xl text-blue-400">
              <Landmark size={20} />
            </div>
            <h3 id="loan-title" className="text-base font-bold text-slate-100">
              Bank Loan
            </h3>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Close"
            className="p-1 rounded-lg text-slate-400 hover:text-slate-100 hover:bg-slate-800 cursor-pointer"
          >
            <X size={18} />
          </button>
        </div>

        <p className="text-xs text-slate-400 mb-2">
          Fixed {formatPercent(annualRate)} a year, repaid over {LOAN_TERM_MONTHS} cycles. Missed instalments add
          their interest to the balance.
        </p>
        <p className="text-xs font-mono text-slate-300 mb-5">
          Credit left: <span className="text-blue-300 font-bold">{formatMoney(availableCredit)}</span> · loan slots
          free: <span className="text-blue-300 font-bold">{loanSlotsLeft}</span>
        </p>

        <div className="space-y-2 mb-6" role="radiogroup" aria-label="Loan amount">
          {LOAN_AMOUNTS.map((amount) => {
            const allowed = amount <= availableCredit && loanSlotsLeft > 0;
            const selected = selectedAmount === amount;
            return (
              <button
                key={amount}
                type="button"
                role="radio"
                aria-checked={selected}
                disabled={!allowed}
                onClick={() => setSelectedAmount(amount)}
                className={`w-full p-3 rounded-xl border text-left font-mono text-xs flex justify-between items-center transition-all ${
                  selected
                    ? 'bg-blue-500/10 border-blue-500 text-blue-300 font-bold'
                    : allowed
                      ? 'bg-slate-950 border-slate-800 text-slate-300 hover:border-slate-700 cursor-pointer'
                      : 'bg-slate-950/50 border-slate-900 text-slate-600 cursor-not-allowed'
                }`}
              >
                <span>{formatMoney(amount)}</span>
                <span className={allowed ? 'text-slate-400' : 'text-slate-600'}>
                  {allowed ? `${formatMoney(monthlyLoanPayment(amount, annualRate))}/cycle` : 'over your limit'}
                </span>
              </button>
            );
          })}
        </div>

        <div className="p-3 bg-amber-500/10 border border-amber-500/20 rounded-xl text-xs text-amber-300/90 flex gap-2 items-start mb-6">
          <AlertCircle size={16} className="shrink-0 mt-0.5 text-amber-400" />
          <span>
            {blockedReason ??
              'Borrowing adds the same amount to cash and debt, so net worth does not change until you invest it.'}
          </span>
        </div>

        <div className="flex gap-3">
          <button
            type="button"
            onClick={onClose}
            className="flex-1 py-2.5 rounded-xl text-xs font-semibold bg-slate-800 hover:bg-slate-700 text-slate-300 transition-colors cursor-pointer"
          >
            Cancel
          </button>
          <button
            type="button"
            disabled={isTakingLoan || selectedAmount === null || blockedReason !== null}
            onClick={() => selectedAmount !== null && onTakeLoan(selectedAmount)}
            className="flex-1 py-2.5 rounded-xl text-xs font-bold bg-blue-500 hover:bg-blue-400 text-slate-950 shadow-md shadow-blue-500/20 transition-all cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
          >
            {isTakingLoan
              ? 'Processing...'
              : selectedAmount !== null
                ? `Borrow ${formatCompactMoney(selectedAmount)}`
                : 'Borrow'}
          </button>
        </div>
      </div>
    </div>
  );
};
