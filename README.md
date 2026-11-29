# OwnBase

Game servers on your own PC. Users sign in, pick a game template and a node, and the
app provisions a real server on a self-hosted [Pelican](https://pelican.dev) panel.

## Architecture

| Piece | What it is |
|---|---|
| `provisionerApi/` | One ASP.NET Core process: serves the React SPA, the `/api` endpoints, the OIDC sign-in (BFF: the browser only holds an HttpOnly session cookie), and the job processor that drives Pelican. |
| `provisionerCore/` | EF Core models + migrations, Pelican Application API client. |
| `web/` | React + Vite SPA. Builds into `provisionerApi/wwwroot`. |
| Postgres | App data **and** the job queue (`RentalJobs`, claimed with `FOR UPDATE SKIP LOCKED`). Also ZITADEL's database. |
| ZITADEL | Identity provider. Own user accounts plus Google/GitHub/etc. as upstream IdPs; the app only trusts ZITADEL. |

Local stack: `docker-compose.yml` runs the whole management plane (panel + redis, postgres, ZITADEL,
the app). Production runs the same services on Railway. `docker-compose.node.yml` is the legacy
nginx proxy for native wings on a node host.

| Service | Local URL |
|---|---|
| App | http://localhost:7035 |
| ZITADEL (api + login UI behind `zitadel-proxy`) | http://localhost:8080 |
| Pelican panel | http://localhost:8000 |

Without `PELICAN_API_KEY` the app runs in **dry-run**: servers are synthesized, nothing reaches Pelican.

## First-time setup

1. `cp .env.example .env` and fill in the secrets.
2. `docker compose up -d --wait postgres zitadel-proxy`
3. In the ZITADEL console (http://localhost:8080/ui/console, `zitadel-admin@zitadel.localhost` / `Password1!`, change it):
   - Create a project, then a **Web** application with auth method **PKCE**.
   - Redirect URIs: `http://localhost:7035/signin-oidc`, `http://localhost:5173/signin-oidc`
   - Post-logout URIs: `http://localhost:7035/signout-callback-oidc`, `http://localhost:5173/signout-callback-oidc`
   - Turn on **Development Mode** (allows `http://` redirects).
   - Put the client ID in `.env` as `ZITADEL_CLIENT_ID`.
   - On the project: add a role with key `admin`, and enable **Assert Roles on Authentication**.
   - Grant `admin` to the operators (Authorizations → New). Only admins can create, edit or
     delete templates and nodes; everyone else can read them and rent. Roles are read at
     sign-in, so a newly granted user has to sign out and back in.
   - Optional: Settings → Identity Providers to add Google/GitHub sign-in.
4. `docker compose up -d --build --wait`, then open http://localhost:7035.

> Postgres only runs `db/init` on a brand-new volume. If you're reusing an old one, create the
> `zitadel` database yourself: `docker compose exec postgres createdb -U provisioner zitadel`.

## Local development

```sh
cd provisionerApi && Zitadel__ClientId=<id> dotnet run   # API on :5035
cd web && npm install && npm run dev                     # SPA on :5173, proxies /api and /auth
```

Open http://localhost:5173. The Vite proxy keeps the `Host` header, so sign-in redirects back to the dev server.

Migrations: `dotnet ef migrations add <Name> --project provisionerCore --startup-project provisionerApi`
