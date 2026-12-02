using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.TimeSystem
{
    /// <summary>
    /// Confirmation popup for Player_House: Rest/Sleep (+100% Energy, +8h) and Save Game.
    /// Gives Player_House an explicit open/hide UI panel.
    /// </summary>
    public class HouseSleepUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button sleepButton;
        [SerializeField] private Button saveNowButton;
        [SerializeField] private Button closeButton;

        private EnergyController energyController;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(EnergyController ctrl)
        {
            energyController = ctrl;

            if (sleepButton != null)
            {
                sleepButton.onClick.RemoveAllListeners();
                sleepButton.onClick.AddListener(async () =>
                {
                    if (energyController != null && await energyController.PerformNormalSleepAsync())
                    {
                        GameManager.Instance?.SaveLocalSnapshot();
                        Close();
                    }
                    else
                    {
                        RefreshStatus();
                    }
                });
            }
            if (saveNowButton != null)
            {
                saveNowButton.onClick.RemoveAllListeners();
                saveNowButton.onClick.AddListener(() => GameManager.Instance?.SaveLocalSnapshot());
            }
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
            if (id == "house_sleep_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("house_sleep_window", true);
            RefreshStatus();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("house_sleep_window", false);
        }

        private void RefreshStatus()
        {
            string timeStr = TimeController.Instance != null ? $"{TimeController.Instance.GetFormattedTime()} | {TimeController.Instance.GetFormattedDate()}" : "06:00 AM";
            int curE = energyController?.Energy != null ? Mathf.CeilToInt(energyController.Energy.Current) : 100;
            int maxE = energyController?.Energy != null ? Mathf.CeilToInt(energyController.Energy.Max) : 100;
            bool canSleep = energyController != null && energyController.CanSleep;

            if (sleepButton != null)
            {
                sleepButton.interactable = canSleep;
                var lbl = sleepButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = canSleep ? "Ngu (+8 gio)" : "Nang luong cao";
            }

            if (statusText != null)
            {
                string ruleLine = canSleep
                    ? "Nang luong dang thap: Co the ngu (+8 gio, hoi 100% Energy)."
                    : $"Chi duoc ngu khi Nang luong <= {GameConstants.LOW_ENERGY_THRESHOLD:0}%!";
                statusText.text = $"Nha Chinh Nong Trai\nThoi gian: {timeStr}\nNang luong: {curE}/{maxE}\n{ruleLine}";
            }
        }
    }
}
