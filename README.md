# SMT Order Management

A web application for managing orders in an SMT (Surface-Mount Technology) manufacturing environment, with full create, read, update and delete for **orders**, **boards** and **components**. Users sign in with Auth0.

Parts are reusable and built bottom-up: create components, select them to form a board, then select boards to form an order. A component or board that is in use cannot be deleted.

## Components

| Project | What it is |
|---|---|
| `src/SmtOrders.Api` | ASP.NET Core Web API with SQL Server persistence |
| `src/SmtOrders.Client` | Blazor WebAssembly web UI that calls the API |
| `src/SmtOrders.Contracts` | Requests, responses and validation rules shared by both |
| `tests/` | Test projects for the API and the client |

## Tech stack

- .NET 11 and C# 15
- ASP.NET Core, EF Core, SQL Server, Serilog
- Blazor WebAssembly, Blazor Blueprint, Tailwind CSS, Refit
- MSTest, NSubstitute, bUnit
- Auth0 for sign-in
- Docker and GitHub Actions

## Getting started

You need the .NET 11 SDK, SQL Server LocalDB and a free Auth0 account. Set Auth0 up once, as described in [Authentication](docs/authentication.md). Then trust the development certificate:

```powershell
dotnet dev-certs https --trust
```

Start the API and the client, each in its own terminal:

```powershell
dotnet run --project src/SmtOrders.Api
```

```powershell
dotnet run --project src/SmtOrders.Client
```

| | Address |
|---|---|
| Web UI | `https://localhost:5080` |
| API reference | `https://localhost:5070/scalar` |

The database is created and migrated automatically in development. The first client build needs internet access to download the Tailwind CLI.

### Or run everything in Docker

```powershell
./docker/New-Env.ps1
docker compose up -d --build
```

`New-Env.ps1` creates `.env` with random database passwords. Fill in the `AUTH0_` values, then open `http://localhost:3080`.

## Testing

```powershell
dotnet test
```

The tests need no SQL Server, Docker or browser.

## Documentation

| Document | What you will find |
|---|---|
| [Architecture](docs/architecture.md) | Project layout, domain model, request flow, patterns |
| [API](docs/api.md) | Endpoints, paging, business rules, validation, errors |
| [Authentication](docs/authentication.md) | Auth0 setup, who gets access, how tokens are checked |
| [Web client](docs/client.md) | UI behaviour, client structure, browser logging |
| [Configuration](docs/configuration.md) | Settings, database, migrations, logging, CORS |
| [Docker](docs/docker.md) | Services, settings, commands, running containers in the cloud |
| [Deployment](docs/deployment.md) | CI pipeline and deployment to MonsterASP.NET |
| [Testing](docs/testing.md) | What the tests cover and how to collect coverage |
| [Decisions](docs/decisions.md) | Design choices, trade-offs and known limits |
| [Requirements](docs/requirements.md) | How the assignment brief is met |
