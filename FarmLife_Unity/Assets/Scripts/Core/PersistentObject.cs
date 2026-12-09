using System.Collections.Generic;
using UnityEngine;

namespace FarmLife.Core
{
    public class PersistentObject : MonoBehaviour
    {
        private static readonly HashSet<string> Alive = new();

        private void Awake()
        {
            if (!Alive.Add(gameObject.name))
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            Alive.Remove(gameObject.name);
        }
    }
}