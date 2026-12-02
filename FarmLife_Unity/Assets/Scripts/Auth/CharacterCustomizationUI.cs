using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Auth
{
    /// <summary>
    /// Character customization panel (/api/v1/players/{id}/customizations).
    /// </summary>
    public class CharacterCustomizationUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;

        [Header("Inputs / Dropdowns")]
        [SerializeField] private TMP_Dropdown avatarDropdown;
        [SerializeField] private TMP_Dropdown frameDropdown;
        [SerializeField] private TMP_Dropdown themeDropdown;
        [SerializeField] private TMP_Dropdown paletteDropdown;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button closeButton;

        private readonly string[] avatarCodes = { "avatar_default_01", "avatar_farmer_m", "avatar_farmer_f", "avatar_straw_hat" };
        private readonly string[] frameCodes = { "frame_wood_basic", "frame_gold_harvest", "frame_spring_flower" };
        private readonly string[] themeCodes = { "theme_spring_meadow", "theme_cozy_autumn", "theme_winter_frost" };
        private readonly string[] palettes = { "cozy_warm", "pastel_mint", "dark_forest" };

        private void Start()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            if (saveButton != null) saveButton.onClick.AddListener(OnClickSave);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnEnable() => GameEvents.OnWindowToggled += HandleWindowToggled;
        private void OnDisable() => GameEvents.OnWindowToggled -= HandleWindowToggled;

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "customization_window")
            {
                if (open) Open();
                else Close();
            }
        }

        public async void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("customization_window", true);
            await LoadCurrentAsync();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("customization_window", false);
        }

        private async Task LoadCurrentAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;
            var res = await ApiClient.Instance.GetAsync<CustomizationResponse>(ApiEndpoints.PlayerCustomizations(AuthManager.PlayerId));
            if (res.IsSuccess && res.Data != null)
            {
                SelectDropdown(avatarDropdown, avatarCodes, res.Data.AvatarCode);
                SelectDropdown(frameDropdown, frameCodes, res.Data.FrameCode);
                SelectDropdown(themeDropdown, themeCodes, res.Data.FarmThemeCode);
                SelectDropdown(paletteDropdown, palettes, res.Data.UiPalette);
            }
        }

        private async void OnClickSave()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null)
            {
                GameEvents.TriggerNotification("Ngoại hình", "Đã lưu tùy chỉnh cục bộ.");
                Close();
                return;
            }

            var req = new UpdateCustomizationRequest
            {
                AvatarCode = GetDropdownValue(avatarDropdown, avatarCodes, "avatar_default_01"),
                FrameCode = GetDropdownValue(frameDropdown, frameCodes, "frame_wood_basic"),
                FarmThemeCode = GetDropdownValue(themeDropdown, themeCodes, "theme_spring_meadow"),
                UiPalette = GetDropdownValue(paletteDropdown, palettes, "cozy_warm")
            };

            var res = await ApiClient.Instance.PutAsync<UpdateCustomizationRequest, CustomizationResponse>(
                ApiEndpoints.PlayerCustomizations(AuthManager.PlayerId), req);

            if (res.IsSuccess)
            {
                GameEvents.TriggerNotification("Ngoại hình", "Đã cập nhật ngoại hình nhân vật!");
                Close();
            }
            else
            {
                GameEvents.TriggerNotification("Lỗi cập nhật", res.FriendlyErrorMessage);
            }
        }

        private void SelectDropdown(TMP_Dropdown dd, string[] values, string current)
        {
            if (dd == null || string.IsNullOrEmpty(current)) return;
            int idx = System.Array.IndexOf(values, current);
            if (idx >= 0) dd.value = idx;
        }

        private string GetDropdownValue(TMP_Dropdown dd, string[] values, string fallback)
        {
            if (dd == null || dd.value < 0 || dd.value >= values.Length) return fallback;
            return values[dd.value];
        }
    }
}
