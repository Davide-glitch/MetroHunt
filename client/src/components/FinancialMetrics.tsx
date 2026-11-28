import React from 'react';
import { ArrowDownRight, ArrowUpRight, DollarSign, Landmark, TrendingUp } from 'lucide-react';
import { formatMoney, formatPercent, formatSignedMoney } from '../lib/format';
import { ANNUAL_MAINTENANCE_RATE, VACANCY_ALLOWANCE } from '../lib/gameConfig';
import type { PlayerState } from '../lib/types';

interface FinancialMetricsProps {
  player: PlayerState;
}

interface MetricCardProps {
  label: string;
  value: React.ReactNode;
  detail: React.ReactNode;
  icon: React.ReactNode;
  tone: 'emerald' | 'blue' | 'rose' | 'amber';
}

const TONES: Record<MetricCardProps['tone'], string> = {
  emerald: 'bg-emerald-500/10 border-emerald-500/20 text-emerald-400',
  blue: 'bg-blue-500/10 border-blue-500/20 text-blue-400',
  rose: 'bg-rose-500/10 border-rose-500/20 text-rose-400',
  amber: 'bg-amber-500/10 border-amber-500/20 text-amber-400',
};

const MetricCard: React.FC<MetricCardProps> = ({ label, value, detail, icon, tone }) => (
  <div className="bg-slate-900 border border-slate-800 rounded-2xl p-5 shadow-lg">
    <div className="flex justify-between items-start mb-2">
      <span className="text-xs font-mono text-slate-400 uppercase tracking-wider">{label}</span>
      <div className={`p-2 rounded-xl border ${TONES[tone]}`}>{icon}</div>
    </div>
    <div className="text-2xl font-bold font-mono tracking-tight">{value}</div>
    <div className="text-xs text-slate-500 mt-2">{detail}</div>
  </div>
);

/**
 * Expected cash flow for the next cycle, using the same rules as the server:
 * rent after the vacancy allowance, less upkeep, less loan instalments.
 */
function expectedMonthlyCashflow(player: PlayerState): { operating: number; afterDebt: number } {
  const operating = player.ownedProperties.reduce(
    (sum, p) => sum + p.monthlyRent * (1 - VACANCY_ALLOWANCE) - (p.price * ANNUAL_MAINTENANCE_RATE) / 12,
    0,
  );
  return { operating, afterDebt: operating - player.monthlyDebtService };
}

export const FinancialMetrics: React.FC<FinancialMetricsProps> = ({ player }) => {
  const { operating, afterDebt } = expectedMonthlyCashflow(player);
  const positive = afterDebt >= 0;

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
      <MetricCard
        label="Cash"
        tone="emerald"
        icon={<DollarSign size={18} />}
        value={<span className="text-emerald-400">{formatMoney(player.liquidBalance)}</span>}
        detail="Available for purchases and renovations"
      />

      <MetricCard
        label="Net worth"
        tone="blue"
        icon={<TrendingUp size={18} />}
        value={<span className="text-slate-100">{formatMoney(player.netWorth)}</span>}
        detail={`${formatMoney(player.portfolioValue)} in property − ${formatMoney(player.totalDebt)} debt`}
      />

      <MetricCard
        label="Cash flow / cycle"
        tone={positive ? 'emerald' : 'rose'}
        icon={positive ? <ArrowUpRight size={18} /> : <ArrowDownRight size={18} />}
        value={<span className={positive ? 'text-emerald-400' : 'text-rose-400'}>{formatSignedMoney(afterDebt)}</span>}
        detail={`${formatSignedMoney(operating)} from rent after vacancy & upkeep, ${formatMoney(player.monthlyDebtService)} to loans`}
      />

      <MetricCard
        label="Debt"
        tone="amber"
        icon={<Landmark size={18} />}
        value={<span className="text-slate-100">{formatMoney(player.totalDebt)}</span>}
        detail={`${formatMoney(player.availableCredit)} credit left · ${formatPercent(player.loanAnnualRate)} APR · ${player.loanSlotsLeft} loan slot${player.loanSlotsLeft === 1 ? '' : 's'} free`}
      />
    </div>
  );
};
