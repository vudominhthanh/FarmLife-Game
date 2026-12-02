using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.HUD
{
    public enum DrawerEdge
    {
        Left = 0,
        Right = 1
    }

    /// <summary>
    /// Collapsible Left/Right side-drawer that docks a UI panel (QuestBar / ChatBar) at the viewport edge
    /// with a protruding arrow tab so clicking opens/collapses smoothly without hiding the toggle button.
    /// </summary>
    public class SideDrawerPanel : MonoBehaviour
    {
        [Header("Drawer Settings")]
        [SerializeField] private DrawerEdge edge = DrawerEdge.Left;
        [SerializeField] private RectTransform drawerRect;
        [SerializeField] private Button toggleButton;
        [SerializeField] private TMP_Text arrowLabel;
        [SerializeField] private TMP_Text badgeLabel;
        [SerializeField] private bool startOpen = false;
        [SerializeField] private float openMargin = 8f;
        [SerializeField] private float slideSpeed = 12f;

        private bool isOpen;
        private float currentX;
        private float targetX;
        private bool initialized;

        public bool IsOpen => isOpen;
        public DrawerEdge Edge => edge;
        public event Action<bool> OnStateChanged;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void Configure(DrawerEdge targetEdge, RectTransform rect, Button btn, TMP_Text arrowTxt, bool openInitially = false)
        {
            edge = targetEdge;
            drawerRect = rect;
            toggleButton = btn;
            arrowLabel = arrowTxt;
            startOpen = openInitially;
            initialized = false;
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (initialized) return;
            if (drawerRect == null) drawerRect = GetComponent<RectTransform>();
            if (drawerRect == null) return;

            ApplyEdgeAnchors();
            EnsureToggleButton();

            isOpen = startOpen;
            targetX = ComputeTargetX(isOpen);
            currentX = targetX;
            SetAnchoredX(currentX);
            UpdateArrowVisual();
            initialized = true;
        }

        private void Update()
        {
            if (!initialized || drawerRect == null) return;
            if (Mathf.Abs(currentX - targetX) <= 0.5f)
            {
                if (!Mathf.Approximately(currentX, targetX))
                {
                    currentX = targetX;
                    SetAnchoredX(currentX);
                }
                return;
            }

            currentX = Mathf.Lerp(currentX, targetX, Mathf.Clamp01(Time.unscaledDeltaTime * slideSpeed));
            SetAnchoredX(currentX);
        }

        public void Toggle() => SetOpen(!isOpen);
        public void Open() => SetOpen(true);
        public void Close() => SetOpen(false);

        public void SetOpen(bool open, bool instant = false)
        {
            InitializeIfNeeded();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            isOpen = open;
            targetX = ComputeTargetX(isOpen);
            if (instant)
            {
                currentX = targetX;
                SetAnchoredX(currentX);
            }
            UpdateArrowVisual();
            OnStateChanged?.Invoke(isOpen);
        }

        public void SetBadgeCount(int count)
        {
            if (badgeLabel == null) return;
            badgeLabel.gameObject.SetActive(count > 0 && !isOpen);
            if (count > 0) badgeLabel.text = count > 9 ? "9+" : count.ToString();
        }

        private float ComputeTargetX(bool open)
        {
            float width = drawerRect != null && drawerRect.rect.width > 10f ? drawerRect.rect.width : 280f;
            if (edge == DrawerEdge.Left)
            {
                return open ? openMargin : -width;
            }
            return open ? -openMargin : width;
        }

        private void SetAnchoredX(float x)
        {
            if (drawerRect == null) return;
            var pos = drawerRect.anchoredPosition;
            pos.x = x;
            drawerRect.anchoredPosition = pos;
        }

        private void ApplyEdgeAnchors()
        {
            float savedY = drawerRect.anchoredPosition.y;
            Vector2 size = drawerRect.sizeDelta;
            if (size.x <= 1f) size.x = 280f;
            if (size.y <= 1f) size.y = 320f;

            if (edge == DrawerEdge.Left)
            {
                drawerRect.anchorMin = new Vector2(0f, 0.5f);
                drawerRect.anchorMax = new Vector2(0f, 0.5f);
                drawerRect.pivot = new Vector2(0f, 0.5f);
            }
            else
            {
                drawerRect.anchorMin = new Vector2(1f, 0.5f);
                drawerRect.anchorMax = new Vector2(1f, 0.5f);
                drawerRect.pivot = new Vector2(1f, 0.5f);
            }
            drawerRect.sizeDelta = size;
            drawerRect.anchoredPosition = new Vector2(drawerRect.anchoredPosition.x, savedY);
        }

        private void EnsureToggleButton()
        {
            if (toggleButton == null)
            {
                var existing = drawerRect.Find("DrawerToggleTab");
                if (existing != null)
                {
                    toggleButton = existing.GetComponent<Button>();
                    arrowLabel = existing.GetComponentInChildren<TMP_Text>(true);
                }
                else
                {
                    var tabGo = new GameObject("DrawerToggleTab", typeof(RectTransform), typeof(Image), typeof(Button));
                    tabGo.transform.SetParent(drawerRect, false);
                    var tabImg = tabGo.GetComponent<Image>();
                    tabImg.color = new Color(0.24f, 0.16f, 0.10f, 0.92f);

                    toggleButton = tabGo.GetComponent<Button>();
                    var tabRect = tabGo.GetComponent<RectTransform>();
                    tabRect.sizeDelta = new Vector2(38f, 76f);
                    if (edge == DrawerEdge.Left)
                    {
                        tabRect.anchorMin = new Vector2(1f, 0.5f);
                        tabRect.anchorMax = new Vector2(1f, 0.5f);
                        tabRect.pivot = new Vector2(0f, 0.5f);
                    }
                    else
                    {
                        tabRect.anchorMin = new Vector2(0f, 0.5f);
                        tabRect.anchorMax = new Vector2(0f, 0.5f);
                        tabRect.pivot = new Vector2(1f, 0.5f);
                    }
                    tabRect.anchoredPosition = Vector2.zero;

                    var txtGo = new GameObject("ArrowLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                    txtGo.transform.SetParent(tabGo.transform, false);
                    var txtRect = txtGo.GetComponent<RectTransform>();
                    txtRect.anchorMin = Vector2.zero;
                    txtRect.anchorMax = Vector2.one;
                    txtRect.sizeDelta = Vector2.zero;

                    var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.fontSize = 24f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = new Color(1f, 0.94f, 0.78f, 1f);
                    arrowLabel = tmp;
                }
            }

            if (toggleButton != null)
            {
                toggleButton.onClick.RemoveListener(Toggle);
                toggleButton.onClick.AddListener(Toggle);
            }
        }

        private void UpdateArrowVisual()
        {
            if (arrowLabel == null) return;
            if (edge == DrawerEdge.Left)
            {
                arrowLabel.text = isOpen ? "<" : ">";
            }
            else
            {
                arrowLabel.text = isOpen ? ">" : "<";
            }
        }
    }
}
