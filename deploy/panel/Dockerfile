# Pelican panel with our Caddyfile and plugins baked in (Railway can't bind-mount files).
# Built from the repository root.
FROM ghcr.io/pelican/panel:latest
COPY Caddyfile /etc/caddy/Caddyfile
# Sign in with the app's Zitadel account (deploy/panel/plugins/zitadel). No migrations, packages or assets, so
# it needs no install step; Pelican loads it from plugin.json.
COPY --chown=www-data:www-data deploy/panel/plugins/zitadel /var/www/html/plugins/zitadel
