# Assignment requirements

How the brief (`Task_New_EN.pdf`) is met.

## Required

| Requirement | Where it is met |
|---|---|
| CRUD for orders, boards and components | `src/SmtOrders.Api/Features/` |
| Order includes boards, board contains components | `src/SmtOrders.Api/Domain/`, see [Architecture](architecture.md#domain-model) |
| JSON serialization | System.Text.Json, configured once in `ApiJson` |
| Persistence | SQL Server with EF Core migrations |
| Logging with a common framework | Serilog, see [Configuration](configuration.md#api-logging) |
| SOLID, DRY, design patterns | see [Architecture](architecture.md#patterns-and-principles) |
| Unit tests | MSTest, see [Testing](testing.md) |
| Outline of classes and architecture | [Architecture](architecture.md) |

## Optional

| Requirement | Status |
|---|---|
| Version control | Git, hosted on GitHub |
| Build and release pipeline | GitHub Actions, see [Deployment](deployment.md) |
| Web interface calling a Web API | Blazor WebAssembly, see [Web client](client.md) |
| Login and authentication | Auth0, see [Authentication](authentication.md) |
| Persistence between restarts | SQL Server |
| Containers | see [Docker](docker.md) |
