# Cẩm Nang Nông Trại FarmLife (RAG Knowledge Base)

## [WORLD_LORE|world_overview_controls|overview,controls,hotbar,time] Tổng quan thế giới FarmLife, thời gian và phím tắt điều khiển
FarmLife là game nông trại 2D Multiplayer lấy bối cảnh thung lũng nông nghiệp yên bình. Mỗi người chơi bắt đầu với một nông trại lưới 20x20 gồm 116 ô đất vườn (44 ô vườn trái và 72 ô vườn phải), Cối xay gió, Rương, Silo và Nhà kho.
Thời gian trong game vận hành theo chuẩn Server: 1 ngày game tương ứng 48 phút đời thực (2.880 giây = 1.440 phút game), mỗi mùa kéo dài 28 ngày theo chu kỳ Xuân (Spring) → Hạ (Summer) → Thu (Autumn) → Đông (Winter). Thời tiết thay đổi theo ngày gồm Nắng, Mưa, Bão hoặc Tuyết.
Điều khiển và phím tắt trên PC:
- Di chuyển: phím `WASD` hoặc các phím mũi tên; giữ `Left Shift` để chạy nhanh (khi kiệt sức 0 Energy tốc độ giảm 50%).
- Thanh Hotbar (10 ô): phím số `1`–`9`, `0` hoặc cuộn chuột để chọn công cụ/hạt giống; ấn `Q` để thả vật phẩm đang chọn.
- Thao tác trên ô đất: nhấn chuột trái vào ô đất trong phạm vi 3.5 ô; tương tác với công trình/NPC bằng phím `E` hoặc click chuột.
- Mở nhanh cửa sổ: `I` (Túi đồ), `C` (Trợ lý AI Guide), `M` (Thương nhân Lily), `V` (Hóa đơn Dân làng), `Esc` (Đóng cửa sổ).

## [CROP_GUIDE|crop_farming_workflow|farming,tools,water,withered] Quy trình trồng trọt, công cụ và chống khô héo cây trồng
Để trồng trọt trên nông trại Home, người chơi thực hiện theo 4 bước chuẩn:
1. Cày đất: chọn Cuốc (`tool_hoe`) trên Hotbar và nhấn vào ô đất trống (tốn 4 Energy).
2. Gieo hạt: chọn Hạt giống (`seed_*`) trên Hotbar và nhấn vào ô đất đã cày (tốn 1 Energy).
3. Tưới nước: chọn Bình tưới nước (`tool_watering_can`) tưới cho ô đất (tốn 2 Energy) để cây phát triển bình thường.
4. Thu hoạch: khi cây đạt giai đoạn chín cuối cùng (`READY`), dùng Liềm (`tool_sickle`, tốn 3 Energy) để thu hoạch vào Túi đồ. Nếu là cây héo, dùng công cụ dọn ô đất (tốn 2 Energy).
Lưu ý bảo vệ cây: thời gian cây lớn và chín được tính theo đồng hồ Server (TIMESTAMPTZ). Nếu người chơi không tưới nước quá 3 ngày thực tế liên tiếp kể từ lúc gieo hoặc lần tưới gần nhất, cây sẽ bị héo (`WITHERED`) và không thể thu hoạch.

