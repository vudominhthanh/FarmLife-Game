using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Farming
{
    public class AnimalHouseInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string animalTypeCode = "chicken";
        public string InteractionPrompt => animalTypeCode == "cow" ? "Nh?n [E] ð? mua b?" : "Nh?n [E] ð? mua gà";

        public void Interact(GameObject player)
        {
            var ui = Object.FindAnyObjectByType<AnimalBarnUI>(FindObjectsInactive.Include);
            if (ui == null)
            {
                GameEvents.TriggerNotification("Chãn nuôi", "Chýa có khung mua v?t nuôi, h?y ch?y FarmLife > Setup Animal Housing.");
                return;
            }
            ui.OpenForType(animalTypeCode);
        }
    }
}