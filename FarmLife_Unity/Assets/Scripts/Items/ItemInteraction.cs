using FarmLife.Inventory;
using UnityEngine;

namespace FarmLife.Items
{
    /// <summary>
    /// Handles dropping items from Hotbar onto the 2D farm map. Preserves PlayerItemDropper.cs.meta GUID.
    /// </summary>
    public class ItemInteraction : MonoBehaviour
    {
        [SerializeField] private GameObject defaultDropPrefab;
        [SerializeField] private float throwForce = 5f;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Q) && InventoryController.Instance != null)
            {
                DropSelectedFromHotbar(transform, InventoryController.Instance, defaultDropPrefab, throwForce);
            }
        }

        public static void DropSelectedFromHotbar(Transform origin, InventoryController invCtrl, GameObject fallbackPrefab, float force = 4f)
        {
            if (origin == null || invCtrl == null) return;
            var stack = invCtrl.GetSelectedHotbarItem();
            if (stack == null || stack.IsEmpty) return;

            var def = stack.Definition;
            string code = stack.ItemCode;
            invCtrl.ConsumeSelectedHotbarItem(1);

            GameObject prefab = (def != null && def.WorldPrefab != null) ? def.WorldPrefab : fallbackPrefab;
            if (prefab == null) return;

            Vector3 spawnPos = origin.position + (Vector3)(Random.insideUnitCircle * 0.5f);
            var obj = Instantiate(prefab, spawnPos, Quaternion.identity);
            var worldItem = obj.GetComponent<WorldItem>() ?? obj.AddComponent<WorldItem>();
            worldItem.Setup(code, 1, def != null ? def.Icon : null);

            var rb = obj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 dir = origin.localScale.x > 0 ? Vector2.right : Vector2.left;
                rb.AddForce(new Vector2(dir.x * force, force), ForceMode2D.Impulse);
            }
        }
    }
}
