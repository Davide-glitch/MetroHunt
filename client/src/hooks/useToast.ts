import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * One toast at a time. A new message replaces the current one and restarts the
 * timer (the old code let an earlier timeout hide a newer message early).
 */
export function useToast(durationMs = 4500) {
  const [toast, setToast] = useState<string | null>(null);
  const timer = useRef<number | undefined>(undefined);

  const showToast = useCallback(
    (message: string) => {
      window.clearTimeout(timer.current);
      setToast(message);
      timer.current = window.setTimeout(() => setToast(null), durationMs);
    },
    [durationMs],
  );

  useEffect(() => () => window.clearTimeout(timer.current), []);

  return { toast, showToast };
}
