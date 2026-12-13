using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;
using System.Linq;

namespace FarmLife.Progression
{
    /// <summary>
    /// Manages player XP, level progression, and backend profile sync (/api/v1/players/{id}/profile).
    /// </summary>
    public class PlayerLevelController : MonoBehaviour
    {
        public PlayerProfile Profile { get; private set; } = new();
        public Wallet Wallet { get; private set; } = new();

        public void Bind(PlayerProfile profile, Wallet wallet)
        {
            Profile = profile ?? new PlayerProfile();
            Wallet = wallet ?? new Wallet();
        }

        public async Task<bool> LoadFromBackendAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode) return false;

            var profileTask = ApiClient.Instance.GetAsync<PlayerProfileResponse>(ApiEndpoints.PlayerProfile(AuthManager.PlayerId));
            var walletTask = ApiClient.Instance.GetAsync<WalletBalanceResponse>(ApiEndpoints.WalletMe);
            var customTask = ApiClient.Instance.GetAsync<CustomizationResponse>(ApiEndpoints.PlayerCustomizations(AuthManager.PlayerId));

            await Task.WhenAll(profileTask, walletTask, customTask);

            bool profileLoaded = false;
            if (profileTask.Result.IsSuccess && profileTask.Result.Data != null)
            {
                var p = profileTask.Result.Data;
                string avt = customTask.Result.IsSuccess && customTask.Result.Data != null
                    ? customTask.Result.Data.AvatarCode
                    : Profile.AvatarCode;
                Profile.SyncFromBackend(p.PlayerId, p.DisplayName, p.Level, p.Xp, p.TitleCode, avt);
                profileLoaded = true;
            }

            if (walletTask.Result.IsSuccess && walletTask.Result.Data != null)
            {
                var w = walletTask.Result.Data;
                Wallet.SyncFromBackend(w.Gold, w.Gems);
            }

            return profileLoaded;
        }

        public async void AddXp(long amount)
        {
            if (amount <= 0) return;

            bool leveledUp = Profile.Progression.AddXP(amount);
            if (leveledUp)
            {
                GameEvents.TriggerNotification("CHÚC MỪNG LÊN CẤP!", $"Bạn đã đạt Cấp độ {Profile.Progression.Level}!");
            }

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null)
            {
                var res = await ApiClient.Instance.PostAsync<object, PlayerProfileResponse>(
                    ApiEndpoints.PlayerAddXp(AuthManager.PlayerId, amount), null);

                if (res.IsSuccess && res.Data != null)
                {
                    Profile.SyncFromBackend(res.Data.PlayerId, res.Data.DisplayName, res.Data.Level, res.Data.Xp, res.Data.TitleCode, Profile.AvatarCode);
                }
            }
        }

        public async Task RefreshWalletAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;
            var res = await ApiClient.Instance.GetAsync<WalletBalanceResponse>(ApiEndpoints.WalletMe);
            if (res.IsSuccess && res.Data != null)
            {
                Wallet.SyncFromBackend(res.Data.Gold, res.Data.Gems);
            }
        }
    }
}