## [CROP_GUIDE|crop_vegetables_grains|crop,wheat,carrot,corn,tomato,pumpkin,strawberry] Danh mục 11 loại rau củ, ngũ cốc và cây ăn quả phổ biến
Theo bản mở rộng catalog V3, toàn bộ 37 loại cây trồng và hoa trong FarmLife đều trồng được quanh năm cả 4 mùa (Xuân, Hạ, Thu, Đông). Trong đó 11 loại rau củ và ngũ cốc gồm:
- Lúa mì vàng (`crop_wheat`, hạt `seed_wheat` 10 Coins): 6 giai đoạn, thu 2–3 bó, giá bán gốc 25 Coins. Dùng xay Bột mì hoặc Thức ăn gia súc.
- Cà rốt tươi (`crop_carrot`, hạt `seed_carrot` 15 Coins): 6 giai đoạn, thu 2–3 củ, giá gốc 35 Coins. Dùng chế biến Thức ăn gia súc.
- Củ cải đỏ (`crop_radish`, hạt `seed_radish` 14 Coins): 6 giai đoạn, thu 2–3 củ, giá gốc 32 Coins.
- Khoai tây nâu (`crop_potato`, hạt `seed_potato` 18 Coins): 6 giai đoạn, thu 2–4 củ, giá gốc 42 Coins.
- Bắp ngô ngọt (`crop_corn`, hạt `seed_corn` 20 Coins): thu 2–4 bắp, giá gốc 45 Coins, **tái thu hoạch (regrow) sau 90 giây**. Dùng xay Bột ngô.
- Bắp cải xanh (`crop_cabbage`, hạt `seed_cabbage` 24 Coins): thu 1–3 cây, giá gốc 56 Coins.
- Cà chua chín (`crop_tomato`, hạt `seed_tomato` 25 Coins): thu 2–4 quả, giá gốc 55 Coins, **tái thu hoạch sau 90 giây**.
- Cà tím tươi (`crop_eggplant`, hạt `seed_eggplant` 28 Coins): thu 2–3 quả, giá gốc 65 Coins, **tái thu hoạch sau 100 giây**.
- Bí ngô khổng lồ (`crop_pumpkin`, hạt `seed_pumpkin` 35 Coins): thu 1–2 quả, giá gốc 85 Coins. Dùng làm Bánh mì bí ngô giá trị cao.
- Dưa hấu ngọt (`crop_watermelon`, hạt `seed_watermelon` 45 Coins): bậc RARE, thu 1–2 quả, giá gốc 110 Coins.
- Dâu tây mọng (`crop_strawberry`, hạt `seed_strawberry` 50 Coins): bậc RARE, thu 2–4 quả, giá gốc 120 Coins, **tái thu hoạch sau 120 giây**. Đây là cây sinh lời cao nhất nhóm nông sản.

## [CROP_GUIDE|crop_flowers_catalog|flower,tulip,rose,daisy,lavender,marigold] Danh mục 26 loại hoa trồng trọt và giá trị kinh tế
Ngoài rau củ, nông trại FarmLife có 26 loại hoa (5 giai đoạn sinh trưởng, trồng được cả 4 mùa):
- Nhóm Hoa Tulip (7 màu): Đỏ, Cam, Vàng (hạt 22 Coins, bán gốc 50 Coins), Hồng (60 Coins), Tím (65 Coins), Xanh (RARE, 75 Coins) và Đen (RARE, 90 Coins).
- Nhóm Hoa Hồng (7 màu): Đỏ, Cam, Vàng (hạt 28 Coins, bán gốc 65 Coins), Hồng (70 Coins), Tím (RARE, 85 Coins), Xanh (RARE, 95 Coins) và **Hoa Hồng Đen (`crop_rose_black`) bậc EPIC** (hạt 48 Coins, giá gốc 115 Coins).
- Nhóm Hoa Cúc (8 màu, thu 1–3 bông): Trắng (42 Coins), Đỏ/Cam/Vàng (46 Coins), Hồng (55 Coins), Tím (60 Coins), Xanh (RARE, 70 Coins), Đen (RARE, 85 Coins).
- Nhóm Hoa đặc biệt (RARE/UNCOMMON): Hoa Sao Kem (`crop_starflower_cream`, 82 Coins), Hoa Oải Hương (`crop_lavender`, thu 2–3 bó, 100 Coins), Hoa Mai Vàng (`crop_marigold`, 108 Coins) và Hoa Sao Vàng (`crop_starflower_gold`, 110 Coins).

## [CROP_GUIDE|crop_greenhouse_pots|greenhouse,indoor,pots,season] Hướng dẫn sử dụng Nhà kính (Greenhouse)
Nhà kính (`GeenHouser` / `GreenhouseUI`) cho phép người chơi trồng mọi loại hạt giống trong các chậu cây trong nhà mà không chịu ảnh hưởng của thời tiết khắc nghiệt ngoài trời.
Cách thao tác trong Nhà kính:
- Chọn hạt giống trên Hotbar (hoặc mang sẵn trong Túi đồ) rồi bấm vào Chậu trống để gieo hạt (tốn 1 Energy).
- Bấm vào chậu đang trồng (hoặc bấm nút Tưới tất cả) để tưới nước (tốn 2 Energy). Chậu được tưới nước có tốc độ sinh trưởng nhanh hơn hẳn (tốc độ 1.5x so với 0.7x khi khô).
- Khi chậu báo chín (`CHÍN!`), bấm trực tiếp vào chậu hoặc nút Thu hoạch tất cả để nhận nông sản vào Túi đồ.

