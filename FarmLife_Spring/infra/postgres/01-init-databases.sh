#!/bin/bash
set -euo pipefail

DATABASES=("identity_db" "world_db" "economy_db" "social_quest_db" "analytics_db" "media_db" "ai_db")

for db in "${DATABASES[@]}"; do
  exists=$(psql -tAc "SELECT 1 FROM pg_database WHERE datname='${db}'" --username "$POSTGRES_USER" --dbname postgres)
  if [ "$exists" != "1" ]; then
    echo ">>> Creating database: $db"
    psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres <<-EOSQL
      CREATE DATABASE ${db};
      GRANT ALL PRIVILEGES ON DATABASE ${db} TO ${POSTGRES_USER};
EOSQL
  else
    echo ">>> Database $db already exists, ensuring extensions..."
  fi

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$db" <<-EOSQL
    CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
    CREATE EXTENSION IF NOT EXISTS "pgcrypto";
    CREATE EXTENSION IF NOT EXISTS "citext";
    CREATE EXTENSION IF NOT EXISTS "btree_gist";
EOSQL
done

echo ">>> Enabling pgvector extension on ai_db"
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "ai_db" <<-EOSQL
  CREATE EXTENSION IF NOT EXISTS "vector";
EOSQL

echo ">>> All 7 databases initialized successfully!"
