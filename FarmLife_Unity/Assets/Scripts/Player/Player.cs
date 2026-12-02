using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Player
{
    public class Player : MonoBehaviour
    {
        public string PlayerId => AuthManager.PlayerId;
        public string DisplayName => AuthManager.DisplayName;
    }
}