## [ANIMAL_CARE|animal_husbandry_care|animal,feed,milk,egg,barn] Chăm sóc vật nuôi và thu hoạch chuồng trại
Người chơi có thể nuôi gia súc, gia cầm trong chuồng trại (`AnimalBarnUI` — Gà cho Trứng gà `product_egg` và Bò cho Sữa bò `product_milk`).
Quy trình chăm nuôi chuẩn:
1. Cho ăn (`Feed Animal`): hệ thống đặt giữ thức ăn từ Túi đồ (như Thức ăn gia súc `item_animal_feed` hoặc Lúa mì) để cho vật nuôi ăn. Sau khi ăn thành công, độ no (`Hunger`) hồi lên 100%, độ vui (`Happiness`) tăng +10 điểm (tối đa 100%) và bắt đầu đếm ngược thời gian tạo sản phẩm tiếp theo.
2. Thu hoạch sản phẩm (`Collect Product`): khi đến thời điểm sẵn sàng theo đồng hồ Server, người chơi thu hoạch được sản phẩm (`product_egg` giá gốc 30 Coins, hồi 10 Energy; `product_milk` giá gốc 45 Coins, hồi 15 Energy) và nhận thêm +15 XP cho mỗi lần thu.

## [CRAFTING_RECIPE|crafting_windmill_recipes|windmill,flour,cornmeal,feed,bread] Công thức chế biến tại Cối xay gió (Windmill)
Cối xay gió (`windmill_basic`) chế biến nông sản thô thành nguyên liệu và thực phẩm giá trị cao. Mỗi lần khởi chạy dây chuyền chế biến tiêu tốn 5 Energy và đếm ngược theo thời gian thực trên Server:
1. Bột mì tinh khiết (`recipe_flour`): cần 2x Lúa mì (`crop_wheat`) → tạo 1x Bột mì (`item_flour`), thời gian 15 giây, yêu cầu Level 1, giá gốc 75 Coins.
2. Bột ngô mịn (`recipe_cornmeal`): cần 2x Bắp ngô (`crop_corn`) → tạo 1x Bột ngô (`item_cornmeal`), thời gian 20 giây, yêu cầu Level 1, giá gốc 110 Coins.
3. Thức ăn gia súc (`recipe_animal_feed`): cần 1x Lúa mì (`crop_wheat`) + 1x Cà rốt (`crop_carrot`) → tạo 2x Thức ăn gia súc (`item_animal_feed`), thời gian 10 giây, yêu cầu Level 1, giá gốc 40 Coins/đơn vị.
4. Bánh mì bí ngô (`recipe_pumpkin_bread`): cần 1x Bí ngô (`crop_pumpkin`) + 1x Bột mì (`item_flour`) → tạo 1x Bánh mì bí ngô (`item_pumpkin_bread`), thời gian 30 giây, yêu cầu **Level 2**, giá gốc 180 Coins và ăn vào hồi 35 Energy.
Khi máy chạy xong (`DONE`), bấm Thu thập (`Collect`) để nhận thành phẩm vào Túi đồ (nếu Túi đầy sẽ chuyển sang Hòm thư).

## [CRAFTING_RECIPE|storage_containers_spoilage|chest,silo,storage,spoilage,mailbox] Phân biệt Rương (Chest), Silo, Nhà kho (Storage), Hỏng đồ và Hòm thư
Hệ thống lưu trữ trong FarmLife chia làm 4 khu vực với sức chứa và công dụng khác nhau:
- Túi đồ & Hotbar (`Backpack` / `Hotbar`): 10 ô mang theo người.
- Rương gỗ (`Chest`): 16 ô, chứa đa dạng vật phẩm thông thường.
- Kho lương (`Silo`): 32 ô, **chuyên dụng bảo quản nông sản thu hoạch (`CROP`) và bảo vệ nông sản không bị hỏng vĩnh viễn**.
- Nhà kho (`Storage`): 24 ô, chứa công cụ, hạt giống, cá, sản phẩm vật nuôi và nguyên liệu chế tạo.
Cơ chế hư hỏng nông sản (Spoilage): nông sản tươi để bên ngoài Silo (trong Túi đồ hoặc Rương thường) sẽ có hạn tươi 3 ngày game (4.320 phút game). Nếu quá hạn mà chưa cất vào Silo, nông sản sẽ bị hỏng mất 50% số lượng và giảm 30 điểm chất lượng.
Hòm thư (`Mailbox`): khi bạn mua đồ, thu hoạch hoặc hủy tin đăng bán mà Túi đồ bị đầy, vật phẩm thừa tự động gửi vào Hòm thư (lưu giữ tối đa 30 ngày) để bạn bấm Nhận về túi sau.

