using System;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Trading;
using UnityEngine;

namespace FarmLife.NPC
{
    /// <summary>
    /// Spawns and animates ONE NPC character at a time walking from outside the map to stand near Player_House.
    /// Follows UTC 30-minute intervals: 50% chance to visit for 5-10 random minutes, then walks off and disappears.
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

        private enum WalkState { Hidden, WalkingIn, StandingAtHouse, WalkingOut }

        private WalkState walkState = WalkState.Hidden;
        private long currentBucket = -1;
        private NpcRoleType activeRole = NpcRoleType.Merchant;
        private NpcRoleType? pendingRole = null;
        private string pendingCode;
        private string pendingName;
        private string pendingGreeting;
        private long pendingExpiresAtUtc = 0;
        private long activeExpiresEpochUtc = 0;
        private bool isVisitorPresent = false;
        private bool hasEvaluatedOnce = false;
        private float pollTimer = 0f;

        private TradingService tradingService;
        private VillagerOrderController villagerController;
        private bool restoreRememberedPosition = false;

        // Presentation state survives Home -> Farm -> Home even though this
        // manager and the NPC object belong to the Home scene.
        private static string rememberedSessionKey;
        private static long rememberedBucket = -1;
        private static NpcRoleType? rememberedRole = null;
        private static string rememberedCode;
        private static long rememberedExpiresAtUtc = 0;
        private static WalkState rememberedWalkState = WalkState.Hidden;
        private static Vector3 rememberedPosition;
        private static bool hasRememberedPosition = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRememberedVisitor()
        {
            rememberedSessionKey = null;
            rememberedBucket = -1;
            rememberedRole = null;
            rememberedCode = null;
            rememberedExpiresAtUtc = 0;
            rememberedWalkState = WalkState.Hidden;
            rememberedPosition = Vector3.zero;
            hasRememberedPosition = false;
        }

        private static string CurrentSessionKey()
        {
            return AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode
                ? "online:" + AuthManager.PlayerId
                : "offline:" + AuthManager.DisplayName;
        }

        private void RememberVisitor()
        {
            if (!isVisitorPresent || pendingRole.HasValue || visitorInteractable == null) return;
            if (walkState != WalkState.WalkingIn && walkState != WalkState.StandingAtHouse) return;

            rememberedSessionKey = CurrentSessionKey();
            rememberedBucket = currentBucket;
            rememberedRole = activeRole;
            rememberedCode = visitorInteractable.NpcCode;
            rememberedExpiresAtUtc = activeExpiresEpochUtc;
            rememberedWalkState = walkState;
            rememberedPosition = visitorInteractable.transform.position;
            hasRememberedPosition = true;
        }

        private static void ClearRememberedVisitor()
        {
            rememberedSessionKey = null;
            rememberedBucket = -1;
            rememberedRole = null;
            rememberedCode = null;
            rememberedExpiresAtUtc = 0;
            rememberedWalkState = WalkState.Hidden;
            hasRememberedPosition = false;
        }

        public static NpcVisitorManager Instance { get; private set; }
        public NpcRoleType ActiveRole => activeRole;
        public bool IsVisitorPresent => isVisitorPresent;
        public long RemainingSeconds => isVisitorPresent ? Math.Max(0L, activeExpiresEpochUtc - DateTimeOffset.UtcNow.ToUnixTimeSeconds()) : 0L;

        public void Bind(TradingService tSvc, VillagerOrderController vCtrl)
        {
            tradingService = tSvc;
            villagerController = vCtrl;
            EnsureSceneReferences();
            SetVisitorVisible(false);
            _ = EvaluateVisitorSlotAsync(forceInitialWalk: true);
        }

        private void Awake()
        {
            Instance = this;
            EnsureSceneReferences();
            SetVisitorVisible(false);
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerSlept += HandlePlayerSlept;
            GameEvents.OnSessionReady += HandleSessionReady;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerSlept -= HandlePlayerSlept;
            GameEvents.OnSessionReady -= HandleSessionReady;
        }

