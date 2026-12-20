using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace FarmLife.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Audio Clips (Optional)")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private AudioClip plantSfx;
        [SerializeField] private AudioClip waterSfx;
        [SerializeField] private AudioClip harvestSfx;
        [SerializeField] private AudioClip tillSfx;
        [SerializeField] private AudioClip levelUpSfx;
        [SerializeField] private AudioClip emergencySfx;
        [SerializeField] private AudioClip coinSfx;

        [Header("Volume Controls")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.8f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1.0f;

        [Header("Playlist (Resources/Audio/Music)")]
        [SerializeField] private bool shufflePlaylist = true;
        [SerializeField] private float fadeSeconds = 1.5f;

        private readonly List<AudioClip> playlist = new();
        private readonly Dictionary<string, AudioClip> sfxCache = new();
        private int currentTrackIndex = -1;
        private float fadeFactor = 1f;
        private bool isFading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => EnsureExists();
        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();

            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            sfxSource.spatialBlend = 0f;
            masterVolume = PlayerPrefs.GetFloat("farmlife_vol_master", 1f);
            musicVolume = PlayerPrefs.GetFloat("farmlife_vol_music", 0.8f);
            sfxVolume = PlayerPrefs.GetFloat("farmlife_vol_sfx", 1f);
            ApplyVolumes();
            LoadPlaylist();
            PlayNextMusic(randomStart: true);
        }

        public static AudioManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioManager");
            return go.AddComponent<AudioManager>();
        }

        private void OnEnable()
        {
            GameEvents.OnCropPlanted += HandlePlanted;
            GameEvents.OnPlotWatered += HandleWatered;
            GameEvents.OnCropHarvested += HandleHarvested;
            GameEvents.OnPlotCleared += HandleCleared;
            GameEvents.OnPlayerLevelUp += HandleLevelUp;
            GameEvents.OnEmergencyExhaustion += HandleEmergency;
            GameEvents.OnCoinsChanged += HandleCoins;
        }

        private void OnDisable()
        {
            GameEvents.OnCropPlanted -= HandlePlanted;
            GameEvents.OnPlotWatered -= HandleWatered;
            GameEvents.OnCropHarvested -= HandleHarvested;
            GameEvents.OnPlotCleared -= HandleCleared;
            GameEvents.OnPlayerLevelUp -= HandleLevelUp;
            GameEvents.OnEmergencyExhaustion -= HandleEmergency;
            GameEvents.OnCoinsChanged -= HandleCoins;
        }

        private void HandlePlanted(string p, string c, bool g) => PlaySound(plantSfx);
        private void HandleWatered(string p) => PlaySound(waterSfx);
        private void HandleHarvested(string p, string c, int a, bool g) => PlaySound(harvestSfx);
        private void HandleCleared(string p) => PlaySound(tillSfx);
        private void HandleLevelUp(int lvl) => PlaySound(levelUpSfx);
        private void HandleEmergency(long fee) => PlaySound(emergencySfx);
        private void HandleCoins(long total, long delta) { if (delta > 0) PlaySound(coinSfx); }

        private void Start()
        {
            if (playlist.Count > 0 && !musicSource.isPlaying)
                PlayNextMusic(randomStart: true);
        }

        private void Update()
        {
            if (playlist.Count <= 1 || isFading || musicSource == null || !musicSource.isPlaying)
                return;
            AudioClip clip = musicSource.clip;
            if (clip != null && clip.length - musicSource.time <= fadeSeconds)
                StartCoroutine(FadeToNextTrack());
        }

        public void PlaySound(AudioClip clip)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip, masterVolume * sfxVolume);
            }
        }

        public void SetMasterVolume(float vol)
        {
            masterVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat("farmlife_vol_master", masterVolume);
            ApplyVolumes();
        }

        public void SetMusicVolume(float vol)
        {
            musicVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat("farmlife_vol_music", musicVolume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float vol)
        {
            sfxVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat("farmlife_vol_sfx", sfxVolume);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = masterVolume * musicVolume;
            if (sfxSource != null) sfxSource.volume = masterVolume * sfxVolume;
        }

        private void LoadPlaylist()
        {
            playlist.Clear();
            playlist.AddRange(Resources.LoadAll<AudioClip>("Audio/Music"));
            playlist.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
            Debug.Log($"[Audio] Playlist count = {playlist.Count}");
            if (playlist.Count == 0 && backgroundMusic != null)
                playlist.Add(backgroundMusic);
            if (musicSource != null)
                musicSource.loop = playlist.Count <= 1;
        }

        public void PlayNextMusic(bool randomStart = false)
        {
            if (playlist.Count == 0 || musicSource == null) return;
            if (playlist.Count == 1)
            {
                currentTrackIndex = 0;
            }
            else if (shufflePlaylist || randomStart)
            {
                int next;
                do { next = Random.Range(0, playlist.Count); }
                while (next == currentTrackIndex);
                currentTrackIndex = next;
            }
            else
            {
                currentTrackIndex = (currentTrackIndex + 1) % playlist.Count;
            }
            musicSource.clip = playlist[currentTrackIndex];
            musicSource.loop = playlist.Count <= 1;
            musicSource.Play();
            Debug.Log($"[Audio] Playing {musicSource.clip.name}, isPlaying={musicSource.isPlaying}, volume={musicSource.volume}, spatial={musicSource.spatialBlend}");
        }

        public void PlayMusicByName(string clipName)
        {
            int index = playlist.FindIndex(c => c.name == clipName);
            if (index < 0 || index == currentTrackIndex) return;
            currentTrackIndex = index;
            musicSource.clip = playlist[index];
            musicSource.loop = playlist.Count <= 1;
            musicSource.Play();
        }

        private IEnumerator FadeToNextTrack()
        {
            isFading = true;
            float half = Mathf.Max(0.1f, fadeSeconds * 0.5f);
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                fadeFactor = 1f - t / half;
                ApplyVolumes();
                yield return null;
            }
            PlayNextMusic();
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                fadeFactor = t / half;
                ApplyVolumes();
                yield return null;
            }
            fadeFactor = 1f;
            ApplyVolumes();
            isFading = false;
        }

        public void PlaySfx(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return;
            if (!sfxCache.TryGetValue(clipName, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("Audio/SFX/" + clipName);
                sfxCache[clipName] = clip;
            }
            PlaySound(clip);
        }
    }
}
