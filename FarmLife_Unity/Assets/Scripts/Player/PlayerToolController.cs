using FarmLife.Core;
using FarmLife.Farming;
using FarmLife.Inventory;
using FarmLife.Items;
using FarmLife.TimeSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLife.Player
{
    /// <summary>
    /// Handles active hotbar tool / seed actions on CropPlot targets.
    /// </summary>
    public class PlayerToolController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject defaultDropPrefab;
        [SerializeField] private float interactionRange = 3.5f;

        private FarmingController farmingController;
        private InventoryController inventoryController;
        private EnergyController energyController;

        public void Bind(FarmingController fCtrl, InventoryController iCtrl, EnergyController eCtrl)
        {
            farmingController = fCtrl;
            inventoryController = iCtrl;
            energyController = eCtrl;
        }

        private void Update()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

            if (Input.GetKeyDown(KeyCode.Q))
            {
                ItemInteraction.DropSelectedFromHotbar(transform, inventoryController, defaultDropPrefab);
            }

            if (Input.GetMouseButtonDown(0))
            {
                //if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                //HandlePrimaryAction();
                bool paused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                Debug.Log($"[ToolClick] paused={paused} reasons={PauseManager.Instance?.DebugReasons} overUi={overUi} farming={(farmingController != null)} inventory={(inventoryController != null)}");
                if (paused || overUi) return;
                HandlePrimaryAction();
            }
        }

        private void HandlePrimaryAction()
        {
            if (Camera.main == null || farmingController == null || inventoryController == null) return;

            Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Collider2D[] hits = Physics2D.OverlapPointAll(mouseWorld);
            CropPlot plot = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].TryGetComponent<CropPlot>(out var candidate))
                {
                    plot = candidate;
                    break;
                }
            }
            if (plot == null)
            {
                Debug.Log("[ToolClick] không trúng CropPlot nào");
                return;
            }

            if (Vector2.Distance(transform.position, plot.transform.position) > interactionRange)
            {
                GameEvents.TriggerNotification("Quá xa", "Hãy tiến lại gần hơn để thao tác với ô đất!");
                return;
            }

            if (energyController != null && energyController.Energy != null && energyController.Energy.IsExhausted)
            {
                energyController.TriggerEmergencyExhaustion(transform, Vector3.zero);
                return;
            }

            var heldStack = inventoryController.GetSelectedHotbarItem();
            ItemDefinition heldDef = heldStack != null && !heldStack.IsEmpty ? heldStack.Definition : null;

            Debug.Log($"[ToolClick] plot={plot.name} soil={plot.PlotState?.SoilState} unlocked={plot.PlotState?.IsUnlocked} crop={plot.PlotState?.Crop?.CropCode} held={heldDef?.ItemCode} tool={heldDef?.ToolType}");//?

            farmingController.ExecutePlotAction(plot, heldDef, inventoryController, energyController);
        }
    }
}
