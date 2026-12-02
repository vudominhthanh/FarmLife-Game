using UnityEngine;

namespace FarmLife.Core
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        void Interact(GameObject player);
    }
}
