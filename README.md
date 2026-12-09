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
