# DMR

An ASP.NET Core Web API that ingests vehicle data from the Danish Motor Register (**Motorstyrelsen's DMR** —
"Digitalt Motorregister"), keeps a local queryable copy of it, and exposes it over an API-key protected HTTP API.

A background worker connects to Motorstyrelsen's FTP export, downloads the newest `ESStatistikListeModtag`
export, converts it into a local SQLite dataset and keeps that dataset up to date — so lookups are served from
disk instead of hitting the register on every request.

## Features

- **Vehicle lookup** by Danish registration number: `GET /Dmr/GetVehicle/{registreringNummer}`.
- **Automatic ingest** four times a day (00:00 / 06:00 / 12:00 / 18:00 local time): list the FTP export →
  skip if unchanged → download (resumable) → stream the XML straight out of the zip into SQLite → register the
  dataset → prune old datasets.
- **API-key authentication** (`x-api-key` header) on every endpoint, with a master key for managing keys and
  reading logs.
- **Health check** at `GET /Health/Get` (anonymous) including DMR data freshness.
- **Log search** at `GET /Logs/Search` over the app's own Serilog database.
- **Swagger UI** at `/swagger` (a bare `GET /` redirects there).

## Tech stack

- [.NET 10](https://dotnet.microsoft.com/) / ASP.NET Core (controllers)
- Entity Framework Core + SQLite (`app_dbs/`)
- Serilog (console + SQLite `log.db`), ProblemDetails for every error response
- [FluentFTP](https://github.com/robinrodricks/FluentFTP) for the FTP integration
- `Microsoft.AspNetCore.OpenApi` + Swagger UI

## Project layout

```
DMR.slnx              solution file
docker-compose.yml    Docker deployment
api/                  the Web API project (api.csproj, root namespace api)
  controllers/        endpoints (Dmr, Health, Keys, Logs)
  dtos/               request/response DTOs + mappers, one folder per controller
  managers/           logic spanning several repositories/services (DmrIngest, Health)
  repositories/       the app's own data (ApiKeys, DmrDatasets, DmrWorkerRuns, Logs)
  services/           external systems (Ftp)
  infrastructure/     authentication, error handling, logging, OpenAPI
  bgworkers/          background jobs (DmrWorker, LogCleanupWorker)
  data/               EF Core: ApiDbContext, models, configurations, migrations, seeds
  app_dbs/            SQLite databases (gitignored, created at runtime)
  app_files/          temporary download folder (gitignored, created at runtime)
```

Each repository, manager and service has a `Documents/<name>.md` describing what it does.

## Getting started (local development)

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- FTP credentials for the Motorstyrelsen export

### Configure

`api/appsettings.json` lists every setting with empty defaults. Create `api/appsettings.Development.json`
(gitignored) with the real values:

```json
{
  "ApiKeys": {
    "MasterKey": "<a long random secret>"
  },
  "Ftp": {
    "Host": "<ftp host>",
    "Port": 21,
    "Username": "<ftp username>",
    "Password": "<ftp password>",
    "UseEncryption": false,
    "RemoteBasePath": "/"
  }
}
```

### Run

```bash
dotnet build
dotnet run --project api
```

The API listens on `http://localhost:5135` with Swagger UI at `/swagger`. On startup it applies pending EF Core
migrations to `api/app_dbs/app.db`.

> The first start against an empty database immediately begins downloading the full export (several GB, hours).
> To only try the endpoints, point FTP at nothing: `Ftp__Host=127.0.0.1 Ftp__Port=1 dotnet run --project api`.

Every endpoint can be tried from Swagger UI (**Authorize** with a key first).

## Deploying with Docker

1. Copy the environment template and fill in the secrets:

   ```bash
   cp .env.example .env
   ```

2. Build and start:

   ```bash
   docker compose up -d --build
   ```

3. The API is available at `http://<server>:5000`, Swagger UI at `/swagger`.

The databases and temporary files live in the named volumes `api_app_dbs` and `api_app_files`, so they survive
container rebuilds. The container runs in Danish time (`TZ=Europe/Copenhagen`) and serves plain HTTP — put a
reverse proxy in front of it to terminate TLS.

## Authentication

Every endpoint except `/Health/Get` requires a key in the `x-api-key` header:

- **Master key** (`ApiKeys:MasterKey` / `ApiKeys__MasterKey`) — the only key that can call `/Keys/*` and
  `/Logs/*`.
- **Standard keys** are created with `POST /Keys/Create`. The raw key (`ak_` + 64 hex characters) is returned
  once, in that response; only its SHA-256 hash is stored.

## API overview

| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/Health/Get` | none | Health + DMR data freshness (503 when unhealthy) |
| GET | `/Dmr/GetVehicle/{registreringNummer}` | any key | Look up a vehicle in the newest dataset |
| GET | `/Keys/GetAll` | master | List keys |
| GET | `/Keys/GetById/{id}` | master | Get one key |
| POST | `/Keys/Create` | master | Issue a new key |
| PUT | `/Keys/Update/{id}` | master | Rename, block (`isActive: false`), change contact or expiry |
| POST | `/Keys/Rollover/{id}` | master | New secret for an existing key |
| DELETE | `/Keys/Delete/{id}` | master | Delete a key |
| GET | `/Logs/Search` | master | Search the app's logs |

Errors are always RFC 9457 ProblemDetails (`application/problem+json`).

## License

[Attribution-NonCommercial 4.0 International (CC BY-NC 4.0)](LICENSE.txt).
