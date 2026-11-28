import React from 'react';
import { Sparkles } from 'lucide-react';

export const Toast: React.FC<{ message: string | null }> = ({ message }) => (
  <div aria-live="polite" role="status" className="fixed bottom-6 right-6 z-[60] max-w-sm">
    {message && (
      <div className="flex items-start gap-2.5 px-4 py-3 rounded-2xl bg-slate-900 border border-slate-700 shadow-2xl text-xs font-mono text-slate-100">
        <Sparkles size={16} className="text-amber-400 shrink-0 mt-px" />
        <span>{message}</span>
      </div>
    )}
  </div>
);
