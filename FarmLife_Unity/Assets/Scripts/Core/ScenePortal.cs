using System;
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

        private async void OnTriggerEnter2D(Collider2D other)
        {
            if (loading || !other.CompareTag("Player")) return;
            loading = true;
            PendingSpawnId = targetSpawnId;

            GameManager manager = GameManager.Instance;
            if (manager == null)
            {
                SceneManager.LoadSceneAsync(targetScene);
                return;
            }

            manager.BeginSceneTransition();

            try
            {
                string status = targetScene switch
                {
                    "Farm" => "Đang đến khu chăn nuôi...",
                    "Home" => "Đang về nhà...",
                    _ => "Đang chuyển cảnh..."
                };

                SessionLoadingScreen loadingScreen = SessionLoadingScreen.EnsureExists();
                await loadingScreen.ShowAsync(status, fadeInDuration: 0.18f);

                if (!Application.isPlaying) return;

                AsyncOperation operation = SceneManager.LoadSceneAsync(targetScene);
                if (operation == null)
                    throw new InvalidOperationException($"Không load được scene '{targetScene}'.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScenePortal] Không chuyển được sang scene '{targetScene}': {ex.Message}");
                PendingSpawnId = null;
                manager.CancelSceneTransition();
                SessionLoadingScreen.Instance?.HideImmediate();
                loading = false;
            }
        }

        public static string ConsumePendingSpawnId()
        {
            string id = PendingSpawnId;
            PendingSpawnId = null;
            return id;
        }
    }
}