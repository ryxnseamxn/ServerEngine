# ZITADEL API. The image's entrypoint is /app/zitadel; this sets its arguments so the
# Railway service needs no start command. The masterkey comes from ZITADEL_MASTERKEY.
FROM ghcr.io/zitadel/zitadel:v4.20.2
CMD ["start-from-init", "--masterkeyFromEnv"]
