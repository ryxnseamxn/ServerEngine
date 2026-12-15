import { database, defineRailway, github, image, postgres, preserve, project, service, volume } from 'railway/iac';

// The management plane in production. Same services as docker-compose.yml, minus the dev-only ports.
// Game traffic never touches Railway: it goes player -> relay VPS -> customer node (see docs/byo-node.md).
//
// Services reach each other over Railway's private network at <service>.railway.internal.
// Public URLs are Railway-generated domains (`railway domain --service <name>`); see deploy/railway.md.

// GitHub repo Railway builds from. Pushes to its default branch redeploy the services built from it.
const REPO = 'ryxnseamxn/ServerEngine';

// Keep in step with deploy/zitadel-api/Dockerfile and docker-compose.yml.
const ZITADEL_VERSION = 'v4.20.2';

// `${{...}}` is Railway's variable-reference syntax, resolved by Railway at deploy time.
const AUTH_HOST = '${{zitadel-proxy.RAILWAY_PUBLIC_DOMAIN}}';
const AUTH_URL = `https://${AUTH_HOST}`;

// Railway's defaults when the volumes were created. Declared so plans don't show them as drift.
const VOLUME = { region: 'us-east4-eqdc4a', sizeMB: 5000 };

export default defineRailway(() => {
  // ---- Data ----
  // One Postgres server: the app's database (`railway`) plus a `zitadel` database that ZITADEL
  // creates on first boot with the admin credentials below.
  const db = postgres('postgres');
  // Not redis(): in railway/iac 3.19.1 it pairs the railwayapp/redis image with a start command that
  // runs docker-entrypoint.sh, which only the official image has, so Redis never starts.
  const cache = database('redis', 'redis', {
    image: 'redis:8.2-alpine',
    output: 'REDIS_URL',
    defaultMountPath: '/bitnami',
  });

  // ---- Pelican panel ----
  // SQLite, APP_KEY and the panel's .env all live on this volume. Losing it loses the panel:
  // back up APP_KEY outside Railway (deploy/railway.md).
  const panelData = volume('panel-data', VOLUME);

  const panel = service('panel', {
    source: github(REPO),
    build: { builder: 'DOCKERFILE', dockerfilePath: 'deploy/panel/Dockerfile' },
    volumeMounts: { '/pelican-data': panelData },
    deploy: { restartPolicyType: 'ON_FAILURE', restartPolicyMaxRetries: 10 },
    env: {
      XDG_DATA_HOME: '/pelican-data',
      APP_URL: 'https://${{RAILWAY_PUBLIC_DOMAIN}}',
      // Encrypts the panel's secrets. Set here rather than generated onto the volume, so it survives
      // volume loss. Back it up; changing it makes existing encrypted data unreadable.
      APP_KEY: preserve(),
      ADMIN_EMAIL: preserve(),
      // Laravel logs to files by default; stderr puts them in Railway's log view.
      LOG_CHANNEL: 'stderr',
      REDIS_HOST: cache.env.REDISHOST,
      REDIS_PORT: cache.env.REDISPORT,
      REDIS_PASSWORD: cache.env.REDIS_PASSWORD,
      // Only Railway's edge and our own services can reach the container, so trust their forwarded headers.
      BEHIND_PROXY: 'true',
      TRUSTED_PROXIES: '*',
      TRUSTED_PROXY_RANGES: '0.0.0.0/0 ::/0',
      // "Sign in with OwnBase": the Zitadel plugin (deploy/panel/plugins/zitadel). A panel user is linked to a
      // Zitadel account by verified email; the app creates panel users, so the panel never creates them itself.
      OAUTH_ZITADEL_ENABLED: 'true',
      OAUTH_ZITADEL_BASE_URL: AUTH_URL,
      OAUTH_ZITADEL_CLIENT_ID: preserve(),
      OAUTH_ZITADEL_CLIENT_SECRET: preserve(),
      OAUTH_ZITADEL_SHOULD_LINK_MISSING_USERS: 'true',
      OAUTH_ZITADEL_SHOULD_CREATE_MISSING_USERS: 'false',
      OAUTH_ZITADEL_DISPLAY_NAME: 'OwnBase',
    },
  });

  // ---- ZITADEL: API + login UI behind one origin (zitadel-proxy) ----
  const zitadelBootstrap = volume('zitadel-bootstrap', VOLUME);

  const zitadelApi = service('zitadel-api', {
    // Thin image over ghcr.io/zitadel/zitadel that runs `start-from-init --masterkeyFromEnv`.
    source: github(REPO),
    build: { builder: 'DOCKERFILE', dockerfilePath: 'deploy/zitadel-api/Dockerfile' },
    healthcheck: '/debug/healthz',
    healthcheckTimeout: 120,
    // First boot writes the login UI's access token here (read it once, see deploy/railway.md).
    volumeMounts: { '/zitadel/bootstrap': zitadelBootstrap },
    deploy: { restartPolicyType: 'ON_FAILURE', restartPolicyMaxRetries: 10 },
    env: {
      ZITADEL_MASTERKEY: preserve(), // exactly 32 chars, never changes after first boot
      ZITADEL_PORT: '8080',
      ZITADEL_EXTERNALDOMAIN: AUTH_HOST,
      ZITADEL_EXTERNALPORT: '443',
      ZITADEL_EXTERNALSECURE: 'true',
      ZITADEL_TLS_ENABLED: 'false',
      ZITADEL_DATABASE_POSTGRES_HOST: db.env.PGHOST,
      ZITADEL_DATABASE_POSTGRES_PORT: db.env.PGPORT,
      ZITADEL_DATABASE_POSTGRES_DATABASE: 'zitadel',
      // 'zitadel' was created passwordless by a boot before its password was set; this role replaced it.
      ZITADEL_DATABASE_POSTGRES_USER_USERNAME: 'zitadel_app',
      ZITADEL_DATABASE_POSTGRES_USER_PASSWORD: preserve(),
      ZITADEL_DATABASE_POSTGRES_USER_SSL_MODE: 'disable', // private network only
      ZITADEL_DATABASE_POSTGRES_ADMIN_USERNAME: db.env.PGUSER,
      ZITADEL_DATABASE_POSTGRES_ADMIN_PASSWORD: db.env.PGPASSWORD,
      ZITADEL_DATABASE_POSTGRES_ADMIN_SSL_MODE: 'disable',
      // First admin: set before the first deploy so the public instance never has the default password.
      ZITADEL_FIRSTINSTANCE_ORG_HUMAN_USERNAME: preserve(),
      ZITADEL_FIRSTINSTANCE_ORG_HUMAN_PASSWORD: preserve(),
      ZITADEL_FIRSTINSTANCE_ORG_HUMAN_PASSWORDCHANGEREQUIRED: 'true',
      ZITADEL_FIRSTINSTANCE_LOGINCLIENTPATPATH: '/zitadel/bootstrap/login-client.pat',
      ZITADEL_FIRSTINSTANCE_ORG_LOGINCLIENT_MACHINE_USERNAME: 'login-client',
      ZITADEL_FIRSTINSTANCE_ORG_LOGINCLIENT_MACHINE_NAME: 'Automatically Initialized IAM_LOGIN_CLIENT',
      ZITADEL_FIRSTINSTANCE_ORG_LOGINCLIENT_PAT_EXPIRATIONDATE: '2099-01-01T00:00:00Z',
      ZITADEL_DEFAULTINSTANCE_FEATURES_LOGINV2_REQUIRED: 'true',
      ZITADEL_DEFAULTINSTANCE_FEATURES_LOGINV2_BASEURI: `${AUTH_URL}/ui/v2/login/`,
      ZITADEL_OIDC_DEFAULTLOGINURLV2: `${AUTH_URL}/ui/v2/login/login?authRequest=`,
      ZITADEL_OIDC_DEFAULTLOGOUTURLV2: `${AUTH_URL}/ui/v2/login/logout?post_logout_redirect=`,
    },
  });

  const zitadelLogin = service('zitadel-login', {
    source: image(`ghcr.io/zitadel/zitadel-login:${ZITADEL_VERSION}`),
    healthcheck: '/ui/v2/login/healthy',
    deploy: { restartPolicyType: 'ON_FAILURE', restartPolicyMaxRetries: 10 },
    env: {
      HOSTNAME: '::', // listen on IPv6 too: Railway's private network is IPv6
      PORT: '3000', // Railway injects PORT=8080 otherwise; zitadel-proxy targets 3000
      ZITADEL_API_URL: 'http://${{zitadel-api.RAILWAY_PRIVATE_DOMAIN}}:8080',
      NEXT_PUBLIC_BASE_PATH: '/ui/v2/login',
      // Railway volumes attach to one service, so the token zitadel-api wrote is copied in once.
      ZITADEL_SERVICE_USER_TOKEN: preserve(),
      ZITADEL_SESSION_COOKIE_SECRET: preserve(), // at least 32 chars
      CUSTOM_REQUEST_HEADERS: `Host:${AUTH_HOST},X-Forwarded-Proto:https`,
    },
  });

  const zitadelProxy = service('zitadel-proxy', {
    source: github(REPO),
    build: { builder: 'DOCKERFILE', dockerfilePath: 'deploy/zitadel-proxy/Dockerfile' },
    deploy: { restartPolicyType: 'ON_FAILURE', restartPolicyMaxRetries: 10 },
    env: {
      ZITADEL_API_UPSTREAM: '${{zitadel-api.RAILWAY_PRIVATE_DOMAIN}}:8080',
      ZITADEL_LOGIN_UPSTREAM: '${{zitadel-login.RAILWAY_PRIVATE_DOMAIN}}:3000',
    },
  });

  // ---- App: ASP.NET API + React SPA + OIDC BFF + job processor ----
  const app = service('app', {
    source: github(REPO),
    build: { builder: 'DOCKERFILE', dockerfilePath: 'provisionerApi/Dockerfile' },
    deploy: { restartPolicyType: 'ON_FAILURE', restartPolicyMaxRetries: 10 },
    env: {
      // Railway terminates TLS; trust X-Forwarded-Proto so OIDC redirect URIs are https.
      ASPNETCORE_FORWARDEDHEADERS_ENABLED: 'true',
      ConnectionStrings__Provisioner:
        'Host=${{postgres.PGHOST}};Port=${{postgres.PGPORT}};Database=${{postgres.PGDATABASE}};' +
        'Username=${{postgres.PGUSER}};Password=${{postgres.PGPASSWORD}}',
      Zitadel__Authority: AUTH_URL,
      Zitadel__InternalUrl: 'http://${{zitadel-proxy.RAILWAY_PRIVATE_DOMAIN}}:80',
      Zitadel__ClientId: preserve(),
      Zitadel__ClientSecret: preserve(), // BFF is a confidential client: code flow + secret + PKCE
      Pelican__Url: 'http://${{panel.RAILWAY_PRIVATE_DOMAIN}}:80',
      Pelican__ApplicationKey: preserve(), // empty = dry-run (no panel calls)
      Pelican__ClientKey: preserve(), // client API key of the owner user; needed for start/stop/restart
      Pelican__OwnerUserId: '1',
      // The relay paired PCs tunnel to (relay/README.md). The agent token authenticates relay-agent's polls.
      Relay__PublicIp: '50.6.206.195',
      Relay__WireGuardPublicKey: '86eNohurUQ/U1bjfxA+ieQBFhW67qLdQzkq3P3s2eTs=',
      Relay__NodesDomain: 'nodes.ryxnseamxn.com',
      Relay__AgentToken: preserve(),
    },
  });

  return project('serverengine', {
    resources: [db, cache, panelData, panel, zitadelBootstrap, zitadelApi, zitadelLogin, zitadelProxy, app],
  });
});
