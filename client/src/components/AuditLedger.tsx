import React from 'react';
import { Briefcase, Building2, History, Landmark, Receipt, RefreshCw, Sparkles, Wrench } from 'lucide-react';
import { formatMoney, formatSignedMoney } from '../lib/format';
import type { AuditLogEntry } from '../lib/types';

interface AuditLedgerProps {
  entries: AuditLogEntry[];
  onRefresh: () => void;
}

const ACTIONS: Record<string, { label: string; icon: React.ElementType; className: string }> = {
  Acquisition: { label: 'Purchase', icon: Building2, className: 'bg-blue-500/10 text-blue-400 border-blue-500/20' },
  RentalIncome: { label: 'Rent', icon: Receipt, className: 'bg-emerald-500/10 text-emerald-300 border-emerald-500/20' },
  MaintenanceFee: { label: 'Upkeep', icon: Wrench, className: 'bg-amber-500/10 text-amber-300 border-amber-500/20' },
  DebtService: { label: 'Loan', icon: Landmark, className: 'bg-indigo-500/10 text-indigo-300 border-indigo-500/20' },
  Renovation: { label: 'Renovation', icon: Wrench, className: 'bg-teal-500/10 text-teal-300 border-teal-500/20' },
  MacroEventImpact: { label: 'Market event', icon: Sparkles, className: 'bg-purple-500/10 text-purple-300 border-purple-500/20' },
  WorkIncome: { label: 'Deal', icon: Briefcase, className: 'bg-cyan-500/10 text-cyan-300 border-cyan-500/20' },
};

const FALLBACK_ACTION = { label: 'Other', icon: History, className: 'bg-slate-800 text-slate-300 border-slate-700' };

/** The player's last 50 money movements, newest first, as recorded by the server. */
export const AuditLedger: React.FC<AuditLedgerProps> = ({ entries, onRefresh }) => (
  <section className="bg-slate-900 border border-slate-800 rounded-2xl p-6 shadow-xl mb-6">
    <div className="flex justify-between items-center mb-5">
      <div>
        <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
          <History size={18} className="text-purple-400" />
          Ledger
        </h3>
        <p className="text-xs text-slate-400">Every purchase, rent payment, loan and deal of this career, newest first.</p>
      </div>
      <button
        type="button"
        onClick={onRefresh}
        className="flex items-center gap-1.5 text-xs font-mono text-slate-400 hover:text-slate-200 transition-colors cursor-pointer"
      >
        <RefreshCw size={12} /> Refresh
      </button>
    </div>

    {entries.length === 0 ? (
      <div className="text-center py-8 border border-dashed border-slate-800 rounded-xl">
        <History size={28} className="mx-auto text-slate-600 mb-2" />
        <p className="text-xs text-slate-400 font-medium">Nothing recorded yet</p>
        <p className="text-[11px] text-slate-500 mt-1">Buy a property or advance a cycle to see entries here.</p>
      </div>
    ) : (
      <div className="overflow-x-auto max-h-80 overflow-y-auto pr-1">
        <table className="w-full text-left border-collapse text-xs font-mono">
          <thead>
            <tr className="border-b border-slate-800 text-slate-400 sticky top-0 bg-slate-900 z-10">
              <th className="pb-3 font-semibold">Cycle</th>
              <th className="pb-3 font-semibold">Type</th>
              <th className="pb-3 font-semibold">Details</th>
              <th className="pb-3 font-semibold text-right">Amount</th>
              <th className="pb-3 font-semibold text-right">Cash after</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-800/60">
            {entries.map((entry) => {
              const action = ACTIONS[entry.actionType] ?? FALLBACK_ACTION;
              const Icon = action.icon;
              return (
                <tr key={entry.id} className="hover:bg-slate-800/30 transition-colors">
                  <td className="py-2.5 text-slate-400 whitespace-nowrap" title={new Date(entry.timestamp).toLocaleString()}>
                    {entry.turnNumber}
                  </td>
                  <td className="py-2.5 whitespace-nowrap">
                    <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded text-[10px] font-semibold border ${action.className}`}>
                      <Icon size={10} />
                      {action.label}
                    </span>
                  </td>
                  <td className="py-2.5 text-slate-300 max-w-md truncate" title={entry.description}>
                    {entry.description}
                  </td>
                  <td
                    className={`py-2.5 text-right font-semibold whitespace-nowrap ${
                      entry.amount > 0 ? 'text-emerald-400' : entry.amount < 0 ? 'text-rose-400' : 'text-slate-400'
                    }`}
                  >
                    {formatSignedMoney(entry.amount)}
                  </td>
                  <td className="py-2.5 text-right text-slate-300 whitespace-nowrap">{formatMoney(entry.postBalance)}</td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    )}
  </section>
);
