# Authentication

Users sign in with Auth0. The web app uses the authorization code flow with PKCE, so it holds no client secret, and the API only accepts access tokens that Auth0 signed for it.

**Signing in is not enough.** The API requires the permission `manage:orders` in the token. A person who creates their own account gets "access denied".

## Auth0 setup

1. **API:** create one with the identifier `https://smt-orders-api`, signing algorithm RS256. Enable **RBAC** and **Add Permissions in the Access Token**, add the permission `manage:orders`, and set the token lifetime to 3600 seconds.
2. **Application:** create a *Single Page Application* with:

   | Field | Values |
   |---|---|
   | Allowed Callback URLs | `https://localhost:5080/authentication/login-callback`, `http://localhost:3080/authentication/login-callback`, `<your client URL>/authentication/login-callback` |
   | Allowed Logout URLs | `https://localhost:5080/authentication/logout-callback`, `http://localhost:3080/authentication/logout-callback`, `<your client URL>/authentication/logout-callback` |
   | Allowed Web Origins | `https://localhost:5080`, `http://localhost:3080`, `<your client URL>` |

3. **Sign-ups and social logins:** turn off sign-ups on the database connection, and turn off Google and other social connections for the application.
4. **Users:** create your user with a long random password, then assign it the `manage:orders` permission.

## Where the values go

The domain, client ID and audience identify your tenant; they are not secrets.

| Run | API | Web client |
|---|---|---|
| Local | `Auth0` section of `appsettings.Development.json` | `Auth0` section of `wwwroot/appsettings.Development.json` |
| Docker | `AUTH0_DOMAIN`, `AUTH0_AUDIENCE` in `.env` | the same, plus `AUTH0_CLIENT_ID` |
| MonsterASP | repository variables, see [Deployment](deployment.md) | repository variables |

Both apps refuse to start when a value is missing.

## Calling the API yourself

Every `/api` request needs `Authorization: Bearer <access token>`. A quick way to get one is to sign in to the web app and copy the header from the browser's network tab. `requests.http` reads it from the `ACCESS_TOKEN` environment variable.
