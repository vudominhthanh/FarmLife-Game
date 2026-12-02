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
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                HandlePrimaryAction();
            }
        }

        private void HandlePrimaryAction()
        {
            if (Camera.main == null || farmingController == null || inventoryController == null) return;

            Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D hit = Physics2D.Raycast(mouseWorld, Vector2.zero);
            if (hit.collider == null) return;

            var plot = hit.collider.GetComponent<CropPlot>();
            if (plot == null) return;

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

            farmingController.ExecutePlotAction(plot, heldDef, inventoryController, energyController);
        }
    }
}
