using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Containers
{
    /// <summary>
    /// World interactable for Chest, Silo, and Storage buildings/objects.
    /// Preserves Chest.cs.meta GUID for Home.unity compatibility.
    /// </summary>
    public class ContainerInteractable : MonoBehaviour, IInteractable
    {
        [Header("Container Configuration")]
        [SerializeField] private ContainerType containerType = ContainerType.Chest;
        [SerializeField] private Animator animator;

        private bool playerInRange = false;
        private bool isOpen = false;

        public string InteractionPrompt => containerType switch
        {
            ContainerType.Silo => "Nhấn [E] để mở Kho Lương (Silo - Bảo quản nông sản)",
            ContainerType.Storage => "Nhấn [E] để mở Nhà Kho (Storage - Cá, Vật nuôi, Dụng cụ, Hạt giống)",
            _ => "Nhấn [E] để mở Rương chứa đồ"
        };

        private void Update()
        {
            if (!playerInRange) return;
            if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Interact(GameObject player)
        {
            if (ContainerController.Instance != null)
            {
                ContainerController.Instance.ToggleContainer(containerType);
                var ui = Object.FindAnyObjectByType<ContainerUI>(FindObjectsInactive.Include);
                isOpen = ui != null && ui.IsOpen;
            }
            else
            {
                isOpen = !isOpen;
                var preset = ContainerData.CreatePreset(containerType);
                if (isOpen) GameEvents.TriggerOpenContainerRequested(preset.ContainerId);
                else GameEvents.TriggerWindowToggled("container_window", false);
            }
            if (animator != null) animator.SetBool("IsOpen", isOpen);
        }

        private void Close()
        {
            isOpen = false;
            if (animator != null) animator.SetBool("IsOpen", false);
            ContainerController.Instance?.CloseContainer();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) playerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                playerInRange = false;
                if (isOpen) Close();
            }
        }
    }
}
