using System;
using FarmLife.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLife.Player
{
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float detectionRadius = 2.6f;

        private IInteractable currentInteractable;
        public IInteractable CurrentInteractable => currentInteractable;
        public event Action<IInteractable> OnFocusChanged;

        private void Update()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

            FindClosestInteractable();
            if (currentInteractable != null && Input.GetKeyDown(KeyCode.E))
            {
                currentInteractable.Interact(gameObject);
                return;
            }

            // Allow clicking directly onto any building, container, or NPC in the world to open/toggle its UI
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                TryInteractByMouseClick();
            }
        }

        public void TriggerCurrentInteractable()
        {
            currentInteractable?.Interact(gameObject);
        }

        private void TryInteractByMouseClick()
        {
            if (Camera.main == null) return;
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            var hits = Physics2D.OverlapPointAll(worldPos);
            for (int i = 0; i < hits.Length; i++)
            {
                var interactable = hits[i].GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    interactable.Interact(gameObject);
                    return;
                }
            }
        }

        private void FindClosestInteractable()
        {
            var colliders = Physics2D.OverlapCircleAll(transform.position, detectionRadius);
            IInteractable closest = null;
            float minDist = float.MaxValue;

            for (int i = 0; i < colliders.Length; i++)
            {
                var interactable = colliders[i].GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    Vector2 closestPt = colliders[i].ClosestPoint(transform.position);
                    float dist = Vector2.Distance(transform.position, closestPt);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closest = interactable;
                    }
                }
            }

            if (!ReferenceEquals(closest, currentInteractable))
            {
                currentInteractable = closest;
                OnFocusChanged?.Invoke(currentInteractable);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
