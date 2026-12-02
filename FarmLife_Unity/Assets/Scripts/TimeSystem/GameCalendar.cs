using System;
using FarmLife.Core;
using UnityEngine;

namespace FarmLife.TimeSystem
{
    [Serializable]
    public class GameCalendar
    {
        [SerializeField] private int currentMinute = 360; // 06:00 AM
        [SerializeField] private int currentDay = 1;
        [SerializeField] private Season currentSeason = Season.Spring;
        [SerializeField] private int currentYear = 1;
        [SerializeField] private WeatherType currentWeather = WeatherType.Sunny;

        public int CurrentMinute => currentMinute;
        public int CurrentHour => (currentMinute / GameConstants.GAME_MINUTES_PER_HOUR) % GameConstants.GAME_HOURS_PER_DAY;
        public int MinuteOfHour => currentMinute % GameConstants.GAME_MINUTES_PER_HOUR;
        public int CurrentDay => currentDay;
        public Season CurrentSeason => currentSeason;
        public int CurrentYear => currentYear;
        public WeatherType CurrentWeather => currentWeather;

        public void SetState(int minute, int day, Season season, int year, WeatherType weather)
        {
            currentMinute = minute;
            currentDay = Mathf.Max(1, day);
            currentSeason = season;
            currentYear = Mathf.Max(1, year);
            currentWeather = weather;
        }

        public void SyncSeasonAndWeather(string seasonStr, string weatherStr)
        {
            if (!string.IsNullOrEmpty(seasonStr) && Enum.TryParse(seasonStr, true, out Season s))
            {
                if (currentSeason != s)
                {
                    currentSeason = s;
                    GameEvents.TriggerSeasonChanged(currentSeason);
                }
            }
            if (!string.IsNullOrEmpty(weatherStr) && Enum.TryParse(weatherStr, true, out WeatherType w))
            {
                if (currentWeather != w)
                {
                    currentWeather = w;
                    GameEvents.TriggerWeatherChanged(currentWeather);
                }
            }
        }

        public bool AdvanceMinutes(int minutes)
        {
            currentMinute += minutes;
            bool dayChanged = false;

            while (currentMinute >= GameConstants.GAME_MINUTES_PER_DAY)
            {
                currentMinute -= GameConstants.GAME_MINUTES_PER_DAY;
                currentDay++;
                dayChanged = true;

                if (currentDay > GameConstants.DAYS_PER_SEASON)
                {
                    currentDay = 1;
                    int nextSeason = (int)currentSeason + 1;
                    if (nextSeason >= GameConstants.SEASONS_PER_YEAR)
                    {
                        nextSeason = 0;
                        currentYear++;
                    }
                    currentSeason = (Season)nextSeason;
                    GameEvents.TriggerSeasonChanged(currentSeason);
                }

                currentWeather = GenerateWeatherForSeason(currentSeason);
                GameEvents.TriggerWeatherChanged(currentWeather);
                GameEvents.TriggerDayChanged(currentDay, currentSeason, currentYear);
            }

            return dayChanged;
        }

        public WeatherType GenerateWeatherForSeason(Season season)
        {
            float roll = UnityEngine.Random.value;
            return season switch
            {
                Season.Spring => roll < 0.70f ? WeatherType.Sunny : (roll < 0.95f ? WeatherType.Rainy : WeatherType.Stormy),
                Season.Summer => roll < 0.75f ? WeatherType.Sunny : (roll < 0.90f ? WeatherType.Rainy : WeatherType.Stormy),
                Season.Autumn => roll < 0.60f ? WeatherType.Sunny : (roll < 0.95f ? WeatherType.Rainy : WeatherType.Stormy),
                Season.Winter => roll < 0.40f ? WeatherType.Sunny : (roll < 0.90f ? WeatherType.Snow : WeatherType.Stormy),
                _ => WeatherType.Sunny
            };
        }
    }
}