## [WORLD_LORE|energy_sleep_exhaustion|energy,sleep,bed,emergency,level] Hệ thống Thể lực (Energy), Ngủ hồi sức và Cấp cứu khẩn cấp
Mỗi nhân vật có tối đa 100 Energy. Các hành động nông trại tiêu tốn Energy như sau: cày đất (-4), thu hoạch (-3), tưới nước (-2), dọn cây héo (-2), gieo hạt (-1), vận hành Cối xay gió (-5).
Có 3 cách hồi phục Energy:
1. Ngủ tại giường trong Nhà chính (`Sleep`): chỉ mở khóa khi Energy hiện tại xuống mức thấp (`<= 30%`). Ngủ kéo dài 8 giờ game và hồi đầy 100% Energy.
2. Nghỉ ngơi ngoài game (Offline Auto-Recover): khi bạn thoát game hoặc không thao tác liên tục từ 15 phút (900 giây) trở lên, Server tự động hồi đầy 100% Energy khi đăng nhập lại.
3. Ăn thực phẩm: sử dụng Bánh mì bí ngô (+35 Energy), Sữa bò (+15 Energy) hoặc Trứng gà (+10 Energy).
Phạt kiệt sức (Emergency Exhaustion): nếu Energy cạn về 0 và bạn cố thao tác nông trại, nhân vật sẽ ngất xỉu, bị đưa về giường nhà chính, **bị phạt 100 Coins phí cấp cứu** và chỉ hồi lại 50% Energy.

## [MARKET_RULES|market_npc_visitor_schedule|merchant,villager,lily,elder,schedule,order] Lịch ghé thăm Thương nhân Lily và Hóa đơn Dân làng (Elder)
Trên bản đồ nông trại có hệ thống NPC ghé thăm theo đồng hồ chuẩn UTC mỗi khung 30 phút:
- Cứ mỗi 30 phút UTC có 50% xác suất xuất hiện 1 NPC khách thăm đứng gần nhà chính trong thời gian ngẫu nhiên từ 5 đến 10 phút rồi rời đi.
- **Thương Nhân Lily (`MERCHANT`):** mang theo 5–7 loại hạt giống và 3–5 loại nông sản/vật phẩm xoay vòng theo khung giờ. Giá bán hạt giống bằng giá thị trường (`current_price`), còn nông sản/hàng hóa Lily bán ra có giá bằng `1.25x` giá thị trường. Lily cũng thu mua nông sản bạn bán với giá `current_price` (riêng hạt giống bán lại bằng 50% giá thị trường).
- **Trưởng Làng Elder (`VILLAGER`):** mang theo 1–5 dòng hóa đơn thu mua nông sản, thực phẩm hoặc nguyên liệu cho dân làng với **giá thưởng cao bằng `1.25x` giá thị trường hiện tại**. Bạn có thể giao từng dòng đơn lẻ hoặc giao gộp cả hóa đơn (`Bundle`) để nhận thưởng Coins nhanh chóng.

## [MARKET_RULES|market_qlearning_board|market,q-learning,price,candle,tax,escrow] Chợ giao dịch người chơi và Cơ chế định giá AI Q-Learning
Ngoài giao dịch với NPC, người chơi có thể mua bán với nhau trên Bảng Chợ (`MarketBoard`) với 2 tính năng chính:
- **Giá thị trường động AI Q-Learning:** cứ mỗi 15 phút (900 giây), hệ thống Q-Learning trong `economy-service` tính chỉ số mất cân bằng cung–cầu `imbalance = (demand - supply) / (demand + supply + 1)`, cập nhật giá mới cho từng mặt hàng trong biên độ `[min_price, max_price]` và ghi thành biểu đồ nến giá OHLCV để người chơi theo dõi xu hướng tăng/giảm (`HOT`, `UP`, `STABLE`).
- **Đăng bán & Mua lại trên Chợ:** tin đăng bán có hiệu lực 48 giờ; vật phẩm đăng bán được khóa an toàn vào kho tạm giữ (Escrow). Nếu hết hạn 48 giờ hoặc bạn hủy bán, hàng tồn tự động trả về Túi đồ hoặc Hòm thư. Khi giao dịch giữa người chơi thành công, hệ thống thu **thuế sàn 5%** trên doanh thu của người bán.

