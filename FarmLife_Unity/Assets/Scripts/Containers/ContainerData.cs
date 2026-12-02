using System;
using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Containers
{
    [Serializable]
    public class ContainerData
    {
        [SerializeField] private string containerId = GameConstants.CONTAINER_CHEST;
        [SerializeField] private ContainerType containerType = ContainerType.Chest;
        [SerializeField] private string title = "Rương Chứa Đồ";
        [SerializeField] private int capacity = GameConstants.DEFAULT_CHEST_SIZE;

        public string ContainerId => containerId;
        public ContainerType ContainerType => containerType;
        public string Title => title;
        public int Capacity => capacity;

        public ContainerData() { }

        public ContainerData(string id, ContainerType type, string displayTitle, int cap)
        {
            containerId = id;
            containerType = type;
            title = displayTitle;
            capacity = cap;
        }

        public static ContainerData CreatePreset(ContainerType type)
        {
            return type switch
            {
                ContainerType.Silo => new ContainerData(GameConstants.CONTAINER_SILO, ContainerType.Silo, "Kho Lương (Silo)", GameConstants.DEFAULT_SILO_SIZE),
                ContainerType.Storage => new ContainerData(GameConstants.CONTAINER_STORAGE, ContainerType.Storage, "Nhà Kho (Storage)", GameConstants.DEFAULT_STORAGE_SIZE),
                _ => new ContainerData(GameConstants.CONTAINER_CHEST, ContainerType.Chest, "Rương Chứa Đồ", GameConstants.DEFAULT_CHEST_SIZE)
            };
        }
    }
}
