import React, { useState } from 'react';
import { Building2, CheckCircle2, Landmark, LogIn, LogOut, Play, UserPlus, Users, Wrench } from 'lucide-react';
import { InvestorAuthModal } from './InvestorAuthModal';
import { useApiHealth, type ApiHealth } from '../hooks/useApiHealth';
import { formatCompactMoney, formatMoney } from '../lib/format';
import { DEFAULT_GOAL, GOAL_PRESETS, STARTING_CASH } from '../lib/gameConfig';
import type { AuthResponse, PlayerState } from '../lib/types';

interface LobbyPageProps {
  /** The career from a still-valid saved session, if any. */
  signedInPlayer: PlayerState | null;
  onContinue: () => void;
  onSignOut: () => void;
  onAuthSuccess: (data: AuthResponse, mode: 'signin' | 'register', target: number) => void;
  onNotify: (message: string) => void;
}

const HEALTH_BADGE: Record<ApiHealth, { label: string; dot: string; text: string }> = {
  checking: { label: 'Connecting', dot: 'bg-slate-400 animate-pulse', text: 'text-slate-300' },
  online: { label: 'Online', dot: 'bg-emerald-400', text: 'text-emerald-400' },
  'database-down': { label: 'Database offline', dot: 'bg-amber-400 animate-pulse', text: 'text-amber-300' },
  offline: { label: 'Server offline', dot: 'bg-rose-500 animate-pulse', text: 'text-rose-400' },
};

const FEATURES = [
  {
    icon: Building2,
    tone: 'bg-emerald-500/10 border-emerald-500/20 text-emerald-400',
    title: 'Your own career',
    text: 'Each investor profile keeps its own cash, properties, loans and goal.',
  },
  {
    icon: Wrench,
    tone: 'bg-amber-500/10 border-amber-500/20 text-amber-400',
    title: 'Upkeep matters',
    text: 'Unpaid upkeep wears buildings down; renovating restores rent and value.',
  },
  {
    icon: Landmark,
    tone: 'bg-blue-500/10 border-blue-500/20 text-blue-400',
    title: 'Leverage with limits',
    text: 'Borrow up to 3x your net worth, and keep the instalments below your rent.',
  },
];

