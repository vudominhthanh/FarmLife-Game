using FarmLife.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace FarmLife.Farming
{
    /// <summary>
    /// ScriptableObject defining crop growth stages, season suitability, and yields.
    /// Preserves CropData.cs.meta GUID for CarrotCrop.asset compatibility.
    /// </summary>
    [CreateAssetMenu(fileName = "Crop_New", menuName = "FarmLife/Farming/Crop Data")]
    public class CropData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string cropCode;
        [SerializeField] private string displayName;
        [FormerlySerializedAs("seedItem")]
        [SerializeField] private ItemDefinition seedItem;
        [FormerlySerializedAs("harvestItem")]
        [SerializeField] private ItemDefinition harvestItem;
        [SerializeField] private string seedItemCode;
        [SerializeField] private string harvestItemCode;

        [Header("Yield & Rewards")]
        [FormerlySerializedAs("yieldAmount")]
        [SerializeField] private int minYield = 1;
        [SerializeField] private int maxYield = 3;
        [SerializeField] private long harvestXP = 15;

        [Header("Growth Stages")]
        [SerializeField] private float timePerStage = 5f;
        [SerializeField] private int[] stageDurationsInMinutes = new int[] { 60, 120, 180, 180 };

        [Header("Visual Sprites")]
        [FormerlySerializedAs("growthSprites")]
        [SerializeField] private Sprite[] stageSprites;
        [SerializeField] private Sprite readySprite;
        [SerializeField] private Sprite witheredSprite;

        [Header("Seasonal Stage Variants (6-stage clusters)")]
        [SerializeField] private Sprite[] summerStageSprites;
        [SerializeField] private Sprite[] autumnStageSprites;
        [SerializeField] private Sprite[] winterStageSprites;

        [Header("Season & Risk")]
        [SerializeField] private Season[] allowedSeasons = new Season[] { Season.Spring, Season.Summer, Season.Autumn };
        [SerializeField] private bool canGrowInGreenhouse = true;
        [Range(0f, 1f)] [SerializeField] private float dailyWitherRiskWithoutWater = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float stormDamageRisk = 0.15f;

        [Header("Regrowth")]
        [SerializeField] private bool regrowAfterHarvest = false;
        [SerializeField] private int regrowToStage = 2;

        public string CropCode => string.IsNullOrEmpty(cropCode) ? name.ToLower() : cropCode;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? CropCode : displayName;
        public ItemDefinition SeedItem => seedItem;
        public ItemDefinition HarvestItem => harvestItem;
        public string SeedItemCode => !string.IsNullOrEmpty(seedItemCode) ? seedItemCode : (seedItem != null ? seedItem.ItemCode : string.Empty);
        public string HarvestItemCode => !string.IsNullOrEmpty(harvestItemCode) ? harvestItemCode : (harvestItem != null ? harvestItem.ItemCode : string.Empty);
        public int MinYield => Mathf.Max(1, minYield);
        public int MaxYield => Mathf.Max(MinYield, maxYield);
        public long HarvestXP => harvestXP;
        public float TimePerStage => timePerStage;
        public int[] StageDurations => stageDurationsInMinutes;
        public int TotalStages => stageSprites != null && stageSprites.Length > 0 ? stageSprites.Length : (stageDurationsInMinutes != null ? stageDurationsInMinutes.Length : 1);
        public bool CanGrowInGreenhouse => canGrowInGreenhouse;
        public float DailyWitherRiskWithoutWater => dailyWitherRiskWithoutWater;
        public float StormDamageRisk => stormDamageRisk;
        public bool RegrowAfterHarvest => regrowAfterHarvest;
        public int RegrowToStage => regrowToStage;

        public bool IsSeasonSuitable(Season currentSeason)
        {
            if (allowedSeasons == null || allowedSeasons.Length == 0) return true;
            for (int i = 0; i < allowedSeasons.Length; i++)
            {
                if (allowedSeasons[i] == currentSeason) return true;
            }
            return false;
        }

        public Sprite GetSpriteForStage(int stage, bool isReady, bool isWithered)
        {
            return GetSpriteForStage(stage, isReady, isWithered, Season.Spring);
        }

        public Sprite GetSpriteForStage(int stage, bool isReady, bool isWithered, Season season)
        {
            if (isWithered && witheredSprite != null) return witheredSprite;

            Sprite[] activeSprites = GetSpritesForSeason(season);
            if (isReady)
            {
                if (activeSprites != null && activeSprites.Length > 0 && activeSprites != stageSprites)
                    return activeSprites[activeSprites.Length - 1];
                if (readySprite != null) return readySprite;
            }
            if (activeSprites != null && activeSprites.Length > 0)
            {
                int idx = Mathf.Clamp(stage, 0, activeSprites.Length - 1);
                return activeSprites[idx];
            }
            return readySprite != null ? readySprite : witheredSprite;
        }

        private Sprite[] GetSpritesForSeason(Season season)
        {
            switch (season)
            {
                case Season.Summer:
                    if (summerStageSprites != null && summerStageSprites.Length > 0) return summerStageSprites;
                    break;
                case Season.Autumn:
                    if (autumnStageSprites != null && autumnStageSprites.Length > 0) return autumnStageSprites;
                    break;
                case Season.Winter:
                    if (winterStageSprites != null && winterStageSprites.Length > 0) return winterStageSprites;
                    break;
            }
            return stageSprites;
        }

        public static CropData CreateRuntime(string code, string displayName, string seedCode, string harvestCode,
            int[] durations, int minYield = 1, int maxYield = 3, bool regrow = false)
        {
            var d = CreateInstance<CropData>();
            d.name = code;
            d.cropCode = code;
            d.displayName = string.IsNullOrEmpty(displayName) ? code : displayName;
            d.seedItemCode = seedCode;
            d.harvestItemCode = harvestCode;
            d.stageDurationsInMinutes = durations != null && durations.Length > 0 ? durations : new[] { 15, 20, 30 };
            d.minYield = Mathf.Max(1, minYield);
            d.maxYield = Mathf.Max(d.minYield, maxYield);
            d.regrowAfterHarvest = regrow;
            d.canGrowInGreenhouse = true;
            return d;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(cropCode)) cropCode = name.ToLower();
        }
#endif
    }
}
