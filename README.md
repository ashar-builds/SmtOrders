# SMT Order Management

A platform-independent .NET 11 Web API, with a Blazor WebAssembly client, for managing orders in an SMT (Surface-Mount Technology) manufacturing environment. It supports full CRUD for **Orders**, **Boards** and **Components**. An order includes one or more boards, and a board uses one or more components. Boards and components are reusable: the same board can be in several orders and the same component on several boards.

Phase 1 is the backend API (`src/SmtOrders.Api`). Phase 2 is the Blazor WebAssembly UI (`src/SmtOrders.Client`), built with Blazor Blueprint and calling the API through Refit. Both share the request and response records through `src/SmtOrders.Contracts`. The client is described under [Phase 2: the Blazor client](#phase-2-the-blazor-client).

## How the assignment requirements are met

| Requirement | Where it is met |
|---|---|
| CRUD for Orders, Boards, Components | `src/SmtOrders.Api/Features/{Orders,Boards,Components}`: five use cases each (create, get by id, list, update, delete) |
| Order → Boards → Components, with the requested attributes | `Domain/Order.cs`, `Board.cs`, `Component.cs`, linked through two link tables as the brief allows ("reference lists") |
| JSON serialization | System.Text.Json, strict settings in `ApiJson` (`src/SmtOrders.Contracts/Common/ApiJson.cs`), used by the API and the client |
| Persistence | SQL Server through EF Core, with migrations in `Migrations/` |
| Logging with a common framework | Serilog (console and daily rolling file), request logging, handler logs for every create, update and delete |
| SOLID, DRY, design patterns | Repository, Result (C# 15 union), Options, Vertical Slice, Dependency Injection. See [Patterns](#patterns-and-principles) |
| Unit tests | 581 MSTest tests (412 for the API, 169 for the client), see [Testing](#testing) |
| Classes and architecture outline | [Architecture](#architecture) below |

## Technology

| Area | Choice |
|---|---|
| Runtime | .NET 11, C# 15 (the default for `net11.0`, which includes the `union` keyword) |
| API | ASP.NET Core controllers, OpenAPI document, Scalar reference UI |
| Data | EF Core 11, SQL Server (LocalDB in development) |
| Logging | Serilog |
| Shared contracts | `SmtOrders.Contracts`: request and response records, validation attributes, `Result<T>`, `ApiJson` |
| Client | Blazor WebAssembly (.NET 11), Blazor Blueprint components and Lucide icons, Tailwind CSS (standalone CLI, no Node) |
| Client HTTP | Refit with generated clients and a source-generated JSON context |
| Containers | Docker: one multi-stage `Dockerfile` (targets `api`, `web`, `migrate`), `docker-compose.yml`, nginx for the client, SQL Server 2022 for the data |
| Tests | MSTest, NSubstitute, EF Core SQLite in-memory, `WebApplicationFactory`, bUnit, coverlet |

## How you build an order

Creation works bottom-up, because parts are created first and then selected:

1. **Create components.** A component asks for nothing else: `{ description, quantity }`.
2. **Create a board by selecting components.** `{ description, length, width, componentIds }`, with at least one component.
3. **Create an order by selecting boards.** `{ description, orderDate, boardIds }`, with at least one board.

Updating a board or an order **replaces** its selection: the ids you send are the new selection, and anything left out is released (not deleted).

## Architecture

### Vertical slices

Code is organised by feature, not by technical layer. Each use case is one file holding its handler, and its request record lives in the contracts project. Each resource has one controller. Shared plumbing lives in `Common`.

```
src/SmtOrders.Api
├── Program.cs                      thin composition root
├── Domain/                         Order, Board, Component, IEntity, DomainRules
├── Common/
│   ├── Api/                        OpenAPI, ProblemDetails, CORS policy
│   ├── Controllers/                ApiControllerBase, problem response attributes
│   ├── Handlers/                   IHandler marker, assembly-scan registration, Selection
│   ├── Logging/                    Serilog setup
│   ├── Middleware/                 GlobalExceptionHandler
│   ├── Options/                    DatabaseOptions, AllowedOriginsOptions
│   └── Persistence/                AppDbContext, entity configurations, generic repository
├── Features/
│   ├── Orders/                     CreateOrder, GetOrderById, GetOrders, UpdateOrder, DeleteOrder,
│   │                               OrdersController, OrderRepository, OrderMapping, OrderErrors
│   ├── Boards/                     same shape
│   └── Components/                 same shape
└── Migrations/
src/SmtOrders.Contracts             shared by the API and the client
├── Orders|Boards|Components/       request and response records
├── Common/                         IdResponse, ApiProblem, ApiJson, DomainRules
├── Validation/                     [Dimension], [Quantity], [DistinctNonEmpty], [NotEmptyGuid]
└── Results/                        Result<T> union, ResultError hierarchy, Unit
src/SmtOrders.Client                the Blazor WebAssembly UI (see Phase 2)
tests/SmtOrders.Api.Tests           mirrors the source tree, plus Http/ and Support/
tests/SmtOrders.Client.Tests        bUnit and handler tests for the client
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

Base URL in development: `https://localhost:5070`. Reference UI at `/scalar`, OpenAPI document at `/openapi/v1.json` (development only).

**CORS.** The browser client runs on its own origin, so the API allows the origins listed under `Cors:AllowedOrigins` (methods GET, POST, PUT and DELETE, header `Content-Type`, and the `Location` header is exposed). Each entry must be an origin only (`https://localhost:5080`, no path or trailing slash). `appsettings.Development.json` allows `https://localhost:5080`. `appsettings.json` has an empty list, so a non-development host fails at startup until you list the origin of your client.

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

Operational endpoints (not part of the OpenAPI document): `GET /health/live` is 200 while the process runs, and `GET /health/ready` is 200 only while the database can be reached (503 otherwise). Both return just `Healthy` or `Unhealthy`, never connection details, and are logged at Debug level so probes do not flood the request log.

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

Then open `https://localhost:5070/scalar`.

**In Development the database is migrated automatically.** On startup the app applies any pending migrations (and logs `Applying N pending migrations` or `The database schema is up to date`). If a migration fails, startup fails. This only happens when the environment is `Development`, and it can be switched off with `Database:MigrateOnStartup` set to `false`. In every other environment nothing is migrated automatically, so run the migrations yourself:

```powershell
dotnet tool restore
dotnet ef database update --project src/SmtOrders.Api
```

The `dotnet ef` tools never trigger the automatic migration.

To use another SQL Server, change `Database:ConnectionString` in `src/SmtOrders.Api/appsettings.json`, or set the environment variable `Database__ConnectionString`. Startup fails with a clear options validation error if it is empty.

Logs go to the console and to `logs/smt-orders-<date>.log` (14 days kept). Levels and sinks are configured under `Serilog` in `appsettings.json`.

### Running the client

```powershell
dotnet run --project src/SmtOrders.Client
```

The client serves on `https://localhost:5080` and calls the API at `Api:BaseAddress` in `src/SmtOrders.Client/wwwroot/appsettings.json` (default `https://localhost:5070`). Start the API first. To point the client somewhere else, add `wwwroot/appsettings.Development.json` with `{ "Api": { "BaseAddress": "http://localhost:5071" } }` (and add that origin of the client to the API's `Cors:AllowedOrigins` if you changed the client port too).

The first build downloads the Tailwind CSS standalone CLI (pinned version, SHA-256 verified) into `tools/tailwind/`, which is git-ignored. It needs internet access once, and it regenerates `wwwroot/css/app.css` on every build, so neither is committed.

### Running with Docker

The whole solution (database, schema, API and client) runs in containers:

```powershell
Copy-Item .env.example .env
docker compose up -d --build
```

Edit `.env` first and set `MSSQL_SA_PASSWORD` (SQL Server rejects weak passwords, and avoid `;` and `=` in it because it is placed inside a connection string). Then open `http://localhost:3080`. The API is on `http://localhost:3081` (health at `/health/ready`).

| Service | Image target | What it does |
|---|---|---|
| `db` | `mssql/server:2022-latest` | SQL Server with the named volume `sqldata`; healthy when it answers a query |
| `migrate` | `--target migrate` | Runs the EF Core migrations bundle once and exits. The API starts only after it succeeds |
| `api` | `--target api` | ASP.NET Core on port 8080 inside the container, as the non-root `app` user |
| `web` | `--target web` | nginx serving the published WebAssembly client on port 8080, as a non-root user |

Settings, all in `.env` (every one except the password has a default):

| Variable | Default | Meaning |
|---|---|---|
| `MSSQL_SA_PASSWORD` | (required) | SA password, also used in the connection strings of `migrate` and `api` |
| `WEB_PORT`, `API_PORT` | `3080`, `3081` | Host ports. The defaults avoid the range 8054 to 8253 that Windows often reserves for Hyper-V, which makes `8080` and `8081` fail to bind there |
| `WEB_URL` | `http://localhost:<WEB_PORT>` | The browser origin of the client; becomes `Cors__AllowedOrigins__0` on the API |
| `API_URL` | `http://localhost:<API_PORT>` | The address the browser uses for the API; written into the client's `appsettings.json` at start |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Set to `Development` to get Scalar and the OpenAPI document in the container |

Useful commands:

```powershell
docker compose logs -f api          # follow one service
docker compose down                 # stop, keep the data
docker compose down -v              # stop and delete the database volume
docker build --target api -t smt-orders-api .
docker build --target web -t smt-orders-web .
docker build --target migrate -t smt-orders-migrate .
```

On Windows use PowerShell or CMD for the compose commands. From Git Bash, Compose's build step can fail with `additional privileges requested`.

**How the pieces fit.** The browser loads the client from `web` and calls the API on its own origin, so it is a cross-origin request and the API must list the client's origin (`Cors__AllowedOrigins__0`). The client image is built once and contains no address: when the `web` container starts it writes `appsettings.json` from `API_BASE_ADDRESS` and refuses to start if that is missing or not an http(s) address. It also deletes the pre-compressed copies of that file so nginx cannot serve a stale address.

**Migrations.** The API only migrates by itself in Development, as before. In containers the schema is created by the `migrate` target, a self-contained `efbundle` that reads `Database__ConnectionString`, creates the database if needed, applies pending migrations, and is safe to run again. It exits non-zero if it fails, which stops compose from starting the API.

**Running it in the cloud.** The images contain no environment-specific values, so the same three images run anywhere that runs containers. The steps are the same on every provider:

1. Build and push the images: `docker build --target api|web|migrate -t <registry>/smt-orders-<name>:<tag> .`, then `docker push`.
2. Provide a SQL Server, for example Azure SQL, and put its connection string in `Database__ConnectionString` (prefer a dedicated login or managed identity over `sa`, and keep it in the platform's secret store).
3. Run the `migrate` image as a one-off job before each release, with the same `Database__ConnectionString`.
4. Run `api` with `Database__ConnectionString` and `Cors__AllowedOrigins__0` set to the public URL of the client. Use `/health/live` for the liveness probe and `/health/ready` for the readiness probe, port 8080.
5. Run `web` with `API_BASE_ADDRESS` set to the public URL of the API. Probe `/healthz` on port 8080.
6. Terminate TLS at the platform's ingress or load balancer. The containers speak plain HTTP, so use `https://` URLs for the two settings above.

Verified here: all four services built and ran under Docker Compose, the whole browser flow ran against them, data survived restarts, and a wrong CORS origin failed visibly and recovered. **Not verified: a deployment to any cloud account.** The SQL Server image is x86-64 only, so on an ARM machine it runs under emulation and needs about 2 GB of memory.

### Deploying to MonsterASP.NET

`.github/workflows/deploy.yml` runs on every push to `main` or `master` (and by hand from the Actions tab). MonsterASP.NET hosts on Windows IIS and supports .NET only up to 10, so the Docker images are not used there and the API is published **self-contained** (the .NET 11 runtime ships in the upload).

| Job | What it does |
|---|---|
| `test` | Calls `.github/workflows/test.yml` (restore, build in Release, run all tests). The deploy jobs wait for it. |
| `deploy-api` | Builds the EF migrations bundle and runs it against the MonsterASP database, publishes the API (`win-x86`, self-contained), writes `appsettings.Production.json` from the secrets, then deploys with Web Deploy. A failed migration stops the job before anything is uploaded. |
| `deploy-client` | Writes the API address into the client's `appsettings.json`, publishes the Blazor client and deploys the whole publish folder (its `web.config` supplies the SPA fallback and the `.wasm` MIME types). Files on the client site that are no longer in the build are deleted. |

**Test pipeline.** `.github/workflows/test.yml` runs the same build and tests on every pull request and on pushes to every branch except `main` and `master`, and can be started by hand. Pushes to `main` or `master` are tested by the deploy workflow, which calls this file, so the steps exist once and a push is never tested twice. A new run on the same pull request cancels the previous one. To block merging a failing pull request, add the check `Build and test` as a required status check in the branch protection settings.

**One-time setup**

1. Create two MonsterASP sites, one for the API and one for the client. On each site, in the Control Panel, enable Web Deploy and note the values on the "Visual Studio access" card.
2. In the API site's settings, keep the default 32-bit mode (the workflow publishes `win-x86`). If you switch it to 64-bit, change `--runtime win-x86` to `win-x64` in the workflow.
3. In the Control Panel under Databases, Users, enable **Remote access** for the database user. The migration step runs on a GitHub-hosted runner, so the database must accept connections from outside.
4. In the GitHub repository, under Settings, Secrets and variables, Actions, add these **secrets**:

   | Secret | Value |
   |---|---|
   | `DB_CONNECTION_STRING` | The remote string from the Control Panel, for example `Server=dbXXXX.public.databaseasp.net; Database=dbXXXX; User Id=dbXXXX; Password=...; Encrypt=True; TrustServerCertificate=True; MultipleActiveResultSets=True;` |
   | `API_WEBSITE_NAME`, `API_SERVER_COMPUTER_NAME`, `API_SERVER_USERNAME`, `API_SERVER_PASSWORD` | Web Deploy values of the API site (`siteXXXX`, `https://siteXXXX.siteasp.net:8172`, `siteXXXX`, the Web Deploy password) |
   | `WEB_WEBSITE_NAME`, `WEB_SERVER_COMPUTER_NAME`, `WEB_SERVER_USERNAME`, `WEB_SERVER_PASSWORD` | The same four values for the client site |

   and these **variables** (not secret, no trailing slash): `API_URL` (public address of the API site, for example `https://siteXXXX.siteasp.net`) and `CLIENT_URL` (public address of the client site). The API allows only `CLIENT_URL` through CORS, and the client calls only `API_URL`.
5. Push to `main` or `master`.

**Checked locally:** the self-contained `win-x86` publish builds, the published API starts and answers `/health/live`, and with the generated `appsettings.Production.json` it allows the client origin through CORS. **Not verified: a run on GitHub Actions or on MonsterASP.** Two things depend on the host and could not be checked from here: that its ASP.NET Core Module can host a self-contained .NET 11 app in process (if the site fails to start, set `<AspNetCoreHostingModel>OutOfProcess</AspNetCoreHostingModel>` in the API project), and that the IIS URL Rewrite module is installed (the client needs it for page refreshes on `/orders` and so on).

The Web Deploy action stops the application pool before uploading and starts it afterwards. If a deployment fails half-way, check in the Control Panel that the site is running and start it if not.

### Upgrading an existing database

Earlier builds stored a parent id on each board and component (one parent only). The `ReusableBoardsAndComponents` migration creates the two link tables, copies every existing relationship into them, and only then drops the old columns, so no relationship is lost. It cannot be reverted, because a board in several orders cannot be stored in the old single column.

## Testing

```powershell
dotnet test
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
```

581 tests (412 API, 169 client), all running without SQL Server, Docker or a browser:

| Kind | What it covers |
|---|---|
| Handler tests | Every use case against a mocked repository: success, unknown and missing ids, in-use conflicts, replace semantics, logging, nothing saved on failure |
| Controller tests | Every action returns the right status code, body and `Location` header |
| Repository tests | EF Core on in-memory SQLite with foreign keys enforced: link tables, shared boards and components, filters, no-tracking reads, replacing a selection, restricted deletes, cascading link removal |
| Domain and validation tests | Selection replacement on the entities, and every create and update request at and beyond each limit, including empty and duplicate id lists |
| Input validation tests | `InputGuard`, `[NotEmptyGuid]`, `[DistinctNonEmpty]`, and every handler rejecting null, empty-id and invalid arguments without touching a repository |
| Infrastructure tests | `Result`, response mapping, `GlobalExceptionHandler`, options validation, handler registration, id lookup, and the automatic migration (environment and switch rules, plus the migrator itself on SQLite with a test-only migration) |
| HTTP tests | The real pipeline through `WebApplicationFactory`: routing, strict JSON, empty ids in routes, filters and selections, 400/404/405/409/415/500 responses, selecting existing parts, shared boards and components, the in-use chain across all three levels, the OpenAPI document, and CORS (preflight, blocked origins, exposed `Location`, headers on error responses) |
| Contract tests | `ApiJson` strictness, and the real 400, 404 and 409 bodies read as `ApiProblem` |

API production line coverage is 99.2% (generated migrations and generated OpenAPI support excluded; the remaining lines are the host's fatal-startup path in `Program` and one `DbSet` getter) and the contracts project is at 100%. The hand-written client code is at 98.0%, excluding the source-generated JSON code and the WebAssembly entry point `Program.cs`; the remaining lines are `return` statements after cancellation and one table-cell lambda.

The client tests (169) are listed under [Phase 2](#phase-2-the-blazor-client).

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

## Phase 2: the Blazor client

`src/SmtOrders.Client` is a standalone Blazor WebAssembly app with a sidebar shell and one page per resource: **Orders**, **Boards** and **Components**. Each page has a searchable, sortable table, a centered dialog to create or edit, and a confirmation dialog to delete. Selecting an order or board row shows its full tree below the table. Creating a board is a multi-select of existing components, and creating an order is a multi-select of existing boards, which mirrors the API.

```mermaid
flowchart LR
    subgraph Browser["Browser (WebAssembly)"]
        Page["Page (Razor)"] --> Handler["Handler (one per use case)"]
        Handler --> Refit["Refit client (generated)"]
        Refit --> Mapper["ApiResponseMapper"]
        Mapper --> Handler
    end
    Contracts["SmtOrders.Contracts<br/>records, validation, Result, ApiJson"]
    Page -. uses .-> Contracts
    Refit -. uses .-> Contracts
    Refit -- "HTTP + JSON (CORS)" --> Api["SmtOrders.Api"]
    Api -. uses .-> Contracts
```

### Structure (the same conventions as the API)

```
src/SmtOrders.Client
├── Program.cs                      composition root
├── Common/
│   ├── Api/                        ApiOptions wiring, Refit registration, ClientJsonContext, ApiResponseMapper
│   ├── Components/                 ProblemAlert, AsyncListView, ConfirmDeleteDialog, ListPageBase, FormDialogBase
│   ├── Forms/                      RequestValidation, FormSubmitter
│   ├── Handlers/                   IHandler marker, assembly-scan registration, result logging
│   ├── Layout/                     MainLayout (sidebar shell)
│   ├── Options/                    ApiOptions
│   └── Results/                    FieldValidationError, UnavailableError, UnexpectedError
├── Features/
│   ├── Orders/                     IOrdersApi, Get/Create/Update/Delete handlers, OrdersPage, OrderFormDialog, OrderDetail
│   ├── Boards/                     same shape
│   └── Components/                 same shape
├── Styles/app.css                  Tailwind input
└── wwwroot/                        index.html, appsettings.json
```

- **Vertical slices.** Each feature owns its Refit interface, its handlers, its page and its dialog. Pages only render and call handlers.
- **Result everywhere.** Handlers return the same `Result<T>` union as the API. `ApiResponseMapper` is the single place that turns an HTTP outcome into a value or a `ResultError`: 400 with field errors, 400 with reasons, 404, 409 with reasons, an unreachable server, and anything else. It switches on the status code because Refit reports every problem+json response as the same exception type.
- **One set of rules.** Forms validate the request with the very attributes from the contracts project (`Validator`), then show the messages next to the fields, so the client and the API cannot disagree. A field error that only the API can detect is shown the same way. The browser's own `required` validation is switched off (`novalidate`) so these messages are the ones users see.
- **One JSON configuration.** `ApiJson` is applied by both sides, and the client registers a source-generated `JsonSerializerContext` (trim safe) whose output is tested to be byte-identical to the reflection-based settings.
- **Options pattern.** `Api:BaseAddress` is validated at startup (`IAsyncStartupValidator`); a missing or malformed address stops the app before any page renders.
- **Cancellation.** Pages and dialogs cancel their in-flight requests when they are disposed.

### Client tests

| Kind | What it covers |
|---|---|
| Response mapper | Every outcome through real Refit clients over an in-memory server: success, empty and malformed bodies, 204, 400 (fields, reasons, no body), 404, 409, other statuses, transport failure |
| Handlers | All twelve use cases: request route, method and camelCase body, success, each failure, warnings logged only on failure, cancellation |
| JSON and options | Every contract type through the generated context against the reflection settings, strictness, `ApiOptions` validation, registration of every handler |
| Forms | `RequestValidation`, `FormSubmitter` (client rules, model rules, server field errors, clearing), and the form models, including the order date as a local date-time and offset |
| Pages and dialogs (bUnit) | Orders, Boards, Components: loading, empty and error states with retry, create, edit and delete flows, validation messages, 404 and 409 reasons, multi-select options, detail trees, cancellation on disposal |
| Shared components | `ProblemAlert`, `AsyncListView`, `ConfirmDeleteDialog`, `MainLayout`, redirect and not-found pages |

The same flows were also run in Microsoft Edge against the real API (create all three levels, the detail trees, form validation, the 409 on an in-use component, deletes, the unreachable-API state, dark mode), including against a trimmed Release publish.
