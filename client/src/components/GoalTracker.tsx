import React from 'react';
import { CheckCircle2, Trophy } from 'lucide-react';
import { GOAL_PRESETS } from '../lib/gameConfig';
import { formatCompactMoney } from '../lib/format';

interface GoalTrackerProps {
  playerName: string;
  netWorth: number;
  target: number;
  propertiesCount: number;
  goalReachedAtTurn: number | null;
  onSetTarget: (target: number) => void;
}

export const GoalTracker: React.FC<GoalTrackerProps> = ({
  playerName,
  netWorth,
  target,
  propertiesCount,
  goalReachedAtTurn,
  onSetTarget,
}) => {
  const progress = target > 0 ? Math.min(100, Math.max(0, (netWorth / target) * 100)) : 0;

  return (
    <section className="bg-slate-900/90 border border-slate-800 rounded-2xl p-5 mb-6 shadow-xl backdrop-blur-md">
      <div className="flex flex-wrap justify-between items-center gap-3 mb-4">
        <div className="flex items-center gap-2.5">
          <div className="p-2.5 bg-amber-500/10 border border-amber-500/20 rounded-xl text-amber-400">
            <Trophy size={20} />
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h3 className="text-sm font-bold tracking-wider text-slate-100 uppercase">Net-worth goal</h3>
              <span className="px-2 py-0.5 text-[10px] font-mono bg-amber-500/20 text-amber-300 rounded font-bold">
                {formatCompactMoney(target)}
              </span>
              {goalReachedAtTurn !== null && (
                <span className="inline-flex items-center gap-1 px-2 py-0.5 text-[10px] font-mono bg-emerald-500/15 text-emerald-300 rounded font-bold">
                  <CheckCircle2 size={11} /> Reached on cycle {goalReachedAtTurn}
                </span>
              )}
            </div>
            <p className="text-xs text-slate-400">Cash plus property value, minus debt, against your goal.</p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2" role="group" aria-label="Change goal">
          <span className="text-[11px] font-mono text-slate-500">Goal:</span>
          {GOAL_PRESETS.map((preset) => {
            const selected = preset.value === target;
            return (
              <button
                key={preset.value}
                type="button"
                aria-pressed={selected}
                onClick={() => !selected && onSetTarget(preset.value)}
                title={preset.description}
                className={`px-2.5 py-1 text-[11px] font-mono rounded border transition-colors cursor-pointer ${
                  selected
                    ? 'bg-amber-500/20 text-amber-300 border-amber-500/40'
                    : 'bg-slate-950 text-slate-400 border-slate-800 hover:text-slate-200'
                }`}
              >
                {formatCompactMoney(preset.value)} {preset.label}
              </button>
            );
          })}
        </div>
      </div>

      <div className="space-y-1.5">
        <div className="flex justify-between items-center text-xs font-mono">
          <span className="text-emerald-400 font-bold">
            {playerName} <span className="text-slate-500 font-normal">· {propertiesCount} {propertiesCount === 1 ? 'property' : 'properties'}</span>
          </span>
          <span className="text-slate-300">
            {formatCompactMoney(netWorth)} / {formatCompactMoney(target)}{' '}
            <span className="text-emerald-400 font-bold">({progress.toFixed(1)}%)</span>
          </span>
        </div>

        <div
          className="w-full bg-slate-950 h-3 rounded-full overflow-hidden border border-slate-800 p-0.5"
          role="progressbar"
          aria-label="Progress toward the net-worth goal"
          aria-valuemin={0}
          aria-valuemax={100}
          aria-valuenow={Math.round(progress)}
        >
          <div
            className="h-full rounded-full transition-all duration-700 ease-out bg-gradient-to-r from-emerald-600 to-emerald-400 shadow-[0_0_12px_rgba(52,211,153,0.5)]"
            style={{ width: `${Math.max(2, progress)}%` }}
          />
        </div>
      </div>
    </section>
  );
};
