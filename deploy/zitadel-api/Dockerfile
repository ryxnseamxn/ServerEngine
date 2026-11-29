# ZITADEL API. The image's entrypoint is /app/zitadel; this sets its arguments so the
# Railway service needs no start command. The masterkey comes from ZITADEL_MASTERKEY.
FROM ghcr.io/zitadel/zitadel:v4.20.2
# Railway mounts volumes owned by root. First boot writes the login client's token to the
# /zitadel/bootstrap volume, which fails as the image's default non-root user.
USER 0
CMD ["start-from-init", "--masterkeyFromEnv"]
