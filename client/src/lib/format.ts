const usd = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'USD',
  maximumFractionDigits: 0,
});

/** "$1,234,567" (rounded to whole dollars). */
export const formatMoney = (value: number): string => usd.format(value);

/** "+$1,234" / "-$1,234" / "$0". */
export const formatSignedMoney = (value: number): string =>
  value > 0 ? `+${usd.format(value)}` : usd.format(value);

const trimNumber = (value: number): string => Number(value.toFixed(value < 10 ? 2 : 1)).toString();

/** Short form for headlines and goal labels: "$950", "$250k", "$1.5M", "$10M", "$1B". */
export function formatCompactMoney(value: number): string {
  const sign = value < 0 ? '-' : '';
  const abs = Math.abs(value);
  if (abs >= 1_000_000_000) return `${sign}$${trimNumber(abs / 1_000_000_000)}B`;
  if (abs >= 1_000_000) return `${sign}$${trimNumber(abs / 1_000_000)}M`;
  if (abs >= 1_000) return `${sign}$${trimNumber(abs / 1_000)}k`;
  return `${sign}$${Math.round(abs)}`;
}

/** 0.065 → "6.5%". */
export const formatPercent = (ratio: number, digits = 1): string => `${(ratio * 100).toFixed(digits)}%`;
