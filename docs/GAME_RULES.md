# Metro Hunt game rules

Every number here comes from `MetroHunt.Server/Models/GameRules.cs` and
`MetroHunt.Server/Services/SimulationEngine.cs`; the tests in `MetroHunt.Tests` pin them down.
A **cycle** is one month of game time.

## Your career

| | |
| --- | --- |
| Starting cash | $100,000 |
| Net worth | cash + value of your properties − remaining loan balances |
| Goals | $2M, $10M (default), $100M or $1B. The server accepts any goal from $1M to $1B. |
| Reaching the goal | Recorded with the cycle it happened on; the game goes on. Changing the goal starts the check over. |
| Abandon | Your properties go back on the market; loans, events and ledger are deleted; you restart at cycle 0 with $100,000. Your goal is kept. |

Each career is separate: turns, goals, events and resets never affect other players. The
listings are shared, though: once someone buys a property, it is gone from everyone's market.

## Properties

A new listing gets a random district and type, a price around the base price below (±15%),
and a condition between 70% and 97%. The first two listings of every batch are apartments,
so a new career can always afford something.

| Type | Base price | | District | Price factor | Appreciation per cycle* |
| --- | --- | --- | --- | --- | --- |
| Apartment | $35,000 | | Financial | ×1.40 | 0.5% |
| House | $120,000 | | Downtown | ×1.25 | 0.4% |
| Commercial | $350,000 | | Suburbs | ×0.95 | 0.3% |
| HighRise | $950,000 | | Industrial | ×0.75 | 0.2% |

\* multiplied by the building's condition (a 50% building appreciates half as fast).

**Rent** per cycle = value × 0.65% × (50% + 50% × condition). A building at 100% condition
yields 7.8% a year gross; at 0% condition it yields half that.

When fewer than 4 listings are for sale after a purchase, 4 new ones come to market.
"More Listings" adds 6 (the API allows 1-12 at a time).

## A market cycle, step by step

1. **Rent.** Gross rent of all your properties, minus a 5% vacancy and collection allowance.
2. **Upkeep.** 1% of each property's value per year, charged monthly. If cash plus rent cannot
   cover it, what can be paid is paid and **every** property loses 2 condition points
   (minimum 10%).
3. **Loans.** Each loan's instalment is paid from what is left, oldest loan first. A loan
   that cannot be paid in full is skipped: you pay nothing, but that month's interest is added
   to its balance. A loan whose balance reaches $0 is closed.
4. **Values.** Each property's value grows by its district trend × condition, then by the
   active market events that cover its district. Rent is recalculated from the new value.
5. **Events.** Active events count down one cycle. Then there is a 20% chance that a new event
   starts; it takes effect from the next cycle.

## Market events

An event spreads its total effect evenly over its duration (a +21% event over 2 cycles adds 10%
per cycle) and only affects your own holdings in its district.

| Event | Area | Total effect | Duration |
| --- | --- | --- | --- |
| Tech Sector Boom | one random district | +25% | 4 cycles |
| Credit Crunch | the whole city | −18% | 3 cycles |
| Transit Line Approved | one random district | +18% | 5 cycles |
| Industrial Re-Zoning | Industrial | +15% | 4 cycles |

## Loans

| | |
| --- | --- |
| Rate | 6.5% a year, fixed |
| Term | 24 cycles, equal instalments (a $100,000 loan costs $4,454.63 per cycle) |
| Credit limit | total debt ≤ 3 × net worth (no new loans while net worth is zero or negative) |
| At most | 3 loans at a time |

Borrowing adds the same amount to cash and to debt, so it does not change net worth until you
invest the money.

## Renovation

Costs 5% of the property's value, restores it to 100% condition and raises its value by 0.4%
for every condition point restored: a 70% building gains 12%, a 99% building only 0.4%.

## Brokerage deals

| Deal | Takes | Pays |
| --- | --- | --- |
| Quick | 3 seconds | $5,000 - $12,000 |
| Syndicate | 6 seconds | $18,000 - $38,000 |
| Institutional | 12 seconds | $55,000 - $125,000 |

Every completed cycle adds an experience bonus of $800 per deal (up to $35,000). The server
enforces the deal length: a deal pays out only if at least that long has passed since your
previous payout.

## Accounts

- Investor names are unique (2-32 characters, case-insensitive). Passwords need at least 4
  characters.
- Five wrong passwords in a row lock a career for 5 minutes.
- A sign-in lasts 7 days.

## Concurrency

- Buying sends the listing's row version; if the listing changed since it was loaded, the
  purchase is refused (`409`) and the market is refreshed.
- Every change to a player rotates its concurrency stamp, so two simultaneous requests for the
  same career (a double click, two tabs, the auto-timer plus a click) cannot both apply: one
  succeeds and the other gets `409` with "refresh and try again".
