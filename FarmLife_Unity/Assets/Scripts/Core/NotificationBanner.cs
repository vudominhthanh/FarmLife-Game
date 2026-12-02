using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Core
{
    public class NotificationBanner : MonoBehaviour
    {
        public static NotificationBanner Instance { get; private set; }

        [Header("Banner Elements")]
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Image background;
        [SerializeField] private float displayDuration = 3.5f;

        private readonly Queue<(string title, string msg)> notificationQueue = new();
        private bool isShowing = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (bannerPanel != null) bannerPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnNotificationPosted += EnqueueNotification;
        }

        private void OnDisable()
        {
            GameEvents.OnNotificationPosted -= EnqueueNotification;
        }

        public void EnqueueNotification(string title, string msg)
        {
            notificationQueue.Enqueue((title, msg));
            if (!isShowing)
            {
                StartCoroutine(ProcessNotificationQueue());
            }
        }

        private IEnumerator ProcessNotificationQueue()
        {
            isShowing = true;

            while (notificationQueue.Count > 0)
            {
                var item = notificationQueue.Dequeue();

                if (titleText != null) titleText.text = item.title;
                if (messageText != null) messageText.text = item.msg;
                if (bannerPanel != null) bannerPanel.SetActive(true);
                else Debug.Log($"[Notification] {item.title}: {item.msg}");

                yield return new WaitForSecondsRealtime(displayDuration);

                if (bannerPanel != null) bannerPanel.SetActive(false);
                yield return new WaitForSecondsRealtime(0.2f);
            }

            isShowing = false;
        }
    }
}
