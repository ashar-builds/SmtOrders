# Docker

One multi-stage `Dockerfile` builds three images, and `docker-compose.yml` runs them with SQL Server.

```powershell
./docker/New-Env.ps1            # creates .env with random database secrets
# fill in the AUTH0_ values in .env
docker compose up -d --build
```

The UI is then at `http://localhost:3080` and the API at `http://localhost:3081`. Compose refuses to start while a required value is missing.

## Services

| Service | What it does |
|---|---|
| `db` | SQL Server 2022, with its data in the `sqldata` volume |
| `migrate` | Applies migrations once as the administrator, then exits |
| `db-user` | Creates the API's database account, which can only read and write data |
| `api` | The API, running as a non-root user with that account |
| `web` | nginx serving the client, running as a non-root user |

## Settings in `.env`

| Variable | Meaning |
|---|---|
| `MSSQL_SA_PASSWORD` | database administrator password |
| `MSSQL_APP_USER`, `MSSQL_APP_PASSWORD` | the API's database account |
| `AUTH0_DOMAIN`, `AUTH0_CLIENT_ID`, `AUTH0_AUDIENCE` | see [Authentication](authentication.md) |
| `WEB_URL`, `API_URL` | the addresses the browser uses |
| `WEB_PORT`, `API_PORT` | host ports, 3080 and 3081 by default |
| `ASPNETCORE_ENVIRONMENT` | `Production` by default; `Development` adds the API reference UI |

Passwords must not contain `;`, `=`, `$` or quotes. An existing database volume keeps the passwords it was created with: after changing them, either change them in SQL Server too or delete the volume (which deletes the data).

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
4. Run `api` with `Database__ConnectionString`, `Cors__AllowedOrigins__0` (the client's public URL), `Auth0__Domain` and `Auth0__Audience`. Probe `/health/live` and `/health/ready` on port 8080.
5. Run `web` with `API_BASE_ADDRESS` (the API's public URL) and the three `AUTH0_` values. Probe `/healthz` on port 8080.
6. Terminate TLS at the platform's load balancer; the containers speak plain HTTP.

These steps have not been tried on a cloud account. The SQL Server image is x86-64 only and needs about 2 GB of memory.
