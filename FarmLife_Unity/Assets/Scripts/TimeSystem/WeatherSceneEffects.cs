using FarmLife.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.TimeSystem
{
    /// <summary>
    /// Hieu ung scene cho thoi tiet: hat mua, bong tuyet, gio bao, chop va lop phu toi.
    /// Particle duoc dung bang code luc chay, khong can prefab hay sprite ngoai.
    /// Gan cung object voi WeatherController bang menu FarmLife > Setup Weather System.
    /// </summary>
    public class WeatherSceneEffects : MonoBehaviour
    {
        [Header("Overlays (setup tool tu gan)")]
        [SerializeField] private Image dimOverlay;
        [SerializeField] private Image lightningOverlay;

        private ParticleSystem rainParticles;
        private ParticleSystem snowParticles;
        private WeatherType currentWeather = WeatherType.Sunny;
        private float targetDimAlpha;
        private float lightningAlpha;
        private float nextLightningAt;

        private void Awake()
        {
            rainParticles = CreateRainParticles();
            snowParticles = CreateSnowParticles();
            SetEmission(rainParticles, false);
            SetEmission(snowParticles, false);
            if (lightningOverlay != null) SetOverlayAlpha(lightningOverlay, 0f);
        }

        private void OnEnable() => GameEvents.OnWeatherChanged += ApplyWeather;
        private void OnDisable() => GameEvents.OnWeatherChanged -= ApplyWeather;

        private void Start()
        {
            var weather = WeatherController.Instance != null
                ? WeatherController.Instance.CurrentWeather
                : (TimeController.Instance != null ? TimeController.Instance.CurrentWeather : WeatherType.Sunny);
            ApplyWeather(weather);
        }

        public void ApplyWeather(WeatherType weather)
        {
            currentWeather = weather;

            bool raining = weather == WeatherType.Rainy || weather == WeatherType.Stormy;
            SetEmission(rainParticles, raining);
            SetEmission(snowParticles, weather == WeatherType.Snow);

            if (rainParticles != null)
            {
                var emission = rainParticles.emission;
                emission.rateOverTime = weather == WeatherType.Stormy ? 900f : 420f;
                var velocity = rainParticles.velocityOverLifetime;
                velocity.x = weather == WeatherType.Stormy ? -5f : -2f;
            }

            targetDimAlpha = weather switch
            {
                WeatherType.Cloudy => 0.12f,
                WeatherType.Rainy => 0.22f,
                WeatherType.Stormy => 0.38f,
                WeatherType.Snow => 0.08f,
                _ => 0f
            };

            if (weather == WeatherType.Stormy)
                nextLightningAt = Time.unscaledTime + Random.Range(2f, 6f);
        }

        private void LateUpdate()
        {
            FollowCamera(rainParticles);
            FollowCamera(snowParticles);

            if (dimOverlay != null)
            {
                float alpha = Mathf.MoveTowards(dimOverlay.color.a, targetDimAlpha, Time.unscaledDeltaTime * 0.25f);
                SetOverlayAlpha(dimOverlay, alpha);
            }

            UpdateLightning();
        }

        private void UpdateLightning()
        {
            if (lightningOverlay == null) return;

            if (currentWeather == WeatherType.Stormy && Time.unscaledTime >= nextLightningAt)
            {
                lightningAlpha = Random.Range(0.35f, 0.6f);
                nextLightningAt = Time.unscaledTime + Random.Range(4f, 9f);
            }

            lightningAlpha = Mathf.MoveTowards(lightningAlpha, 0f, Time.unscaledDeltaTime * 2.5f);
            SetOverlayAlpha(lightningOverlay, lightningAlpha);
        }

        private static void FollowCamera(ParticleSystem particles)
        {
            if (particles == null || Camera.main == null) return;
            var cam = Camera.main.transform.position;
            float halfHeight = Camera.main.orthographic ? Camera.main.orthographicSize : 6f;
            particles.transform.position = new Vector3(cam.x, cam.y + halfHeight + 1f, 0f);

            var shape = particles.shape;
            float width = Camera.main.orthographic
                ? halfHeight * 2f * Camera.main.aspect + 4f
                : 24f;
            shape.scale = new Vector3(width, 0.5f, 1f);
        }

        private ParticleSystem CreateRainParticles()
        {
            var go = new GameObject("RainParticles");
            go.transform.SetParent(transform, false);
            var particles = go.AddComponent<ParticleSystem>();

            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.startColor = new Color(0.65f, 0.80f, 1f, 0.55f);
            main.maxParticles = 2500;

            var emission = particles.emission;
            emission.rateOverTime = 420f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 0.5f, 1f);

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = -2f;
            velocity.y = -14f;
            velocity.z = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = CreateParticleMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 5f;
            renderer.velocityScale = 0.08f;
            renderer.sortingOrder = 500;

            particles.Play();
            return particles;
        }

        private ParticleSystem CreateSnowParticles()
        {
            var go = new GameObject("SnowParticles");
            go.transform.SetParent(transform, false);
            var particles = go.AddComponent<ParticleSystem>();

            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.maxParticles = 1200;

            var emission = particles.emission;
            emission.rateOverTime = 130f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 0.5f, 1f);

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f);
            velocity.z = 0f;

            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.35f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = CreateParticleMaterial();
            renderer.sortingOrder = 500;

            particles.Play();
            return particles;
        }

        private static Material CreateParticleMaterial()
        {
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                float alpha = Mathf.Clamp01(1f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
            texture.Apply();

            var shader = Shader.Find("Sprites/Default");
            var material = new Material(shader) { mainTexture = texture };
            return material;
        }

        private static void SetEmission(ParticleSystem particles, bool enabled)
        {
            if (particles == null) return;
            var emission = particles.emission;
            emission.enabled = enabled;
            if (enabled && !particles.isPlaying) particles.Play();
        }

        private static void SetOverlayAlpha(Image overlay, float alpha)
        {
            var color = overlay.color;
            color.a = alpha;
            overlay.color = color;
        }
    }
}
