# 🌾 FarmLife — 2D Multiplayer Farming Game & Microservices Platform

**FarmLife** là dự án game nông trại 2D Multiplayer kết hợp hệ thống **Microservices hướng sự kiện (Event-Driven)**, **AI Agent / RAG (`pgvector`)**, **Định giá thị trường động bằng Q-Learning**, và **WebSocket STOMP thời gian thực**.

Dự án được tổ chức dưới dạng monorepo gồm:
- **`FarmLife_Spring/`**: Hệ thống Backend 10 modules (Java 21, Spring Boot, Spring Cloud Gateway, Spring AI, Kafka, Redis, PostgreSQL 16 + `pgvector`, MinIO).
- **`FarmLife_Unity/`**: Game Client 2D phát triển trên Unity 6 (`6000.6.5f1`, Universal Render Pipeline).
- **`docs/` & `AGENTS.md`**: Đặc tả kiến trúc sự kiện Kafka, mẫu SQL chống xung đột, đặc tả AI RAG/Q-Learning và hợp đồng giao tiếp Unity Client.

---

## ✨ Tính năng nổi bật

### 🎮 Gameplay 2D Nông trại & Sinh tồn (`FarmLife_Unity`)
- **Canh tác & Thời gian chuẩn Server:** Nông trại lưới `20x20` gồm `116` ô đất ngoài trời cùng **Nhà kính (Greenhouse)** trồng quanh năm không phụ thuộc thời tiết. Đồng hồ thế giới vận hành theo chuẩn Server (`48` phút thực = `1` ngày game, `4` mùa × `28` ngày, thời tiết Nắng / Mưa / Bão / Tuyết). Cây trồng tự héo (`WITHERED`) nếu không tưới quá `3` ngày thực tế.
- **37 loại cây trồng & hoa:** Gồm 11 loại rau củ/ngũ cốc (Lúa mì, Cà rốt, Củ cải, Khoai tây, Ngô, Cải, Cà chua, Cà tím, Bí ngô, Dưa hấu, Dâu tây — một số cây hỗ trợ tái thu hoạch) và 26 loại hoa nhiều màu sắc/độ hiếm.
- **Chăn nuôi & Chế biến:** Nuôi gà/bò trong chuồng trại (`AnimalBarnUI`) để thu hoạch trứng/sữa; chế biến nguyên liệu và thực phẩm tại Cối xay gió (`windmill_basic`).
- **Quản lý Kho phân tầng & Hư hỏng nông sản:** Hotbar/Backpack (`10` ô), Rương (`Chest`), Nhà kho (`Storage`), Kho lương chuyên dụng (`Silo` bảo quản nông sản không bị hỏng) và Hòm thư (`Mailbox`).
- **Thể lực (Energy) & Chế độ Offline:** Tiêu hao Energy khi làm vườn/chế biến; hồi phục bằng ngủ, ăn thực phẩm hoặc tự hồi sau 15 phút nghỉ offline; hỗ trợ chuyển sang **Offline Guest Mode** (`SaveService`) khi mất kết nối Backend.

### 📈 Kinh tế & Thị trường Động Q-Learning (`economy-service`)
- **Định giá động Q-Learning:** `QLearningPricingScheduler` chạy định kỳ mỗi 15 phút tính tỷ lệ mất cân bằng cung–cầu, cập nhật Q-Table, kẹp giá trong `[min_price, max_price]`, ghi nến giá **OHLCV** (`price_candles`) và phát sự kiện biến động giá thời gian thực.
- **Chợ P2P & Escrow:** Đăng tin bán hàng có tạm giữ vật phẩm an toàn (`escrow_records`), tự động hoàn trả hàng hết hạn về Mailbox và thu thuế sàn giao dịch.
- **Thương nhân & Dân làng:** Thương nhân lưu động **Lily** xoay vòng danh mục hàng theo khung giờ và **Hóa đơn Dân làng (Elder)** thưởng hệ số `1.25x` giá thị trường.

