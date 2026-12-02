using UnityEngine;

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
            masterVolume = PlayerPrefs.GetFloat("farmlife_vol_master", 1f);
            musicVolume = PlayerPrefs.GetFloat("farmlife_vol_music", 0.8f);
            sfxVolume = PlayerPrefs.GetFloat("farmlife_vol_sfx", 1f);
            ApplyVolumes();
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
            if (backgroundMusic != null && !musicSource.isPlaying)
            {
                musicSource.clip = backgroundMusic;
                musicSource.Play();
            }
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
    }
}
