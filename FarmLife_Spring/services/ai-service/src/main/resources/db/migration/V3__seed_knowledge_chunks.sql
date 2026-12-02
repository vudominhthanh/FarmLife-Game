-- ============================================================================
-- FarmLife V6.1 · AI RAG Handbook Seed Chunks (Vietnamese FarmLife Guide)
-- ============================================================================

INSERT INTO ai.knowledge_chunks (
    doc_category, ref_code, chunk_index, title, content, metadata, content_hash, token_count, embedding
) VALUES
    ('CROP_GUIDE', 'guide_farming_basics', 0,
     'Hướng dẫn trồng trọt cơ bản tại FarmLife',
     'Để bắt đầu trồng trọt: chọn Cuốc (tool_hoe) để cày ô đất trên nông trại, chọn Hạt giống trên thanh Hotbar để gieo xuống ô đất, dùng Bình tưới (tool_watering_can) tưới nước mỗi ngày giúp cây phát triển đúng hạn, và dùng Liềm (tool_sickle) hoặc nhấn E khi cây chín để thu hoạch.',
     '{"scene":"Home","tags":["farming","seed","water","harvest"]}'::jsonb,
     encode(sha256('guide_farming_basics_v1'::bytea), 'hex'), 95,
     ('[0.05,' || repeat('0.01,', 766) || '0.01]')::vector(768)),

    ('CROP_GUIDE', 'guide_seasons_crops', 0,
     'Mùa vụ và cây trồng phổ biến',
     'Lúa mì (crop_wheat) và Ngô (crop_corn) trồng được cả Xuân, Hạ, Thu. Cà rốt (crop_carrot) thích hợp Xuân và Thu. Cà chua (crop_tomato) và Dâu tây (crop_strawberry) cho thu hoạch lại nhiều lần (regrow) vào mùa Xuân và Hạ. Bí ngô (crop_pumpkin) có giá trị kinh tế cao vào mùa Xuân và Thu.',
     '{"scene":"Home","tags":["season","wheat","carrot","pumpkin","strawberry"]}'::jsonb,
     encode(sha256('guide_seasons_crops_v1'::bytea), 'hex'), 105,
     ('[0.01,0.05,' || repeat('0.01,', 765) || '0.01]')::vector(768)),

    ('CRAFTING_RECIPE', 'guide_windmill', 0,
     'Sử dụng Cối xay gió (Windmill) để chế biến nông sản',
     'Tại Cối xay gió trên nông trại Home, bạn có thể xay 2 Lúa mì (crop_wheat) thành Bột mì (item_flour), 2 Ngô thành Bột ngô (item_cornmeal), hoặc kết hợp Lúa mì + Cà rốt thành Thức ăn gia súc (item_animal_feed). Khi hết thời gian chế biến theo đồng hồ Server, hãy nhấn Thu thập để nhận thành phẩm vào túi đồ.',
     '{"scene":"Home","tags":["windmill","crafting","flour","cornmeal"]}'::jsonb,
     encode(sha256('guide_windmill_v1'::bytea), 'hex'), 110,
     ('[0.01,0.01,0.05,' || repeat('0.01,', 764) || '0.01]')::vector(768)),

    ('MARKET_RULES', 'guide_containers_storage', 0,
     'Phân biệt Rương (Chest), Kho (Storage) và Silo',
     'Rương gỗ (Chest) chứa đa dạng vật phẩm với khung thông tin chi tiết và ảnh mùa hiện tại. Nhà kho (Storage) có sức chứa lớn hơn cho thành phẩm và công cụ. Silo là kho chuyên dụng lưu trữ lượng lớn nông sản thu hoạch và giúp bảo quản nông sản lâu hơn.',
     '{"scene":"Home","tags":["chest","silo","storage","inventory"]}'::jsonb,
     encode(sha256('guide_containers_storage_v1'::bytea), 'hex'), 90,
     ('[0.01,0.01,0.01,0.05,' || repeat('0.01,', 763) || '0.01]')::vector(768)),

    ('MARKET_RULES', 'guide_merchant_villager', 0,
     'Mua bán với Thương nhân và Đơn đặt hàng Dân làng',
     'Thương nhân Lily (NPCMerchant) bán hạt giống và thu mua nông sản với giá biến động theo thị trường AI Q-Learning theo cung cầu. Ngoài ra dân làng (NPCVillager) thỉnh thoảng sẽ ghé thăm với đơn đặt mua nông sản riêng có giá thưởng cao — bạn có thể Chấp nhận bán hoặc Từ chối.',
     '{"scene":"Home","tags":["merchant","villager","trade","q-learning"]}'::jsonb,
     encode(sha256('guide_merchant_villager_v1'::bytea), 'hex'), 95,
     ('[0.01,0.01,0.01,0.01,0.05,' || repeat('0.01,', 762) || '0.01]')::vector(768)),

    ('QUEST_GUIDE', 'guide_quests_energy', 0,
     'Nhiệm vụ AI, Cấp độ và Thể lực (Energy)',
     'Bảng Nhiệm vụ (QuestBar bên trái màn hình) hiển thị nhiệm vụ hàng ngày và nhiệm vụ AI được cá nhân hóa từ Trưởng làng và Thương nhân. Thu hoạch và giao dịch giúp tăng EXP và lên cấp (LevelBar). Mỗi thao tác nông trại tiêu tốn Energy; khi mệt bạn có thể về giường trong nhà để ngủ hồi đầy năng lượng.',
     '{"scene":"Home","tags":["quest","energy","level","exp"]}'::jsonb,
     encode(sha256('guide_quests_energy_v1'::bytea), 'hex'), 100,
     ('[0.01,0.01,0.01,0.01,0.01,0.05,' || repeat('0.01,', 761) || '0.01]')::vector(768))
ON CONFLICT (doc_category, ref_code, chunk_index) DO NOTHING;