### 🤖 AI Agent, RAG & Nhiệm vụ Cá nhân hóa (`ai-service`)
- **Trợ lý Cẩm nang RAG (`pgvector` + Ollama):** Nạp tài liệu `farmlife-knowledge-base.md` thành vector embedding `768` chiều trên PostgreSQL `pgvector` (chỉ mục HNSW, `COSINE_DISTANCE`), có cơ chế fallback tìm kiếm từ khóa khi Ollama không khả dụng.
- **NPC AI với FSM & Trí nhớ:** 3 NPC (`npc_merchant_lily`, `npc_blacksmith_gorn`, `npc_mayor_elder`) có lịch trình trạng thái (`IDLE`, `WORKING`, `TRADING`, `SLEEPING`), lưu trí nhớ hội thoại và điểm thân thiết riêng với từng người chơi (`STRANGER` → `ACQUAINTANCE` → `FRIEND` → `CLOSE_FRIEND`).
- **Sinh nhiệm vụ AI & Guardrail Clamping:** Tạo trước bộ nhiệm vụ theo cấp độ và phong cách chơi (`pregenerated_quests`) ở background; mọi số lượng mục tiêu và phần thưởng từ LLM đều được ép trần an toàn (`Math.clamp`) theo `quest_generation_rules`.

### 🌐 Multiplayer, Cộng đồng, Media & Analytics
- **Realtime WebSocket STOMP (`realtime-service` + Redis Pub/Sub):** Đẩy cập nhật túi đồ, nông trại, giá thị trường và tin nhắn chat theo thời gian thực qua `/ws-farmlife`.
- **Xã hội & Nhiệm vụ (`social-quest-service`):** Nhiệm vụ tĩnh/AI, thành tựu, kết bạn, tặng quà, bang hội, World/Guild chat (bảng `chat_messages` phân vùng theo tháng), phân quyền nông trại Co-op.
- **Media Pipeline (`media-service` + MinIO):** Cấp Pre-signed URL upload qua 3 buckets (`farmlife-catalog`, `farmlife-user`, `farmlife-temp`), kiểm tra chữ ký MIME bằng Apache Tika và chuyển đổi ảnh WebP bằng Scrimage.
- **Analytics & A/B Testing (`analytics-service`):** Nhận sự kiện theo lô từ Kafka & REST vào bảng phân vùng `events`, tổng hợp KPI ngày và phân luồng thử nghiệm A/B (`ab_experiments`).

---

## 🏛️ Kiến trúc Tổng thể

```mermaid
flowchart TB
    Client["Unity 2D Client (FarmLife_Unity)"]

    Gateway["API Gateway (:8080)<br/>JWT Auth & Routing"]
    Realtime["Realtime Service (:8081)<br/>WebSocket STOMP"]

    Identity["identity-service (:8082)"]
    World["world-service (:8083)"]
    Economy["economy-service (:8084)"]
    Social["social-quest-service (:8085)"]
    Media["media-service (:8086)"]
    Analytics["analytics-service (:8087)"]
    AI["ai-service (:8088)"]

    PG["PostgreSQL 16 + pgvector (:5432)<br/>7 Databases / 79 Base Tables"]
    Redis["Redis 7.2 (:6379)<br/>Pub/Sub & Cache"]
    Kafka["Apache Kafka 3.8 KRaft (:9092)<br/>Event Bus (6 Partitions/Topic)"]
    MinIO["MinIO Object Storage (:9000/:9001)"]
    Ollama["Ollama LLM & Embedding (:11434)"]

    Client -->|HTTP REST| Gateway
    Client -->|STOMP WebSocket| Gateway
    Gateway -->|/ws-farmlife| Realtime
    Gateway --> Identity
    Gateway --> World
    Gateway --> Economy
    Gateway --> Social
    Gateway --> Media
    Gateway --> Analytics
    Gateway --> AI

    Realtime <--> Redis
    Realtime <-- Kafka
    Identity & World & Economy & Social & Media & Analytics & AI <--> PG
    Identity & World & Economy & Social & Media & Analytics & AI <--> Kafka
    Media <--> MinIO
    AI <--> Ollama
```

---

## 📂 Cấu trúc Thư mục Monorepo

