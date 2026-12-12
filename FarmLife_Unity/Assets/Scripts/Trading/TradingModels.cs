using System;
using UnityEngine;

namespace FarmLife.Trading
{
    [Serializable]
    public class ShopOffer
    {
        public string OfferId;
        public string ListingId;
        public string ItemCode;
        public string DisplayName;
        public long UnitPrice;   
        public long SellPrice;   
        public int Stock = -1;  
        public int StockInitial;
        public int RequiredLevel = 1;
        public string Season;  
        public bool IsAvailable => Stock == -1 || Stock > 0;
    }

    [Serializable]
    public class VillagerOrder
    {
        public string OrderId;
        public string VillagerCode;
        public string VillagerName;
        public string RequestedItemCode;
        public int RequestedAmount;
        public long RewardCoins;
        public long RewardXP;
        public bool IsFulfilled;
        public bool IsDeclined;
    }
}
