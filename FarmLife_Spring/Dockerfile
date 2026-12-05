# syntax=docker/dockerfile:1.7

# ==============================================================================
# Stage 1: Single Monorepo Build & Spring Boot JAR Layer Extraction
# Builds all 10 modules ONCE (shared across all 9 service targets in BuildKit)
# ==============================================================================
FROM maven:3.9.9-eclipse-temurin-21-alpine AS builder
WORKDIR /workspace
ENV MAVEN_OPTS="-Xms128m -Xmx512m -XX:TieredStopAtLevel=1"

COPY . .

RUN --mount=type=cache,target=/root/.m2 \
    mvn -B package -DskipTests -Dmaven.javadoc.skip=true

RUN mkdir -p /extracted && \
    extract_service() { \
      name="$1"; \
      dir="$2"; \
      jar=$(ls "$dir"/target/*.jar | grep -v '\.original$' | head -n 1); \
      java -Djarmode=tools -jar "$jar" extract \
        --application-filename app.jar \
        --destination "/extracted/$name"; \
    } && \
    extract_service "api-gateway" "api-gateway" && \
    extract_service "realtime-service" "realtime-service" && \
    extract_service "identity-service" "services/identity-service" && \
    extract_service "world-service" "services/world-service" && \
    extract_service "economy-service" "services/economy-service" && \
    extract_service "social-quest-service" "services/social-quest-service" && \
    extract_service "media-service" "services/media-service" && \
    extract_service "analytics-service" "services/analytics-service" && \
    extract_service "ai-service" "services/ai-service"

# ==============================================================================
# Stage 2: Shared Lightweight JRE 21 Alpine Runtime Base
# ==============================================================================
FROM eclipse-temurin:21-jre-alpine AS runtime-base
WORKDIR /app

RUN addgroup -S farmlife && adduser -S farmlife -G farmlife

ENV JAVA_BASE_OPTS="-XX:+UseG1GC -XX:ParallelGCThreads=2 -XX:ConcGCThreads=1 -XX:CICompilerCount=2 -XX:ActiveProcessorCount=2 -XX:G1PeriodicGCInterval=30000 -XX:+UseStringDeduplication -XX:ReservedCodeCacheSize=64m -XX:MaxDirectMemorySize=48m -Xss384k -XX:+ExitOnOutOfMemoryError -Djava.security.egd=file:/dev/./urandom -Duser.timezone=UTC" \
    JAVA_OPTS="-Xms48m -Xmx144m -XX:MaxMetaspaceSize=160m"

USER farmlife:farmlife
ENTRYPOINT ["sh", "-c", "exec java $JAVA_BASE_OPTS $JAVA_OPTS -jar app.jar"]

# ==============================================================================
# Stage 3: Per-Service Runtime Targets (copy extracted lib/ + app.jar)
# ==============================================================================
FROM runtime-base AS api-gateway
COPY --from=builder --chown=farmlife:farmlife /extracted/api-gateway/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/api-gateway/app.jar ./app.jar
EXPOSE 8080

FROM runtime-base AS realtime-service
COPY --from=builder --chown=farmlife:farmlife /extracted/realtime-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/realtime-service/app.jar ./app.jar
EXPOSE 8081

FROM runtime-base AS identity-service
COPY --from=builder --chown=farmlife:farmlife /extracted/identity-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/identity-service/app.jar ./app.jar
EXPOSE 8082

FROM runtime-base AS world-service
COPY --from=builder --chown=farmlife:farmlife /extracted/world-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/world-service/app.jar ./app.jar
EXPOSE 8083

FROM runtime-base AS economy-service
COPY --from=builder --chown=farmlife:farmlife /extracted/economy-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/economy-service/app.jar ./app.jar
EXPOSE 8084

FROM runtime-base AS social-quest-service
COPY --from=builder --chown=farmlife:farmlife /extracted/social-quest-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/social-quest-service/app.jar ./app.jar
EXPOSE 8085

FROM runtime-base AS media-service
USER root
# scrimage-webp bundles glibc-linked cwebp/dwebp binaries
RUN apk add --no-cache gcompat libstdc++
USER farmlife:farmlife
COPY --from=builder --chown=farmlife:farmlife /extracted/media-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/media-service/app.jar ./app.jar
EXPOSE 8086

FROM runtime-base AS analytics-service
COPY --from=builder --chown=farmlife:farmlife /extracted/analytics-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/analytics-service/app.jar ./app.jar
EXPOSE 8087

FROM runtime-base AS ai-service
COPY --from=builder --chown=farmlife:farmlife /extracted/ai-service/lib ./lib
COPY --from=builder --chown=farmlife:farmlife /extracted/ai-service/app.jar ./app.jar
EXPOSE 8088
