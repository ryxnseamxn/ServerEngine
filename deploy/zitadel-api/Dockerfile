# ZITADEL API. The image's entrypoint is /app/zitadel; this sets its arguments so the
# Railway service needs no start command. The masterkey comes from ZITADEL_MASTERKEY.
FROM ghcr.io/zitadel/zitadel:v4.20.2
# The image has no shell, and `railway ssh` needs one to read the login client's token
# (deploy/railway.md). Static busybox: `railway ssh --service zitadel-api busybox cat <file>`.
COPY --from=busybox:1.37.0-musl /bin/busybox /bin/busybox
COPY --from=busybox:1.37.0-musl /bin/busybox /bin/sh
# Railway mounts volumes owned by root. First boot writes the login client's token to the
# /zitadel/bootstrap volume, which fails as the image's default non-root user.
USER 0
CMD ["start-from-init", "--masterkeyFromEnv"]