## [NPC_BIO|npc_profiles_memory|npc,lily,gorn,elder,thomas,affection,relationship] Danh sách các NPC chính, tính cách và hệ thống trí nhớ
Thung lũng FarmLife có 3 nhân vật NPC AI chủ chốt với tính cách, lịch trình FSM (`IDLE`, `WORKING`, `TRADING`, `SLEEPING`) và trí nhớ riêng với từng người chơi:
1. **Lily (`npc_merchant_lily`):** Chủ cửa hàng hạt giống 28 tuổi ở quảng trường (`town_square`). Tính cách thân thiện, hay cười, thích thương lượng nhẹ nhàng. Rất thích Hạt giống Bí ngô (`seed_pumpkin`) và Hạt giống Dâu tây (`seed_strawberry`), không thích cây bị héo (`crop_withered`).
2. **Gorn (`npc_blacksmith_gorn`):** Thợ rèn 45 tuổi làm việc tại xưởng rèn (`smithy`). Trầm tính, nói ít, chuyên bàn về dụng cụ và chế tạo, không thích chuyện xã giao. Thích quặng sắt (`material_iron_ore`) và công thức Cuốc vàng (`recipe_tool_hoe_gold`), ghét bánh ngọt (`food_cake`).
3. **Elder Thomas (`npc_mayor_elder`):** Thị trưởng / Trưởng làng 65 tuổi tại tòa thị chính (`town_hall`). Nghiêm trang, quan tâm đến sự phát triển nông trại, an sinh cộng đồng và điều phối hóa đơn thu mua cho dân làng.
Mỗi lần trò chuyện với NPC sẽ cộng thêm điểm thân thiết (`affection_score`, tối đa 1000) và nâng cấp quan hệ theo 4 bậc: Người lạ (`STRANGER`, 0–49) → Người quen (`ACQUAINTANCE`, 50–199) → Bạn bè (`FRIEND`, 200–499) → Bạn thân (`CLOSE_FRIEND`, 500+).

## [QUEST_GUIDE|quests_static_and_ai|quest,ai,daily,story,reward,xp] Hệ thống Nhiệm vụ tĩnh, Nhiệm vụ AI và Thăng cấp
Bảng Nhiệm vụ (`QuestBar` bên trái màn hình) tổng hợp cả nhiệm vụ cố định và nhiệm vụ AI cá nhân hóa:
- **Nhiệm vụ khởi đầu & hàng ngày tĩnh:** gồm `QUEST_DAILY_HARVEST_1` (thu hoạch 3 nông sản nhận 120 Coins, 50 XP, 3 Hạt Cà rốt), `QUEST_DAILY_TRADE_1` (hoàn thành 1 giao dịch nhận 150 Coins, 60 XP, 5 Hạt Lúa mì) và `QUEST_STORY_FARMER_1` (thu hoạch 10 nông sản nhận 350 Coins, 150 XP, 2 Hạt Dâu tây).
- **Nhiệm vụ AI cá nhân hóa:** được `ai-service` sinh dựa trên cấp độ và phong cách chơi (`casual`, `hardcore`, `trader`, `social`, `collector`) dưới sự kiểm soát giới hạn phần thưởng (Guardrail) và đồng bộ tiến độ tự động qua sự kiện Kafka khi bạn thu hoạch hoặc giao dịch.
Hoàn thành nhiệm vụ giúp nhận Coins, EXP để tăng cấp độ (`LevelBar`) và mở khóa các công thức/khu vực mới trên nông trại.

## [WORLD_LORE|social_friends_guild_coop|social,friend,gift,guild,chat,coop] Tính năng Cộng đồng: Kết bạn, Tặng quà, Bang hội và Co-op
Trong bảng Cộng đồng (`SocialHub`), người chơi có thể tương tác Multiplayer gồm 4 mục:
- **Bạn bè (`Friends`):** gửi lời mời kết bạn theo ID người chơi và chấp nhận yêu cầu kết bạn.
- **Hộp quà (`Gifts`):** nhận quà vật phẩm do bạn bè gửi kèm lời nhắn và bấm Nhận quà vào Túi đồ.
- **Bang hội (`Guild`):** tạo bang hội mới hoặc tham gia bang hội hiện có (sức chứa mặc định tối đa 50 thành viên/bang) với các vai trò Leader, Officer, Member.
- **Chat Thế giới (`World Chat`):** trò chuyện thời gian thực với toàn máy chủ và nhận thông báo tin đồn biến động giá thị trường (`[MARKET RUMOR]`).
Ngoài ra, chủ nông trại có thể phân quyền Co-op (`co_owner`, `helper`, `visitor`) cho người chơi khác phụ giúp tưới nước, thu hoạch hoặc xây dựng.
