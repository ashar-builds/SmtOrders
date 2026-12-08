# Architecture

The solution has an API and a browser client that share one contracts project, so requests, responses, validation rules and JSON settings are written once.

```mermaid
flowchart LR
    Client["SmtOrders.Client<br/>Blazor WebAssembly"] -- "HTTP + JSON" --> Api["SmtOrders.Api<br/>ASP.NET Core"]
    Api --> Db[("SQL Server")]
    Client -. uses .-> Contracts["SmtOrders.Contracts"]
    Api -. uses .-> Contracts
```

## Vertical slices

Code is organised by feature rather than by technical layer. Each use case is one file holding its handler, and shared plumbing lives in `Common`. The client follows the same layout, described in [Web client](client.md).

```
src/SmtOrders.Api
├── Program.cs                      composition root
├── Domain/                         Order, Board, Component, IEntity
├── Common/
│   ├── Api/                        OpenAPI, ProblemDetails, CORS, sign-in, rate limit
│   ├── Controllers/                ApiControllerBase, problem response attributes
│   ├── Handlers/                   IHandler, registration, InputGuard, Selection
│   ├── Health/                     liveness and readiness checks
│   ├── Logging/                    Serilog setup, request IDs
│   ├── Middleware/                 GlobalExceptionHandler
│   ├── Options/                    DatabaseOptions, AllowedOriginsOptions, RateLimitOptions
│   └── Persistence/                AppDbContext, configurations, repository, paging, migrator
├── Features/
│   ├── Orders/                     one file per use case, controller, repository, errors
│   ├── Boards/                     same shape
│   └── Components/                 same shape
└── Migrations/

src/SmtOrders.Contracts
├── Orders|Boards|Components/       request and response records
├── Common/                         DomainRules, ApiJson, ApiProblem, IdResponse, paging
├── Validation/                     [Dimension], [Quantity], [DistinctNonEmpty], [DistinctIds], [NotEmptyGuid]
└── Results/                        Result<T> union, ResultError types, Unit
```

## Domain model

```mermaid
classDiagram
    class Order {
        +Guid Id
        +string Description
        +DateTimeOffset OrderDate
        +ChangeBoards(add, removeIds)
    }
    class Board {
        +Guid Id
        +string Description
        +decimal Length
        +decimal Width
        +ChangeComponents(add, removeIds)
    }
    class Component {
        +Guid Id
        +string Description
        +int Quantity
    }
    Order "*" -- "*" Board : OrderBoards
    Board "*" -- "*" Component : BoardComponents
```

Ids are Guid v7. Both relationships are many-to-many, stored in link tables with composite keys. The database itself enforces the in-use rule:

| Link row to | Delete action | Effect |
|---|---|---|
| the order or board that owns the selection | cascade | deleting it removes only its own links |
| the board or component that was selected | restrict | a part in use cannot be deleted |

## Request flow

```mermaid
flowchart LR
    Caller --> Controller["Controller<br/>binding and validation"]
    Controller --> Handler["Handler<br/>one per use case"]
    Handler --> Repository
    Repository --> Db[("SQL Server")]
    Handler -->|"Result&lt;T&gt;"| Controller
    Handler -. "unexpected exception" .-> Global["GlobalExceptionHandler<br/>500 + log"]
```

### Selecting existing parts

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as CreateOrderHandler
    participant B as BoardRepository
    participant O as OrderRepository
    C->>H: POST /api/orders with boardIds
    H->>B: GetByIdsAsync(boardIds)
    B-->>H: the boards that exist
    alt some ids unknown
        H-->>C: 404 naming the missing ids, nothing saved
    else all found
        H->>O: Add(order), SaveChanges
        H-->>C: 201 with Location and the new id
    end
```

### Deleting something still in use

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as DeleteBoardHandler
    participant R as BoardRepository
    C->>H: DELETE /api/boards/{id}
    H->>R: IsUsedByAnOrderAsync(id)
    R-->>H: yes
    H-->>C: 409, without listing the orders
```

## Core types

```mermaid
classDiagram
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
    class Result~T~ {
        <<union>>
        +Match(onSuccess, onFailure)
    }
    class ResultError {
        <<abstract>>
        +Title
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

## Patterns and principles

| Pattern or principle | How it shows up |
|---|---|
| Vertical slice | Each use case owns its handler and error mapping |
| Repository | `Repository<T>` holds shared data access; each aggregate adds only its own queries |
| Result (C# 15 `union`) | Expected failures are returned as values, not thrown |
| Options | Settings are bound, validated and checked at startup |
| Single responsibility | Controllers translate, handlers decide, repositories query |
| Open/closed | A new resource is a new slice; shared plumbing does not change |
| Dependency inversion | Handlers depend on repository interfaces |
| DRY | One result-to-HTTP mapping, one generic repository, one set of validation rules |
| Global exception handling | Problem details responses that never leak exception messages |
