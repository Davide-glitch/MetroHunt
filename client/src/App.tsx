import { useCallback, useEffect, useRef, useState } from 'react';
import { Navbar } from './components/Navbar';
import { RaceTracker } from './components/RaceTracker';
import { FinancialMetrics } from './components/FinancialMetrics';
import { PortfolioTable } from './components/PortfolioTable';
import { Marketplace } from './components/Marketplace';
import { LoanModal } from './components/LoanModal';
import { VictoryModal } from './components/VictoryModal';
import type { VictoryInfo } from './components/VictoryModal';
import { LobbyPage } from './components/LobbyPage';
import { WorkDealModal } from './components/WorkDealModal';
import { MarketCycleTimer } from './components/MarketCycleTimer';
import { Toast } from './components/Toast';
import { useToast } from './hooks/useToast';
import { api, ApiError, tokenStore } from './lib/api';
import { formatSignedMoney } from './lib/format';
import { ANNUAL_MAINTENANCE_RATE, DEFAULT_GOAL, VACANCY_ALLOWANCE } from './lib/gameConfig';
import type { AuthResponse, PlayerState, Property, WorkTier } from './lib/types';

type View = 'lobby' | 'game';
type BusyAction = 'advance' | 'buy' | 'renovate' | 'loan';

export function App() {
  const [view, setView] = useState<View>('lobby');
  const [player, setPlayer] = useState<PlayerState | null>(null);
  const [listings, setListings] = useState<Property[]>([]);
  const [busy, setBusy] = useState<BusyAction | null>(null);
  const [isLoanOpen, setIsLoanOpen] = useState(false);
  const [isWorkDealOpen, setIsWorkDealOpen] = useState(false);
  const [victory, setVictory] = useState<VictoryInfo | null>(null);
  const { toast, showToast } = useToast();

  // Latest state for callbacks that compare "before" and "after" a refresh.
  const playerRef = useRef<PlayerState | null>(null);
  const busyRef = useRef<BusyAction | null>(null);

  const applyState = useCallback((state: PlayerState) => {
    const previous = playerRef.current;
    if (previous?.id === state.id && previous.goalReachedAtTurn === null && state.goalReachedAtTurn !== null) {
      setVictory({
        playerName: state.userName,
        netWorth: state.netWorth,
        target: state.targetNetWorth,
        turn: state.goalReachedAtTurn,
      });
    }
    playerRef.current = state;
    setPlayer(state);
  }, []);

  const signOut = useCallback(
    (message?: string) => {
      tokenStore.clear();
      playerRef.current = null;
      setPlayer(null);
      setListings([]);
      setVictory(null);
      setView('lobby');
      if (message) showToast(message);
    },
    [showToast],
  );

  const reportError = useCallback(
    (error: unknown) => {
      if (error instanceof ApiError && error.status === 401) {
        signOut(error.message);
      } else {
        showToast(error instanceof Error ? error.message : 'Something went wrong.');
      }
    },
    [showToast, signOut],
  );

  const refresh = useCallback(async () => {
    const [state, open] = await Promise.all([api.state(), api.listings()]);
    applyState(state);
    setListings(open);
  }, [applyState]);

  // Resume a stored session on page load (the lobby offers "continue" once it is loaded).
  useEffect(() => {
    if (!tokenStore.get()) return;
    let cancelled = false;
    Promise.all([api.state(), api.listings()]).then(
      ([state, open]) => {
        if (cancelled) return;
        applyState(state);
        setListings(open);
      },
      (error: unknown) => {
        if (error instanceof ApiError && error.status === 401) tokenStore.clear();
      },
    );
    return () => {
      cancelled = true;
    };
  }, [applyState]);

  /** Runs one game action at a time, shows its message, then reloads the state either way. */
  const runAction = useCallback(
    async (kind: BusyAction, action: () => Promise<{ message: string }>) => {
      if (busyRef.current) return;
      busyRef.current = kind;
      setBusy(kind);
      try {
        const result = await action();
        showToast(result.message);
      } catch (error) {
        reportError(error);
      } finally {
        await refresh().catch(reportError);
        busyRef.current = null;
        setBusy(null);
      }
    },
    [refresh, reportError, showToast],
  );

  const handleAuthSuccess = async (auth: AuthResponse, mode: 'signin' | 'register', target: number) => {
    tokenStore.set(auth.token);
    try {
      if (mode === 'register') await api.setTarget(target);
      await refresh();
      setView('game');
      showToast(auth.message);
    } catch (error) {
      reportError(error);
    }
  };

  const handleAdvanceTurn = () =>
    runAction('advance', async () => {
      const result = await api.advanceTurn();
      const parts = [`Cycle ${result.turnNumber} complete · net cash flow ${formatSignedMoney(result.netCashflow)}`];
      if (result.missedLoanPayments > 0) parts.push(`${result.missedLoanPayments} loan payment(s) missed`);
      if (result.newEventTitle) parts.push(`New event: ${result.newEventTitle}`);
      return { message: parts.join(' · ') };
    });

  const handleBuyProperty = (propertyId: number, rowVersion: string) =>
    runAction('buy', () => api.buy(propertyId, rowVersion));

  const handleRenovateProperty = (propertyId: number) => runAction('renovate', () => api.renovate(propertyId));

  const handleTakeLoan = (principal: number) =>
    runAction('loan', async () => {
      const result = await api.takeLoan(principal);
      setIsLoanOpen(false);
      return result;
    });

  const handleGenerateListings = async () => {
    try {
      const { created } = await api.generateListings(6);
      setListings(await api.listings());
      showToast(`${created} new properties came to market.`);
    } catch (error) {
      reportError(error);
    }
  };

  const handleWorkDeal = async (tier: string) => {
    try {
      const result = await api.work(tier as WorkTier);
      showToast(result.message);
      await refresh();
      return { success: true, earnedAmount: result.earnedAmount, dealTitle: result.dealTitle, message: result.message };
    } catch (error) {
      reportError(error);
      return { success: false, message: error instanceof Error ? error.message : 'The deal fell through.' };
    }
  };

  const handleSetTarget = async (target: number) => {
    try {
      applyState(await api.setTarget(target));
    } catch (error) {
      reportError(error);
    }
  };

  const handleAbandonCareer = async () => {
    try {
      const result = await api.abandon();
      setVictory(null);
      playerRef.current = null;
      await refresh();
      showToast(result.message);
      setView('lobby');
    } catch (error) {
      reportError(error);
    }
  };

  if (view === 'lobby' || !player) {
    return (
      <>
        <LobbyPage
          initialPlayerName={player?.userName ?? ''}
          initialTarget={player?.targetNetWorth ?? DEFAULT_GOAL}
          onAuthSuccess={handleAuthSuccess}
          onNotify={showToast}
        />
        <Toast message={toast} />
      </>
    );
  }

  // Rent after the vacancy allowance, less upkeep; loan payments are shown separately.
  const monthlyCashflow = player.ownedProperties.reduce(
    (sum, p) => sum + p.monthlyRent * (1 - VACANCY_ALLOWANCE) - (p.price * ANNUAL_MAINTENANCE_RATE) / 12,
    0,
  );

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 flex flex-col font-sans selection:bg-emerald-500 selection:text-slate-950">
      <Navbar
        userName={player.userName}
        onOpenLobby={() => setView('lobby')}
        onAbandon={handleAbandonCareer}
        onOpenLoan={() => setIsLoanOpen(true)}
        onWorkDeal={() => setIsWorkDealOpen(true)}
        isWorking={false}
        onAdvanceTurn={handleAdvanceTurn}
        isAdvancing={busy === 'advance'}
        onResetGame={handleAbandonCareer}
      />

      <main className="flex-1 max-w-7xl w-full mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <MarketCycleTimer
          currentTurn={player.turnsSurvived}
          onAdvanceTurn={handleAdvanceTurn}
          isAdvancing={busy === 'advance'}
          centralBankRate={player.loanAnnualRate}
        />

        <RaceTracker
          targetNetWorth={player.targetNetWorth}
          players={[
            {
              playerId: player.id,
              playerName: player.userName,
              netWorth: player.netWorth,
              propertiesOwned: player.ownedProperties.length,
              isEliminated: false,
            },
          ]}
          currentPlayerId={player.id}
          currentNetWorth={player.netWorth}
          currentPropertiesCount={player.ownedProperties.length}
          onSetTarget={handleSetTarget}
        />

        <FinancialMetrics
          liquidBalance={player.liquidBalance}
          netWorth={player.netWorth}
          monthlyCashflow={monthlyCashflow}
          centralBankRate={player.loanAnnualRate}
          turnsSurvived={player.turnsSurvived}
        />

        <PortfolioTable
          properties={player.ownedProperties}
          liquidBalance={player.liquidBalance}
          onRenovate={handleRenovateProperty}
          isRenovating={busy === 'renovate'}
        />

        <Marketplace
          listings={listings}
          liquidBalance={player.liquidBalance}
          onBuyProperty={handleBuyProperty}
          onGenerateListings={handleGenerateListings}
          isBuying={busy === 'buy'}
        />
      </main>

      <Toast message={toast} />

      <WorkDealModal
        isOpen={isWorkDealOpen}
        onClose={() => setIsWorkDealOpen(false)}
        onCompleteDeal={handleWorkDeal}
        turnsSurvived={player.turnsSurvived}
      />

      <LoanModal
        isOpen={isLoanOpen}
        onClose={() => setIsLoanOpen(false)}
        onTakeLoan={handleTakeLoan}
        isTakingLoan={busy === 'loan'}
      />

      <VictoryModal
        victory={victory}
        onKeepPlaying={() => setVictory(null)}
        onStartNewCareer={handleAbandonCareer}
      />
    </div>
  );
}

export default App;
