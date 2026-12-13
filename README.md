# DMR

An ASP.NET Core Web API that ingests vehicle data from the Danish Motor Register (**Motorstyrelsen's DMR** —
"Digitalt Motorregister"), keeps a local queryable copy of it, and exposes it over an API-key protected HTTP API
and an [MCP](https://modelcontextprotocol.io) server for AI clients.

A background worker connects to Motorstyrelsen's FTP export, downloads the newest `ESStatistikListeModtag`
export, converts it into a local SQLite dataset and keeps that dataset up to date — so lookups are served from
disk instead of hitting the register on every request.

## Features

- **Vehicle lookup** by Danish registration number (`GET /api/Dmr/GetVehicle/{registreringNummer}`, the active
  vehicle when a number has been reused) or by the vehicle's fixed id (`GET /api/Dmr/GetById/{koeretoejIdent}`).
- **Vehicle search** (`GET /api/Dmr/GetAll`) on registration number (full history), VIN or make, filtered by model,
  status, vehicle type and model year, with paging. Every search starts from an index and answers in under a second
  on ~13 million vehicles.
- **Brand list** (`GET /api/Dmr/GetMaerker`) with vehicle and registered counts per make, to find the spelling the
  search expects.
- **Automatic ingest** four times a day (00:00 / 06:00 / 12:00 / 18:00 local time): list the FTP export →
  skip if unchanged → download (resumable) → stream the XML straight out of the zip into SQLite → register the
  dataset → prune old datasets.
- **API-key authentication** (`x-api-key` header) on every endpoint, with a master key for managing keys and
  reading logs.
- **Health check** at `GET /api/Health/Get` (anonymous) including DMR data freshness.
- **Log search** at `GET /api/Logs/Search` over the app's own Serilog database.
- **MCP server** at `/mcp` with the same functions, keys and access as the HTTP API, plus a built-in guide and
  prompts for AI clients (Claude, Copilot, your own agents).
- **Swagger UI** at `/api/swagger` (a bare `GET /` or `GET /api` redirects there). The OpenAPI document is at `/api/openapi/v1.json`.

## Tech stack

- [.NET 10](https://dotnet.microsoft.com/) / ASP.NET Core (controllers)
- Entity Framework Core + SQLite (`app_dbs/`)
- Serilog (console + SQLite `log.db`), ProblemDetails for every error response
- [FluentFTP](https://github.com/robinrodricks/FluentFTP) for the FTP integration
- `Microsoft.AspNetCore.OpenApi` + Swagger UI
- [ModelContextProtocol.AspNetCore](https://github.com/modelcontextprotocol/csharp-sdk) (official C# MCP SDK)

## Project layout

```
DMR.slnx              solution file
docker-compose.yml    Docker deployment
api/                  the Web API project (api.csproj, root namespace api)
  controllers/        endpoints (Dmr, Health, Keys, Logs)
  dtos/               request/response DTOs + mappers, one folder per controller
  mcp/                MCP tools (one per API action), prompts and the guide for AI clients
  managers/           logic spanning several repositories/services (DmrIngest, Health)
  repositories/       the app's own data (ApiKeys, DmrDatasets, DmrWorkerRuns, Logs)
  services/           external systems (Ftp)
  infrastructure/     authentication, error handling, logging, OpenAPI, MCP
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

The API listens on `http://localhost:5135` with Swagger UI at `/api/swagger`. On startup it applies pending EF Core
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

3. The API is available at `http://<server>:5000/api`, Swagger UI at `/api/swagger`.

The databases and temporary files live in the named volumes `api_app_dbs` and `api_app_files`, so they survive
container rebuilds. The container runs in Danish time (`TZ=Europe/Copenhagen`) and serves plain HTTP — put a
reverse proxy in front of it to terminate TLS. MCP answers with server-sent events, so turn off response
buffering for `/mcp` in the proxy (for nginx: `proxy_buffering off`).

## Authentication

Every endpoint except `/api/Health/Get` requires a key in the `x-api-key` header:

- **Master key** (`ApiKeys:MasterKey` / `ApiKeys__MasterKey`) — the only key that can call `/api/Keys/*` and
  `/api/Logs/*`.
- **Standard keys** are created with `POST /api/Keys/Create`. The raw key (`ak_` + 64 hex characters) is returned
  once, in that response; only its SHA-256 hash is stored.

## API overview

| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/Health/Get` | none | Health + DMR data freshness (503 when unhealthy) |
| GET | `/api/Dmr/GetVehicle/{registreringNummer}` | any key | Look up a vehicle in the newest dataset (the active one if the number was reused) |
| GET | `/api/Dmr/GetById/{koeretoejIdent}` | any key | Get a vehicle by its fixed id |
| GET | `/api/Dmr/GetAll` | any key | Search vehicles; needs `registreringNummer`, `stelNummer` or `maerkeNavn`, plus optional `modelNavn`, `status`, `koeretoejArtNavn`, `modelAarFra`, `modelAarTil`, `page`, `pageSize` |
| GET | `/api/Dmr/GetMaerker` | any key | Makes with vehicle and registered counts (optional `maerkeNavn` prefix, paging) |
| GET | `/api/Keys/GetAll` | master | List keys |
| GET | `/api/Keys/GetById/{id}` | master | Get one key |
| POST | `/api/Keys/Create` | master | Issue a new key |
| PUT | `/api/Keys/Update/{id}` | master | Rename, block (`isActive: false`), change contact or expiry |
| POST | `/api/Keys/Rollover/{id}` | master | New secret for an existing key |
| DELETE | `/api/Keys/Delete/{id}` | master | Delete a key |
| GET | `/api/Logs/Search` | master | Search the app's logs |

Errors are always RFC 9457 ProblemDetails (`application/problem+json`).

## MCP

AI clients connect to `/mcp` (Streamable HTTP, stateless) with an API key in the `x-api-key` header. The key gives
the same access as in the HTTP API: the master key sees every tool, a standard key sees `health_get`, the four
`dmr_*` tools and `get_guide`. `/mcp` always requires a key, also for `health_get`.

```bash
claude mcp add --transport http dmr https://<server>/mcp --header "x-api-key: <your-api-key>"
```

| Tool | HTTP API | Access |
|---|---|---|
| `health_get` | `GET /api/Health/Get` | any key |
| `dmr_get_vehicle` | `GET /api/Dmr/GetVehicle/{registreringNummer}` | any key |
| `dmr_get_by_id` | `GET /api/Dmr/GetById/{koeretoejIdent}` | any key |
| `dmr_get_all` | `GET /api/Dmr/GetAll` | any key |
| `dmr_get_maerker` | `GET /api/Dmr/GetMaerker` | any key |
| `keys_get_all`, `keys_get_by_id`, `keys_create`, `keys_update`, `keys_delete`, `keys_rollover` | `/api/Keys/*` | master |
| `logs_search` | `GET /api/Logs/Search` | master |
| `get_guide` | – (MCP only) | any key |

Prompts: `dmr_lookup_vehicle` and `dmr_find_vehicles` (any key), `keys_issue_key` and `logs_find_errors` (master). The guide is also
available as resources (`guide://overview`, `guide://dmr`, …). Tool descriptions, the guide and error messages are
in Danish.

## License

[Attribution-NonCommercial 4.0 International (CC BY-NC 4.0)](LICENSE.txt).
