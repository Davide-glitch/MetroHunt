import React, { useEffect, useRef, useState } from 'react';
import { Activity, ArrowUpRight, Clock3, PauseCircle, TrendingDown, TrendingUp } from 'lucide-react';
import { MARKET_CYCLE_SECONDS } from '../lib/gameConfig';
import type { MarketEvent } from '../lib/types';

interface MarketCycleTimerProps {
  /** Completed cycles; give the component `key={turn}` so the countdown restarts each cycle. */
  turn: number;
  onAdvance: () => void;
  isAdvancing: boolean;
  /** True while a dialog is open; the countdown also pauses while the tab is hidden. */
  paused: boolean;
  events: MarketEvent[];
}

function useDocumentHidden(): boolean {
  const [hidden, setHidden] = useState(() => document.hidden);
  useEffect(() => {
    const onChange = () => setHidden(document.hidden);
    document.addEventListener('visibilitychange', onChange);
    return () => document.removeEventListener('visibilitychange', onChange);
  }, []);
  return hidden;
}

const eventEffect = (event: MarketEvent) => {
  const change = Math.round((event.multiplier - 1) * 100);
  return `${change > 0 ? '+' : ''}${change}% ${event.affectedDistrict ?? 'city-wide'}`;
};

export const MarketCycleTimer: React.FC<MarketCycleTimerProps> = ({ turn, onAdvance, isAdvancing, paused, events }) => {
  const [secondsLeft, setSecondsLeft] = useState(MARKET_CYCLE_SECONDS);
  const remaining = useRef(MARKET_CYCLE_SECONDS);
  const advance = useRef(onAdvance);
  const hidden = useDocumentHidden();
  const running = !paused && !isAdvancing && !hidden;

  useEffect(() => {
    advance.current = onAdvance;
  });

  useEffect(() => {
    if (!running) return;
    const timer = window.setInterval(() => {
      remaining.current -= 1;
      if (remaining.current <= 0) {
        // If the advance fails the turn does not change, so start a new countdown here.
        remaining.current = MARKET_CYCLE_SECONDS;
        advance.current();
      }
      setSecondsLeft(remaining.current);
    }, 1000);
    return () => window.clearInterval(timer);
  }, [running]);

  const progress = ((MARKET_CYCLE_SECONDS - secondsLeft) / MARKET_CYCLE_SECONDS) * 100;
  const status = isAdvancing ? 'Updating…' : running ? `${secondsLeft}s` : 'Paused';

  return (
    <section className="mb-6 overflow-hidden rounded-2xl border border-slate-800 bg-slate-900/90 text-slate-100 shadow-xl backdrop-blur-md">
      <div className="grid gap-5 px-5 py-5 lg:grid-cols-[minmax(170px,.7fr)_minmax(220px,1.3fr)_minmax(240px,1.2fr)] lg:items-center sm:px-6">
        <div className="flex items-center gap-3.5">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 shrink-0">
            <Activity size={20} />
          </div>
          <div>
            <p className="text-[10px] font-mono uppercase tracking-widest text-slate-400 font-semibold">City economy</p>
            <h2 className="mt-0.5 text-sm font-bold text-slate-100">
              Market cycle <span className="font-mono text-emerald-400 font-extrabold">{String(turn + 1).padStart(2, '0')}</span>
            </h2>
          </div>
        </div>

        <div>
          <div className="mb-2 flex items-center justify-between text-xs font-mono">
            <span className="flex items-center gap-1.5 text-slate-400">
              {running || isAdvancing ? (
                <Clock3 size={13} className="text-cyan-400" />
              ) : (
                <PauseCircle size={13} className="text-amber-400" />
              )}
              Next market update
            </span>
            <span className="font-bold tabular-nums text-slate-200">{status}</span>
          </div>
          <div
            className="h-2.5 overflow-hidden rounded-full bg-slate-950 border border-slate-800 p-0.5"
            role="progressbar"
            aria-label="Time until the next market cycle"
            aria-valuemin={0}
            aria-valuemax={100}
            aria-valuenow={Math.round(progress)}
          >
            <div
              className="h-full rounded-full bg-gradient-to-r from-emerald-600 via-emerald-500 to-teal-400 transition-[width] duration-1000 ease-linear"
              style={{ width: `${progress}%` }}
            />
          </div>
          <p className="mt-1.5 text-[10px] font-mono text-slate-500">
            Rent, upkeep and loan payments settle every {MARKET_CYCLE_SECONDS}s. The timer pauses while a dialog is open.
          </p>
        </div>

        <div className="flex items-center justify-between gap-4 border-t border-slate-800 pt-4 lg:border-l lg:border-t-0 lg:pl-5 lg:pt-0">
          <div className="min-w-0">
            <p className="text-[10px] font-mono uppercase tracking-widest text-slate-400 font-semibold">Market events</p>
            {events.length === 0 ? (
              <p className="mt-0.5 text-xs text-slate-500">Calm market, no active events.</p>
            ) : (
              <ul className="mt-1 space-y-1.5">
                {events.map((event) => {
                  const rising = event.multiplier >= 1;
                  return (
                    <li
                      key={`${event.title}-${event.affectedDistrict}-${event.remainingTurns}`}
                      className="flex items-start gap-1.5 text-xs"
                      title={event.description}
                    >
                      {rising ? (
                        <TrendingUp size={13} className="text-emerald-400 shrink-0 mt-0.5" />
                      ) : (
                        <TrendingDown size={13} className="text-rose-400 shrink-0 mt-0.5" />
                      )}
                      <span className="leading-tight">
                        <span className="font-semibold text-slate-200">{event.title}</span>
                        <span className="block font-mono text-[11px]">
                          <span className={rising ? 'text-emerald-400' : 'text-rose-400'}>{eventEffect(event)}</span>
                          <span className="text-slate-500">
                            {' '}
                            · {event.remainingTurns} {event.remainingTurns === 1 ? 'cycle' : 'cycles'} left
                          </span>
                        </span>
                      </span>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
          <button
            type="button"
            onClick={onAdvance}
            disabled={isAdvancing}
            className="inline-flex shrink-0 items-center justify-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 px-4 py-2.5 text-xs font-bold transition-all shadow-md shadow-emerald-500/20 disabled:cursor-wait disabled:opacity-50 cursor-pointer"
          >
            {isAdvancing ? 'Advancing…' : 'Advance Now'}
            <ArrowUpRight size={15} />
          </button>
        </div>
      </div>
    </section>
  );
};
