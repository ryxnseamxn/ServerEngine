# Railway (production management plane)

Infrastructure is declared in [`.railway/railway.ts`](../.railway/railway.ts) with Railway IaC. It runs the same
services as `docker-compose.yml`:

| Service | Source | Public | Notes |
|---|---|---|---|
| `postgres` | Railway Postgres | no | App database plus a `zitadel` database ZITADEL creates on first boot |
| `redis` | Railway Redis | no | Panel cache, sessions and queue |
| `panel` | `deploy/panel/Dockerfile` | yes, port 80 | Volume `panel-data` at `/pelican-data` (SQLite, `.env`). `APP_KEY` is a variable |
| `zitadel-api` | `deploy/zitadel-api/Dockerfile` | no | Volume `zitadel-bootstrap` holds the login client's token |
| `zitadel-login` | `ghcr.io/zitadel/zitadel-login` | no | |
| `zitadel-proxy` | `deploy/zitadel-proxy/Dockerfile` | yes, port 80 | The auth origin: API + login UI |
| `app` | `provisionerApi/Dockerfile` | yes, port 8080 | |

Services talk over Railway's private network (`<service>.railway.internal`). Game traffic never reaches
Railway: it goes through the relay VPS to customer nodes.

## One-time setup

Order matters: ZITADEL binds itself to its domain and first admin on first boot, and the panel's web
installer is public until you finish it.

1. **CLI.** IaC needs Railway CLI 5.42.1 or newer (the one at `/usr/local/bin/railway` is 4.0.0):
   ```sh
   brew install railway && hash -r && railway --version
   railway login
   ```
2. **Repo.** Push this repo to the GitHub path in `REPO` (top of `railway.ts`) and give Railway's GitHub
   app access to it.
3. **Project.** From the repo root:
   ```sh
   railway init --name serverengine          # or `railway link` to an existing project
   (cd .railway && npm install)
   railway config plan                       # review
   railway config apply
   ```
4. **Domains** (generated `*.up.railway.app` for now):
   ```sh
   railway domain --service zitadel-proxy --port 80
   railway domain --service panel --port 80
   railway domain --service app --port 8080
   ```
5. **Secrets** (`preserve()` in `railway.ts` keeps them out of git). Set them before the services first start
   successfully:
   ```sh
   railway variables --service zitadel-api \
     --set "ZITADEL_MASTERKEY=$(openssl rand -base64 24)" \
     --set "ZITADEL_DATABASE_POSTGRES_USER_PASSWORD=$(openssl rand -hex 24)" \
     --set "ZITADEL_FIRSTINSTANCE_ORG_HUMAN_USERNAME=<your admin username>" \
     --set "ZITADEL_FIRSTINSTANCE_ORG_HUMAN_PASSWORD=<strong password>"
   railway variables --service zitadel-login --set "ZITADEL_SESSION_COOKIE_SECRET=$(openssl rand -base64 32)"
   railway variables --service panel \
     --set "APP_KEY=base64:$(head -c 32 /dev/urandom | base64)" \
     --set "ADMIN_EMAIL=<you>"
   ```
   Save `ZITADEL_MASTERKEY` and the panel's `APP_KEY` in your password manager. Each encrypts its service's
   data and can never change.

   ZITADEL won't create its instance until `ZITADEL_MASTERKEY` is set, so set the master key last, after the
   first admin's username and password. A boot without `ZITADEL_DATABASE_POSTGRES_USER_PASSWORD` creates its
   database role with no password, and later boots fail with "password authentication failed". If that
   happens, change `ZITADEL_DATABASE_POSTGRES_USER_USERNAME` in `railway.ts` to a new role name.
6. **Login UI token.** After `zitadel-api` has booted once, copy the token it wrote into `zitadel-login`
   (Railway volumes attach to one service only):
   ```sh
   railway variables --service zitadel-login \
     --set "ZITADEL_SERVICE_USER_TOKEN=$(railway ssh --service zitadel-api busybox cat /zitadel/bootstrap/login-client.pat)"
   ```
7. **Panel.** Railway mounts the volume owned by root, but the panel runs as `www-data`. Hand it over once
   (again if the volume is ever recreated), or the panel can't write its `.env` and database:
   ```sh
   railway ssh --service panel chown www-data:www-data /pelican-data && railway redeploy --service panel --yes
   ```
   Then open `https://<panel domain>/installer` right away and finish it (it's public until you do). Use
   SQLite, and Redis at `redis.railway.internal:6379`, user `default`, password from
   `railway variables --service redis --kv`.
   `railway ssh` needs an SSH key registered with Railway first (`railway ssh keys github`).
8. **ZITADEL app.** In the console (`https://<zitadel-proxy domain>/ui/console`), sign in as the first admin
   and create the project and a **Web** app with authentication method **Code** (client secret; the app is
   a BFF, so it can keep one, and ASP.NET adds PKCE on top), with:
   - Redirect URI `https://<app domain>/signin-oidc`, post-logout URI `https://<app domain>/signout-callback-oidc`
   - Development Mode **off**
   ```sh
   railway variables --service app --set "Zitadel__ClientId=<client id>" --set "Zitadel__ClientSecret=<client secret>"
   ```
9. **Panel API key.** In the panel, create an Application API key, then:
   ```sh
   railway variables --service app --set "Pelican__ApplicationKey=<papp_...>"
   ```
   Until this is set the app runs in dry-run mode.

   Each renter gets their own panel account, which owns their servers. Start, stop and restart use Pelican's
   client API, so the app needs a client key that can reach every server: signed in to the panel as a root admin,
   create one under your profile's API keys, then:
   ```sh
   railway variables --service app --set "Pelican__ClientKey=<client key>"
   ```

10. **Panel sign-in.** Customers sign in to the panel with their OwnBase (ZITADEL) account through the plugin in
    `deploy/panel/plugins/zitadel`. In the ZITADEL console, in the same project, create a second **Web** app with
    authentication method **Code**:
    - Redirect URI `https://<panel domain>/auth/oauth/callback/zitadel`, post-logout URI `https://<panel domain>/`
    - Development Mode **off**
    ```sh
    railway variables --service panel --set "OAUTH_ZITADEL_CLIENT_ID=<client id>" --set "OAUTH_ZITADEL_CLIENT_SECRET=<client secret>"
    ```
    The other `OAUTH_ZITADEL_*` settings are in `railway.ts`. The panel links a ZITADEL account to the panel user
    with the same verified email and never creates users itself.

After that, pushes to the default branch redeploy. Change infrastructure by editing `railway.ts`, then
`railway config plan` and `railway config apply`.

## Logs

Every service logs to stdout/stderr, so Railway's log view covers all of them. The panel sets
`LOG_CHANNEL=stderr`, because Laravel otherwise writes to files only.

## Known gaps

- **Custom domains.** The generated domains are fine to start with. Moving ZITADEL to its own domain later
  means adding it as an instance domain in ZITADEL first, not just changing `ZITADEL_EXTERNALDOMAIN`.
- **Panel image tag.** `deploy/panel/Dockerfile` uses `ghcr.io/pelican/panel:latest`. Pin a version before
  real customers.
- **Backups.** Railway backs up managed Postgres. Add a volume backup schedule for `panel-data`, which holds
  the panel's SQLite database.
- **Node APIs.** The panel and browsers must reach each node's Wings API through the relay
  (`*.nodes.<domain>`, see docs/byo-node.md). Not built yet.
