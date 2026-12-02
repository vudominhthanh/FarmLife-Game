namespace FarmLife.Core
{
    public enum Season
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3
    }

    public enum WeatherType
    {
        Sunny = 0,
        Rainy = 1,
        Stormy = 2,
        Snow = 3
    }

    public enum ItemType
    {
        Material = 0,
        Seed = 1,
        Crop = 2,
        Tool = 3,
        Processed = 4,
        Consumable = 5,
        Fish = 6,
        AnimalProduct = 7,
        Quest = 8,
        Decor = 9
    }

    public enum ToolType
    {
        None = 0,
        Hoe = 1,         // Cuốc đất
        WateringCan = 2, // Bình tưới
        Sickle = 3,      // Liềm gặt
        Axe = 4,         // Rìu
        Pickaxe = 5,     // Cuốc đá
        FishingRod = 6   // Cần câu
    }

    public enum SoilState
    {
        Empty = 0,
        Tilled = 1,
        Watered = 2,
        Growing = 3,
        Ready = 4,
        Withered = 5
    }

    public enum ContainerType
    {
        Backpack = 0,
        Hotbar = 1,
        Chest = 2,
        Silo = 3,          // Chỉ chứa nông sản thu hoạch (chống hỏng)
        Storage = 4,       // Nhà kho chứa cá, vật nuôi, dụng cụ, hạt giống
        MachineInput = 5,
        MachineOutput = 6
    }

    public enum QuestType
    {
        Tutorial = 0,
        Farming = 1,
        Processing = 2,
        Delivery = 3,
        Exploration = 4,
        Building = 5,
        Daily = 6,
        AiDynamic = 7
    }
}
