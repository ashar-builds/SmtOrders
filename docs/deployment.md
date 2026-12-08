# Deployment

## Pipelines

| Workflow | When it runs | What it does |
|---|---|---|
| `test.yml` | pull requests, pushes to other branches | build and test |
| `deploy.yml` | pushes to `main` or `master`, or manually | runs `test.yml`, then deploys the API and the client |

To block merging a failing pull request, make `Build and test` a required status check.

## MonsterASP.NET

The host runs Windows IIS and supports .NET only up to 10, so the API is published self-contained and Docker is not used.

1. **Check settings:** every secret and variable below must be present, and the URLs must be `https`. Nothing else runs if one is wrong.
2. **API job:** applies migrations, publishes `win-x86`, writes the settings into `web.config` as environment variables, uploads, then waits for `/health/ready`.
3. **Client job:** runs after the API job. It writes the client settings, publishes and uploads. Files no longer in the build are deleted from the site.

### One-time setup

1. Create two sites, one for the API and one for the client, and enable Web Deploy on both.
2. Keep the API site in 32-bit mode, or change `win-x86` to `win-x64` in the workflow.
3. Enable remote access for the database user, because migrations run from GitHub.
4. Add these repository **secrets**:

   | Secret | Value |
   |---|---|
   | `DB_CONNECTION_STRING` | remote connection string from the control panel |
   | `API_WEBSITE_NAME`, `API_SERVER_COMPUTER_NAME`, `API_SERVER_USERNAME`, `API_SERVER_PASSWORD` | Web Deploy values of the API site |
   | `WEB_WEBSITE_NAME`, `WEB_SERVER_COMPUTER_NAME`, `WEB_SERVER_USERNAME`, `WEB_SERVER_PASSWORD` | Web Deploy values of the client site |

5. Add these repository **variables**: `API_URL` and `CLIENT_URL` (public addresses of the two sites, without a trailing slash), `AUTH0_DOMAIN`, `AUTH0_CLIENT_ID` and `AUTH0_AUDIENCE`.
6. Add the client's address to the Auth0 application, see [Authentication](authentication.md).
7. Push to `main` or `master`.

### If something fails

- **The API site does not start:** set `<AspNetCoreHostingModel>OutOfProcess</AspNetCoreHostingModel>` in the API project.
- **Refreshing a page such as `/orders` gives 404:** the site needs the IIS URL Rewrite module.
- **A deployment stops half-way:** check in the control panel that the site is running.
