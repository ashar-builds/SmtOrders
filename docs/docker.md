# Docker

One multi-stage `Dockerfile` builds three images, and `docker-compose.yml` runs them with SQL Server.

```powershell
Copy-Item .env.example .env
docker compose up -d --build
```

Set `MSSQL_SA_PASSWORD` in `.env` before starting. SQL Server rejects weak passwords, and the value must not contain `;` or `=`. The UI is then at `http://localhost:3080` and the API at `http://localhost:3081`.

## Services

| Service | What it does |
|---|---|
| `db` | SQL Server 2022, with its data in the `sqldata` volume |
| `migrate` | Applies migrations once and exits; the API starts only if it succeeds |
| `api` | The API, running as a non-root user |
| `web` | nginx serving the client, running as a non-root user |

## Settings in `.env`

| Variable | Default | Meaning |
|---|---|---|
| `MSSQL_SA_PASSWORD` | required | database password |
| `WEB_PORT`, `API_PORT` | `3080`, `3081` | host ports |
| `WEB_URL` | `http://localhost:<WEB_PORT>` | client address, allowed by the API's CORS |
| `API_URL` | `http://localhost:<API_PORT>` | address the browser uses to reach the API |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Development` adds the API reference UI |

## Commands

```powershell
docker compose logs -f api     # follow one service
docker compose down            # stop and keep the data
docker compose down -v         # stop and delete the database
```

On Windows run these from PowerShell or CMD; the build can fail from Git Bash.

## Running the containers in the cloud

The images hold no environment-specific values.

1. Build and push each target: `api`, `web` and `migrate`.
2. Provide a SQL Server and keep its connection string in the platform's secret store.
3. Run `migrate` as a one-off job before each release, with `Database__ConnectionString`.
4. Run `api` with `Database__ConnectionString` and `Cors__AllowedOrigins__0` (the client's public URL). Probe `/health/live` and `/health/ready` on port 8080.
5. Run `web` with `API_BASE_ADDRESS` (the API's public URL). Probe `/healthz` on port 8080.
6. Terminate TLS at the platform's load balancer; the containers speak plain HTTP.

These steps have not been tried on a cloud account. The SQL Server image is x86-64 only and needs about 2 GB of memory.