```text
FarmLifeWorkspace/
├── AGENTS.md                           # Quy chuẩn kiến trúc & lập trình Backend
├── README.md                           # Tài liệu tổng quan dự án
├── .gitignore                          # Quy tắc loại trừ Unity & Java/Maven
├── docs/                               # Tài liệu đặc tả kỹ thuật
│   ├── 01-ARCHITECTURE-AND-EVENTS.md   # Hợp đồng sự kiện Kafka & EventEnvelope
│   ├── 02-SQL-CONCURRENCY-PATTERNS.md  # Các mẫu SQL CTE chống xung đột
│   ├── 03-AI-RAG-QLEARNING-SPEC.md     # Đặc tả RAG pgvector & Q-Learning
│   └── 04-UNITY-CLIENT-CONTRACT.md     # Quy chuẩn REST/WS cho Unity Client
├── FarmLife_Spring/                    # Backend Java 21 / Spring Boot Multi-module
│   ├── pom.xml                         # Parent POM (10 modules)
│   ├── Dockerfile                      # Multi-stage BuildKit trích xuất layer cho 9 services
│   ├── docker-compose.yml              # Khởi chạy gộp hạ tầng + toàn bộ services
│   ├── docker-compose.infra.yml        # PostgreSQL, Redis, Kafka, MinIO, Prometheus
│   ├── docker-compose.services.yml     # 9 microservices runtime containers
│   ├── Makefile                        # Phím tắt thao tác Docker Compose
│   ├── .env                            # Biến môi trường cục bộ (bị ignore trên Git)
│   ├── commonlib/                      # Thư viện dùng chung (.jar)
│   ├── api-gateway/                    # Spring Cloud Gateway (:8080)
│   ├── realtime-service/               # WebSocket STOMP & Redis Pub/Sub (:8081)
│   ├── infra/                          # Scripts khởi tạo DB, Kafka topics, MinIO, Cron, Prometheus
│   └── services/
│       ├── identity-service/           # (:8082)
│       ├── world-service/              # (:8083)
│       ├── economy-service/            # (:8084)
│       ├── social-quest-service/       # (:8085)
│       ├── media-service/              # (:8086)
│       ├── analytics-service/          # (:8087)
│       └── ai-service/                 # (:8088)
└── FarmLife_Unity/                     # Game Client Unity 6 (6000.6.5f1)
    ├── Assets/
    │   ├── Scenes/                     # Login.unity, Home.unity, Farm.unity, Lake.unity
    │   └── Scripts/                    # Core (Network/STOMP), Farming, Inventory, Trading, AI, Social...
    ├── Packages/                       # manifest.json & packages-lock.json
    └── ProjectSettings/                # Cấu hình Project & Build Settings
```

---

## 🧩 Bản đồ 10 Module Backend & Cơ sở dữ liệu

| # | Module | Port | Database / Schema | Số bảng gốc | Trách nhiệm chính |
|---|--------|------|-------------------|-------------|-------------------|
| 1 | `commonlib` | — | — | — | `EventEnvelope`, `KafkaTopics`, `IdempotencyAspect`, `Outbox`/`Inbox` helpers, `GlobalExceptionHandler`, `JwtUtils` |
| 2 | `api-gateway` | `8080` | Redis | — | Định tuyến WebFlux tới `/api/v1/**`, `/bootstrap`, `/ws-farmlife/**`; xác thực JWT và gắn header `X-Player-Id` |
| 3 | `realtime-service` | `8081` | Redis | — | Máy chủ WebSocket STOMP (`/ws-farmlife`), đồng bộ đa instance qua Redis Pub/Sub |
| 4 | `identity-service` | `8082` | `identity_db` / `identity` | 14 | Đăng ký/Đăng nhập/Refresh JWT, hồ sơ, thể lực (Energy), thiết bị, tùy chỉnh nhân vật, phong cách chơi |
| 5 | `world-service` | `8083` | `world_db` / `world` | 15 | Nông trại, ô đất, cây trồng, vật nuôi, máy chế biến, vật thể đặt trên map, phân quyền Co-op, đồng bộ replay |
| 6 | `economy-service` | `8084` | `economy_db` / `economy` | 17 | Túi đồ multi-slot, ví tiền, đặt chỗ/tạm giữ (Reservation & Escrow), chợ P2P, nến giá OHLCV, Q-Learning, Mailbox |
| 7 | `social-quest-service` | `8085` | `social_quest_db` / `social_quest` | 12 | Nhiệm vụ tĩnh & động, thành tựu, bạn bè, bang hội, tặng quà, chat thời gian thực |
| 8 | `media-service` | `8086` | `media_db` / `media` | 7 | Quản lý asset trên MinIO, Pre-signed URL upload, kiểm tra file (Apache Tika), nén WebP (Scrimage) |
| 9 | `analytics-service` | `8087` | `analytics_db` / `analytics` | 5 | Thu thập event theo lô, tổng hợp KPI người chơi hàng ngày, cấu hình & phân luồng A/B Testing |
| 10 | `ai-service` | `8088` | `ai_db` / `ai` | 9 | RAG cẩm nang (`pgvector`), NPC FSM & trí nhớ, sinh nhiệm vụ cá nhân hóa có Guardrail, tin đồn thị trường |

