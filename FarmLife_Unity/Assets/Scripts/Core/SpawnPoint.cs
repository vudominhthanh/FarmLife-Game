using UnityEngine;

namespace FarmLife.Core
{
    public class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private string spawnId;
        public string SpawnId => spawnId;
    }
}