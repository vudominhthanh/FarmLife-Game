using System;
using System.Collections.Generic;
using FarmLife.Production;

namespace FarmLife.Core
{
    [Serializable]
    public class SlotSaveData
    {
        public int SlotIndex;
        public string ItemCode;
        public int Amount;
    }

    [Serializable]
    public class ContainerSaveData
    {
        public string ContainerId;
        public int ContainerType;
        public int Capacity;
        public List<SlotSaveData> Slots = new();
    }

    [Serializable]
    public class SaveData
    {
        public int Version = 2;
        public string SavedAtUtc;
        public long SavedAtUnixSeconds;
        public string PlayerName = "Nông Dân";
        public int Level = 1;
        public long CurrentXP = 0;
        public float CurrentEnergy = 100f;
        public float MaxEnergy = 100f;
        public long TotalCoins = 500;
        public int GameMinute = 360;
        public int Day = 1;
        public int Season = 0;
        public int Year = 1;
        public int Weather = 0;
        public List<ContainerSaveData> Containers = new();
        public List<string> UnlockedAreas = new();
        public List<MachineJob> MachineJobs = new();
    }
}