> **Tổng cộng:** **7 Databases PostgreSQL 16 độc lập** với **79 bảng gốc** (quản lý phiên bản bằng Flyway; Hibernate cấu hình `ddl-auto: validate` và `open-in-view: false`).

---

## 🛠️ Tech Stack

### Backend & Hạ tầng (`FarmLife_Spring`)
- **Ngôn ngữ & Runtime:** Java 21 (Virtual Threads enabled, Java Records)
- **Framework:** Spring Boot `4.1.2`, Spring Cloud `2025.1.4`, Spring AI `2.0.2`
- **Database & Mapping:** PostgreSQL 16 (`pgvector/pgvector:pg16`), Flyway, Hypersistence Utils `3.16.0` (JSONB & PostgreSQL Arrays), MapStruct `1.6.2`
- **Messaging & Cache:** Apache Kafka `3.8.0` (KRaft mode, 6 partitions/topic), Redis `7.2`
- **Storage & Media:** MinIO (AWS SDK S3 `2.28.11`), Apache Tika `2.9.2`, Scrimage `4.2.0` (`scrimage-core`, `scrimage-webp`)
- **AI / LLM:** Ollama (`spring-ai-starter-model-ollama` + `spring-ai-starter-vector-store-pgvector`, mặc định `qwen2.5:1.5b` cho chat và `qwen3-embedding:0.6b` 768 chiều)
- **Bảo mật & Giám sát:** JJWT `0.12.6`, Spring Boot Actuator + Micrometer Prometheus

### Game Client (`FarmLife_Unity`)
- **Unity Editor:** `6000.6.5f1` (Unity 6)
- **Rendering & 2D:** Universal Render Pipeline (`17.6.0`), 2D Tilemap / Extras, 2D Animation, 2D SpriteShape, 2D Aseprite & PSD Importer
- **Input & UI:** Input System (`1.20.0`), Unity UI (`ugui 2.6.0`), TextMesh Pro
- **Networking:** `ApiClient` (wraps `UnityWebRequest` kèm JWT Bearer & `Idempotency-Key`), `StompClient` (native `ClientWebSocket` STOMP 1.2)

---

## ⚙️ Các Pattern Kỹ thuật Cốt lõi

1. **Transactional Outbox & Inbox Idempotency:** Mọi thay đổi trạng thái phát sự kiện Kafka đều được ghi vào `{schema}.outbox_events` trong cùng transaction DB với nghiệp vụ chính rồi mới được Outbox Relay đẩy lên Kafka. Phía Consumer kiểm tra khóa chính phức hợp `(event_id, consumer_group)` trong `{schema}.processed_events` trước khi xử lý.
2. **API Idempotency (`Idempotency-Key`):** Các API ghi trạng thái được bảo vệ bởi annotation `@Idempotent` (`IdempotencyAspect`), yêu cầu header `Idempotency-Key: <UUIDv4>` để chống xử lý trùng lặp khi client retry.
3. **Chống xung đột Túi đồ & Khóa lạc quan:** Các entity có `version` sử dụng `@Version`; thao tác cộng/trừ vật phẩm trên nhiều ô túi đồ sử dụng Native SQL CTE với `FOR UPDATE` theo đúng mẫu trong [docs/02-SQL-CONCURRENCY-PATTERNS.md](docs/02-SQL-CONCURRENCY-PATTERNS.md).
4. **Chuẩn hóa Event Bus:** `infra/kafka/init-topics.sh` khởi tạo sẵn 14 topics (bao gồm 12 topics hợp đồng trong `KafkaTopics.java` như `farmlife.identity.player-created.v1`, `farmlife.world.crop-harvested.v1`, `farmlife.economy.market-price-tick.v1`, `farmlife.ai.quest-assigned.v1`, v.v.).

