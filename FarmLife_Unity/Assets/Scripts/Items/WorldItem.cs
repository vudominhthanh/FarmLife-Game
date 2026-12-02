using FarmLife.Core;
using FarmLife.Inventory;
using UnityEngine;
using UnityEngine.Serialization;

namespace FarmLife.Items
{
    /// <summary>
    /// World collectable / dropped item pickup behavior. Preserves Collectable.cs.meta GUID compatibility.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WorldItem : MonoBehaviour
    {
        [Header("Drop Data")]
        [FormerlySerializedAs("itemData")]
        [SerializeField] private ItemDefinition itemDefinition;
        [SerializeField] private string itemCode;
        [SerializeField] private int amount = 1;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Magnet & Bobbing")]
        [SerializeField] private float magnetRadius = 2.0f;
        [SerializeField] private float attractSpeed = 6.0f;
        [SerializeField] private float bobbingSpeed = 3.0f;
        [SerializeField] private float bobbingHeight = 0.1f;

        private float pickupCooldown = 0.3f;
        private Vector3 startPos;
        private Transform playerTarget;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            startPos = transform.position;
            if (itemDefinition != null && string.IsNullOrEmpty(itemCode)) itemCode = itemDefinition.ItemCode;
        }

        public void Setup(string code, int qty, Sprite icon = null)
        {
            itemCode = code;
            amount = Mathf.Max(1, qty);
            pickupCooldown = 0.3f;
            if (spriteRenderer != null && icon != null) spriteRenderer.sprite = icon;
        }

        public void Setup(ItemDefinition def, int qty)
        {
            itemDefinition = def;
            Setup(def != null ? def.ItemCode : string.Empty, qty, def != null ? def.Icon : null);
        }

        private void Update()
        {
            if (pickupCooldown > 0f) pickupCooldown -= Time.deltaTime;

            float newY = Mathf.Sin(Time.time * bobbingSpeed) * bobbingHeight;
            transform.position = new Vector3(transform.position.x, startPos.y + newY, transform.position.z);

            if (pickupCooldown > 0f) return;

            if (playerTarget == null)
            {
                var hit = Physics2D.OverlapCircle(transform.position, magnetRadius);
                if (hit != null && hit.CompareTag("Player")) playerTarget = hit.transform;
            }
            else
            {
                transform.position = Vector3.MoveTowards(transform.position, playerTarget.position, attractSpeed * Time.deltaTime);
                if (Vector2.Distance(transform.position, playerTarget.position) < 0.4f) TryCollect();
            }
        }

        private void TryCollect()
        {
            if (InventoryController.Instance == null) return;
            string code = !string.IsNullOrEmpty(itemCode) ? itemCode : (itemDefinition != null ? itemDefinition.ItemCode : string.Empty);
            if (string.IsNullOrEmpty(code)) return;

            if (InventoryController.Instance.AddItemToBackpack(code, amount, out int remaining))
            {
                int picked = amount - remaining;
                GameEvents.TriggerItemPickedUp(code, picked);
                amount = remaining;
                if (amount <= 0) Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (pickupCooldown > 0f) return;
            if (collision.CompareTag("Player"))
            {
                playerTarget = collision.transform;
                TryCollect();
            }
        }
    }
}
