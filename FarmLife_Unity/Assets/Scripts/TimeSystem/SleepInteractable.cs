using FarmLife.Core;
using UnityEngine;

namespace FarmLife.TimeSystem
{
    public class SleepInteractable : MonoBehaviour, IInteractable
    {
        private EnergyController energyController;

        public string InteractionPrompt => "Nhan [E] de mo Nha Chinh (Nghi ngoi / Luu Game)";

        public void Bind(EnergyController controller)
        {
            energyController = controller;
        }

        public void Interact(GameObject player)
        {
            var ui = Object.FindAnyObjectByType<HouseSleepUI>(FindObjectsInactive.Include);
            if (ui != null)
            {
                ui.Toggle();
            }
            else
            {
                energyController?.PerformNormalSleep();
            }
        }
    }
}
