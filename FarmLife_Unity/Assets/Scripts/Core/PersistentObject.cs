using System.Collections.Generic;
using UnityEngine;

namespace FarmLife.Core
{
    public class PersistentObject : MonoBehaviour
    {
        private static readonly HashSet<string> Alive = new();
        private bool isOwner;

        private void Awake()
        {
            if (!Alive.Add(gameObject.name))
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            isOwner = true;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (isOwner) Alive.Remove(gameObject.name);
        }
    }
}