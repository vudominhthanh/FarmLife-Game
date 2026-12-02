using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Containers
{
    /// <summary>
    /// Dedicated component attached directly onto each Container window GameObject
    /// (Chest_UI, Silo, Storage) so each building/container exposes explicit Inspector bindings,
    /// quick deposit/withdraw buttons, and open/hide control.
    /// </summary>
    public class ContainerPanelView : MonoBehaviour
    {
        [SerializeField] private ContainerType containerType = ContainerType.Chest;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text ruleText;
        [SerializeField] private Button depositMatchingButton;
        [SerializeField] private Button takeAllButton;
        [SerializeField] private Button closeButton;

        public ContainerType ContainerType => containerType;

        private void Start()
        {
            WireButtons();
        }

        public void WireButtons()
        {
            if (depositMatchingButton != null)
            {
                depositMatchingButton.onClick.RemoveAllListeners();
                depositMatchingButton.onClick.AddListener(() =>
                {
                    ContainerController.Instance?.DepositMatchingFromBackpack();
                    FindAnyObjectByType<ContainerUI>(FindObjectsInactive.Include)?.RefreshAll();
                });
            }

            if (takeAllButton != null)
            {
                takeAllButton.onClick.RemoveAllListeners();
                takeAllButton.onClick.AddListener(() =>
                {
                    ContainerController.Instance?.TakeAllToBackpack();
                    FindAnyObjectByType<ContainerUI>(FindObjectsInactive.Include)?.RefreshAll();
                });
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            RefreshHeaderLabels();
        }

        public void RefreshHeaderLabels()
        {
            var data = ContainerData.CreatePreset(containerType);
            if (titleText != null) titleText.text = data.Title;
            if (ruleText != null)
            {
                ruleText.text = containerType switch
                {
                    ContainerType.Silo => "Kho Silo: Chi chua nong san (khong bi hong theo thoi gian).",
                    ContainerType.Storage => "Nha Kho Storage: Chua dung cu, hat giong, ca, vat nuoi.",
                    _ => "Ruong Ca Nhan (Chest): Chua moi loai vat pham."
                };
            }
        }

        public void Open()
        {
            ContainerController.Instance?.OpenContainer(ContainerData.CreatePreset(containerType));
        }

        public void Close()
        {
            ContainerController.Instance?.CloseContainer();
        }

        public void Toggle()
        {
            ContainerController.Instance?.ToggleContainer(containerType);
        }
    }
}
