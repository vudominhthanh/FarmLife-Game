using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Farming
{
    /// <summary>
    /// World trigger attached to 'greenhouse' in Home.unity.
    /// Opening it toggles the GeenHouser UI panel cleanly.
    /// </summary>
    public class GreenhouseInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "Nhan [E] de mo Nha Kinh (Greenhouse - Trong moi mua)";

        public void Interact(GameObject player)
        {
            var ui = Object.FindAnyObjectByType<GreenhouseUI>(FindObjectsInactive.Include);
            if (ui != null)
            {
                ui.Toggle();
            }
            else
            {
                GameEvents.TriggerWindowToggled("greenhouse_window", true);
            }
        }
    }
}
