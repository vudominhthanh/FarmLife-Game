using System;
using FarmLife.Core;
using UnityEngine;

namespace FarmLife.TimeSystem
{
    /// <summary>
    /// He thong thoi tiet theo thoi gian thuc, cung co che voi thuong nhan ghe tham:
    /// chia thoi gian UTC thanh cac khung 10 phut. Moi khung quay so xac dinh
    /// (deterministic theo chi so khung + mua) nen moi nguoi choi cung mua se thay
    /// cung mot thoi tiet, khong can server quyet dinh.
    ///
    /// Ti le xuat hien thoi tiet dac biet trong mot khung 10 phut (thap):
    ///   Xuan: mua 18%, bao 3% | Ha: mua 12%, bao 5%
    ///   Thu : mua 22%, bao 4% | Dong: tuyet 20%, bao 3%
    /// Neu trung, mua/tuyet/bao keo dai 4-7 phut thuc, truoc va sau co 1 phut nhieu may
    /// lam dau hieu chuyen tiep. Cac khung con lai: 30% nhieu may, 70% nang.
    /// </summary>
    public class WeatherController : MonoBehaviour
    {
        public static WeatherController Instance { get; private set; }

        private const long BucketSeconds = 600;          // 10 phut thuc
        private const long TransitionSeconds = 60;       // 1 phut nhieu may truoc/sau
        private const float PollIntervalSeconds = 1f;

        private float pollTimer;
        private bool hasEvaluatedOnce;
        private WeatherType currentWeather = WeatherType.Sunny;
        private WeatherType? debugOverride;
        private long debugOverrideUntilUtc;

        public WeatherType CurrentWeather => currentWeather;
        public long NextBucketStartUtc => (DateTimeOffset.UtcNow.ToUnixTimeSeconds() / BucketSeconds + 1) * BucketSeconds;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start() => Evaluate(notify: false);

        private void Update()
        {
            pollTimer += Time.unscaledDeltaTime;
            if (pollTimer < PollIntervalSeconds) return;
            pollTimer = 0f;
            Evaluate(notify: true);
        }

        private void Evaluate(bool notify)
        {
            long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var season = TimeController.Instance != null ? TimeController.Instance.CurrentSeason : Season.Spring;

            WeatherType desired;
            if (debugOverride.HasValue && nowUtc < debugOverrideUntilUtc)
            {
                desired = debugOverride.Value;
            }
            else
            {
                debugOverride = null;
                desired = WeatherAt(nowUtc, season);
            }

            if (hasEvaluatedOnce && desired == currentWeather) return;

            var previous = currentWeather;
            currentWeather = desired;
            hasEvaluatedOnce = true;

            // Day vao lich game de HUD, FarmingController (tu tuoi khi mua) va
            // DayNightLighting cung nhan duoc qua GameEvents nhu truoc.
            TimeController.EnsureExists().SyncFarmSeasonAndWeather(null, desired.ToString());

            if (notify && IsSpecial(desired) && !IsSpecial(previous))
            {
                GameEvents.TriggerNotification("Thời tiết thay đổi", NotificationText(desired));
            }
        }

        /// <summary>Thoi tiet tai mot moc UTC, xac dinh hoan toan boi khung + mua.</summary>
        public static WeatherType WeatherAt(long utcSeconds, Season season)
        {
            long bucket = utcSeconds / BucketSeconds;
            long secondInBucket = utcSeconds % BucketSeconds;
            var rng = new DeterministicRandom(Hash(bucket, season));

            float specialChance = season switch
            {
                Season.Spring => 0.21f,
                Season.Summer => 0.17f,
                Season.Autumn => 0.26f,
                Season.Winter => 0.23f,
                _ => 0.15f
            };

            if (rng.NextFloat() < specialChance)
            {
                var special = PickSpecial(rng, season);
                long duration = 240 + (long)(rng.NextFloat() * 180); // 4-7 phut
                long latestStart = BucketSeconds - TransitionSeconds - duration;
                long start = TransitionSeconds + (long)(rng.NextFloat() * Math.Max(1, latestStart - TransitionSeconds));
                long end = start + duration;

                if (secondInBucket >= start && secondInBucket < end) return special;
                if (secondInBucket >= start - TransitionSeconds && secondInBucket < end + TransitionSeconds)
                    return WeatherType.Cloudy;
                return WeatherType.Sunny;
            }

            return rng.NextFloat() < 0.30f ? WeatherType.Cloudy : WeatherType.Sunny;
        }

        private static WeatherType PickSpecial(DeterministicRandom rng, Season season)
        {
            float roll = rng.NextFloat();
            return season switch
            {
                // Ti le bao trong nhom dac biet: Xuan 3/21, Ha 5/17, Thu 4/26, Dong 3/23.
                Season.Spring => roll < 0.143f ? WeatherType.Stormy : WeatherType.Rainy,
                Season.Summer => roll < 0.294f ? WeatherType.Stormy : WeatherType.Rainy,
                Season.Autumn => roll < 0.154f ? WeatherType.Stormy : WeatherType.Rainy,
                Season.Winter => roll < 0.130f ? WeatherType.Stormy : WeatherType.Snow,
                _ => WeatherType.Rainy
            };
        }

        private static bool IsSpecial(WeatherType weather) =>
            weather == WeatherType.Rainy || weather == WeatherType.Stormy || weather == WeatherType.Snow;

        private static string NotificationText(WeatherType weather) => weather switch
        {
            WeatherType.Rainy => "Trời bắt đầu mưa. Cây ngoài trời sẽ được tưới tự động.",
            WeatherType.Stormy => "Bão đang đến! Cây ngoài trời vẫn được tưới, hãy cẩn thận.",
            WeatherType.Snow => "Tuyết bắt đầu rơi.",
            _ => "Thời tiết đã thay đổi."
        };

        private static ulong Hash(long bucket, Season season)
        {
            ulong x = (ulong)bucket * 0x9E3779B97F4A7C15UL ^ (ulong)((int)season + 1) * 0xBF58476D1CE4E5B9UL;
            x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL;
            x ^= x >> 27; x *= 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return x;
        }

        private struct DeterministicRandom
        {
            private ulong state;
            public DeterministicRandom(ulong seed) => state = seed == 0 ? 0x123456789ABCDEFUL : seed;

            public float NextFloat()
            {
                state ^= state << 13;
                state ^= state >> 7;
                state ^= state << 17;
                return (state >> 40) / (float)(1UL << 24);
            }
        }

        // ===== Test hieu ung ma khong phai cho quay so (chuot phai component trong Inspector) =====

        [ContextMenu("Test Weather/Rain 2 Minutes")] private void TestRain() => SetDebugOverride(WeatherType.Rainy);
        [ContextMenu("Test Weather/Storm 2 Minutes")] private void TestStorm() => SetDebugOverride(WeatherType.Stormy);
        [ContextMenu("Test Weather/Snow 2 Minutes")] private void TestSnow() => SetDebugOverride(WeatherType.Snow);
        [ContextMenu("Test Weather/Cloudy 2 Minutes")] private void TestCloudy() => SetDebugOverride(WeatherType.Cloudy);
        [ContextMenu("Test Weather/Clear Override")] private void ClearOverride()
        {
            debugOverride = null;
            Evaluate(notify: false);
        }

        private void SetDebugOverride(WeatherType weather)
        {
            debugOverride = weather;
            debugOverrideUntilUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 120;
            Evaluate(notify: false);
        }
    }
}