---

## 🚀 Hướng dẫn Cài đặt & Khởi chạy

### 1. Yêu cầu môi trường
- **Docker** & **Docker Compose** (v2 hỗ trợ `include` trong `docker-compose.yml`)
- **JDK 21** (chỉ cần nếu muốn build/chạy trực tiếp bằng Maven bên ngoài Docker)
- **Ollama** (tùy chọn — dùng cho tính năng AI Guide RAG, NPC dialogue & AI Quest)
- **Unity Hub & Unity Editor `6000.6.5f1`** (để mở và chạy game client)

### 2. Cấu hình biến môi trường Backend
Tạo hoặc kiểm tra file `FarmLife_Spring/.env` trước khi chạy Docker Compose (file `.env` không được commit lên Git):

```env
# PostgreSQL
POSTGRES_USER=farmlife
POSTGRES_PASSWORD=farmlife_secret

# MinIO Object Storage
MINIO_ROOT_USER=minioadmin
MINIO_ROOT_PASSWORD=minioadmin
MINIO_PUBLIC_ENDPOINT=http://localhost:9000

# Security / JWT (tối thiểu 256-bit / 32 ký tự)
JWT_SECRET=FarmLifeSuperSecretKeyForJwtSigningMustBeAtLeast256BitsLong2026!
JWT_EXPIRATION_MS=86400000

# AI Service (Ollama trên máy host)
OLLAMA_BASE_URL=http://host.docker.internal:11434
AI_CHAT_MODEL=qwen2.5:1.5b
AI_EMBEDDING_MODEL=qwen3-embedding:0.6b
GEMINI_API_KEY=

# Tinh chỉnh hiệu năng (tùy chọn)
HIKARI_MAX_POOL_SIZE=6
HIKARI_MIN_IDLE=1
OUTBOX_POLL_MS=1500
LOG_LEVEL=INFO
```

