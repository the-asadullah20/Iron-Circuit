using UnityEngine;

namespace IronCircuit.Effects
{
    public enum WeatherType
    {
        None,
        Rain,
        HeavyRain,
        Fog,
        Dust,
        Sparks,
        Embers,
        Snow
    }

    /// <summary>
    /// Manages dynamic weather per arena. Creates particle systems programmatically.
    /// Arena Suggestions:
    /// Scrap Ring = Sparks
    /// Catwalks = Fog
    /// Furnace = Embers
    /// Workshop = Dust
    /// Broadcast = Rain
    /// Overseer = HeavyRain
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        [Header("Weather Settings")]
        [SerializeField] private WeatherType _currentWeather = WeatherType.None;
        [Tooltip("Controls the emission rate and speed of the weather particles.")]
        [Range(0f, 1f)]
        [SerializeField] private float _intensity = 1f;
        [SerializeField] private Vector2 _windDirection = new Vector2(-1f, -0.5f);

        private ParticleSystem _currentParticleSystem;
        private GameObject _weatherObject;

        private void Start()
        {
            if (_currentWeather != WeatherType.None)
            {
                SetWeather(_currentWeather);
            }
        }

        /// <summary>
        /// Sets the active weather type, generating the appropriate particle system.
        /// </summary>
        /// <param name="type">The type of weather to activate.</param>
        public void SetWeather(WeatherType type)
        {
            _currentWeather = type;

            if (_weatherObject != null)
            {
                Destroy(_weatherObject);
            }

            if (type == WeatherType.None) return;

            _weatherObject = new GameObject($"Weather_{type}");
            _weatherObject.transform.SetParent(transform);
            _weatherObject.transform.localPosition = new Vector3(0, 10f, 0); // High up for 2D view

            _currentParticleSystem = _weatherObject.AddComponent<ParticleSystem>();
            var renderer = _weatherObject.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));

            ConfigureWeather(type, _currentParticleSystem, renderer);
            _currentParticleSystem.Play();
        }

        /// <summary>
        /// Updates the wind direction which affects the particle drift.
        /// </summary>
        public void SetWindDirection(Vector2 direction)
        {
            _windDirection = direction.normalized;
            if (_currentParticleSystem != null)
            {
                var velocityOverLifetime = _currentParticleSystem.velocityOverLifetime;
                velocityOverLifetime.enabled = true;
                velocityOverLifetime.x = _windDirection.x * 5f * _intensity;
                velocityOverLifetime.y = _windDirection.y * 5f * _intensity;
            }
        }

        private void ConfigureWeather(WeatherType type, ParticleSystem ps, ParticleSystemRenderer renderer)
        {
            var main = ps.main;
            var emission = ps.emission;
            var shape = ps.shape;
            var velocity = ps.velocityOverLifetime;

            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 1f, 1f); // Wide spread

            velocity.enabled = true;

            switch (type)
            {
                case WeatherType.Rain:
                    main.startLifetime = 1.5f;
                    main.startSpeed = 15f;
                    main.startSize = 0.1f;
                    main.startColor = new Color(1f, 1f, 1f, 0.4f);
                    emission.rateOverTime = 300f * _intensity;
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.lengthScale = 5f;
                    velocity.y = -15f;
                    velocity.x = _windDirection.x * 3f;
                    break;
                case WeatherType.HeavyRain:
                    main.startLifetime = 1.2f;
                    main.startSpeed = 25f;
                    main.startSize = 0.15f;
                    main.startColor = new Color(0.8f, 0.8f, 0.9f, 0.6f);
                    emission.rateOverTime = 800f * _intensity;
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.lengthScale = 8f;
                    velocity.y = -25f;
                    velocity.x = _windDirection.x * 6f;
                    // Note: Camera shake and darkened ambient should be triggered via a global manager
                    break;
                case WeatherType.Fog:
                    main.startLifetime = 10f;
                    main.startSpeed = 1f;
                    main.startSize = 5f;
                    main.startColor = new Color(1f, 1f, 1f, 0.1f);
                    emission.rateOverTime = 10f * _intensity;
                    shape.scale = new Vector3(40f, 10f, 1f);
                    _weatherObject.transform.localPosition = Vector3.zero;
                    velocity.x = _windDirection.x * 2f;
                    velocity.y = 0;
                    break;
                case WeatherType.Dust:
                    main.startLifetime = 5f;
                    main.startSpeed = 0.5f;
                    main.startSize = 0.2f;
                    main.startColor = new Color(0.82f, 0.7f, 0.53f, 0.5f); // Tan
                    emission.rateOverTime = 50f * _intensity;
                    shape.scale = new Vector3(30f, 15f, 1f);
                    _weatherObject.transform.localPosition = Vector3.zero;
                    velocity.x = _windDirection.x * 2f;
                    velocity.y = Mathf.Sin(Time.time) * 0.5f;
                    break;
                case WeatherType.Sparks:
                    _weatherObject.transform.localPosition = new Vector3(0, -5f, 0); // Bottom up
                    main.startLifetime = 2f;
                    main.startSpeed = 5f;
                    main.startSize = 0.1f;
                    main.startColor = new Color(1f, 0.6f, 0f, 1f); // Bright orange/yellow
                    emission.rateOverTime = 40f * _intensity;
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.lengthScale = 2f;
                    velocity.y = 5f;
                    velocity.x = Random.Range(-2f, 2f);
                    break;
                case WeatherType.Embers:
                    _weatherObject.transform.localPosition = new Vector3(0, -5f, 0); // Bottom up
                    main.startLifetime = 6f;
                    main.startSpeed = 1f;
                    main.startSize = 0.15f;
                    main.startColor = new Color(1f, 0.3f, 0f, 0.8f);
                    emission.rateOverTime = 20f * _intensity;
                    velocity.y = 1.5f;
                    velocity.x = Mathf.Sin(Time.time * 2f);
                    break;
                case WeatherType.Snow:
                    main.startLifetime = 8f;
                    main.startSpeed = 2f;
                    main.startSize = 0.2f;
                    main.startColor = new Color(1f, 1f, 1f, 0.8f);
                    emission.rateOverTime = 100f * _intensity;
                    velocity.y = -2f;
                    velocity.x = _windDirection.x * 2f;
                    break;
            }
        }
    }
}
