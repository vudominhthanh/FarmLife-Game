using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLife.Core
{
    public class ScenePortal : MonoBehaviour
    {
        [SerializeField] private string targetScene;
        [SerializeField] private string targetSpawnId;
        private bool loading;

        public static string PendingSpawnId { get; private set; }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (loading || !other.CompareTag("Player")) return;
            loading = true;
            PendingSpawnId = targetSpawnId;
            SceneManager.LoadSceneAsync(targetScene);
        }

        public static string ConsumePendingSpawnId()
        {
            string id = PendingSpawnId;
            PendingSpawnId = null;
            return id;
        }
    }
}