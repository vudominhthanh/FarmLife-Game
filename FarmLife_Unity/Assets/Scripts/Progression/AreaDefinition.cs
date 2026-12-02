using UnityEngine;

namespace FarmLife.Progression
{
    [CreateAssetMenu(fileName = "Area_New", menuName = "FarmLife/World/Area Definition")]
    public class AreaDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string areaId;
        [SerializeField] private string areaName;
        [TextArea(2, 3)]
        [SerializeField] private string description;

        [Header("Unlock Requirements")]
        [SerializeField] private bool unlockedByDefault = false;
        [SerializeField] private int requiredLevel = 1;
        [SerializeField] private long unlockCostCoins = 500;

        public string AreaId => string.IsNullOrEmpty(areaId) ? name : areaId;
        public string AreaName => string.IsNullOrEmpty(areaName) ? AreaId : areaName;
        public string Description => description;
        public bool IsUnlockedByDefault => unlockedByDefault;
        public int RequiredLevel => requiredLevel;
        public long UnlockCostCoins => unlockCostCoins;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(areaId)) areaId = name.ToLower();
        }
#endif
    }
}
