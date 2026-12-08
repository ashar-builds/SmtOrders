# API

In development the API runs at `https://localhost:5070`, with a reference UI at `/scalar` and the OpenAPI document at `/openapi/v1.json`. The file `requests.http` at the repository root exercises every endpoint, including the error cases.

## Endpoints

| Method | Route | Success | Errors |
|---|---|---|---|
| GET | `/api/orders` | 200, orders with boards and components | |
| GET | `/api/orders/{id}` | 200 | 400, 404 |
| POST | `/api/orders` | 201 with `Location` | 400, 404 for an unknown board |
| PUT | `/api/orders/{id}` | 200, replaces the boards | 400, 404 |
| DELETE | `/api/orders/{id}` | 204 | 400, 404 |
| GET | `/api/boards?orderId=` | 200, boards with components | 400 |
| GET | `/api/boards/{id}` | 200 | 400, 404 |
| POST | `/api/boards` | 201 with `Location` | 400, 404 for an unknown component |
| PUT | `/api/boards/{id}` | 200, replaces the components | 400, 404 |
| DELETE | `/api/boards/{id}` | 204 | 400, 404, 409 while an order uses it |
| GET | `/api/components?boardId=` | 200 | 400 |
| GET | `/api/components/{id}` | 200 | 400, 404 |
| POST | `/api/components` | 201 with `Location` | 400 |
| PUT | `/api/components/{id}` | 200 | 400, 404 |
| DELETE | `/api/components/{id}` | 204 | 400, 404, 409 while a board uses it |

Create and update return only `{ "id": ... }`. Lists are not sorted.

Every response carries an `X-Request-ID` header, which identifies the request in the [logs](configuration.md#following-one-request).

### Request bodies

| Resource | Body |
|---|---|
| Component | `{ description, quantity }` |
| Board | `{ description, length, width, componentIds }` |
| Order | `{ description, orderDate, boardIds }` |

### Health

`GET /health/live` is 200 while the process runs. `GET /health/ready` is 200 only while the database can be reached, otherwise 503.

## Business rules

- A board in an order, or a component on a board, cannot be deleted. The 409 lists everything that uses it in `reasons`.
- Deleting an order or a board is always allowed and only removes its links.
- An order needs at least one board, and a board at least one component. Duplicate ids are rejected.
- Updating replaces the selection: anything left out is released, not deleted.
- If any selected id does not exist, nothing is saved.

## Limits

| Field | Rule |
|---|---|
| `description` | required, at most 200 characters |
| `length`, `width` | millimetres, 0.001 to 1000 |
| `quantity` | 1 to 100000 |

## Validation

| Layer | What it checks | Failure |
|---|---|---|
| Controller | JSON, request annotations, ids in routes and filters | 400, `errors` names the field |
| Handler | The same rules again through `InputGuard`, so they hold for any caller | `ValidationError`, 400 with `reasons` |
| Repository | Nothing; it trusts the handlers | |

The all-zero Guid is never a valid id and gives a 400, not a 404.

## Format and errors

- JSON is strict: names are case sensitive, numbers must be JSON numbers, duplicate properties are rejected and nulls are omitted.
- Errors are `application/problem+json`.
