# Decisions and trade-offs

## Design choices

- **Reusable parts (many-to-many).** A board design goes into many orders and a component onto many boards. The cost is that deleting is guarded.
- **Quantity** is a plain number on the component. It does not mean "how many on this board".
- **Controllers return `StatusCode(StatusCodes.X, ...)`** through one base class, so status codes are explicit and uniform.
- **Updates add and remove ids** instead of replacing a selection, so a large selection is never loaded or sent whole.
- **Auth0 holds the accounts,** so the app stores no passwords and no signing key.
- **Handlers are concrete classes.** An interface each would add noise; repositories are the seams.
- **Handlers validate again,** so they stay correct when called from somewhere other than a controller.
- **No MediatR or AutoMapper.** Explicit handlers and query projections keep dependencies small.
- **C# 15 unions for `Result<T>`** need no extra package. A union boxes value types, which is acceptable because results carry reference types.
- **Guid v7 keys** are time-ordered and unguessable. SQL Server does not sort them chronologically, so lists are not "ordered by id".
- **Automatic migration only in development** saves a step without risking production.

## Known limits

- A race between two requests, such as selecting a board while it is being deleted, can return a 500 instead of a 404 or 409.
- Paging is by page number, so rows can shift between pages while others are adding or deleting.
- Search matches text inside the description and cannot use an index.
- There is one permission: whoever can sign in with it can do everything.
- The rate limit is counted in memory, so each API instance counts separately.
