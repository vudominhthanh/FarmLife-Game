using UnityEngine;
using UnityEngine.Serialization;

namespace FarmLife.Core
{
    [CreateAssetMenu(fileName = "Item_New", menuName = "FarmLife/Core/Item Definition")]
    public class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [FormerlySerializedAs("itemID")]
        [SerializeField] private string itemCode;
        [FormerlySerializedAs("itemName")]
        [SerializeField] private string displayName;
        [TextArea(2, 4)]
        [SerializeField] private string description;
        [SerializeField] private string sourceDescription = "Nông trại";

        [Header("Visuals")]
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject worldPrefab;

        [Header("Classification")]
        [FormerlySerializedAs("itemType")]
        [SerializeField] private ItemType category = ItemType.Material;
        [SerializeField] private ToolType toolType = ToolType.None;

        [Header("Stacking & Container Rules")]
        [SerializeField] private bool isStackable = true;
        [FormerlySerializedAs("maxStackSize")]
        [SerializeField, Min(1)] private int maxStack = 99;
        [FormerlySerializedAs("isAllowedInGranary")]
        [SerializeField] private bool isAllowedInSilo = false;     // Silo: chỉ chứa nông sản thu hoạch
        [FormerlySerializedAs("isAllowedInWarehouse")]
        [SerializeField] private bool isAllowedInStorage = true;   // Storage: chứa cá, vật nuôi, dụng cụ, hạt giống
        [SerializeField] private int spoilageMinutesOutsideSilo = 0; // >0 nếu là nông sản dễ hỏng khi để ngoài Silo

        [Header("Economy")]
        [SerializeField] private long baseBuyPrice = 10;
        [SerializeField] private long baseSellPrice = 5;
        [SerializeField] private int requiredLevelToBuy = 1;

        [Header("Consumable")]
        [SerializeField] private float energyRestore = 0f;

        public string ItemCode => string.IsNullOrEmpty(itemCode) ? name : itemCode;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? ItemCode : displayName;
        public string Description => description;
        public string SourceDescription => sourceDescription;
        public Sprite Icon => icon;
        public GameObject WorldPrefab => worldPrefab;
        public ItemType Category => category;
        public ToolType ToolType => toolType;
        public bool IsStackable => isStackable;
        public int MaxStack => isStackable ? Mathf.Max(1, maxStack) : 1;
        public bool IsAllowedInSilo => isAllowedInSilo || category == ItemType.Crop;
        public bool IsAllowedInStorage => isAllowedInStorage || category == ItemType.Fish || category == ItemType.AnimalProduct || category == ItemType.Tool || category == ItemType.Seed || category == ItemType.Material;
        public int SpoilageMinutesOutsideSilo => spoilageMinutesOutsideSilo > 0
            ? spoilageMinutesOutsideSilo
            : (category == ItemType.Crop ? GameConstants.DEFAULT_CROP_SPOILAGE_MINUTES : 0);
        public long BaseBuyPrice => baseBuyPrice;
        public long BaseSellPrice => baseSellPrice;
        public int RequiredLevelToBuy => requiredLevelToBuy;
        public float EnergyRestore => energyRestore;

        public static ItemDefinition CreateRuntime(string code, string name, ItemType cat, long sellPrice = 10, Sprite sprite = null)
        {
            var def = CreateInstance<ItemDefinition>();
            def.name = code;
            def.itemCode = code;
            def.displayName = string.IsNullOrEmpty(name) ? code : name;
            def.category = cat;
            def.toolType = InferToolType(code, cat);
            def.baseSellPrice = sellPrice;
            def.baseBuyPrice = sellPrice * 2;
            def.icon = sprite;
            def.isAllowedInSilo = cat == ItemType.Crop;
            def.isAllowedInStorage = cat != ItemType.Crop;
            def.isStackable = cat != ItemType.Tool;
            def.maxStack = cat == ItemType.Tool ? 1 : 99;
            return def;
        }

        public static ItemType InferCategoryFromCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return ItemType.Material;
            string low = code.ToLowerInvariant();
            if (low.StartsWith("tool_") || low.Contains("hoe") || low.Contains("watering") || low.Contains("sickle") || low.Contains("scythe"))
                return ItemType.Tool;
            if (low.StartsWith("seed_")) return ItemType.Seed;
            if (low.StartsWith("crop_")) return ItemType.Crop;
            if (low.StartsWith("fish_")) return ItemType.Fish;
            if (low.StartsWith("product_") || low.Contains("egg") || low.Contains("milk")) return ItemType.AnimalProduct;
            if (low.Contains("bread")) return ItemType.Consumable;
            if (low.StartsWith("item_")) return ItemType.Processed;
            return ItemType.Material;
        }

        public static string GetDefaultVietnameseName(string code)
        {
            if (string.IsNullOrEmpty(code)) return string.Empty;
            return code.ToLowerInvariant() switch
            {
                "tool_hoe" => "Cuoc dat",
                "tool_watering_can" => "Binh tuoi nuoc",
                "tool_sickle" => "Liem thu hoach",
                "seed_wheat" => "Hat giong Lua mi",
                "seed_carrot" => "Hat giong Ca rot",
                "seed_corn" => "Hat giong Ngo",
                "seed_tomato" => "Hat giong Ca chua",
                "seed_pumpkin" => "Hat giong Bi ngo",
                "seed_strawberry" => "Hat giong Dau tay",
                "crop_wheat" => "Lua mi vang",
                "crop_carrot" => "Ca rot tuoi",
                "crop_corn" => "Bap ngo ngot",
                "crop_tomato" => "Ca chua chin",
                "crop_pumpkin" => "Bi ngo khong lo",
                "crop_strawberry" => "Dau tay mong",
                "item_flour" => "Bot mi tinh khiet",
                "item_cornmeal" => "Bot ngo min",
                "item_animal_feed" => "Thuc an gia suc",
                "item_pumpkin_bread" => "Banh mi bi ngo",
                "product_egg" => "Trung ga tuoi",
                "product_milk" => "Sua bo tuoi",
                _ => code
            };
        }

        private static ToolType InferToolType(string code, ItemType cat)
        {
            if (cat != ItemType.Tool || string.IsNullOrEmpty(code)) return ToolType.None;
            string low = code.ToLowerInvariant();
            if (low.Contains("hoe")) return ToolType.Hoe;
            if (low.Contains("water")) return ToolType.WateringCan;
            if (low.Contains("sickle") || low.Contains("scythe")) return ToolType.Sickle;
            if (low.Contains("axe")) return ToolType.Axe;
            return ToolType.None;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(itemCode)) itemCode = name.ToLower();
        }
#endif
    }
}
