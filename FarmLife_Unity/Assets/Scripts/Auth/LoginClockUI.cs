using System;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace FarmLife.Auth
{
    /// <summary>
    /// Updates Timetext (Hour, Minute, DayText, DayNumber, NothingText) in Login.unity with live clock & English 3-letter weekday.
    /// </summary>
    public class LoginClockUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text hourText;
        [SerializeField] private TMP_Text minuteText;
        [SerializeField] private TMP_Text dayNameText;
        [SerializeField] private TMP_Text dayNumberText;
        [SerializeField] private TMP_Text subtitleText;

        private void Awake()
        {
            AutoResolve();
        }

        private void OnEnable()
        {
            AutoResolve();
            RefreshClock();
        }

        private void Update()
        {
            if (Time.frameCount % 20 == 0) RefreshClock();
        }

        private void AutoResolve()
        {
            if (hourText == null) hourText = transform.Find("TImeDot/Hour")?.GetComponent<TMP_Text>();
            if (minuteText == null) minuteText = transform.Find("TImeDot/Minute")?.GetComponent<TMP_Text>();
            if (dayNameText == null) dayNameText = transform.Find("DayText")?.GetComponent<TMP_Text>();
            if (dayNumberText == null) dayNumberText = transform.Find("DayText/DayNumber")?.GetComponent<TMP_Text>();
            if (subtitleText == null) subtitleText = transform.Find("NothingText")?.GetComponent<TMP_Text>();
        }

        private void RefreshClock()
        {
            var now = DateTime.Now;
            if (hourText != null) hourText.text = now.ToString("HH");
            if (minuteText != null) minuteText.text = now.ToString("mm");
            if (dayNameText != null) dayNameText.text = now.ToString("ddd", CultureInfo.InvariantCulture);
            if (dayNumberText != null) dayNumberText.text = now.Day.ToString("D2");
            if (subtitleText != null) subtitleText.text = now.ToString("ddd, dd/MM", CultureInfo.InvariantCulture);
        }
    }
}
