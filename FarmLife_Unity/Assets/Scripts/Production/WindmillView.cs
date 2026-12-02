using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Production
{
    public class WindmillView : MonoBehaviour, IInteractable
    {
        [Header("Blades Visual")]
        [SerializeField] private Transform bladesTransform;
        [SerializeField] private float rotationSpeedIdle = 15f;
        [SerializeField] private float rotationSpeedProcessing = 90f;

        private ProductionController productionController;
        public string InteractionPrompt => "Nhấn [E] để mở Cối Xay Gió";

        public void Bind(ProductionController ctrl) => productionController = ctrl;

        private void Update()
        {
            if (bladesTransform == null) return;
            bool isProcessing = productionController != null && productionController.ActiveJobs.Count > 0;
            float speed = isProcessing ? rotationSpeedProcessing : rotationSpeedIdle;
            bladesTransform.Rotate(0f, 0f, -speed * Time.deltaTime);
        }

        public void Interact(GameObject player)
        {
            var ui = Object.FindAnyObjectByType<ProductionUI>(FindObjectsInactive.Include);
            bool nextOpen = ui == null || !ui.IsOpen;
            GameEvents.TriggerWindowToggled("windmill_window", nextOpen);
        }
    }
}
