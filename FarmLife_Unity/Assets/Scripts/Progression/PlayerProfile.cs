using System;
using FarmLife.Core;
using UnityEngine;
using System.Linq;

namespace FarmLife.Progression
{
    [Serializable]
    public class PlayerEnergy
    {
        [SerializeField] private float currentEnergy = GameConstants.DEFAULT_MAX_ENERGY;
        [SerializeField] private float maxEnergy = GameConstants.DEFAULT_MAX_ENERGY;

        public float Current => currentEnergy;
        public float Max => maxEnergy;
        public float Ratio => maxEnergy > 0 ? Mathf.Clamp01(currentEnergy / maxEnergy) : 0f;
        public bool IsLow => currentEnergy <= GameConstants.LOW_ENERGY_THRESHOLD;
        public bool IsExhausted => currentEnergy <= 0.05f;

        public PlayerEnergy(float max = GameConstants.DEFAULT_MAX_ENERGY)
        {
            maxEnergy = max;
            currentEnergy = max;
        }

        public bool CanSpend(float amount) => currentEnergy >= amount;

        public bool Spend(float amount)
        {
            if (amount <= 0f) return true;
            if (currentEnergy < amount) return false;

            currentEnergy = Mathf.Max(0f, currentEnergy - amount);
            GameEvents.TriggerEnergyChanged(currentEnergy, maxEnergy);
            GameEvents.TriggerEnergyConsumed(amount);
            if (IsLow) GameEvents.TriggerEnergyLowWarning();
            return true;
        }

        public void RestoreFull()
        {
            currentEnergy = maxEnergy;
            GameEvents.TriggerEnergyChanged(currentEnergy, maxEnergy);
        }

        public void RestoreRatio(float ratio)
        {
            currentEnergy = Mathf.Clamp(currentEnergy + maxEnergy * ratio, 0f, maxEnergy);
            GameEvents.TriggerEnergyChanged(currentEnergy, maxEnergy);
        }

        public void SetState(float cur, float max)
        {
            maxEnergy = Mathf.Max(10f, max);
            currentEnergy = Mathf.Clamp(cur, 0f, maxEnergy);
            GameEvents.TriggerEnergyChanged(currentEnergy, maxEnergy);
        }
    }

    [Serializable]
    public class PlayerProgression
    {
        [SerializeField] private int level = 1;
        [SerializeField] private long currentXP = 0;

        public int Level => level;
        public long CurrentXP => currentXP;
        public long RequiredXP => CalculateRequiredXP(level);
        public float ProgressNormalized => RequiredXP > 0 ? Mathf.Clamp01((float)currentXP / RequiredXP) : 0f;

        public PlayerProgression(int lvl = 1, long xp = 0)
        {
            level = Math.Max(1, lvl);
            currentXP = Math.Max(0, xp);
        }

        public static long CalculateRequiredXP(int lvl) => 100L * lvl + 50L * (lvl - 1) * (lvl - 1);

        public bool AddXP(long amount)
        {
            if (amount <= 0) return false;
            currentXP += amount;
            bool leveledUp = false;

            while (currentXP >= RequiredXP)
            {
                currentXP -= RequiredXP;
                level++;
                leveledUp = true;
                GameEvents.TriggerPlayerLevelUp(level);
            }

            GameEvents.TriggerPlayerLevelProgress(level, currentXP, RequiredXP);
            return leveledUp;
        }

        public void SetState(int lvl, long xp)
        {
            level = Math.Max(1, lvl);
            currentXP = Math.Max(0, xp);
            GameEvents.TriggerPlayerLevelProgress(level, currentXP, RequiredXP);
        }
    }

    [Serializable]
    public class Wallet
    {
        [SerializeField] private long totalCoins = 500;
        [SerializeField] private long gems = 0;

        public long TotalCoins => totalCoins;
        public long Gems => gems;

        public Wallet(long initialCoins = 500, long initialGems = 0)
        {
            totalCoins = Math.Max(0, initialCoins);
            gems = Math.Max(0, initialGems);
        }

        public bool CanAfford(long amount) => totalCoins >= amount;

        public void SyncFromBackend(long serverGold, long serverGems)
        {
            long delta = serverGold - totalCoins;
            totalCoins = Math.Max(0, serverGold);
            gems = Math.Max(0, serverGems);
            GameEvents.TriggerCoinsChanged(totalCoins, delta);
            GameEvents.TriggerGemsChanged(gems);
        }

        public void AddCoins(long amount)
        {
            if (amount <= 0) return;
            totalCoins += amount;
            GameEvents.TriggerCoinsChanged(totalCoins, amount);
        }

        public bool DeductCoins(long amount)
        {
            if (amount <= 0) return true;
            if (totalCoins < amount) return false;
            totalCoins -= amount;
            GameEvents.TriggerCoinsChanged(totalCoins, -amount);
            return true;
        }

        public void ForceDeductEmergencyFee(long fee)
        {
            long deducted = Math.Min(totalCoins, fee);
            totalCoins -= deducted;
            GameEvents.TriggerCoinsChanged(totalCoins, -deducted);
        }
    }

    [Serializable]
    public class PlayerProfile
    {
        [SerializeField] private string playerId = string.Empty;
        [SerializeField] private string playerName = "Nông Dân";
        [SerializeField] private string avatarCode = "avatar_default_01";
        [SerializeField] private string titleCode = "newbie_farmer";
        [SerializeField] private PlayerEnergy energy = new();
        [SerializeField] private PlayerProgression progression = new();

        public string PlayerId => playerId;
        public string PlayerName => playerName;
        public string AvatarCode => avatarCode;
        public string TitleCode => titleCode;
        public PlayerEnergy Energy => energy;
        public PlayerProgression Progression => progression;

        public PlayerProfile(string name = "Nông Dân")
        {
            playerName = string.IsNullOrEmpty(name) ? "Nông Dân" : name;
            energy = new PlayerEnergy();
            progression = new PlayerProgression();
        }

        public void SetName(string name)
        {
            if (!string.IsNullOrEmpty(name)) playerName = name;
        }

        public void SyncFromBackend(string id, string displayName, int lvl, long xp, string title, string avt)
        {
            playerId = id ?? playerId;
            if (!string.IsNullOrEmpty(displayName)) playerName = displayName;
            if (!string.IsNullOrEmpty(title)) titleCode = title;
            if (!string.IsNullOrEmpty(avt)) avatarCode = avt;
            progression.SetState(lvl, xp);
        }
    }
}