export const LobbyPage: React.FC<LobbyPageProps> = ({
  signedInPlayer,
  onContinue,
  onSignOut,
  onAuthSuccess,
  onNotify,
}) => {
  const [selectedTarget, setSelectedTarget] = useState<number>(DEFAULT_GOAL);
  const [authModalMode, setAuthModalMode] = useState<'signin' | 'register' | null>(null);
  const health = useApiHealth();
  const badge = HEALTH_BADGE[health];

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 flex flex-col font-sans selection:bg-emerald-500 selection:text-slate-950">
      <header className="border-b border-slate-800/80 bg-slate-900/60 backdrop-blur-md sticky top-0 z-40">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <img
              src="/metrohunt-mark.svg"
              alt=""
              className="h-9 w-9 rounded-xl object-cover shadow-md shadow-cyan-500/20 border border-cyan-500/30 shrink-0"
            />
            <span className="font-extrabold tracking-wider text-lg bg-gradient-to-r from-emerald-400 via-teal-300 to-cyan-400 bg-clip-text text-transparent">
              METRO HUNT
            </span>
          </div>

          <div
            className="flex items-center gap-2 px-3 py-1 rounded-full bg-slate-900 border border-slate-800 text-xs font-mono"
            title="Status of the Metro Hunt API and its database"
            aria-live="polite"
          >
            <span className={`w-2 h-2 rounded-full ${badge.dot}`} />
            <span className={`text-[11px] font-semibold uppercase tracking-wider ${badge.text}`}>{badge.label}</span>
          </div>
        </div>
      </header>

      <main className="flex-1 max-w-5xl w-full mx-auto px-4 sm:px-6 py-8 flex flex-col gap-6">
        {health === 'offline' && (
          <div className="p-4 rounded-2xl border border-rose-500/30 bg-rose-950/30 text-sm text-rose-200">
            The game server is not reachable on port 5000. Start it with <code className="font-mono">start.bat</code> (or{' '}
            <code className="font-mono">dotnet run</code> in MetroHunt.Server) and this page will reconnect by itself.
          </div>
        )}
        {health === 'database-down' && (
          <div className="p-4 rounded-2xl border border-amber-500/30 bg-amber-950/30 text-sm text-amber-100">
            The server is running but cannot reach its database. Start SQL Server (<code className="font-mono">docker compose up -d</code>)
            or run the server in SQLite mode (<code className="font-mono">start.bat sqlite</code>).
          </div>
        )}

        {signedInPlayer && (
          <section className="p-5 rounded-3xl border border-emerald-500/30 bg-emerald-950/20 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div>
              <p className="text-[11px] font-mono uppercase tracking-wider text-emerald-300 font-semibold">Welcome back</p>
              <p className="text-lg font-bold text-slate-100">{signedInPlayer.userName}</p>
              <p className="text-xs font-mono text-slate-400 mt-0.5">
                Net worth {formatMoney(signedInPlayer.netWorth)} · cycle {signedInPlayer.turnsSurvived} · goal{' '}
                {formatCompactMoney(signedInPlayer.targetNetWorth)}
              </p>
            </div>
            <div className="flex gap-2">
              <button
                type="button"
                onClick={onContinue}
                autoFocus
                className="flex items-center gap-2 py-3 px-5 rounded-2xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-extrabold text-xs uppercase tracking-wider cursor-pointer"
              >
                <Play size={15} /> Continue
              </button>
              <button
                type="button"
                onClick={onSignOut}
                className="flex items-center gap-2 py-3 px-4 rounded-2xl bg-slate-900 hover:bg-slate-800 text-slate-300 border border-slate-700 font-semibold text-xs cursor-pointer"
              >
                <LogOut size={14} /> Sign out
              </button>
            </div>
          </section>
        )}

        <section className="bg-slate-900/90 border border-slate-800 rounded-3xl p-6 sm:p-8 shadow-2xl backdrop-blur-md relative overflow-hidden">
          <div className="absolute -top-20 -right-20 w-72 h-72 bg-emerald-500/10 rounded-full blur-3xl pointer-events-none" />
          <div className="absolute -bottom-20 -left-20 w-72 h-72 bg-cyan-500/10 rounded-full blur-3xl pointer-events-none" />

          <div className="relative z-10 max-w-3xl mb-8">
            <h1 className="text-3xl sm:text-4xl font-extrabold text-slate-100 tracking-tight leading-tight">
              Build your property empire{' '}
              <span className="inline-block bg-gradient-to-r from-emerald-400 via-teal-300 to-cyan-400 bg-clip-text text-transparent whitespace-nowrap">
                step by step
              </span>
            </h1>
            <p className="text-sm text-slate-400 mt-2">
              Start with {formatMoney(STARTING_CASH)}, buy rental properties, manage upkeep and debt, and ride the market
              cycles until your net worth reaches your goal.
            </p>
          </div>

          <div className="relative z-10 mb-8">
            <span className="text-xs font-mono uppercase tracking-wider text-slate-400 block mb-3 font-semibold" id="goal-label">
              Goal for a new career
            </span>
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3" role="radiogroup" aria-labelledby="goal-label">
              {GOAL_PRESETS.map((preset) => {
                const isSelected = selectedTarget === preset.value;
                return (
                  <button
                    key={preset.value}
                    type="button"
                    role="radio"
                    aria-checked={isSelected}
                    onClick={() => setSelectedTarget(preset.value)}
                    className={`p-3.5 rounded-2xl border text-left transition-all cursor-pointer flex flex-col justify-between ${
                      isSelected
                        ? 'bg-slate-950 border-emerald-500/60 shadow-lg shadow-emerald-500/10 ring-1 ring-emerald-500/30'
                        : 'bg-slate-950/50 border-slate-800/80 hover:border-slate-700 text-slate-400 hover:text-slate-200'
                    }`}
                  >
                    <div className="flex justify-between items-center gap-1 mb-1">
                      <span className={`text-sm font-bold font-mono ${isSelected ? 'text-emerald-400' : 'text-slate-200'}`}>
                        {formatCompactMoney(preset.value)} {preset.label}
                      </span>
                      {isSelected && <CheckCircle2 size={15} className="text-emerald-400 shrink-0" />}
                    </div>
                    <span className="text-[11px] text-slate-500 font-medium">{preset.description}</span>
                  </button>
                );
              })}
            </div>
            <p className="text-[11px] text-slate-500 mt-2">Existing careers keep their own goal; you can change it in the game.</p>
          </div>

          <div className="pt-6 border-t border-slate-800/80 flex flex-col sm:flex-row items-stretch sm:items-center gap-3 relative z-10">
            <button
              type="button"
              onClick={() => setAuthModalMode('signin')}
              className="flex-1 py-3.5 px-6 rounded-2xl bg-slate-900 hover:bg-slate-800 text-cyan-300 border border-cyan-500/40 hover:border-cyan-400 font-extrabold text-xs uppercase tracking-wider shadow-lg transition-all cursor-pointer flex items-center justify-center gap-2"
            >
              <LogIn size={15} className="text-cyan-400" />
              <span>{signedInPlayer ? 'Switch Career' : 'Sign In & Resume'}</span>
            </button>

            <button
              type="button"
              onClick={() => setAuthModalMode('register')}
              className="flex-1 py-3.5 px-6 rounded-2xl bg-gradient-to-r from-emerald-500 via-teal-500 to-cyan-500 hover:from-emerald-400 hover:via-teal-400 hover:to-cyan-400 text-slate-950 font-extrabold text-xs uppercase tracking-wider shadow-xl shadow-emerald-500/25 transition-all cursor-pointer flex items-center justify-center gap-2"
            >
              <UserPlus size={15} />
              <span>Start New Career</span>
            </button>

            <button
              type="button"
              onClick={() => onNotify('Multiplayer is planned for a future update.')}
              className="py-3.5 px-4 rounded-2xl bg-slate-950/80 hover:bg-slate-900 text-slate-400 hover:text-slate-200 border border-slate-800/80 transition-all cursor-pointer flex items-center justify-center gap-2 text-xs font-semibold shrink-0"
            >
              <Users size={14} className="text-slate-500" />
              <span>Multiplayer</span>
              <span className="text-[9px] uppercase font-mono px-1.5 py-0.5 rounded bg-slate-800 text-slate-400 font-bold">Soon</span>
            </button>
          </div>
        </section>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          {FEATURES.map(({ icon: Icon, tone, title, text }) => (
            <div key={title} className="p-4 rounded-2xl bg-slate-900/50 border border-slate-800/60 flex items-start gap-3">
              <div className={`w-8 h-8 rounded-xl border flex items-center justify-center shrink-0 mt-0.5 ${tone}`}>
                <Icon size={16} />
              </div>
              <div>
                <h3 className="text-xs font-bold text-slate-200">{title}</h3>
                <p className="text-[11px] text-slate-400 mt-0.5">{text}</p>
              </div>
            </div>
          ))}
        </div>
      </main>

      <InvestorAuthModal
        isOpen={authModalMode !== null}
        initialMode={authModalMode ?? 'signin'}
        initialName=""
        onClose={() => setAuthModalMode(null)}
        onSuccess={(data, mode) => onAuthSuccess(data, mode, selectedTarget)}
      />
    </div>
  );
};
