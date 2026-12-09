using FarmLife.Core;
using FarmLife.Inventory;
using UnityEngine;

namespace FarmLife.Farming
{
    public class AnimalTroughInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string animalTypeCode = "chicken";
        [SerializeField] private GameObject feedFill;
        public string InteractionPrompt => "Cầm thức ăn gia súc rồi nhấn [E] để đổ đầy máng";

        public async void Interact(GameObject player)
        {
            var held = InventoryController.Instance != null ? InventoryController.Instance.GetSelectedHotbarItem() : null;
            if (held == null || held.IsEmpty || held.ItemCode != "item_animal_feed")
            {
                GameEvents.TriggerNotification("Máng ăn", "Hãy cầm thức ăn gia súc trên hotbar trước.");
                return;
            }
            var controller = Object.FindAnyObjectByType<AnimalBarnController>(FindObjectsInactive.Include);
            if (controller == null) controller = gameObject.AddComponent<AnimalBarnController>();
            bool ok = await controller.FeedHousingAsync(animalTypeCode);
            if (ok && feedFill != null) feedFill.SetActive(true);
        }
    }
}