using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

namespace FarmLife.Farming
{
    public class AnimalBarnUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private Transform animalListParent;
        [SerializeField] private GameObject animalCardPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text buyInfoText;
        [SerializeField] private Button buyButton;

        private AnimalBarnController controller;
        private string selectedTypeCode = "chicken";
        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(AnimalBarnController ctrl)
        {
            controller = ctrl;
            WireButtons();
            Close();
        }

        private void Awake()
        {
            if (controller == null) controller = GetComponent<AnimalBarnController>() ?? gameObject.AddComponent<AnimalBarnController>();
            WireButtons();
        }

        private void WireButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (buyButton != null)
            {
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(async () =>
                {
                    buyButton.interactable = false;
                    await controller.BuyAnimalAsync(selectedTypeCode);
                    buyButton.interactable = true;
                    RefreshUI();
                });
            }
        }

        public void OpenForType(string animalTypeCode)
        {
            selectedTypeCode = animalTypeCode;
            Open();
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
            if (controller == null) controller = GetComponent<AnimalBarnController>() ?? gameObject.AddComponent<AnimalBarnController>();
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("animal_barn_window", true);
            RefreshUI();
            await controller.LoadAnimalsAsync();
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("animal_barn_window", false);
        }

        public void RefreshUI()
        {
            bool isCow = selectedTypeCode == "cow";
            int price = isCow ? 500 : 100;
            int capacity = isCow ? 4 : 6;
            var animals = controller != null
                ? controller.Animals.Where(a => a.AnimalTypeCode == selectedTypeCode).ToList()
                : new System.Collections.Generic.List<FarmLife.Core.Network.AnimalResponse>();

            if (titleText != null) titleText.text = isCow ? "Chuồng bò" : "Chuồng gà";
            if (buyInfoText != null) buyInfoText.text = $"{(isCow ? "Bò" : "Gà")} - {price} vàng - {animals.Count}/{capacity} con";
            if (buyButton != null) buyButton.interactable = animals.Count < capacity;
            if (animalListParent == null) return;
            foreach (Transform child in animalListParent) Destroy(child.gameObject);

            foreach (var animal in animals)
            {
                GameObject card = animalCardPrefab != null
                    ? Instantiate(animalCardPrefab, animalListParent)
                    : new GameObject($"Animal_{animal.AnimalTypeCode}", typeof(RectTransform), typeof(TextMeshProUGUI));
                if (animalCardPrefab == null) card.transform.SetParent(animalListParent, false);
                var txt = card.GetComponentInChildren<TMP_Text>() ?? card.AddComponent<TextMeshProUGUI>();
                txt.text = $"{animal.Name} | No: {animal.Hunger}% | Vui: {animal.Happiness}%";
                var buttons = card.GetComponentsInChildren<Button>();
                string aId = animal.AnimalId;
                if (buttons.Length >= 1) buttons[0].onClick.AddListener(async () => { await controller.FeedAnimalAsync(aId); RefreshUI(); });
                if (buttons.Length >= 2) buttons[1].onClick.AddListener(async () => { await controller.CollectProductAsync(aId); RefreshUI(); });
            }
        }
    }
}
