# Web client

A standalone Blazor WebAssembly app with a sidebar and one page each for orders, boards and components. Opening a page sends you to Auth0 to sign in.

## What the UI does

- **Tables** page, sort and search on the server (5 rows by default). Columns can be hidden, except Description and Actions. Orders can be filtered by board, and boards by component.
- **Actions** on a row are view, edit and delete. View (the eye icon, on orders and boards) opens a popup that loads boards page by page, and a board's components only when you ask.
- **Forms** open in a dialog. Required fields are marked `*`, errors appear as you type, and Save stays disabled until the form is valid.
- **Progress** is shown on Save and Delete, which ignore repeat clicks.
- **Selections** mirror the API: a new board picks components, a new order picks boards. Editing lists the current ones page by page with Remove, and a searchable picker adds more. Choices load when a picker is opened.
- **Sidebar** collapses to icons with tooltips, and becomes a drawer on small screens.

## Structure

```
src/SmtOrders.Client
├── Program.cs                      composition root
├── Common/
│   ├── Api/                        Refit registration, JSON context, ApiResponseMapper
│   ├── Auth/                       sign-in setup, token handler, account menu
│   ├── Components/                 shared dialogs, pickers, paged lists, list and form base classes
│   ├── Forms/                      request validation and submission
│   ├── Handlers/                   IHandler, registration, result logging
│   ├── Layout/                     MainLayout
│   ├── Logging/                    log messages, redacted production errors
│   ├── Options/                    ApiOptions
│   └── Results/                    client-side error types
├── Features/
│   ├── Orders/                     API interface, handlers, page, dialogs
│   ├── Boards/                     same shape
│   └── Components/                 same shape
├── Styles/app.css                  Tailwind input
└── wwwroot/                        index.html, appsettings.json
```

## Conventions

- Pages only render and call handlers; handlers return the same `Result<T>` as the API.
- `ApiResponseMapper` is the one place that turns an HTTP response into a value or an error.
- Forms validate with the attributes from the contracts project, so client and API cannot disagree.
- JSON uses a source-generated context, which is safe when the published app is trimmed.
- Pages and dialogs cancel their requests when they close.

## Browser console

In development the client logs what pages and dialogs do, and one line per API call with its request ID. Search the [API log](configuration.md#following-one-request) for the same ID to see the server's side.

Outside development only errors are printed: the error type, stack trace and, for a failed call, its request ID. Messages and values are left out. The browser still reports failed requests itself.

## Styling

The build downloads a pinned, checksum-verified Tailwind CLI into `tools/tailwind/` and generates `wwwroot/css/app.css`. Neither is committed, and Node is not needed.
