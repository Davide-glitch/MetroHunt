import React from 'react';
import { Play, RotateCcw, Trophy } from 'lucide-react';
import { formatCompactMoney, formatMoney } from '../lib/format';

export interface VictoryInfo {
  playerName: string;
  netWorth: number;
  target: number;
  turn: number;
}

interface VictoryModalProps {
  victory: VictoryInfo | null;
  onKeepPlaying: () => void;
  onStartNewCareer: () => void;
}

/** Shown once, when the server records that the career just reached its net-worth goal. */
export const VictoryModal: React.FC<VictoryModalProps> = ({ victory, onKeepPlaying, onStartNewCareer }) => {
  if (!victory) return null;

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/85 backdrop-blur-md"
      role="dialog"
      aria-modal="true"
      aria-labelledby="victory-title"
    >
      <div className="relative w-full max-w-lg bg-slate-900 border border-slate-700/80 rounded-3xl p-8 shadow-2xl overflow-hidden text-center">
        <div className="absolute -top-20 -left-20 w-64 h-64 rounded-full blur-3xl opacity-30 bg-amber-500" />

        <div className="relative flex flex-col items-center">
          <div className="w-20 h-20 rounded-2xl flex items-center justify-center mb-6 shadow-xl bg-gradient-to-br from-amber-400 to-amber-600 text-slate-950 ring-4 ring-amber-400/30">
            <Trophy size={42} />
          </div>

          <span className="text-xs font-mono uppercase tracking-widest text-amber-400 font-bold mb-1">
            Goal reached
          </span>

          <h2 id="victory-title" className="text-3xl font-extrabold text-slate-100 tracking-tight mb-2">
            {formatCompactMoney(victory.target)} net worth!
          </h2>

          <p className="text-sm text-slate-400 mb-6 max-w-md">
            Congratulations, {victory.playerName}. Keep growing this portfolio (you can raise the goal at any time),
            or give the holdings back and start a fresh career.
          </p>

          <dl className="w-full bg-slate-950/90 border border-slate-800 rounded-2xl p-5 mb-8 space-y-3 font-mono text-sm">
            <div className="flex justify-between items-center text-slate-400">
              <dt>Net worth</dt>
              <dd className="text-emerald-400 font-bold">{formatMoney(victory.netWorth)}</dd>
            </div>
            <div className="flex justify-between items-center text-slate-400">
              <dt>Reached on</dt>
              <dd className="text-slate-200">Market cycle {victory.turn}</dd>
            </div>
          </dl>

          <div className="w-full flex flex-col sm:flex-row gap-3">
            <button
              type="button"
              onClick={onKeepPlaying}
              autoFocus
              className="flex-1 flex items-center justify-center gap-2 py-3.5 px-6 rounded-xl font-bold bg-emerald-500 hover:bg-emerald-400 text-slate-950 transition-all shadow-lg shadow-emerald-500/20 cursor-pointer"
            >
              <Play size={18} />
              Keep Playing
            </button>
            <button
              type="button"
              onClick={onStartNewCareer}
              className="flex-1 flex items-center justify-center gap-2 py-3.5 px-6 rounded-xl font-bold bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 transition-all cursor-pointer"
            >
              <RotateCcw size={18} />
              Start a New Career
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
