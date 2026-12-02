using System.Collections.Generic;
using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Farming
{
    [CreateAssetMenu(fileName = "CropDatabase", menuName = "FarmLife/Farming/Crop Database")]
    public class CropDatabase : ScriptableObject
    {
        [SerializeField] private List<CropData> allCrops = new();

        public IReadOnlyList<CropData> AllCrops => allCrops;

        public CropData GetCropBySeed(ItemDefinition seed)
        {
            if (seed == null) return null;
            for (int i = 0; i < allCrops.Count; i++)
            {
                var c = allCrops[i];
                if (c != null && (c.SeedItem == seed || c.SeedItemCode == seed.ItemCode)) return c;
            }
            return null;
        }

        public CropData GetCropByCode(string cropCode)
        {
            if (string.IsNullOrEmpty(cropCode)) return null;
            for (int i = 0; i < allCrops.Count; i++)
            {
                if (allCrops[i] != null && allCrops[i].CropCode == cropCode) return allCrops[i];
            }
            return null;
        }
    }
}
