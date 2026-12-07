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
