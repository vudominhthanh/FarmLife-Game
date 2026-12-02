using FarmLife.Core;
using UnityEngine;

namespace FarmLife.TimeSystem
{
    public class TimeController : MonoBehaviour
    {
        public static TimeController Instance { get; private set; }

        [SerializeField] private GameCalendar calendar = new();
        [SerializeField] private float timeScaleMultiplier = 1.0f;

        private float secondAccumulator = 0f;

        public GameCalendar Calendar => calendar;
        public int CurrentMinute => calendar.CurrentMinute;
        public int CurrentHour => calendar.CurrentHour;
        public int MinuteOfHour => calendar.MinuteOfHour;
        public int CurrentDay => calendar.CurrentDay;
        public Season CurrentSeason => calendar.CurrentSeason;
        public int CurrentYear => calendar.CurrentYear;
        public WeatherType CurrentWeather => calendar.CurrentWeather;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static TimeController EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("TimeController");
            return go.AddComponent<TimeController>();
        }

        private void Start() => PublishTimeEvent();

        private void Update()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;

            secondAccumulator += Time.deltaTime * timeScaleMultiplier;
            if (secondAccumulator >= GameConstants.REAL_SECONDS_PER_GAME_MINUTE)
            {
                int minutesPassed = (int)(secondAccumulator / GameConstants.REAL_SECONDS_PER_GAME_MINUTE);
                secondAccumulator -= minutesPassed * GameConstants.REAL_SECONDS_PER_GAME_MINUTE;
                calendar.AdvanceMinutes(minutesPassed);
                PublishTimeEvent();
            }
        }

        public void Sleep(int hours = GameConstants.SLEEP_DURATION_HOURS)
        {
            calendar.AdvanceMinutes(hours * GameConstants.GAME_MINUTES_PER_HOUR);
            secondAccumulator = 0f;
            PublishTimeEvent();
            GameEvents.TriggerPlayerSlept(hours);
            GameEvents.TriggerNotification("Giấc ngủ ngon lành", $"Bạn đã ngủ {hours} tiếng. Năng lượng được phục hồi hoàn toàn!");
        }

        public void FastForward(int minutes)
        {
            calendar.AdvanceMinutes(minutes);
            secondAccumulator = 0f;
            PublishTimeEvent();
        }

        public void SetTimeState(int minute, int day, Season season, int year, WeatherType weather)
        {
            calendar.SetState(minute, day, season, year, weather);
            secondAccumulator = 0f;
            PublishTimeEvent();
        }

        public void SyncFarmSeasonAndWeather(string seasonStr, string weatherStr)
        {
            calendar.SyncSeasonAndWeather(seasonStr, weatherStr);
            PublishTimeEvent();
        }

        private void PublishTimeEvent()
        {
            GameEvents.TriggerTimeAdvanced(
                calendar.CurrentMinute,
                calendar.CurrentHour,
                calendar.CurrentDay,
                calendar.CurrentSeason,
                calendar.CurrentYear,
                calendar.CurrentWeather
            );
        }

        public string GetFormattedTime()
        {
            int h = calendar.CurrentHour;
            int m = calendar.MinuteOfHour;
            string ampm = h >= 12 ? "PM" : "AM";
            int displayH = h % 12;
            if (displayH == 0) displayH = 12;
            return $"{displayH:D2}:{m:D2} {ampm}";
        }

        public string GetFormattedDate()
        {
            string seasonName = calendar.CurrentSeason switch
            {
                Season.Spring => "Mùa Xuân",
                Season.Summer => "Mùa Hạ",
                Season.Autumn => "Mùa Thu",
                Season.Winter => "Mùa Đông",
                _ => "Mùa Xuân"
            };
            return $"{seasonName} - Ngày {calendar.CurrentDay}, Năm {calendar.CurrentYear}";
        }
    }
}
