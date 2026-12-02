using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Farming
{
    public class AnimalBarnUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private Transform animalListParent;
        [SerializeField] private GameObject animalCardPrefab;
        [SerializeField] private Button closeButton;

        private AnimalBarnController controller;
        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(AnimalBarnController ctrl)
        {
            controller = ctrl;
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            Close();
        }

        private void OnEnable() => GameEvents.OnWindowToggled += HandleWindowToggled;
        private void OnDisable() => GameEvents.OnWindowToggled -= HandleWindowToggled;

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "animal_barn_window")
            {
                if (open) Open();
                else Close();
            }
        }

        public async void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("animal_barn_window", true);
            if (controller != null) await controller.LoadAnimalsAsync();
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("animal_barn_window", false);
        }

        public void RefreshUI()
        {
            if (controller == null || animalListParent == null) return;
            foreach (Transform child in animalListParent) Destroy(child.gameObject);

            foreach (var animal in controller.Animals)
            {
                GameObject card = animalCardPrefab != null
                    ? Instantiate(animalCardPrefab, animalListParent)
                    : new GameObject($"Animal_{animal.AnimalTypeCode}");
                if (animalCardPrefab == null) card.transform.SetParent(animalListParent, false);

                var txt = card.GetComponentInChildren<TMP_Text>() ?? card.AddComponent<TextMeshProUGUI>();
                txt.text = $"{animal.Name} ({animal.AnimalTypeCode}) | No: {animal.Hunger}% | Vui: {animal.Happiness}%";

                var buttons = card.GetComponentsInChildren<Button>();
                string aId = animal.AnimalId;
                if (buttons.Length >= 1) buttons[0].onClick.AddListener(async () => { await controller.FeedAnimalAsync(aId); RefreshUI(); });
                if (buttons.Length >= 2) buttons[1].onClick.AddListener(async () => { await controller.CollectProductAsync(aId); RefreshUI(); });
            }
        }
    }
}
