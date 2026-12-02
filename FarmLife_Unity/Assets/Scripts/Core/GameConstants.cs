namespace FarmLife.Core
{
    public static class GameConstants
    {
        // Thời gian: 1 ngày game = 48 phút đời thực (2880 giây)
        public const float REAL_SECONDS_PER_GAME_DAY = 48f * 60f;
        public const int GAME_MINUTES_PER_DAY = 1440;
        public const float REAL_SECONDS_PER_GAME_MINUTE = REAL_SECONDS_PER_GAME_DAY / GAME_MINUTES_PER_DAY;

        public const int GAME_MINUTES_PER_HOUR = 60;
        public const int GAME_HOURS_PER_DAY = 24;
        public const int SLEEP_DURATION_HOURS = 8;
        public const int SLEEP_DURATION_MINUTES = SLEEP_DURATION_HOURS * GAME_MINUTES_PER_HOUR;

        public const int DAYS_PER_SEASON = 28;
        public const int SEASONS_PER_YEAR = 4;

        // Năng lượng
        public const float DEFAULT_MAX_ENERGY = 100f;
        public const float LOW_ENERGY_THRESHOLD = 30f;
        public const long AUTO_RECOVER_OFFLINE_SECONDS = 900; // 15 phút ngoài game -> hồi full 100% Energy
        public const float TILL_ENERGY_COST = 4f;
        public const float WATER_ENERGY_COST = 2f;
        public const float HARVEST_ENERGY_COST = 3f;
        public const float PLANT_ENERGY_COST = 1f;
        public const float CLEAR_WITHERED_ENERGY_COST = 2f;
        public const float PROCESS_MACHINE_ENERGY_COST = 5f;

        // Cấp cứu khi cạn năng lượng
        public const long EMERGENCY_FEE_COINS = 100;
        public const float EMERGENCY_RESTORED_ENERGY_RATIO = 0.5f;

        // Sức chứa mặc định theo thiết kế (người chơi chỉ mang 10 ô Hotbar; kho chính là Chest / Silo / Storage)
        public const int DEFAULT_HOTBAR_SIZE = 10;
        public const int DEFAULT_BACKPACK_SIZE = 10;
        public const int DEFAULT_CHEST_SIZE = 16;
        public const int DEFAULT_SILO_SIZE = 32;
        public const int DEFAULT_STORAGE_SIZE = 24;
        public const int DEFAULT_MACHINE_SLOTS = 3;

        // Thời gian bảo quản nông sản ngoài Silo (phút game; mặc định 3 ngày = 4320 phút)
        public const int DEFAULT_CROP_SPOILAGE_MINUTES = 3 * GAME_MINUTES_PER_DAY;

        // ID Container mặc định
        public const string CONTAINER_BACKPACK = "backpack";
        public const string CONTAINER_HOTBAR = "hotbar";
        public const string CONTAINER_CHEST = "chest_farm";
        public const string CONTAINER_SILO = "silo_farm";
        public const string CONTAINER_STORAGE = "storage_farm";
        public const string CONTAINER_WINDMILL_IN = "windmill_in";
        public const string CONTAINER_WINDMILL_OUT = "windmill_out";
    }
}
