import { useEffect, useState } from 'react';
import { api } from '../lib/api';

export type ApiHealth = 'checking' | 'online' | 'database-down' | 'offline';

/** Polls GET /api/health so the lobby can say whether the game can actually be played. */
export function useApiHealth(intervalMs = 15_000): ApiHealth {
  const [health, setHealth] = useState<ApiHealth>('checking');

  useEffect(() => {
    let cancelled = false;

    const check = () => {
      api.health().then(
        (status) => !cancelled && setHealth(status.database === 'ok' ? 'online' : 'database-down'),
        () => !cancelled && setHealth('offline'),
      );
    };

    check();
    const timer = window.setInterval(check, intervalMs);
    return () => {
      cancelled = true;
      window.clearInterval(timer);
    };
  }, [intervalMs]);

  return health;
}
