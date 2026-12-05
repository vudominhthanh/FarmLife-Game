.PHONY: infra-up infra-down services-build services-up services-down up down restart ps logs stats

infra-up:
	docker compose -f docker-compose.infra.yml up -d

infra-down:
	docker compose -f docker-compose.infra.yml down

services-build:
	docker compose -f docker-compose.services.yml build

services-up:
	docker compose -f docker-compose.services.yml up -d --build

services-down:
	docker compose -f docker-compose.services.yml down

up:
	docker compose up -d --build

down:
	docker compose down

ps:
	docker compose ps -a

logs:
	docker compose logs -f --tail=100

stats:
	docker stats --no-stream --format "table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}\t{{.MemPerc}}"
