// Client-side copies of a few rules from MetroHunt.Server/Models/GameRules.cs,
// used for previews before the server confirms an action. Keep them in sync.

export const STARTING_CASH = 100_000;
export const VACANCY_ALLOWANCE = 0.05;
export const ANNUAL_MAINTENANCE_RATE = 0.01;
export const RENOVATION_COST_RATE = 0.05;
export const RENOVATION_UPLIFT_PER_POINT = 0.004;
export const LOAN_TERM_MONTHS = 24;

/** Seconds between automatic market cycles on the game screen. */
export const MARKET_CYCLE_SECONDS = 45;

export interface GoalPreset {
  value: number;
  label: string;
  description: string;
}

/** The net-worth goals a career can aim for (the lobby and the in-game tracker use the same list). */
export const GOAL_PRESETS: readonly GoalPreset[] = [
  { value: 2_000_000, label: 'Sprint', description: 'A quick run' },
  { value: 10_000_000, label: 'Standard', description: 'A balanced portfolio' },
  { value: 100_000_000, label: 'Marathon', description: 'A long growth run' },
  { value: 1_000_000_000, label: 'Empire', description: 'High stakes' },
];

export const DEFAULT_GOAL = 10_000_000;

/** Monthly instalment of a fixed-rate loan, as the server computes it. */
export function monthlyLoanPayment(principal: number, annualRate: number, months = LOAN_TERM_MONTHS): number {
  const monthlyRate = annualRate / 12;
  if (monthlyRate === 0) return principal / months;
  return (principal * monthlyRate) / (1 - Math.pow(1 + monthlyRate, -months));
}
