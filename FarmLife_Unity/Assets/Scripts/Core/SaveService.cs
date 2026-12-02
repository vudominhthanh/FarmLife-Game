using System;
using System.IO;
using FarmLife.Inventory;
using FarmLife.Progression;
using FarmLife.TimeSystem;
using UnityEngine;

namespace FarmLife.Core
{
    /// <summary>
    /// Local JSON fallback cache / offline save persistence.
    /// </summary>
    public class SaveService
    {
        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "farmlife_v6_save.json");

        public bool HasSaveFile() => File.Exists(SaveFilePath);

        public void SaveLocal(PlayerProfile profile, Wallet wallet, TimeController clock, InventoryService invSvc, AreaUnlockService areaSvc)
        {
            var data = new SaveData
            {
                SavedAtUtc = DateTime.UtcNow.ToString("O"),
                SavedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                PlayerName = profile.PlayerName,
                Level = profile.Progression.Level,
                CurrentXP = profile.Progression.CurrentXP,
                CurrentEnergy = profile.Energy.Current,
                MaxEnergy = profile.Energy.Max,
                TotalCoins = wallet.TotalCoins
            };

            if (clock != null)
            {
                data.GameMinute = clock.CurrentMinute;
                data.Day = clock.CurrentDay;
                data.Season = (int)clock.CurrentSeason;
                data.Year = clock.CurrentYear;
                data.Weather = (int)clock.CurrentWeather;
            }

            if (invSvc != null)
            {
                SaveContainer(data, invSvc.Backpack);
                SaveContainer(data, invSvc.Chest);
                SaveContainer(data, invSvc.Silo);
                SaveContainer(data, invSvc.Storage);
            }

            if (areaSvc != null) data.UnlockedAreas.AddRange(areaSvc.UnlockedAreaIds);

            File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
        }

        public bool LoadLocal(PlayerProfile profile, Wallet wallet, TimeController clock, InventoryController invCtrl, AreaUnlockService areaSvc)
        {
            if (!HasSaveFile()) return false;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SaveFilePath));
                if (data == null) return false;

                profile.SetName(data.PlayerName);
                profile.Progression.SetState(data.Level, data.CurrentXP);

                long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                bool autoRecovered = data.SavedAtUnixSeconds > 0
                                     && (nowSec - data.SavedAtUnixSeconds) >= GameConstants.AUTO_RECOVER_OFFLINE_SECONDS
                                     && data.CurrentEnergy < data.MaxEnergy;
                profile.Energy.SetState(autoRecovered ? data.MaxEnergy : data.CurrentEnergy, data.MaxEnergy);
                if (autoRecovered)
                {
                    GameEvents.TriggerNotification("Hoi phuc Nang Luong", "Ban da nghi ngoi ngoai game du lau, nang luong da hoi day 100%!");
                }

                wallet.SyncFromBackend(data.TotalCoins, wallet.Gems);

                clock?.SetTimeState(data.GameMinute, data.Day, (Season)data.Season, data.Year, (WeatherType)data.Weather);
                areaSvc?.LoadUnlockedAreas(data.UnlockedAreas);

                if (invCtrl != null && invCtrl.Service != null)
                {
                    foreach (var cSave in data.Containers)
                    {
                        var cont = invCtrl.Service.GetContainer(cSave.ContainerId);
                        if (cont == null) continue;
                        cont.ClearAll();
                        foreach (var s in cSave.Slots)
                        {
                            var def = invCtrl.Service.GetOrCreateDefinition(s.ItemCode);
                            cont.SetSlot(s.SlotIndex, new FarmItemStack(s.ItemCode, s.Amount, def));
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Load error: {ex.Message}");
                return false;
            }
        }

        private void SaveContainer(SaveData data, InventoryContainer cont)
        {
            if (cont == null) return;
            var cs = new ContainerSaveData
            {
                ContainerId = cont.ContainerId,
                ContainerType = (int)cont.ContainerType,
                Capacity = cont.Capacity
            };
            for (int i = 0; i < cont.Slots.Count; i++)
            {
                var slot = cont.Slots[i];
                if (slot != null && !slot.IsEmpty)
                {
                    cs.Slots.Add(new SlotSaveData { SlotIndex = i, ItemCode = slot.ItemCode, Amount = slot.Amount });
                }
            }
            data.Containers.Add(cs);
        }
    }
}
