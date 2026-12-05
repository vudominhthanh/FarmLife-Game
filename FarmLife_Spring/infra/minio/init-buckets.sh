#!/bin/sh
set -eu

MINIO_ALIAS="${MINIO_ALIAS:-local}"
MINIO_URL="${MINIO_URL:-http://minio:9000}"

mc alias set "$MINIO_ALIAS" "$MINIO_URL" "$MINIO_ROOT_USER" "$MINIO_ROOT_PASSWORD"

mc mb --ignore-existing "$MINIO_ALIAS/farmlife-catalog"
mc mb --ignore-existing "$MINIO_ALIAS/farmlife-user"
mc mb --ignore-existing "$MINIO_ALIAS/farmlife-temp"

mc version enable "$MINIO_ALIAS/farmlife-user"
mc anonymous set download "$MINIO_ALIAS/farmlife-catalog"

if [ -f /etc/minio/temp-expire-7d.json ]; then
  mc ilm rule import "$MINIO_ALIAS/farmlife-temp" < /etc/minio/temp-expire-7d.json \
    || mc ilm import "$MINIO_ALIAS/farmlife-temp" < /etc/minio/temp-expire-7d.json
fi

if [ -f /etc/minio/user-versions-90d.json ]; then
  mc ilm rule import "$MINIO_ALIAS/farmlife-user" < /etc/minio/user-versions-90d.json \
    || mc ilm import "$MINIO_ALIAS/farmlife-user" < /etc/minio/user-versions-90d.json
fi

echo ">>> MinIO 3 buckets & lifecycle rules initialized!"
