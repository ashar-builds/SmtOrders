# Testing

```powershell
dotnet test
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
```

There are about 600 tests across the two projects. They need no SQL Server, Docker or browser.

## API tests

| Kind | What it covers |
|---|---|
| Handlers | every use case against a mocked repository, including failures and logging |
| Controllers | status codes, bodies and `Location` headers |
| Repositories | EF Core on in-memory SQLite with foreign keys enforced |
| Validation | every rule at and beyond its limits, in both layers |
| Infrastructure | result mapping, exception handling, options, health checks, migrations |
| HTTP | the real pipeline: routing, JSON, paging, sign-in, rate limit, error responses, CORS, OpenAPI |

SQLite stands in for SQL Server because it also enforces foreign keys.

## Client tests

| Kind | What it covers |
|---|---|
| Handlers and response mapping | real Refit clients over an in-memory server, every outcome |
| JSON and options | the generated JSON context and settings validation |
| Forms | validation, server errors, disabled and loading states |
| Pages and dialogs (bUnit) | tables, create, edit, delete, details, empty and error states |
| Layout and logging | navigation, sidebar behaviour, redacted browser errors |
