// Shapes of the JSON the Metro Hunt API returns (see MetroHunt.Server/DTOs).

export type PropertyType = 'Apartment' | 'House' | 'Commercial' | 'HighRise';

export interface Property {
  id: number;
  title: string;
  district: string;
  type: string;
  price: number;
  monthlyRent: number;
  condition: number;
  isOccupied: boolean;
  /** Optimistic-concurrency token; send it back when buying. */
  rowVersion: string;
}

export interface Loan {
  id: number;
  principal: number;
  interestRate: number;
  remainingBalance: number;
  monthlyPayment: number;
}

export interface MarketEvent {
  title: string;
  description: string;
  /** null means city-wide. */
  affectedDistrict: string | null;
  multiplier: number;
  remainingTurns: number;
}

export interface PlayerState {
  id: string;
  userName: string;
  liquidBalance: number;
  turnsSurvived: number;
  portfolioValue: number;
  totalDebt: number;
  netWorth: number;
  targetNetWorth: number;
  goalReachedAtTurn: number | null;
  creditLimit: number;
  availableCredit: number;
  loanSlotsLeft: number;
  loanAnnualRate: number;
  monthlyDebtService: number;
  ownedProperties: Property[];
  activeLoans: Loan[];
  activeEvents: MarketEvent[];
}

export interface AuthResponse {
  success: boolean;
  message: string;
  token: string;
  userId: string;
  userName: string;
  liquidBalance: number;
}

export interface SavedInvestor {
  userName: string;
  liquidBalance: number;
  propertiesCount: number;
  turnsSurvived: number;
}

export interface NameCheck {
  exists: boolean;
  available: boolean;
  message: string;
}

export interface ActionResult {
  success: boolean;
  message: string;
}

export interface AdvanceTurnResult {
  turnNumber: number;
  grossRent: number;
  rentCollected: number;
  vacancyLoss: number;
  maintenancePaid: number;
  loanPaymentsPaid: number;
  missedLoanPayments: number;
  netCashflow: number;
  newBalance: number;
  newNetWorth: number;
  newEventTitle: string | null;
  newEventDescription: string | null;
}

export type WorkTier = 'quick' | 'syndicate' | 'institutional';

export interface WorkDealResult extends ActionResult {
  earnedAmount: number;
  newBalance: number;
  newNetWorth: number;
  dealTitle: string;
}

export interface AuditLogEntry {
  id: number;
  actionType: string;
  description: string;
  amount: number;
  postBalance: number;
  turnNumber: number;
  timestamp: string;
  propertyTitle: string | null;
}

export interface HealthStatus {
  status: string;
  database: string;
}
