import React from 'react';
import { Briefcase, Flag, Landmark, LogOut, Play, User } from 'lucide-react';

interface NavbarProps {
  userName: string;
  onLeave: () => void;
  onAbandon: () => void;
  onOpenLoan: () => void;
  onWorkDeal: () => void;
  onAdvanceTurn: () => void;
  isAdvancing: boolean;
}

const ABANDON_WARNING =
  'Abandon this career?\n\nYour properties go back to the market, your loans, events and ledger are cleared, ' +
  'and you restart at cycle 0 with $100,000. This cannot be undone.';

export const Navbar: React.FC<NavbarProps> = ({
  userName,
  onLeave,
  onAbandon,
  onOpenLoan,
  onWorkDeal,
  onAdvanceTurn,
  isAdvancing,
}) => {
  return (
    <header className="border-b border-slate-800 bg-slate-950/80 backdrop-blur-md sticky top-0 z-40">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 min-h-16 py-2 flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <img
            src="/metrohunt-mark.svg"
            alt=""
            className="h-10 w-10 rounded-xl object-cover shadow-lg shadow-cyan-500/25 border border-cyan-500/30 shrink-0"
          />
          <span className="font-extrabold tracking-wider text-base bg-gradient-to-r from-emerald-400 via-teal-300 to-cyan-400 bg-clip-text text-transparent">
            METRO HUNT
          </span>
        </div>

        <nav className="flex flex-wrap items-center gap-2" aria-label="Game actions">
          <button
            type="button"
            onClick={onLeave}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold bg-slate-900 hover:bg-slate-800 text-slate-200 hover:text-white border border-slate-700/80 transition-all cursor-pointer shadow-sm"
            title="Back to the lobby. Your career is saved."
          >
            <LogOut size={13} className="text-slate-400" />
            <span>Lobby</span>
          </button>

          <button
            type="button"
            onClick={() => window.confirm(ABANDON_WARNING) && onAbandon()}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold bg-rose-950/40 hover:bg-rose-900/60 text-rose-300 hover:text-rose-200 border border-rose-500/40 transition-all cursor-pointer shadow-sm"
            title="Give everything back and restart this career"
          >
            <Flag size={13} className="text-rose-400" />
            <span>Abandon</span>
          </button>

          <button
            type="button"
            onClick={onOpenLoan}
            className="flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold bg-slate-900 hover:bg-slate-800 text-slate-200 border border-slate-800 transition-colors cursor-pointer"
          >
            <Landmark size={14} className="text-blue-400" />
            <span>Bank Loan</span>
          </button>

          <button
            type="button"
            onClick={onWorkDeal}
            className="flex items-center gap-1.5 px-3.5 py-1.5 rounded-xl text-xs font-bold bg-amber-500 hover:bg-amber-400 text-slate-950 shadow-md shadow-amber-500/20 transition-all cursor-pointer"
            title="Broker a deal to earn cash"
          >
            <Briefcase size={14} />
            <span>Work Deal</span>
          </button>

          <button
            type="button"
            disabled={isAdvancing}
            onClick={onAdvanceTurn}
            className="flex items-center gap-1.5 px-4 py-1.5 rounded-xl text-xs font-bold bg-emerald-500 hover:bg-emerald-400 text-slate-950 shadow-md shadow-emerald-500/20 transition-all cursor-pointer disabled:opacity-60 disabled:cursor-wait"
          >
            <Play size={14} />
            <span>{isAdvancing ? 'Processing…' : 'Advance Cycle'}</span>
          </button>

          <div
            className="flex items-center gap-1.5 px-2.5 py-1.5 rounded-xl text-xs font-mono text-slate-300 bg-slate-900 border border-slate-800"
            title={`Signed in as ${userName}`}
          >
            <User size={13} className="text-emerald-400" />
            <span className="max-w-[120px] truncate">{userName}</span>
          </div>
        </nav>
      </div>
    </header>
  );
};
