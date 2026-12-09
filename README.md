# Student Fee & Due Ledger

.NET 8 (CQRS + Clean Architecture) · PostgreSQL 16 · Redis 7 · React 18 + TypeScript + Vite

```
StudentFeeLedger/
├── backend/            .NET 8 solution (Domain / Application / Infrastructure / Api / tests)
├── frontend/           React app
├── docker-compose.yml  PostgreSQL + Redis (and optional API container)
├── DECISIONS.md
└── AI_USAGE.md
```

## Requirements
.NET 8 SDK, Node 18+ (20+ recommended), Docker Desktop.

## Run locally

**1. PostgreSQL + Redis**
```
docker compose up -d postgres redis
```

**2. Backend** (http://localhost:8080, Swagger at /swagger)
```
cd backend
dotnet restore
dotnet run --project src/StudentFee.Api
```
`launchSettings.json` provides the local env vars. To override them yourself:
`POSTGRES_CONNECTION`, `REDIS_CONNECTION` (optional `CORS_ORIGINS`, `ASPNETCORE_URLS`).

PowerShell example:
```
$env:POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=studentfee;Username=postgres;Password=postgres"
$env:REDIS_CONNECTION="localhost:6379"
dotnet run --project src/StudentFee.Api --urls http://localhost:8080
```
The schema is created automatically on first start.

**3. Frontend** (http://localhost:5173)
```
cd frontend
npm install
npm run dev
```
Backend URL is read from `VITE_API_URL` (see `frontend/.env.example`, default `http://localhost:8080`).

## Tests
```
cd backend
dotnet test
```

## Everything in Docker (optional)
```
docker compose --profile full up --build
```

## First-use flow
Setup → add a branch → create a program with courses → Enroll student → open the student → Take payment / Reverse → Daily collection.

## Configuration
| Variable | Used by | Example |
|---|---|---|
| `POSTGRES_CONNECTION` | backend | `Host=localhost;Port=5432;Database=studentfee;Username=postgres;Password=postgres` |
| `REDIS_CONNECTION` | backend | `localhost:6379` |
| `ASPNETCORE_URLS` | backend (optional) | `http://localhost:8080` (default) |
| `CORS_ORIGINS` | backend (optional) | `http://localhost:5173` (default: any) |
| `VITE_API_URL` | frontend | `http://localhost:8080` |

No connection strings are hard-coded; for local development `launchSettings.json` supplies them.

## API
| Method & path | Purpose | Notable errors |
|---|---|---|
| `POST /branches`, `GET /branches` | create / list branches | 400 invalid code, 409 duplicate code |
| `POST /programs`, `GET /programs` | create program with courses / list with current fees | 400 |
| `PATCH /courses/{id}` | update current fee (enrolled students unaffected) | 404 |
| `POST /students` | enrol (snapshots fees, rounds discount) | 400, 404, 409 duplicate mobile+program |
| `GET /students?search=&branchId=&page=&pageSize=` | list with payable / paid / due, search by name or mobile | |
| `GET /students/{id}` | full ledger: courses, payments, reversals | 404 |
| `POST /students/{id}/payments` | take payment (optional `receivedAt`) | 400 future date, **422 overpayment**, 503 lock/Redis unavailable |
| `POST /payments/{id}/reversal` | reverse with mandatory reason | 400, **409 already reversed**, 404 |
| `GET /branches/{id}/collections?date=YYYY-MM-DD` | daily collection (Asia/Dhaka) | 400 |

Errors always have the shape `{ "code": "...", "message": "..." }`. Swagger UI: `/swagger`.

## Requirement coverage
- FR-01 to FR-07: implemented as API + commands/queries listed above.
- FR-08 / UI: global branch selector on every page, all operations available from the UI, double-click protection on Pay and Reverse, plain-language errors, Asia/Dhaka dates.
- NFR-01 to NFR-03: Redis lock + transaction + row lock; gap-free per-branch receipts; integer Taka and AwayFromZero rounding; UTC storage with a fixed UTC+6 business day.
- Deviations from the design document are listed in DECISIONS.md.

## Troubleshooting
- Needs the **.NET 8 SDK/runtime** (`dotnet --list-sdks`).
- If `dotnet` fails with an `MSB4062 ... csdevkit` error, run the commands from a normal terminal outside VS Code (the C# Dev Kit injects MSBuild variables into VS Code terminals).
- Do not run commands from a folder you have moved or deleted (the shell keeps pointing at the old path).
- "Cannot reach the server" in the UI means the backend is not running on port 8080.

## Known limitations
Unit tests cover the domain rules only; there are no integration tests with Testcontainers yet. See DECISIONS.md for the production improvements.
