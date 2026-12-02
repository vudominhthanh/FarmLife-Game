using System;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Trading;
using UnityEngine;

namespace FarmLife.NPC
{
    /// <summary>
    /// Spawns and animates ONE NPC character at a time walking from outside the map to stand near Player_House.
    /// Randomly/alternating switches between Merchant and Villager every 30 minutes (1800s) — never both simultaneously.
    /// </summary>
    public class NpcVisitorManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private NpcInteractable visitorInteractable;
        [SerializeField] private SpriteRenderer visitorRenderer;
        [SerializeField] private Transform playerHouseTransform;
        [SerializeField] private Animator visitorAnimator;

        [Header("Walk Positions & Movement")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private Vector3 offMapOffset = new Vector3(-12f, -2.5f, 0f);
        [SerializeField] private Vector3 houseStandOffset = new Vector3(-1.2f, -2.2f, 0f);
        [SerializeField] private Color merchantTint = new Color(0.95f, 0.78f, 0.45f, 1f);
        [SerializeField] private Color villagerTint = new Color(0.55f, 0.88f, 0.62f, 1f);

        private enum WalkState { WalkingIn, StandingAtHouse, WalkingOut }

        private WalkState walkState = WalkState.WalkingIn;
        private long currentBucket = -1;
        private NpcRoleType activeRole = NpcRoleType.Merchant;
        private NpcRoleType? pendingRole = null;
        private string pendingCode;
        private string pendingName;
        private string pendingGreeting;
        private float pollTimer = 0f;

        private TradingService tradingService;
        private VillagerOrderController villagerController;

        public NpcRoleType ActiveRole => activeRole;

        public void Bind(TradingService tSvc, VillagerOrderController vCtrl)
        {
            tradingService = tSvc;
            villagerController = vCtrl;
            EnsureSceneReferences();
            _ = EvaluateVisitorSlotAsync(forceInitialWalk: true);
        }

        private void Awake()
        {
            EnsureSceneReferences();
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerSlept += HandlePlayerSlept;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerSlept -= HandlePlayerSlept;
        }

        private void EnsureSceneReferences()
        {
            if (visitorInteractable == null)
                visitorInteractable = GetComponentInChildren<NpcInteractable>(true);

            if (visitorRenderer == null && visitorInteractable != null)
                visitorRenderer = visitorInteractable.GetComponentInChildren<SpriteRenderer>(true);

            if (visitorAnimator == null && visitorInteractable != null)
                visitorAnimator = visitorInteractable.GetComponentInChildren<Animator>(true);

            if (playerHouseTransform == null)
            {
                var house = GameObject.Find("Player_House");
                if (house != null)
                    playerHouseTransform = house.transform;
            }
        }

        private Vector3 GetStandPosition()
        {
            Vector3 anchor = playerHouseTransform != null ? playerHouseTransform.position : Vector3.zero;
            return anchor + houseStandOffset;
        }

        private Vector3 GetSpawnPosition()
        {
            Vector3 anchor = playerHouseTransform != null ? playerHouseTransform.position : Vector3.zero;
            return anchor + offMapOffset;
        }

        private void Update()
        {
            pollTimer += Time.deltaTime;

            if (pollTimer >= 15f)
            {
                pollTimer = 0f;

                long bucketNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 1800L;

                if (bucketNow != currentBucket)
                {
                    _ = EvaluateVisitorSlotAsync(forceInitialWalk: false);
                }
            }

            if (visitorInteractable == null) return;

            Transform npcTf = visitorInteractable.transform;

            if (walkState == WalkState.WalkingIn)
            {
                Vector3 target = GetStandPosition();

                // Calculate movement direction
                Vector2 dir = ((Vector2)(target - npcTf.position)).normalized;

                // Update Animator
                if (visitorAnimator != null)
                {
                    visitorAnimator.SetBool("isMoving", true);
                    visitorAnimator.SetFloat("horizontal", dir.x);
                    visitorAnimator.SetFloat("vertical", dir.y);
                }

                // Move NPC
                npcTf.position = Vector3.MoveTowards(
                    npcTf.position,
                    target,
                    walkSpeed * Time.deltaTime
                );

                if (Vector3.Distance(npcTf.position, target) <= 0.05f)
                {
                    npcTf.position = target;
                    walkState = WalkState.StandingAtHouse;

                    // Stop animation
                    if (visitorAnimator != null)
                        visitorAnimator.SetBool("isMoving", false);
                }
            }
            else if (walkState == WalkState.WalkingOut)
            {
                Vector3 exit = GetSpawnPosition();

                // Calculate movement direction
                Vector2 dir = ((Vector2)(exit - npcTf.position)).normalized;

                // Update Animator
                if (visitorAnimator != null)
                {
                    visitorAnimator.SetBool("isMoving", true);
                    visitorAnimator.SetFloat("horizontal", dir.x);
                    visitorAnimator.SetFloat("vertical", dir.y);
                }

                // Move NPC
                npcTf.position = Vector3.MoveTowards(
                    npcTf.position,
                    exit,
                    walkSpeed * Time.deltaTime
                );

                if (Vector3.Distance(npcTf.position, exit) <= 0.08f)
                {
                    if (visitorAnimator != null)
                        visitorAnimator.SetBool("isMoving", false);

                    ApplyPendingVisitor();
                }
            }
            else if (walkState == WalkState.StandingAtHouse)
            {
                if (visitorAnimator != null)
                    visitorAnimator.SetBool("isMoving", false);
            }
        }

        private void HandlePlayerSlept(int hours)
        {
            // Advancing 8 game hours simulates next visitor arrival cleanly
            SwitchToAlternatingVisitorNow();
        }

        public void SwitchToAlternatingVisitorNow()
        {
            NpcRoleType next = activeRole == NpcRoleType.Merchant ? NpcRoleType.Villager : NpcRoleType.Merchant;
            long nextBucket = Math.Max(currentBucket + 1, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 1800L);
            QueueVisitorArrival(next,
                next == NpcRoleType.Merchant ? "npc_merchant_lily" : "npc_mayor_elder",
                next == NpcRoleType.Merchant ? "Thuong Nhan Lily" : "Truong Lang Elder",
                next == NpcRoleType.Merchant
                    ? "Xin chao nong dan! Hom nay toi mang hat giong va thu mua nong san day!"
                    : "Chao chau! Dan lang dang dat mua nong san tuoi theo hoa don nay nhe!",
                nextBucket,
                forceInitialWalk: false);
        }

        private async System.Threading.Tasks.Task EvaluateVisitorSlotAsync(bool forceInitialWalk)
        {
            long bucket = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 1800L;
            if (!forceInitialWalk && bucket == currentBucket) return;

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && tradingService != null)
            {
                var dto = await tradingService.FetchCurrentNpcVisitorAsync();
                if (dto != null)
                {
                    NpcRoleType role = string.Equals(dto.VisitorRole, "MERCHANT", StringComparison.OrdinalIgnoreCase)
                        ? NpcRoleType.Merchant
                        : NpcRoleType.Villager;
                    QueueVisitorArrival(role, dto.NpcCode, dto.NpcName, dto.Greeting, dto.BucketIndex, forceInitialWalk);
                    return;
                }
            }

            // Offline deterministic randomized 30-min rotation (strictly 1 NPC per 30m bucket)
            var rng = new System.Random((int)(bucket * 2654435761L));
            NpcRoleType chosen = ((rng.Next(2) + (int)(bucket % 2)) % 2 == 0) ? NpcRoleType.Merchant : NpcRoleType.Villager;
            QueueVisitorArrival(
                chosen,
                chosen == NpcRoleType.Merchant ? "npc_merchant_lily" : "npc_mayor_elder",
                chosen == NpcRoleType.Merchant ? "Thuong Nhan Lily" : "Truong Lang Elder",
                chosen == NpcRoleType.Merchant
                    ? "Xin chao! Toi la Thuong Nhan Lily, hay xem cua hang hat giong va ban nong san nhe!"
                    : "Chao chau! Toi dai dien Dan Lang den dat mua nong san theo hoa don!",
                bucket,
                forceInitialWalk);
        }

        private void QueueVisitorArrival(NpcRoleType role, string code, string dispName, string greeting, long bucket, bool forceInitialWalk)
        {
            currentBucket = bucket;
            pendingRole = role;
            pendingCode = code;
            pendingName = dispName;
            pendingGreeting = greeting;

            if (forceInitialWalk || walkState == WalkState.WalkingIn)
            {
                ApplyPendingVisitor();
            }
            else
            {
                walkState = WalkState.WalkingOut;
            }
        }

        private void ApplyPendingVisitor()
        {
            if (pendingRole.HasValue) activeRole = pendingRole.Value;
            pendingRole = null;

            if (activeRole == NpcRoleType.Villager)
            {
                villagerController?.SeedOfflineInvoiceForBucket(currentBucket);
            }

            if (visitorInteractable != null)
            {
                visitorInteractable.gameObject.SetActive(true);
                visitorInteractable.Configure(pendingCode, activeRole, pendingName, pendingGreeting);
                visitorInteractable.transform.position = GetSpawnPosition();
            }
            if (visitorRenderer != null)
            {
                visitorRenderer.color = activeRole == NpcRoleType.Merchant ? merchantTint : villagerTint;
            }
            walkState = WalkState.WalkingIn;
        }
    }
}
