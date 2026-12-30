using System.Collections.Generic;
using System.Linq;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Farming
{
    public class AnimalVisualSpawner : MonoBehaviour
    {
        [Header("Chuồng")]
        [SerializeField] private string animalTypeCode = "chicken";
        [SerializeField] private Vector2 areaSize = new Vector2(4f, 3f);
        [SerializeField] private Transform trough;

        [Header("Animator của loài này (làm ở mục 1.4)")]
        [SerializeField] private RuntimeAnimatorController animatorController;

        [Header("Thông số hiển thị")]
        [SerializeField] private float moveSpeed = 1.2f;
        [SerializeField] private float visualScale = 4f;
        [SerializeField] private float hopHeight = 0.12f;

        private readonly Dictionary<string, AnimalVisual> visuals = new();
        private AnimalBarnController controller;

        private Bounds AreaBounds => new Bounds(transform.position,
            new Vector3(areaSize.x, areaSize.y, 0f));

        private void OnEnable()
        {
            AnimalBarnController.AnimalsChanged += Sync;
            AnimalBarnController.HousingFed += HandleHousingFed;
        }

        private void OnDisable()
        {
            AnimalBarnController.AnimalsChanged -= Sync;
            AnimalBarnController.HousingFed -= HandleHousingFed;
            CancelInvoke(nameof(Refresh));
        }

        private void Start()
        {
            controller = FindAnyObjectByType<AnimalBarnController>(FindObjectsInactive.Include)
                             ?? gameObject.AddComponent<AnimalBarnController>();
            Refresh();
            InvokeRepeating(nameof(Refresh), 15f, 15f);
        }

        private async void Refresh()
        {
            if (controller == null) return;
            await controller.LoadAnimalsAsync();
            Sync(controller.Animals);
        }

        private void Sync(List<AnimalResponse> serverAnimals)
        {
            if (serverAnimals == null) return;
            var mine = serverAnimals
                .Where(a => string.Equals(a.AnimalTypeCode, animalTypeCode,
                    System.StringComparison.OrdinalIgnoreCase))
                .ToList();
            var seen = new HashSet<string>();

            foreach (var animal in mine)
            {
                if (string.IsNullOrEmpty(animal.AnimalId)) continue;
                seen.Add(animal.AnimalId);
                if (visuals.TryGetValue(animal.AnimalId, out var existing) && existing != null)
                {
                    existing.SetData(animal);
                }
                else
                {
                    visuals[animal.AnimalId] = Spawn(animal);
                }
            }

            foreach (var id in visuals.Keys.Where(id => !seen.Contains(id)).ToList())
            {
                if (visuals[id] != null) Destroy(visuals[id].gameObject);
                visuals.Remove(id);
            }
        }

        private AnimalVisual Spawn(AnimalResponse animal)
        {
            var go = new GameObject($"Animal_{animalTypeCode}_{animal.AnimalId[..8]}");
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.8f, 0.8f);
            collider.offset = new Vector2(0f, 0.35f);

            var bounds = AreaBounds;
            var start = new Vector3(
                Random.Range(bounds.min.x + 0.3f, bounds.max.x - 0.3f),
                Random.Range(bounds.min.y + 0.3f, bounds.max.y - 0.3f),
                transform.position.z);

            var visual = go.AddComponent<AnimalVisual>();
            visual.Init(animal, bounds, start, animatorController,
                moveSpeed, visualScale, hopHeight);
            visual.Clicked += HandleClicked;
            return visual;
        }

        private void HandleHousingFed(string typeCode)
        {
            if (!string.Equals(typeCode, animalTypeCode,
                    System.StringComparison.OrdinalIgnoreCase)) return;
            Vector3 troughPos = trough != null ? trough.position : transform.position;
            int i = 0;
            foreach (var visual in visuals.Values)
            {
                if (visual == null) continue;
                var slot = troughPos + new Vector3((i % 3 - 1) * 0.55f, -0.35f - (i / 3) * 0.45f, 0f);
                visual.GoEat(slot);
                i++;
            }
        }

        private async void HandleClicked(AnimalVisual visual)
        {
            if (visual == null || visual.Data == null || controller == null) return;
            if (visual.ProductReady)
            {
                await controller.CollectProductAsync(visual.Data.AnimalId);
                Refresh();
            }
            else
            {
                GameEvents.TriggerNotification(visual.Data.Name,
                    $"No: {visual.Data.Hunger}% | Vui: {visual.Data.Happiness}% | Chưa có sản phẩm, hãy cho ăn rồi chờ.");
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, areaSize.y, 0f));
            if (trough != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(trough.position, 0.3f);
            }
        }
    }
}