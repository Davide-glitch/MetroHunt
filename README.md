# Metro Hunt

[![CI](https://github.com/Davide-glitch/MetroHunt/actions/workflows/ci.yml/badge.svg)](https://github.com/Davide-glitch/MetroHunt/actions/workflows/ci.yml)

Metro Hunt is a real estate investment tycoon game. You start with $100,000, buy rental
properties, keep them in good repair, borrow against your net worth and ride the market
cycles until you reach the net-worth goal you picked: $2M, $10M, $100M or $1B.

It is a full-stack project: an **ASP.NET Core 9** API with **Entity Framework Core**
(SQL Server or SQLite) and a **React 19 + TypeScript + Vite** client.

![The game screen](docs/images/game.jpg)

## Features

- **Your own career.** Each investor profile (name + password) keeps its own cash, properties,
  loans, goal, market events and ledger. Several people can play on one server without
  touching each other's games.
- **A real economy.** Rent depends on value and condition, buildings need upkeep, unpaid
  upkeep wears them down, values follow district trends, and random market events
  (booms, a credit crunch, a new metro line) move them for a few cycles.
- **Leverage with limits.** Borrow up to 3x your net worth (at most 3 loans), repaid over 24
  cycles at 6.5%. Missed instalments add their interest to the balance.
- **Renovations, brokerage deals, a ledger.** Restore buildings to 100% for a value boost,
  broker 3/6/12-second deals for cash, and review every money movement in the ledger.
- **Market cycles.** A cycle settles rent, upkeep and loan payments. It runs every 45 seconds
  (paused while a dialog is open or the tab is hidden), or on demand.
- **Built to be correct under concurrency.** Listings use optimistic concurrency (row
  versions), player rows rotate a concurrency stamp on every write, and conflicting requests
  get a clean `409` instead of silently losing money.

| Lobby | Portfolio and marketplace |
| --- | --- |
| ![Lobby](docs/images/lobby.jpg) | ![Portfolio and marketplace](docs/images/portfolio.jpg) |

The exact rules and numbers are in [docs/GAME_RULES.md](docs/GAME_RULES.md).

## Quick start (Windows)

You need the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and
[Node.js 20.19+](https://nodejs.org/). Docker Desktop is optional.

```powershell
git clone https://github.com/Davide-glitch/MetroHunt.git
cd MetroHunt
.\setup.bat
```

`setup.bat` checks the tools, starts SQL Server in Docker (if Docker is installed), builds the
API and installs the client packages. Then start the game:

```powershell
.\start.bat
```

`start.bat` opens two windows (API and web client), waits until the API answers and opens
<http://localhost:5173>. Close the two windows to stop the game.

**No Docker or SQL Server?** Use the built-in SQLite mode; the game is saved to
`MetroHunt.Server\metrohunt.db`:

```powershell
.\start.bat sqlite
```

Add `nobrowser` to either command to skip opening the browser.

## Running it by hand (any OS)

```bash
# Terminal 1 - API on http://localhost:5000
cd MetroHunt.Server
dotnet run --urls http://localhost:5000
# or, without SQL Server:
Database__Provider=Sqlite dotnet run --urls http://localhost:5000   # PowerShell: $env:Database__Provider="Sqlite"

# Terminal 2 - client on http://localhost:5173 (proxies /api to port 5000)
cd client
npm ci
npm run dev
```

For SQL Server you can also use `docker compose up -d` (SQL Server 2022 on port 1433, using
the `sa` password from `docker-compose.yml`).

## Configuration

Settings live in `MetroHunt.Server/appsettings.json` and can be overridden with environment
variables (`Section__Key`) or `dotnet user-secrets`.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Database:Provider` | `SqlServer` | `SqlServer` or `Sqlite` |
| `ConnectionStrings:DefaultConnection` | Docker SQL Server on `localhost,1433` | Used when the provider is SQL Server |
| `ConnectionStrings:Sqlite` | `Data Source=metrohunt.db` | Used when the provider is SQLite |
| `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` | development values | Token signing. **Use your own key (32+ characters) anywhere public.** |

Using a local SQL Server instance instead of Docker (Windows authentication):

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=.;Database=MetroHuntDb;Trusted_Connection=True;TrustServerCertificate=True"
```

The database is created on first start. Databases created by older versions of Metro Hunt are
upgraded in place (new columns are added; nothing is dropped).

## How to play

1. **Pick a goal and start a career.** In the lobby, choose a goal and create an investor
   profile. Next time, sign in with the same name and password, or press **Continue**.
2. **Buy rentals.** Cheap apartments are always on the market. Look at price, rent, yield and
   condition. **More Listings** brings new properties to market.
3. **Keep cash for upkeep.** Each cycle collects rent (minus 5% vacancy) and charges upkeep
   (1% of value per year). If you cannot pay, your buildings lose condition and rent.
4. **Renovate** worn buildings: 5% of the value restores them to 100% and adds 0.4% of value
   per condition point restored.
5. **Borrow carefully.** Loans multiply what you can buy, but the instalments come first.
6. **Work deals** when you need cash quickly.
7. **Reach your goal.** You can keep playing afterwards, raise the goal, or start over.
   **Abandon** gives everything back and restarts the career at $100,000.

## API

All game endpoints need the token returned by register or login
(`Authorization: Bearer <token>`). In development, Swagger UI is at
<http://localhost:5000/swagger> (use **Authorize** to paste the token), and
`MetroHunt.Server/MetroHunt.Server.http` has ready-made requests.

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/health` | API and database status |
| POST | `/api/auth/register-investor` | Create a career `{ userName, password }` |
| POST | `/api/auth/login-investor` | Sign in (5 wrong passwords lock the career for 5 minutes) |
| GET | `/api/auth/check-name?name=` | Is an investor name free? |
| GET | `/api/auth/saved-investors` | Recently active careers for the sign-in list |
| GET | `/api/game/state` | Cash, net worth, holdings, loans, credit, goal and events |
| POST | `/api/game/advance-turn` | Settle one market cycle |
| POST | `/api/game/work?tier=quick\|syndicate\|institutional` | Broker a deal |
| POST | `/api/game/target?target=` | Change the net-worth goal |
| POST | `/api/game/abandon` | Restart the career |
| GET | `/api/market/properties` | Listings for sale |
| POST | `/api/market/buy/{id}` | Buy a listing `{ rowVersionBase64 }` |
| POST | `/api/market/renovate/{id}` | Renovate a property you own |
| POST | `/api/market/loan` | Borrow `{ principal }` |
| POST | `/api/market/generate?count=` | Bring 1-12 new listings to market |
| GET | `/api/market/audit-logs` | The career's last 50 ledger entries |

Errors come back as `{ "message": "..." }` or a ProblemDetails `{ "title": "..." }` with the
matching status (`400`, `401`, `404`, `409`, `429`).

## Project structure

```
MetroHunt.Server/          ASP.NET Core 9 API
  Controllers/             Auth, Game and Market endpoints
  Services/                SimulationEngine (the game rules), WorkDealThrottle
  Models/                  EF Core entities and GameRules (all tuning numbers)
  Data/                    DbContext (concurrency stamps) and DatabaseInitializer
  Infrastructure/          Exception handler, claims helpers
  Hubs/                    SignalR lobby hub (groundwork for multiplayer, not used yet)
MetroHunt.Tests/           xUnit tests: engine rules on SQLite + API tests with WebApplicationFactory
client/                    React 19 + TypeScript + Vite + Tailwind CSS 4
  src/lib/                 API client, response types, formatting, shared game constants
  src/components/          Lobby, sign-in dialog, game screen panels and dialogs
  src/hooks/               Toasts and API health polling
docs/                      Game rules and screenshots
setup.bat, start.bat       Windows setup and launcher
docker-compose.yml         SQL Server 2022 for local development
```

## Tests and CI

```powershell
dotnet test MetroHunt.sln     # 48 server tests, about 2 seconds, no database server needed
cd client
npm run lint                  # oxlint, fails on any warning
npm run build                 # type-check + production build
```

GitHub Actions runs all three on every push and pull request.

## Troubleshooting

- **The lobby says "Server offline".** The API is not running on port 5000. Run `start.bat`,
  or check the "MetroHunt API" window for errors.
- **"Database offline" / the API stops with "Could not reach or prepare the SQL Server
  database".** SQL Server is not reachable. Start Docker Desktop and run
  `docker compose up -d`, or use `start.bat sqlite`. A local SQL Server instance must have
  TCP/IP enabled, or use the Windows authentication connection string above.
- **"Port 5173 is already in use".** Another dev server is running; close it. The client
  refuses to move to another port so that `start.bat` and the links above stay correct.
- **"Your session has expired".** Tokens last 7 days, and a token for a career that no longer
  exists (for example after switching databases) is rejected. Sign in again.
- **"Too many wrong passwords".** Wait 5 minutes and try again.

## Tech stack

- **Backend:** ASP.NET Core 9, Entity Framework Core 9 (SQL Server / SQLite), ASP.NET Core
  Identity, JWT bearer authentication, Swagger
- **Frontend:** React 19, TypeScript 6, Vite 8, Tailwind CSS 4, lucide-react, oxlint
- **Tests:** xUnit, Microsoft.AspNetCore.Mvc.Testing, SQLite in-memory
- **Tooling:** GitHub Actions, Docker Compose
