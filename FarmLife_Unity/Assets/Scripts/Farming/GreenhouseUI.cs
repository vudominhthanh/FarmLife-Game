using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.Inventory;
using FarmLife.TimeSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Farming
{
    /// <summary>
    /// UI controller attached to GeenHouser in Home.unity.
    /// Lets players grow crops in indoor greenhouse pots regardless of outside season.
    /// </summary>
    public class GreenhouseUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button waterAllButton;
        [SerializeField] private Button harvestAllButton;

        [Header("Greenhouse Pots (Uses Pot, Pot (1) inside GeenHouser)")]
        [SerializeField] private List<Button> potButtons = new();
        [SerializeField] private List<TMP_Text> potLabels = new();

        private class GreenhousePotState
        {
            public string CropCode;
            public string DisplayName;
            public int Stage;
            public int MaxStage = 3;
            public bool IsWatered;
            public float ProgressSec;
            public float TotalGrowSec = 15f;
            public bool IsReady => !string.IsNullOrEmpty(CropCode) && ProgressSec >= TotalGrowSec;
        }

        private readonly List<GreenhousePotState> pots = new();
        private InventoryController inventoryController;
        private FarmingController farmingController;
        private EnergyController energyController;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(InventoryController invCtrl, FarmingController farmCtrl, EnergyController energyCtrl)
        {
            inventoryController = invCtrl;
            farmingController = farmCtrl;
            energyController = energyCtrl;

            while (pots.Count < Mathf.Max(2, potButtons.Count))
            {
                pots.Add(new GreenhousePotState());
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (waterAllButton != null)
            {
                waterAllButton.onClick.RemoveAllListeners();
                waterAllButton.onClick.AddListener(WaterAllPots);
            }
            if (harvestAllButton != null)
            {
                harvestAllButton.onClick.RemoveAllListeners();
                harvestAllButton.onClick.AddListener(HarvestAllPots);
            }

            for (int i = 0; i < potButtons.Count; i++)
            {
                if (potButtons[i] == null) continue;
                int capturedIdx = i;
                potButtons[i].onClick.RemoveAllListeners();
                potButtons[i].onClick.AddListener(() => OnClickPot(capturedIdx));
            }

            Close();
        }

        private void OnEnable() => GameEvents.OnWindowToggled += HandleWindowToggled;
        private void OnDisable() => GameEvents.OnWindowToggled -= HandleWindowToggled;

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "greenhouse_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void TickGrowth(float deltaTime)
        {
            bool anyChanged = false;
            for (int i = 0; i < pots.Count; i++)
            {
                var p = pots[i];
                if (!string.IsNullOrEmpty(p.CropCode) && !p.IsReady)
                {
                    float speed = p.IsWatered ? 1.5f : 0.7f;
                    p.ProgressSec = Mathf.Min(p.TotalGrowSec, p.ProgressSec + deltaTime * speed);
                    int nextStage = Mathf.Min(p.MaxStage, Mathf.FloorToInt((p.ProgressSec / p.TotalGrowSec) * p.MaxStage));
                    if (nextStage != p.Stage || p.IsReady)
                    {
                        p.Stage = nextStage;
                        anyChanged = true;
                    }
                }
            }

            if (IsOpen && (anyChanged || Time.frameCount % 15 == 0)) RefreshUI();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("greenhouse_window", true);
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("greenhouse_window", false);
        }

        private void OnClickPot(int index)
        {
            if (index < 0 || index >= pots.Count) return;
            var pot = pots[index];

            if (pot.IsReady)
            {
                HarvestPot(index);
                return;
            }

            if (!string.IsNullOrEmpty(pot.CropCode))
            {
                pot.IsWatered = true;
                energyController?.TrySpend(GameConstants.WATER_ENERGY_COST);
                RefreshUI();
                return;
            }

            // Plant currently selected seed from hotbar, or first available seed in Backpack
            FarmItemStack seedStack = inventoryController?.GetSelectedHotbarItem();
            if (seedStack == null || seedStack.IsEmpty || seedStack.Definition == null || seedStack.Definition.Category != ItemType.Seed)
            {
                seedStack = FindFirstSeedInBackpack();
            }

            if (seedStack == null || seedStack.IsEmpty)
            {
                GameEvents.TriggerNotification("Nha Kinh", "Hay chon hoac mang theo hat giong trong Tui do de trong vao chau!");
                return;
            }

            var cropDef = farmingController != null ? farmingController.FindCropBySeed(seedStack.Definition) : null;
            string cropCode = cropDef != null ? cropDef.CropCode : seedStack.ItemCode.Replace("seed_", "crop_");
            string cropName = cropDef != null ? cropDef.DisplayName : seedStack.Definition.DisplayName;

            if (inventoryController?.Backpack != null)
            {
                inventoryController.Backpack.RemoveItem(seedStack.ItemCode, 1);
                inventoryController.Backpack.NotifyChanged();
                GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            }

            energyController?.TrySpend(GameConstants.PLANT_ENERGY_COST);
            pot.CropCode = cropCode;
            pot.DisplayName = cropName;
            pot.Stage = 0;
            pot.IsWatered = true;
            pot.ProgressSec = 0f;
            pot.TotalGrowSec = 12f;

            GameEvents.TriggerNotification("Nha Kinh", $"Da gieo {cropName} vao Chau {index + 1} (Tang truong quanh nam).");
            RefreshUI();
        }

        private FarmItemStack FindFirstSeedInBackpack()
        {
            var bp = inventoryController?.Backpack;
            if (bp == null) return null;
            for (int i = 0; i < bp.Capacity; i++)
            {
                var st = bp.GetSlot(i);
                if (st != null && !st.IsEmpty && st.Definition != null && st.Definition.Category == ItemType.Seed)
                    return st;
            }
            return null;
        }

        private void WaterAllPots()
        {
            for (int i = 0; i < pots.Count; i++)
            {
                if (!string.IsNullOrEmpty(pots[i].CropCode)) pots[i].IsWatered = true;
            }
            RefreshUI();
        }

        private void HarvestAllPots()
        {
            for (int i = 0; i < pots.Count; i++)
            {
                if (pots[i].IsReady) HarvestPot(i);
            }
            RefreshUI();
        }

        private void HarvestPot(int index)
        {
            var pot = pots[index];
            if (!pot.IsReady) return;

            var cropDef = farmingController != null ? farmingController.GetCropData(pot.CropCode) : null;
            string harvestItem = cropDef != null && !string.IsNullOrEmpty(cropDef.HarvestItemCode)
                ? cropDef.HarvestItemCode
                : pot.CropCode;
            int qty = cropDef != null ? Random.Range(cropDef.MinYield, cropDef.MaxYield + 1) : 2;

            inventoryController?.AddItemToBackpack(harvestItem, qty, out _);
            GameEvents.TriggerCropHarvested($"greenhouse_pot_{index + 1}", harvestItem, qty, true);
            GameEvents.TriggerNotification("Thu hoach Nha Kinh", $"+{qty}x {ItemDefinition.GetDefaultVietnameseName(harvestItem)}!");

            pot.CropCode = null;
            pot.DisplayName = null;
            pot.ProgressSec = 0f;
            pot.Stage = 0;
            pot.IsWatered = false;
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (statusText != null)
            {
                statusText.text = "Nha Kinh (Greenhouse): Trong moi loai cay bat ke mua! Bam vao Chau de Gieo / Tuoi / Thu hoach.";
            }

            for (int i = 0; i < potLabels.Count && i < pots.Count; i++)
            {
                if (potLabels[i] == null) continue;
                var p = pots[i];
                if (string.IsNullOrEmpty(p.CropCode))
                {
                    potLabels[i].text = $"Chau {i + 1}\n(Trong)\n[Bam de gieo]";
                }
                else if (p.IsReady)
                {
                    potLabels[i].text = $"{p.DisplayName}\n[CHIN!]\n[Thu hoach]";
                }
                else
                {
                    int pct = Mathf.RoundToInt((p.ProgressSec / p.TotalGrowSec) * 100f);
                    potLabels[i].text = $"{p.DisplayName}\n{pct}% {(p.IsWatered ? "(Da tuoi)" : "(Kho)")}";
                }
            }
        }
    }
}
