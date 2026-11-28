import React, { useEffect, useRef, useState } from 'react';
import {
  AlertCircle,
  CheckCircle2,
  ChevronRight,
  Eye,
  EyeOff,
  Loader2,
  Lock,
  LogIn,
  Sparkles,
  User,
  UserPlus,
  X,
} from 'lucide-react';
import { api, ApiError } from '../lib/api';
import { formatMoney } from '../lib/format';
import { STARTING_CASH } from '../lib/gameConfig';
import type { AuthResponse, SavedInvestor } from '../lib/types';

type Mode = 'signin' | 'register';

interface InvestorAuthModalProps {
  initialMode: Mode;
  onClose: () => void;
  onSuccess: (data: AuthResponse, mode: Mode) => void;
}

const MIN_NAME = 2;
const MIN_PASSWORD = 4;

/** Sign in to a saved career or create a new one. Render it only while it is open. */
export const InvestorAuthModal: React.FC<InvestorAuthModalProps> = ({ initialMode, onClose, onSuccess }) => {
  const [mode, setMode] = useState<Mode>(initialMode);
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [nameCheck, setNameCheck] = useState<{ name: string; available: boolean; message: string } | null>(null);
  const [savedProfiles, setSavedProfiles] = useState<SavedInvestor[]>([]);
  const passwordInputRef = useRef<HTMLInputElement>(null);

  const trimmedName = userName.trim();
  // Only trust an availability answer for the name currently typed.
  const availability = mode === 'register' && nameCheck?.name === trimmedName ? nameCheck : null;
  const isCheckingName = mode === 'register' && trimmedName.length >= MIN_NAME && availability === null;

  useEffect(() => {
    let cancelled = false;
    api.savedInvestors().then(
      (profiles) => !cancelled && setSavedProfiles(profiles),
      () => undefined, // the account chooser is optional
    );
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    if (mode !== 'register' || trimmedName.length < MIN_NAME) return;
    let cancelled = false;
    const timer = window.setTimeout(() => {
      api.checkName(trimmedName).then(
        (result) => !cancelled && setNameCheck({ name: trimmedName, available: result.available, message: result.message }),
        () => undefined,
      );
    }, 400);
    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [mode, trimmedName]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !isSubmitting) onClose();
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [isSubmitting, onClose]);

  const switchMode = (next: Mode) => {
    setMode(next);
    setErrorMessage(null);
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setErrorMessage(null);

    if (trimmedName.length < MIN_NAME) {
      setErrorMessage(`Investor name must be at least ${MIN_NAME} characters.`);
      return;
    }
    if (password.length < MIN_PASSWORD) {
      setErrorMessage(`Password must be at least ${MIN_PASSWORD} characters.`);
      passwordInputRef.current?.focus();
      return;
    }
    if (availability && !availability.available) {
      setErrorMessage(availability.message);
      return;
    }

    setIsSubmitting(true);
    try {
      const data = mode === 'register' ? await api.register(trimmedName, password) : await api.login(trimmedName, password);
      onSuccess(data, mode);
      onClose();
    } catch (error) {
      const message = error instanceof Error ? error.message : 'Something went wrong. Try again.';
      setErrorMessage(message);
      if (mode === 'register' && error instanceof ApiError && error.status === 409) {
        setNameCheck({ name: trimmedName, available: false, message });
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleSelectSavedProfile = (profileName: string) => {
    setUserName(profileName);
    switchMode('signin');
    window.setTimeout(() => passwordInputRef.current?.focus(), 0);
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-md"
      onClick={(event) => {
        if (event.target === event.currentTarget && !isSubmitting) onClose();
      }}
    >
      <div
        className="w-full max-w-md bg-slate-900 border border-slate-800 rounded-3xl shadow-2xl shadow-cyan-950/40 overflow-hidden relative flex flex-col text-slate-100"
        role="dialog"
        aria-modal="true"
        aria-labelledby="auth-title"
      >
        <div className="absolute top-0 left-0 right-0 h-1.5 bg-gradient-to-r from-emerald-400 via-teal-400 to-cyan-500" />

        <div className="p-6 pb-4 flex items-start justify-between border-b border-slate-800/80 relative z-10">
          <div className="flex items-center gap-3">
            <img
              src="/metrohunt-mark.svg"
              alt=""
              className="h-10 w-10 rounded-xl object-cover shadow-md shadow-cyan-500/20 border border-cyan-500/30 shrink-0"
            />
            <div>
              <span className="font-extrabold tracking-wider text-base bg-gradient-to-r from-emerald-400 via-teal-300 to-cyan-400 bg-clip-text text-transparent">
                METRO HUNT
              </span>
              <p id="auth-title" className="text-xs text-slate-400 mt-0.5">
                {mode === 'signin' ? 'Sign in to a saved career' : 'Create a new investor career'}
              </p>
            </div>
          </div>

          <button
            type="button"
            onClick={onClose}
            disabled={isSubmitting}
            className="p-1.5 rounded-xl text-slate-400 hover:text-slate-100 hover:bg-slate-800 transition-colors cursor-pointer"
            aria-label="Close"
          >
            <X size={18} />
          </button>
        </div>

        <div className="px-6 pt-4 relative z-10">
          <div className="grid grid-cols-2 p-1 rounded-2xl bg-slate-950 border border-slate-800 text-xs font-bold" role="tablist">
            <button
              type="button"
              role="tab"
              aria-selected={mode === 'signin'}
              onClick={() => switchMode('signin')}
              className={`py-2.5 rounded-xl transition-all cursor-pointer flex items-center justify-center gap-2 ${
                mode === 'signin' ? 'bg-slate-800 text-cyan-400 shadow-md border border-cyan-500/30' : 'text-slate-400 hover:text-slate-200'
              }`}
            >
              <LogIn size={14} />
              <span>Sign In</span>
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={mode === 'register'}
              onClick={() => switchMode('register')}
              className={`py-2.5 rounded-xl transition-all cursor-pointer flex items-center justify-center gap-2 ${
                mode === 'register'
                  ? 'bg-emerald-500/15 text-emerald-300 shadow-md border border-emerald-500/30'
                  : 'text-slate-400 hover:text-slate-200'
              }`}
            >
              <UserPlus size={14} />
              <span>New Career</span>
            </button>
          </div>
        </div>

        <div className="p-6 pt-4 flex-1 overflow-y-auto max-h-[75vh] relative z-10 space-y-4">
          {mode === 'signin' && savedProfiles.length > 0 && (
            <div className="space-y-2">
              <span className="text-[11px] font-mono uppercase tracking-wider text-slate-400 font-semibold block">
                Saved careers
              </span>
              <div className="space-y-1.5 max-h-36 overflow-y-auto pr-1">
                {savedProfiles.map((profile) => {
                  const isSelected = trimmedName.toLowerCase() === profile.userName.toLowerCase();
                  return (
                    <button
                      key={profile.userName}
                      type="button"
                      onClick={() => handleSelectSavedProfile(profile.userName)}
                      className={`w-full p-2.5 rounded-2xl border text-left transition-all flex items-center justify-between cursor-pointer ${
                        isSelected
                          ? 'bg-slate-800/90 border-cyan-500/50 text-cyan-300 ring-1 ring-cyan-500/20'
                          : 'bg-slate-950/60 border-slate-800 hover:border-slate-700 text-slate-300'
                      }`}
                    >
                      <div className="flex items-center gap-3 min-w-0">
                        <div className="w-8 h-8 rounded-full bg-gradient-to-br from-cyan-500 to-blue-600 flex items-center justify-center text-xs font-bold text-white uppercase shrink-0 shadow-sm">
                          {profile.userName.charAt(0)}
                        </div>
                        <div className="truncate">
                          <p className="text-xs font-bold truncate text-slate-100">{profile.userName}</p>
                          <p className="text-[10px] text-slate-400 font-mono">
                            {formatMoney(profile.liquidBalance)} cash · {profile.propertiesCount} properties · cycle{' '}
                            {profile.turnsSurvived}
                          </p>
                        </div>
                      </div>
                      <ChevronRight size={14} className="text-slate-500 shrink-0 ml-2" />
                    </button>
                  );
                })}
              </div>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4" noValidate>
            <div>
              <div className="flex items-center justify-between mb-1.5">
                <label htmlFor="investor-name" className="text-xs font-mono uppercase tracking-wider text-slate-300 font-semibold">
                  Investor name
                </label>
                {mode === 'register' && <span className="text-[11px] text-slate-400 font-mono">Must be unique</span>}
              </div>

              <div className="relative">
                <User size={16} className="absolute left-3.5 top-3.5 text-slate-500" />
                <input
                  id="investor-name"
                  type="text"
                  autoFocus
                  autoComplete="username"
                  maxLength={32}
                  value={userName}
                  onChange={(event) => {
                    setUserName(event.target.value);
                    setErrorMessage(null);
                  }}
                  placeholder={mode === 'signin' ? 'Your investor name' : 'Choose an investor name'}
                  disabled={isSubmitting}
                  className={`w-full pl-10 pr-10 py-3 bg-slate-950 border rounded-2xl text-sm font-semibold text-slate-100 placeholder-slate-600 focus:outline-none transition-colors ${
                    availability
                      ? availability.available
                        ? 'border-emerald-500/70 focus:border-emerald-400'
                        : 'border-red-500/70 focus:border-red-400'
                      : 'border-slate-800 focus:border-cyan-500/80'
                  }`}
                />
                <div className="absolute right-3.5 top-3.5">
                  {isCheckingName ? (
                    <Loader2 size={16} className="text-cyan-400 animate-spin" />
                  ) : availability ? (
                    availability.available ? (
                      <CheckCircle2 size={16} className="text-emerald-400" />
                    ) : (
                      <AlertCircle size={16} className="text-red-400" />
                    )
                  ) : null}
                </div>
              </div>

              {availability && (
                <p
                  className={`mt-1.5 flex items-center gap-1 text-xs font-medium ${
                    availability.available ? 'text-emerald-400' : 'text-red-400'
                  }`}
                >
                  {availability.available ? <CheckCircle2 size={13} /> : <AlertCircle size={13} />}
                  {availability.message}
                </p>
              )}
            </div>

            <div>
              <div className="flex items-center justify-between mb-1.5">
                <label htmlFor="investor-password" className="text-xs font-mono uppercase tracking-wider text-slate-300 font-semibold">
                  Password
                </label>
                <span className="text-[11px] text-slate-400 font-mono">At least {MIN_PASSWORD} characters</span>
              </div>

              <div className="relative">
                <Lock size={16} className="absolute left-3.5 top-3.5 text-slate-500" />
                <input
                  id="investor-password"
                  ref={passwordInputRef}
                  type={showPassword ? 'text' : 'password'}
                  autoComplete={mode === 'register' ? 'new-password' : 'current-password'}
                  value={password}
                  onChange={(event) => {
                    setPassword(event.target.value);
                    setErrorMessage(null);
                  }}
                  placeholder="Password"
                  disabled={isSubmitting}
                  className="w-full pl-10 pr-10 py-3 bg-slate-950 border border-slate-800 rounded-2xl text-sm font-semibold text-slate-100 placeholder-slate-600 focus:outline-none focus:border-cyan-500/80 transition-colors"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword((shown) => !shown)}
                  className="absolute right-3 top-3 p-1 text-slate-500 hover:text-slate-300 cursor-pointer"
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                >
                  {showPassword ? <EyeOff size={16} /> : <Eye size={16} />}
                </button>
              </div>
            </div>

            {mode === 'register' && (
              <div className="p-3.5 rounded-2xl bg-slate-950/80 border border-slate-800 text-xs flex items-center gap-3">
                <div className="w-8 h-8 rounded-xl bg-emerald-500/10 border border-emerald-500/20 flex items-center justify-center text-emerald-400 shrink-0">
                  <Sparkles size={16} />
                </div>
                <div className="leading-tight">
                  <p className="font-bold text-slate-200">Starts with {formatMoney(STARTING_CASH)} in cash</p>
                  <p className="text-[11px] text-slate-400 mt-0.5">Your career is saved on the server; sign in again any time.</p>
                </div>
              </div>
            )}

            {errorMessage && (
              <div role="alert" className="p-3 rounded-2xl bg-red-500/10 border border-red-500/30 text-red-300 text-xs flex items-center gap-2">
                <AlertCircle size={15} className="shrink-0 text-red-400" />
                <span>{errorMessage}</span>
              </div>
            )}

            <button
              type="submit"
              disabled={isSubmitting || (availability !== null && !availability.available)}
              className={`w-full py-3.5 px-6 rounded-2xl font-extrabold text-xs uppercase tracking-wider shadow-lg transition-all flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed ${
                mode === 'register'
                  ? 'bg-gradient-to-r from-emerald-500 via-teal-500 to-cyan-500 hover:from-emerald-400 hover:to-cyan-400 text-slate-950 shadow-emerald-500/25'
                  : 'bg-cyan-500 hover:bg-cyan-400 text-slate-950 shadow-cyan-500/25'
              }`}
            >
              {isSubmitting ? (
                <>
                  <Loader2 size={16} className="animate-spin" />
                  <span>{mode === 'register' ? 'Creating career…' : 'Signing in…'}</span>
                </>
              ) : mode === 'register' ? (
                <>
                  <UserPlus size={16} />
                  <span>Create Career</span>
                </>
              ) : (
                <>
                  <LogIn size={16} />
                  <span>Sign In</span>
                </>
              )}
            </button>
          </form>
        </div>
      </div>
    </div>
  );
};
