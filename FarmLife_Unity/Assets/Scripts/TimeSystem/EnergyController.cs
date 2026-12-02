using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Progression;
using UnityEngine;

namespace FarmLife.TimeSystem
{
    public class EnergyController : MonoBehaviour
    {
        private PlayerEnergy energy;
        private Wallet wallet;
        private TimeController timeController;

        public PlayerEnergy Energy => energy;
        public bool CanSleep => energy != null && energy.Current <= GameConstants.LOW_ENERGY_THRESHOLD;

        public void Bind(PlayerEnergy e, Wallet w, TimeController timeCtrl)
        {
            energy = e ?? new PlayerEnergy();
            wallet = w ?? new Wallet();
            timeController = timeCtrl;
        }

        public bool CanPerformAction(float cost) => energy == null || energy.CanSpend(cost);

        public bool TrySpend(float cost)
        {
            if (energy != null && !energy.Spend(cost)) return false;
            if (cost > 0f && AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null)
            {
                _ = SyncConsumeOnlineAsync(cost);
            }
            return true;
        }

        public void RestoreFull() => energy?.RestoreFull();

        public async Task SyncFromBackendAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null || string.IsNullOrEmpty(AuthManager.PlayerId))
                return;

            var res = await ApiClient.Instance.GetAsync<PlayerEnergyResponse>(ApiEndpoints.PlayerEnergy(AuthManager.PlayerId));
            if (res.IsSuccess && res.Data != null)
            {
                energy?.SetState(res.Data.CurrentEnergy, res.Data.MaxEnergy > 0 ? res.Data.MaxEnergy : GameConstants.DEFAULT_MAX_ENERGY);
                if (res.Data.AutoRecoveredByInactivity)
                {
                    GameEvents.TriggerNotification("Hoi phuc Nang Luong", "Ban da nghi ngoi du lau, nang luong da duoc hoi day 100%!");
                }
            }
        }

        private async Task SyncConsumeOnlineAsync(float amount)
        {
            await ApiClient.Instance.PostAsync<EnergyConsumeRequest, PlayerEnergyResponse>(
                ApiEndpoints.PlayerEnergyConsume(AuthManager.PlayerId),
                new EnergyConsumeRequest { Amount = amount }
            );
        }

        public async void PerformNormalSleep()
        {
            await PerformNormalSleepAsync();
        }

        public async Task<bool> PerformNormalSleepAsync()
        {
            if (!CanSleep)
            {
                GameEvents.TriggerNotification(
                    "Chua can ngu",
                    $"Chi duoc ngu khi nang luong thap (<= {GameConstants.LOW_ENERGY_THRESHOLD:0}%). Hien co: {Mathf.CeilToInt(energy?.Current ?? 100f)}%.");
                return false;
            }

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null && !string.IsNullOrEmpty(AuthManager.PlayerId))
            {
                var res = await ApiClient.Instance.PostAsync<object, PlayerEnergyResponse>(
                    ApiEndpoints.PlayerEnergySleep(AuthManager.PlayerId),
                    null
                );
                if (!res.IsSuccess)
                {
                    GameEvents.TriggerNotification("Khong the ngu", res.FriendlyErrorMessage);
                    return false;
                }
                if (res.Data != null)
                {
                    energy?.SetState(res.Data.CurrentEnergy, res.Data.MaxEnergy > 0 ? res.Data.MaxEnergy : GameConstants.DEFAULT_MAX_ENERGY);
                }
            }
            else
            {
                energy?.RestoreFull();
            }

            timeController?.Sleep(GameConstants.SLEEP_DURATION_HOURS);
            return true;
        }

        public void TriggerEmergencyExhaustion(Transform playerTransform, Vector3 homeBedPosition)
        {
            long penalty = GameConstants.EMERGENCY_FEE_COINS;
            wallet?.ForceDeductEmergencyFee(penalty);
            timeController?.FastForward(GameConstants.SLEEP_DURATION_MINUTES);
            energy?.RestoreRatio(GameConstants.EMERGENCY_RESTORED_ENERGY_RATIO);

            if (playerTransform != null) playerTransform.position = homeBedPosition;

            GameEvents.TriggerEmergencyExhaustion(penalty);
            GameEvents.TriggerNotification("CẤP CỨU KHẨN CẤP",
                $"Bạn đã gục ngã vì kiệt sức! Chi phí cấp cứu: -{penalty} Coins.");
        }
    }
}
