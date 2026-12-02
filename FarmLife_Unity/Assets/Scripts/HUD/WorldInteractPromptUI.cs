using FarmLife.Core;
using FarmLife.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.HUD
{
    /// <summary>
    /// Displays an interactive floating banner when the player approaches any building, container, or NPC.
    /// Players can either press [E] or click directly on this banner to open the building's UI.
    /// </summary>
    public class WorldInteractPromptUI : MonoBehaviour
    {
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private Button actionButton;

        private PlayerInteraction playerInteraction;

        public void Bind(PlayerInteraction interaction)
        {
            if (playerInteraction != null) playerInteraction.OnFocusChanged -= HandleFocusChanged;
            playerInteraction = interaction;
            if (playerInteraction != null)
            {
                playerInteraction.OnFocusChanged += HandleFocusChanged;
                HandleFocusChanged(playerInteraction.CurrentInteractable);
            }

            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(() => playerInteraction?.TriggerCurrentInteractable());
            }
        }

        private void Start()
        {
            if (playerInteraction == null)
            {
                var pi = FindAnyObjectByType<PlayerInteraction>();
                if (pi != null) Bind(pi);
                else if (promptRoot != null) promptRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (playerInteraction != null) playerInteraction.OnFocusChanged -= HandleFocusChanged;
        }

        private void HandleFocusChanged(IInteractable target)
        {
            bool hasTarget = target != null;
            if (promptRoot != null) promptRoot.SetActive(hasTarget);
            if (hasTarget && promptText != null)
            {
                promptText.text = $"{target.InteractionPrompt}  (hoac Click)";
            }
        }
    }
}
