-- Run once by the postgres container's docker-entrypoint-initdb.d on first
-- volume creation. ZITADEL keeps its data in its own database, next to the
-- app's `provisioner` database (created via POSTGRES_DB).
CREATE DATABASE zitadel;
