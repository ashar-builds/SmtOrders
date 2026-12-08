# Configuration

## Settings

| Setting | Where | Default |
|---|---|---|
| `Database:ConnectionString` | API | `AsmptAssignment` on `(localdb)\MSSQLLocalDB` |
| `Database:MigrateOnStartup` | API | `true`, used in development only |
| `Cors:AllowedOrigins` | API | `https://localhost:5080` in development, empty otherwise |
| `Api:BaseAddress` | client, `wwwroot/appsettings.json` | `https://localhost:5070` |

API settings live in `src/SmtOrders.Api/appsettings.json` and can be overridden with environment variables, such as `Database__ConnectionString`. Invalid settings stop the app at startup with a clear message.

## Database and migrations

In development the API applies pending migrations when it starts. In every other environment run them yourself:

```powershell
dotnet tool restore
dotnet ef database update --project src/SmtOrders.Api
```

### Upgrading an old database

Early builds gave each board and component a single parent. The `ReusableBoardsAndComponents` migration copies those relationships into link tables before dropping the old columns. It cannot be reverted.

## CORS

The client runs on its own origin, so the API must list it in `Cors:AllowedOrigins`. Each entry is an origin only, with no path or trailing slash. Outside development the list is empty, and the API will not start until it is set.

To run the client against a different API address, add `wwwroot/appsettings.Development.json` to the client:

```json
{ "Api": { "BaseAddress": "http://localhost:5071" } }
```

## API logging

Serilog writes to the console and to `logs/smt-orders-<date>.log`, keeping 14 days. Levels and sinks are set under `Serilog` in `appsettings.json`.

### Following one request

Every line written while a request runs carries its request ID in square brackets. The web client creates the ID and sends it as `X-Request-ID`; other callers may send their own (letters, digits, `-` and `_`, up to 64 characters), otherwise the API creates one. The response returns it, so search the log for that value:

```
[INF] [01a2...] ...RequestIdMiddleware: HTTP DELETE /api/components/{id} started
[DBG] [01a2...] ...DeleteComponentHandler: Deleting a component started
[WRN] [01a2...] ...DeleteComponentHandler: Component {id} was not deleted because it is used by 1 boards
[WRN] [01a2...] ...RequestLoggingMiddleware: HTTP DELETE /api/components/{id} responded 409
```

### Levels

| Level | Used for |
|---|---|
| Debug (development only) | handler start, saving, health checks, CORS preflights |
| Information | a request arriving and completing, and what it changed or returned |
| Warning | rejected requests: invalid input, not found, in use, any other 4xx |
| Error | unhandled exceptions and 5xx responses |

Descriptions and other typed values are never logged.
