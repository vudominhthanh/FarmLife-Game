#!/bin/bash
set -euo pipefail

BOOTSTRAP="${KAFKA_BOOTSTRAP_SERVER:-kafka:29092}"
PARTITIONS="${KAFKA_DEFAULT_PARTITIONS:-6}"

TOPICS=(
  "farmlife.identity.player-created.v1"
  "farmlife.identity.playstyle-updated.v1"
  "farmlife.world.crop-harvested.v1"
  "farmlife.world.item-reserve-requested.v1"
  "farmlife.world.item-granted.v1"
  "farmlife.economy.reservation-resolved.v1"
  "farmlife.economy.inventory-updated.v1"
  "farmlife.economy.trade-completed.v1"
  "farmlife.economy.market-price-tick.v1"
  "farmlife.media.asset-ready.v1"
  "farmlife.social.quest-completed.v1"
  "farmlife.ai.quest-assigned.v1"
  "farmlife.ai.npc-state-changed.v1"
  "farmlife.ai.market-rumor-published.v1"
)

for topic in "${TOPICS[@]}"; do
  /opt/kafka/bin/kafka-topics.sh --bootstrap-server "$BOOTSTRAP" \
    --create --if-not-exists --topic "$topic" \
    --partitions "$PARTITIONS" --replication-factor 1
done

echo ">>> All ${#TOPICS[@]} Kafka topics ensured successfully!"
