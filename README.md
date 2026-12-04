# SMT Order Management API

A platform-independent .NET 11 Web API for managing orders in an SMT (Surface-Mount Technology) manufacturing environment. It supports full CRUD for **Orders**, **Boards** and **Components**. An order includes one or more boards, and a board uses one or more components. Boards and components are reusable: the same board can be in several orders and the same component on several boards.

Phase 1 (this repository) is the backend. Phase 2 adds a Blazor WebAssembly UI built with Blazor Blueprint.

## How the assignment requirements are met

| Requirement | Where it is met |
|---|---|
| CRUD for Orders, Boards, Components | `src/SmtOrders.Api/Features/{Orders,Boards,Components}`: five use cases each (create, get by id, list, update, delete) |
| Order → Boards → Components, with the requested attributes | `Domain/Order.cs`, `Board.cs`, `Component.cs`, linked through two link tables as the brief allows ("reference lists") |
| JSON serialization | System.Text.Json, strict settings in `Common/Api/ApiServiceCollectionExtensions.cs` |
| Persistence | SQL Server through EF Core, with migrations in `Migrations/` |
| Logging with a common framework | Serilog (console and daily rolling file), request logging, handler logs for every create, update and delete |
| SOLID, DRY, design patterns | Repository, Result (C# 15 union), Options, Vertical Slice, Dependency Injection. See [Patterns](#patterns-and-principles) |
| Unit tests | 366 MSTest tests, see [Testing](#testing) |
| Classes and architecture outline | [Architecture](#architecture) below |

## Technology

| Area | Choice |
|---|---|
| Runtime | .NET 11, C# 15 (the default for `net11.0`, which includes the `union` keyword) |
| API | ASP.NET Core controllers, OpenAPI document, Scalar reference UI |
| Data | EF Core 11, SQL Server (LocalDB in development) |
| Logging | Serilog |
| Tests | MSTest, NSubstitute, EF Core SQLite in-memory, `WebApplicationFactory`, coverlet |

## How you build an order

Creation works bottom-up, because parts are created first and then selected:

1. **Create components.** A component asks for nothing else: `{ description, quantity }`.
2. **Create a board by selecting components.** `{ description, length, width, componentIds }`, with at least one component.
3. **Create an order by selecting boards.** `{ description, orderDate, boardIds }`, with at least one board.

Updating a board or an order **replaces** its selection: the ids you send are the new selection, and anything left out is released (not deleted).

## Architecture

### Vertical slices

Code is organised by feature, not by technical layer. Each use case is one file holding its request record and its handler. Each resource has one controller. Shared plumbing lives in `Common`.

```
src/SmtOrders.Api
├── Program.cs                      thin composition root
├── Domain/                         Order, Board, Component, IEntity, DomainRules
├── Common/
│   ├── Api/                        JSON, OpenAPI, ProblemDetails, IdResponse
│   ├── Controllers/                ApiControllerBase, problem response attributes
│   ├── Handlers/                   IHandler marker, assembly-scan registration, Selection
│   ├── Logging/                    Serilog setup
│   ├── Middleware/                 GlobalExceptionHandler
│   ├── Options/                    DatabaseOptions
│   ├── Persistence/                AppDbContext, entity configurations, generic repository
│   ├── Results/                    Result<T> union, ResultError hierarchy, Unit
│   └── Validation/                 [Dimension], [Quantity], [DistinctNonEmpty]
├── Features/
│   ├── Orders/                     CreateOrder, GetOrderById, GetOrders, UpdateOrder, DeleteOrder,
│   │                               OrdersController, OrderRepository, OrderResponse, OrderErrors
│   ├── Boards/                     same shape
│   └── Components/                 same shape
└── Migrations/
tests/SmtOrders.Api.Tests           mirrors the source tree, plus Http/ and Support/
```

### Domain model

```mermaid
classDiagram
    class Order {
        +Guid Id
        +string Description
        +DateTimeOffset OrderDate
        +ICollection~Board~ Boards
        +ReplaceBoards(boards)
    }
    class Board {
        +Guid Id
        +string Description
        +decimal Length
        +decimal Width
        +ICollection~Order~ Orders
        +ICollection~Component~ Components
        +ReplaceComponents(components)
    }
    class Component {
        +Guid Id
        +string Description
        +int Quantity
        +ICollection~Board~ Boards
    }
    Order "*" -- "*" Board : OrderBoards
    Board "*" -- "*" Component : BoardComponents
```

Ids are Guid v7 (`Guid.CreateVersion7()`). The two relationships are stored in link tables, `OrderBoards (OrderId, BoardId)` and `BoardComponents (BoardId, ComponentId)`, each with a composite primary key.

The delete actions on the link tables enforce the in-use rule inside the database itself:

| Link row to | Delete action | Effect |
|---|---|---|
| the order or the board that owns the selection | cascade | deleting an order or a board removes only its own link rows |
| the board or the component being selected | restrict | the database refuses to delete a board that is in an order, or a component that is on a board |

### Request flow

```mermaid
flowchart LR
    Client --> Controller["Controller action<br/>(binding and validation)"]
    Controller --> Handler["Handler<br/>(one per use case)"]
    Handler --> Repository["Repository"]
    Repository --> Db[("SQL Server")]
    Handler -->|"Result&lt;T&gt;"| Controller
    Controller -->|"ApiControllerBase<br/>maps to StatusCode"| Client
    Handler -. "unexpected exception" .-> Global["GlobalExceptionHandler<br/>500 ProblemDetails + log"]
```

### Core types

```mermaid
classDiagram
    class IHandler {
        <<marker>>
    }
    class IRepository~T~ {
        <<interface>>
        +FindAsync(id)
        +GetByIdsAsync(ids)
        +Add(entity)
        +Remove(entity)
        +SaveChangesAsync()
    }
    class Repository~T~ {
        <<abstract>>
    }
    class OrderRepository
    class BoardRepository
    class ComponentRepository
    class Result~T~ {
        <<union>>
        +Match(onSuccess, onFailure)
    }
    class ResultError {
        <<abstract>>
        +Title
    }
    class NotFoundError
    class ConflictError {
        +Reasons
    }
    class ValidationError {
        +Reasons
    }
    class ApiControllerBase {
        #ToOk(result)
        #ToCreated(result)
        #ToNoContent(result)
    }
    IRepository~T~ <|.. Repository~T~
    Repository~T~ <|-- OrderRepository
    Repository~T~ <|-- BoardRepository
    Repository~T~ <|-- ComponentRepository
    ResultError <|-- NotFoundError
    ResultError <|-- ConflictError
    ResultError <|-- ValidationError
    Result~T~ ..> ResultError
    ApiControllerBase ..> Result~T~
```

### Input validation

Inputs are checked in two layers, so the rules hold no matter who calls a handler.

```mermaid
flowchart LR
    Request --> Binding["Controller<br/>JSON binding, data annotations,<br/>[NotEmptyGuid] on route and query ids"]
    Binding -->|"invalid"| Bad1["400 problem details<br/>(field named in errors)"]
    Binding -->|"valid"| Guard["Handler<br/>InputGuard: null request, empty ids,<br/>the same annotations again"]
    Guard -->|"invalid"| Bad2["ValidationError result<br/>400 with reasons"]
    Guard -->|"valid"| Work["Lookups and changes"]
```

| Layer | What it checks | Failure |
|---|---|---|
| Controller | Strict JSON, request annotations (descriptions, dimensions, quantity, id lists), the route `id` and the `orderId` / `boardId` filters must not be the empty Guid (`00000000-...`) | 400, `errors` names the field |
| Handler | Every argument again through `InputGuard`: null request, empty ids, and the same request annotations (so the empty, duplicate or empty-Guid selections are rejected even without the controller) | `ValidationError`, mapped to 400 with `reasons`; nothing is looked up or saved |
| Repository | Trusts its callers (the handlers) | not validated |

### Deleting something that is still in use

```mermaid
sequenceDiagram
    participant C as Client
    participant K as BoardsController
    participant H as DeleteBoardHandler
    participant R as BoardRepository
    C->>K: DELETE /api/boards/{id}
    K->>H: HandleAsync(id)
    H->>R: GetWithOrdersAsync(id)
    R-->>H: board used by 2 orders
    H-->>K: ConflictError (one reason per order)
    K-->>C: 409 problem+json with "reasons"
    Note over C,K: Once no order uses the board, the same call returns 204
```

### Selecting existing parts

```mermaid
sequenceDiagram
    participant C as Client
    participant H as CreateOrderHandler
    participant B as BoardRepository
    participant O as OrderRepository
    C->>H: POST /api/orders with boardIds
    H->>B: GetByIdsAsync(boardIds)
    B-->>H: the boards that exist
    alt some ids unknown
        H-->>C: 404 naming only the missing ids, nothing saved
    else all found
        H->>O: Add(order with those boards), SaveChanges
        H-->>C: 201 with Location and the new id
    end
```

## Patterns and principles

| Pattern or principle | How it shows up |
|---|---|
| Vertical slice | Each use case owns its request, handler and error mapping. Adding a feature does not touch existing ones |
| Repository | `IRepository<T>` and `Repository<T>` hold the shared data access (including `GetByIdsAsync`). Each aggregate adds only its own queries, and reads use `AsNoTracking` |
| Result (C# 15 `union`) | Handlers return `Result<T>`, which is either a value or a `ResultError`. Expected failures are values, not exceptions |
| Options | `DatabaseOptions` is bound from configuration, validated with data annotations and checked at startup (`ValidateOnStart`) |
| Single responsibility | Controllers only translate, handlers only decide, repositories only query, entities own how their selection is replaced |
| Open/closed | New resources are added as new slices. The shared mapping, error handling and registration do not change |
| Dependency inversion | Handlers depend on repository interfaces. The composition root is the only place that picks implementations |
| DRY | One `ApiControllerBase` maps every result to HTTP. One generic repository. One `Selection.Missing` for unknown ids. Shared `DomainRules`, `[Dimension]`, `[Quantity]` and `[DistinctNonEmpty]` are used by the entity configuration and by every request |
| Validation in depth | The same annotations drive the controller and `InputGuard` in the handlers, so a rule is written once ([Input validation](#input-validation)) |
| Global exception handling | `GlobalExceptionHandler` returns RFC 7807 ProblemDetails, logs the exception and never leaks its message |

## API

Base URL in development: `http://localhost:5070`. Reference UI at `/scalar`, OpenAPI document at `/openapi/v1.json` (development only).

| Method | Route | Success | Errors |
|---|---|---|---|
| GET | `/api/orders` | 200, every order with boards and components | |
| GET | `/api/orders/{id}` | 200, the full tree | 404 |
| POST | `/api/orders` | 201 with `Location`, body `{ "id": ... }` | 400, **404 if a selected board does not exist** |
| PUT | `/api/orders/{id}` | 200, body `{ "id": ... }`, replaces the boards | 400, 404 (the order, or a selected board) |
| DELETE | `/api/orders/{id}` | 204, its boards are released | 404 |
| GET | `/api/boards?orderId=` | 200, boards with components, optional order filter | |
| GET | `/api/boards/{id}` | 200 | 404 |
| POST | `/api/boards` | 201 with `Location` | 400, **404 if a selected component does not exist** |
| PUT | `/api/boards/{id}` | 200, replaces the components | 400, 404 (the board, or a selected component) |
| DELETE | `/api/boards/{id}` | 204 | 404, **409 while any order uses it** |
| GET | `/api/components?boardId=` | 200, optional board filter | |
| GET | `/api/components/{id}` | 200 | 404 |
| POST | `/api/components` | 201 with `Location` | 400 |
| PUT | `/api/components/{id}` | 200 | 400, 404 |
| DELETE | `/api/components/{id}` | 204 | 404, **409 while any board uses it** |

Rules worth knowing:

- **In use means protected.** A board that is in any order, or a component that is on any board, cannot be deleted. The 409 lists every order or board that uses it. Deleting an order or a board is always allowed and only removes its links, so cleaning up goes order, then boards, then components.
- **At least one is required.** An order needs at least one board and a board at least one component, on create and on update. An empty list or the same id twice is a 400.
- **Unknown ids are a 404.** If any selected id does not exist, nothing is saved and the title names the missing ids.
- **The empty id is a 400, not a 404.** `00000000-0000-0000-0000-000000000000` is never a valid id, in a route, a filter or a selection.
- Lists are returned in the order the database returns them. There is no sorting.
- Create and update return only the id.
- Descriptions are required, at most 200 characters. `length` and `width` are in millimetres, from 0.001 to 999999999999999.999. `quantity` is at least 1.
- JSON is strict: property names are case sensitive, numbers must be JSON numbers (not strings), duplicate properties are rejected, and nulls are omitted.
- Errors are `application/problem+json`. A 409 carries the explanation in `title` and one entry per user of the part in `reasons`.

`requests.http` at the repository root exercises every endpoint, including the 400, 404 and 409 paths.

## Running it

Prerequisites: the .NET 11 SDK and SQL Server (the default connection string targets LocalDB, `(localdb)\MSSQLLocalDB`, database `AsmptAssignment`).

```powershell
dotnet run --project src/SmtOrders.Api
```

Then open `http://localhost:5070/scalar`.

**In Development the database is migrated automatically.** On startup the app applies any pending migrations (and logs `Applying N pending migrations` or `The database schema is up to date`). If a migration fails, startup fails. This only happens when the environment is `Development`, and it can be switched off with `Database:MigrateOnStartup` set to `false`. In every other environment nothing is migrated automatically, so run the migrations yourself:

```powershell
dotnet tool restore
dotnet ef database update --project src/SmtOrders.Api
```

The `dotnet ef` tools never trigger the automatic migration.

To use another SQL Server, change `Database:ConnectionString` in `src/SmtOrders.Api/appsettings.json`, or set the environment variable `Database__ConnectionString`. Startup fails with a clear options validation error if it is empty.

Logs go to the console and to `logs/smt-orders-<date>.log` (14 days kept). Levels and sinks are configured under `Serilog` in `appsettings.json`.

### Upgrading an existing database

Earlier builds stored a parent id on each board and component (one parent only). The `ReusableBoardsAndComponents` migration creates the two link tables, copies every existing relationship into them, and only then drops the old columns, so no relationship is lost. It cannot be reverted, because a board in several orders cannot be stored in the old single column.

## Testing

```powershell
dotnet test
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
```

366 tests, all running without SQL Server or Docker:

| Kind | What it covers |
|---|---|
| Handler tests | Every use case against a mocked repository: success, unknown and missing ids, in-use conflicts, replace semantics, logging, nothing saved on failure |
| Controller tests | Every action returns the right status code, body and `Location` header |
| Repository tests | EF Core on in-memory SQLite with foreign keys enforced: link tables, shared boards and components, filters, no-tracking reads, replacing a selection, restricted deletes, cascading link removal |
| Domain and validation tests | Selection replacement on the entities, and every create and update request at and beyond each limit, including empty and duplicate id lists |
| Input validation tests | `InputGuard`, `[NotEmptyGuid]`, `[DistinctNonEmpty]`, and every handler rejecting null, empty-id and invalid arguments without touching a repository |
| Infrastructure tests | `Result`, response mapping, `GlobalExceptionHandler`, options validation, handler registration, id lookup, and the automatic migration (environment and switch rules, plus the migrator itself on SQLite with a test-only migration) |
| HTTP tests | The real pipeline through `WebApplicationFactory`: routing, strict JSON, empty ids in routes, filters and selections, 400/404/405/409/415/500 responses, selecting existing parts, shared boards and components, the in-use chain across all three levels, and the OpenAPI document |

Production code line coverage is about 99% (generated migrations and generated OpenAPI support excluded). The remaining lines are the host's fatal-startup path in `Program` and one `DbSet` getter.

The tests use SQLite because it enforces foreign keys like SQL Server does. The SQL Server specifics (the exact delete actions, the data-preserving migration, and the automatic migration on an empty database) were checked against LocalDB directly.

## Decisions and trade-offs

- **Reusable parts (many-to-many)**: a board design is built into many orders and a component is used on many boards, so parts are created once and selected. The cost is that deleting is guarded: a part in use cannot be deleted until its users let go.
- **Controllers with `StatusCode(StatusCodes.X, ...)`**: every response, success or failure, goes through `ApiControllerBase`, so status codes are explicit and uniform.
- **Handlers are concrete classes**, injected per action. They are small enough that an interface per handler adds noise without adding seams. Repositories are the seams.
- **Guid v7 keys**: time-ordered and unguessable. SQL Server does not sort `uniqueidentifier` chronologically, which is why lists are unsorted instead of "ordered by id".
- **Automatic migration only in Development**: it saves a manual step while developing, and the environment check plus the `Database:MigrateOnStartup` switch keep it out of production by construction.
- **Handlers validate again**: the controller already rejects bad input, but handlers re-check so they stay correct when called from anywhere else. Repositories are not validated; they trust the handlers.
- **Quantity** is a plain number on the component. It does not mean "how many on this board".
- **No MediatR or AutoMapper**: explicit handlers and mapping extension methods keep dependencies small.
- **C# 15 unions for the Result type**: `union Result<T>(T, ResultError)` needs no extra package or language-version setting on .NET 11. A union is a struct and boxes value-type cases, which is acceptable here because results carry reference types. The type is isolated in `Common/Results`.
- **Concurrency**: the in-use checks and the foreign keys protect against orphans. A race between two requests, for example selecting a board while it is being deleted, can surface as a generic 500 from the database constraint rather than a 404 or 409.

## Phase 2

A Blazor WebAssembly client using Blazor Blueprint. It will need CORS on the API and a shared contracts project for the request and response records, to be extracted from the slices when the UI work starts.
