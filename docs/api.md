# API

In development the API runs at `https://localhost:5070`, with a reference UI at `/scalar` and the OpenAPI document at `/openapi/v1.json`. The file `requests.http` at the repository root exercises every endpoint, including the error cases.

## Endpoints

Every `/api` endpoint needs a signed-in user with permission (see [Authentication](authentication.md)): otherwise 401 or 403.

| Method | Route | Success | Errors |
|---|---|---|---|
| GET | `/api/orders` | 200, one page of orders | 400 |
| GET | `/api/orders/{id}` | 200 | 400, 404 |
| POST | `/api/orders` | 201 with `Location` | 400, 404 for an unknown board |
| PUT | `/api/orders/{id}` | 200, adds and removes boards | 400, 404 |
| DELETE | `/api/orders/{id}` | 204 | 400, 404 |
| GET | `/api/boards` | 200, one page of boards | 400 |
| GET | `/api/boards/{id}` | 200 | 400, 404 |
| POST | `/api/boards` | 201 with `Location` | 400, 404 for an unknown component |
| PUT | `/api/boards/{id}` | 200, adds and removes components | 400, 404 |
| DELETE | `/api/boards/{id}` | 204 | 400, 404, 409 while an order uses it |
| GET | `/api/components` | 200, one page of components | 400 |
| GET | `/api/components/{id}` | 200 | 400, 404 |
| POST | `/api/components` | 201 with `Location` | 400 |
| PUT | `/api/components/{id}` | 200 | 400, 404 |
| DELETE | `/api/components/{id}` | 204 | 400, 404, 409 while a board uses it |

Create and update return only `{ "id": ... }`.

Every response carries an `X-Request-ID` header, which identifies the request in the [logs](configuration.md#following-one-request).

## Lists

Nothing is nested: an order carries `boardCount` and a board `componentCount`. Fetch children when you need them with the filters below.

```
GET /api/boards?orderId={id}&page=2&pageSize=10
→ { "items": [ ... ], "totalCount": 12, "page": 2, "pageSize": 10 }
```

| Parameter | Meaning |
|---|---|
| `page`, `pageSize` | page from 1; size 20 by default, 100 at most |
| `search` | description contains this text |
| `sortBy`, `descending` | orders: `orderDate` (default, newest first), `description`, `boardCount`; boards: `description`, `length`, `width`, `componentCount`; components: `description`, `quantity` |
| `boardId` on orders | orders that include a board |
| `orderId`, `componentId` on boards | boards of an order, or boards using a component |
| `boardId` on components | components of a board |

## Request bodies

| Resource | Create | Update |
|---|---|---|
| Component | `{ description, quantity }` | the same |
| Board | `{ description, length, width, componentIds }` | `{ description, length, width, addComponentIds, removeComponentIds }` |
| Order | `{ description, orderDate, boardIds }` | `{ description, orderDate, addBoardIds, removeBoardIds }` |

One request selects, adds or removes at most 100 ids. In an update, leaving both lists out keeps the selection.

## Rate limit

Each user (or address, before signing in) may make 100 requests a minute. Beyond that the answer is 429 with `Retry-After`.

## Health

`GET /health/live` is 200 while the process runs. `GET /health/ready` is 200 only while the database can be reached, otherwise 503. Neither needs a login or counts toward the limit.

## Business rules

- A board in an order, or a component on a board, cannot be deleted. The 409 says so without listing what uses it.
- Deleting an order or a board is always allowed and only removes its links.
- An order needs at least one board, and a board at least one component. Duplicate ids are rejected.
- Removing a part from an order or board releases it; it is not deleted.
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