        private void HandleSessionReady()
        {
            _ = EvaluateVisitorSlotAsync(forceInitialWalk: true);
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

        private void SetVisitorVisible(bool visible)
        {
            if (visitorRenderer != null) visitorRenderer.enabled = visible;
            if (visitorAnimator != null) visitorAnimator.enabled = visible;
            if (visitorInteractable != null)
            {
                visitorInteractable.enabled = visible;
                var col = visitorInteractable.GetComponent<Collider2D>();
                if (col != null) col.enabled = visible;
                if (visitorInteractable.gameObject != gameObject)
                {
                    visitorInteractable.gameObject.SetActive(visible);
                }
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
            long utcNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long bucketNow = utcNow / 1800L;

            if (isVisitorPresent && activeExpiresEpochUtc > 0 && utcNow >= activeExpiresEpochUtc)
            {
                DismissExpiredVisitor();
            }

            if (hasEvaluatedOnce && pollTimer >= 1f && bucketNow != currentBucket)
            {
                pollTimer = 0f;
                _ = EvaluateVisitorSlotAsync(forceInitialWalk: false);
            }
            else if (pollTimer >= 30f)
            {
                pollTimer = 0f;
            }

            if (visitorInteractable == null || walkState == WalkState.Hidden) return;

            Transform npcTf = visitorInteractable.transform;

            if (walkState == WalkState.WalkingIn)
            {
                Vector3 target = GetStandPosition();
                Vector2 dir = ((Vector2)(target - npcTf.position)).normalized;

                if (visitorAnimator != null)
                {
                    visitorAnimator.SetBool("isMoving", true);
                    visitorAnimator.SetFloat("horizontal", dir.x);
                    visitorAnimator.SetFloat("vertical", dir.y);
                }

                npcTf.position = Vector3.MoveTowards(npcTf.position, target, walkSpeed * Time.deltaTime);

                if (Vector3.Distance(npcTf.position, target) <= 0.05f)
                {
                    npcTf.position = target;
                    walkState = WalkState.StandingAtHouse;
                    if (visitorAnimator != null) visitorAnimator.SetBool("isMoving", false);
                }
            }
            if (walkState == WalkState.WalkingIn || walkState == WalkState.StandingAtHouse)
            {
                RememberVisitor();
            }

            if (walkState == WalkState.WalkingOut)
            {
                Vector3 exit = GetSpawnPosition();
                Vector2 dir = ((Vector2)(exit - npcTf.position)).normalized;

                if (visitorAnimator != null)
                {
                    visitorAnimator.SetBool("isMoving", true);
                    visitorAnimator.SetFloat("horizontal", dir.x);
                    visitorAnimator.SetFloat("vertical", dir.y);
                }

                npcTf.position = Vector3.MoveTowards(npcTf.position, exit, walkSpeed * Time.deltaTime);

                if (Vector3.Distance(npcTf.position, exit) <= 0.08f)
                {
                    if (visitorAnimator != null) visitorAnimator.SetBool("isMoving", false);

                    if (pendingRole.HasValue)
                    {
                        ApplyPendingVisitor();
                    }
                    else
                    {
                        walkState = WalkState.Hidden;
                        SetVisitorVisible(false);
                    }
                }
            }
            else if (walkState == WalkState.StandingAtHouse)
            {
                if (visitorAnimator != null) visitorAnimator.SetBool("isMoving", false);
            }
        }

        private void HandlePlayerSlept(int hours)
        {
            _ = EvaluateVisitorSlotAsync(forceInitialWalk: false);
        }

        private void DismissExpiredVisitor()
        {
            ClearRememberedVisitor();
            bool wasPresent = isVisitorPresent;
            isVisitorPresent = false;
            activeExpiresEpochUtc = 0;
            pendingRole = null;

            var dlg = FindAnyObjectByType<NPCDialogueUI>();
            if (dlg != null && dlg.IsOpen) dlg.Close();
            var merchantUi = FindAnyObjectByType<MerchantUI>();
            if (merchantUi != null && merchantUi.IsOpen) merchantUi.Close();
            var villagerUi = FindAnyObjectByType<VillagerOrderUI>();
            if (villagerUi != null && villagerUi.IsOpen) villagerUi.Close();

            if (wasPresent)
            {
                GameEvents.TriggerNotification("Khách thăm đã rời đi", "Thương nhân / Dân làng sẽ kiểm tra ghé thăm lại ở khung giờ 30 phút (UTC) tiếp theo.");
            }

            if (visitorInteractable != null && walkState != WalkState.Hidden)
            {
                walkState = WalkState.WalkingOut;
            }
            else
            {
                walkState = WalkState.Hidden;
                SetVisitorVisible(false);
            }
        }

        public void SwitchToAlternatingVisitorNow()
        {
            long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            NpcRoleType next = activeRole == NpcRoleType.Merchant ? NpcRoleType.Villager : NpcRoleType.Merchant;
            long nextBucket = Math.Max(currentBucket + 1, nowUtc / 1800L);
            QueueVisitorArrival(
                next,
                next == NpcRoleType.Merchant ? "npc_merchant_lily" : "npc_mayor_elder",
                next == NpcRoleType.Merchant ? "Thương Nhân Lily" : "Trưởng Làng Elder",
                next == NpcRoleType.Merchant
                    ? "Xin chào nông dân! Hôm nay tôi mang hạt giống chọn lọc và thu mua nông sản giá tốt đây!"
                    : "Chào cháu! Dân làng đang đặt mua nông sản tươi theo hóa đơn này nhé!",
                nextBucket,
                nowUtc + 420L,
                forceInitialWalk: false);
        }

        private static ulong SplitMix64(ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private async System.Threading.Tasks.Task EvaluateVisitorSlotAsync(bool forceInitialWalk)
        {
            long utcNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long bucket = utcNow / 1800L;
            if (hasEvaluatedOnce && !forceInitialWalk && bucket == currentBucket) return;
            hasEvaluatedOnce = true;

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && tradingService != null)
            {
                var dto = await tradingService.FetchCurrentNpcVisitorAsync();
                if (this == null) return;
                if (dto != null)
                {
                    if (!dto.Present || dto.RemainingSeconds <= 0 || string.Equals(dto.VisitorRole, "NONE", StringComparison.OrdinalIgnoreCase))
                    {
                        HandleNoVisitorPresent(dto.BucketIndex, forceInitialWalk);
                        return;
                    }

                    NpcRoleType role = string.Equals(dto.VisitorRole, "MERCHANT", StringComparison.OrdinalIgnoreCase)
                        ? NpcRoleType.Merchant
                        : NpcRoleType.Villager;
                    long expiresUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + dto.RemainingSeconds;
                    QueueVisitorArrival(role, dto.NpcCode, dto.NpcName, dto.Greeting, dto.BucketIndex, expiresUtc, forceInitialWalk);
                    return;
                }
            }

            // Offline deterministic UTC 30-min cadence: 50% spawn rate, staying 5-10 minutes
            ulong ub = (ulong)bucket;
            bool spawnsThisWindow = (SplitMix64(ub ^ 0x517CC1B727220A95UL) & 1UL) == 0UL;
            long staySeconds = 300L + (long)(SplitMix64(ub ^ 0x9E3779B97F4A7C15UL) % 301UL);
            long slotStart = bucket * 1800L;
            long visitEnd = slotStart + staySeconds;
            if (!spawnsThisWindow || utcNow < slotStart || utcNow >= visitEnd)
            {
                HandleNoVisitorPresent(bucket, forceInitialWalk);
                return;
            }

            bool isMerchant = (SplitMix64(ub ^ 0xD6E8FEB86659FD93UL) & 1UL) == 0UL;
            NpcRoleType chosen = isMerchant ? NpcRoleType.Merchant : NpcRoleType.Villager;
            long stayMins = Math.Max(5L, (long)Math.Round(staySeconds / 60.0));
            QueueVisitorArrival(
                chosen,
                chosen == NpcRoleType.Merchant ? "npc_merchant_lily" : "npc_mayor_elder",
                chosen == NpcRoleType.Merchant ? "Thương Nhân Lily" : "Trưởng Làng Elder",
                chosen == NpcRoleType.Merchant
                    ? $"Xin chào! Chuyến này tôi ghé khoảng {stayMins} phút với một số mặt hàng chọn lọc!"
                    : $"Chào cháu! Tôi ghé khoảng {stayMins} phút để gom hóa đơn nông sản cho làng!",
                bucket,
                visitEnd,
                forceInitialWalk);
        }

        private void HandleNoVisitorPresent(long bucket, bool forceImmediateHide)
        {
            currentBucket = bucket;
            if (!isVisitorPresent && (forceImmediateHide || walkState == WalkState.Hidden))
            {
                ClearRememberedVisitor();
                pendingRole = null;
                activeExpiresEpochUtc = 0;
                walkState = WalkState.Hidden;
                SetVisitorVisible(false);
                return;
            }

            DismissExpiredVisitor();
        }

        private void QueueVisitorArrival(NpcRoleType role, string code, string dispName, string greeting, long bucket, long expiresAtUtc, bool forceInitialWalk)
        {
            if (this == null) return;
            bool wasPresent = isVisitorPresent && currentBucket == bucket && activeRole == role;
            restoreRememberedPosition =
                hasRememberedPosition &&
                rememberedSessionKey == CurrentSessionKey() &&
                rememberedBucket == bucket &&
                rememberedRole.HasValue && rememberedRole.Value == role &&
                string.Equals(rememberedCode, code, StringComparison.Ordinal) &&
                rememberedExpiresAtUtc > DateTimeOffset.UtcNow.ToUnixTimeSeconds() &&
                (rememberedWalkState == WalkState.WalkingIn || rememberedWalkState == WalkState.StandingAtHouse);
            currentBucket = bucket;
            pendingRole = role;
            pendingCode = code;
            pendingName = dispName;
            pendingGreeting = greeting;
            pendingExpiresAtUtc = expiresAtUtc;

            if (wasPresent && walkState == WalkState.StandingAtHouse && !restoreRememberedPosition)
            {
                activeExpiresEpochUtc = expiresAtUtc;
                pendingRole = null;
                if (visitorInteractable != null)
                {
                    visitorInteractable.Configure(code, activeRole, dispName, greeting, activeExpiresEpochUtc);
                }
                RememberVisitor();
                return;
            }

            if (forceInitialWalk || restoreRememberedPosition || walkState == WalkState.Hidden || walkState == WalkState.WalkingIn)
            {
                ApplyPendingVisitor();
            }
            else
            {
                walkState = WalkState.WalkingOut;
            }

            if (!forceInitialWalk && !restoreRememberedPosition)
            {
                long minsLeft = Math.Max(1L, (expiresAtUtc - DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 59L) / 60L);
                GameEvents.TriggerNotification($"{dispName} đã ghé thăm!", $"NPC sẽ ở lại khoảng {minsLeft} phút trước khi rời đi.");
            }
        }

        private void ApplyPendingVisitor()
        {
            if (pendingRole.HasValue) activeRole = pendingRole.Value;
            pendingRole = null;
            isVisitorPresent = true;
            activeExpiresEpochUtc = pendingExpiresAtUtc;

            if (activeRole == NpcRoleType.Villager)
            {
                if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
                    _ = villagerController?.RefreshOrdersAsync();
                else
                    villagerController?.SeedOfflineInvoiceForBucket(currentBucket);
            }
            else if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
            {
                var merchantCtrl = FindAnyObjectByType<MerchantController>();
                if (merchantCtrl != null) _ = merchantCtrl.RefreshMarketPricesAsync();
            }

            bool restore = restoreRememberedPosition && hasRememberedPosition;
            restoreRememberedPosition = false;

            SetVisitorVisible(true);
            if (visitorInteractable != null)
            {
                visitorInteractable.Configure(pendingCode, activeRole, pendingName, pendingGreeting, activeExpiresEpochUtc);
                visitorInteractable.transform.position = restore ? rememberedPosition : GetSpawnPosition();
            }
            if (visitorRenderer != null)
            {
                visitorRenderer.color = activeRole == NpcRoleType.Merchant ? merchantTint : villagerTint;
            }
            walkState = restore ? rememberedWalkState : WalkState.WalkingIn;
            if (visitorAnimator != null)
            {
                visitorAnimator.SetBool("isMoving", walkState == WalkState.WalkingIn);
            }
            RememberVisitor();
        }
    }
}
