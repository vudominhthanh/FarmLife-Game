using System.Collections.Generic;
using UnityEngine;

namespace FarmLife.Core
{
    public class PauseManager : MonoBehaviour
    {
        public static PauseManager Instance { get; private set; }

        private readonly HashSet<string> activePauseReasons = new();

        public bool IsPaused => activePauseReasons.Count > 0;

        public string DebugReasons => string.Join(",", activePauseReasons);//?

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static PauseManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("PauseManager");
            return go.AddComponent<PauseManager>();
        }

        public void SetPause(string reason, bool paused)
        {
            if (paused) activePauseReasons.Add(reason);
            else activePauseReasons.Remove(reason);
        }

        public void ClearAllPauses()
        {
            activePauseReasons.Clear();
        }
    }
}