### 3. Chuẩn bị AI Model với Ollama (Tùy chọn)
Nếu muốn sử dụng đầy đủ tính năng chat NPC, hỏi đáp cẩm nang RAG và sinh nhiệm vụ AI, hãy cài [Ollama](https://ollama.com/) trên máy host và tải sẵn 2 model mặc định:

```bash
ollama pull qwen2.5:1.5b
ollama pull qwen3-embedding:0.6b
```

> Lưu ý: Nếu Ollama chưa chạy, `ai-service` vẫn khởi động bình thường và tự động chuyển sang chế độ tìm kiếm từ khóa dự phòng cho phần hỏi đáp cẩm nang.

### 4. Khởi chạy Backend (`FarmLife_Spring`)

Di chuyển vào thư mục backend:

```bash
cd FarmLife_Spring
```

#### Cách A: Chạy toàn bộ Hạ tầng + 9 Microservices bằng Docker Compose
```bash
# Hoặc dùng Makefile: make up
docker compose up -d --build
```

Kiểm tra trạng thái và log của các container:
```bash
docker compose ps -a
docker compose logs -f --tail=100
```

Nếu muốn bật thêm **Prometheus** để thu thập metrics (`/actuator/prometheus`):
```bash
docker compose -f docker-compose.infra.yml --profile observability up -d
```

#### Cách B: Chỉ chạy Hạ tầng bằng Docker, chạy Java Services bằng IDE / Maven (Local Dev)
Phù hợp khi phát triển và debug từng microservice trên IntelliJ IDEA / VS Code:

```bash
# 1. Khởi chạy Postgres, Redis, Kafka (+ init topics), MinIO (+ init buckets)
docker compose -f docker-compose.infra.yml up -d

# 2. Build toàn bộ 10 module (từ FarmLife_Spring)
./mvnw clean install -DskipTests      # Linux / macOS
.\mvnw.cmd clean install -DskipTests  # Windows PowerShell

# 3. Chạy từng service mong muốn (ví dụ identity-service)
.\mvnw.cmd -pl services/identity-service spring-boot:run
```

> Lưu ý: Các tác vụ dọn dẹp DB định kỳ (giải phóng reservation quá hạn, hoàn trả listing chợ hết hạn về Mailbox, đánh dấu cây khô sau 3 ngày không tưới, dọn `idempotency_keys`) được lưu trong `FarmLife_Spring/infra/cron/all-jobs.sql`.

### 5. Mở và chạy Unity Client (`FarmLife_Unity`)
1. Mở **Unity Hub** → **Add project from disk** → chọn thư mục `FarmLife_Unity`.
2. Chọn đúng phiên bản Unity Editor **`6000.6.5f1`** để mở dự án (Unity sẽ tự tái tạo thư mục `Library/` ở lần mở đầu tiên).
3. Trong Build Settings, các scene hoạt động gồm `Assets/Scenes/Login.unity` và `Assets/Scenes/Home.unity` (bộ scene đầy đủ trong `Assets/Scenes/` còn có `Farm.unity` và `Lake.unity`).
4. Mặc định client kết nối tới API Gateway tại:
   - REST API: `http://localhost:8080`
   - WebSocket STOMP: `ws://localhost:8080/ws-farmlife`
5. Nhấn **Play** từ scene `Login.unity` để đăng nhập / đăng ký tài khoản hoặc thử nghiệm chế độ Offline Guest Mode.

#### Phím tắt điều khiển trong game
| Phím | Chức năng |
|------|-----------|
| `WASD` / Phím mũi tên | Di chuyển nhân vật |
| `Left Shift` | Chạy nhanh |
| `1` – `9`, `0` / Cuộn chuột | Chọn ô trên Hotbar |
| Chuột trái | Tác động lên ô đất / công trình trong phạm vi |
| `E` | Tương tác với công trình / NPC |
| `Q` | Thả vật phẩm đang chọn |
| `I` | Mở / đóng Túi đồ |
| `C` | Mở Trợ lý AI Guide |
| `M` | Mở cửa sổ Thương nhân Lily |
| `V` | Mở Hóa đơn Dân làng |
| `Esc` | Đóng cửa sổ hiện tại |

---

## 🔌 Bảng tổng hợp Cổng (Ports)

| Thành phần | Cổng mặc định | Ghi chú |
|------------|---------------|---------|
| API Gateway | `8080` | Cổng vào duy nhất cho REST & WebSocket (`/ws-farmlife`) |
| Realtime Service | `8081` | WebSocket STOMP server nội bộ |
| Identity Service | `8082` | Auth, Profile, Energy |
| World Service | `8083` | Farm, Plots, Animals, Crafting |
| Economy Service | `8084` | Inventory, Wallet, Market, Q-Learning |
| Social & Quest Service | `8085` | Quests, Friends, Guilds, Chat, Gifts |
| Media Service | `8086` | Asset metadata & MinIO Pre-signed URLs |
| Analytics Service | `8087` | Events & A/B Testing |
| AI Service | `8088` | RAG Guide, NPC Agent, AI Quests |
| PostgreSQL 16 (`pgvector`) | `5432` | Chứa 7 DBs độc lập |
| Redis 7.2 | `6379` | Cache & Pub/Sub |
| Apache Kafka 3.8 | `9092` | External listener (`29092` cho internal Docker) |
| MinIO API / Console | `9000` / `9001` | Object Storage & Web Console |
| Prometheus | `9090` | Chỉ bật khi dùng `--profile observability` |

---

## 📚 Tài liệu Tham khảo Nội bộ

- [AGENTS.md](AGENTS.md) — Kiến trúc hệ thống, 10 luật bất biến và quy chuẩn viết code Java/Spring Boot.
- [docs/01-ARCHITECTURE-AND-EVENTS.md](docs/01-ARCHITECTURE-AND-EVENTS.md) — Đặc tả kiến trúc liên service và khung bản tin Kafka (`EventEnvelope`).
- [docs/02-SQL-CONCURRENCY-PATTERNS.md](docs/02-SQL-CONCURRENCY-PATTERNS.md) — Các mẫu truy vấn Native SQL chống xung đột tồn kho & cron jobs.
- [docs/03-AI-RAG-QLEARNING-SPEC.md](docs/03-AI-RAG-QLEARNING-SPEC.md) — Đặc tả thuật toán Q-Learning, RAG `pgvector` và Guardrail Clamping.
- [docs/04-UNITY-CLIENT-CONTRACT.md](docs/04-UNITY-CLIENT-CONTRACT.md) — Hợp đồng giao tiếp HTTP Headers, RFC 7807 `ProblemDetail` và WebSocket với Unity Client.
