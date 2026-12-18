using UnityEngine;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Simulates wind blowing on 2D sprites using procedural oscillation.
    /// Ideal for hair, cloth, capes, etc.
    /// </summary>
    public class WindEffect : MonoBehaviour
    {
        [Header("Wind Settings")]
        [Tooltip("Degrees of rotation sway.")]
        [SerializeField] private float _swayAmount = 5f;
        [Tooltip("Base speed of the swaying motion.")]
        [SerializeField] private float _swaySpeed = 2f;
        [Tooltip("Direction the wind is blowing (1 for right, -1 for left).")]
        [SerializeField] private float _windDirection = 1f;
        
        [Header("Gust Settings")]
        [SerializeField] private float _minGustInterval = 3f;
        [SerializeField] private float _maxGustInterval = 8f;
        [SerializeField] private float _gustMultiplier = 2.5f;

        private float _swayOffset;
        private Quaternion _initialRotation;
        private float _timeSinceLastGust;
        private float _nextGustTime;
        private bool _isGusting;
        private float _gustTimer;
        private bool _isOverclocked;

        private void Start()
        {
            _initialRotation = transform.localRotation;
            _swayOffset = Random.Range(0f, 100f); // Randomized offset for natural look across multiple instances
            ScheduleNextGust();
        }

        private void Update()
        {
            float currentSwaySpeed = _swaySpeed;
            float currentSwayAmount = _swayAmount;

            // Handle gust logic
            _timeSinceLastGust += Time.deltaTime;
            if (_timeSinceLastGust >= _nextGustTime && !_isGusting)
            {
                _isGusting = true;
                _gustTimer = 1f; // Gust lasts 1 second
            }

            if (_isGusting)
            {
                _gustTimer -= Time.deltaTime;
                currentSwaySpeed *= _gustMultiplier;
                currentSwayAmount *= _gustMultiplier;

                if (_gustTimer <= 0f)
                {
                    _isGusting = false;
                    ScheduleNextGust();
                }
            }

            // Handle Overclock intensity
            if (_isOverclocked)
            {
                currentSwaySpeed *= 3f;
                currentSwayAmount *= 2f;
            }

            // Use Perlin noise combined with sine for an organic feel
            float noise = Mathf.PerlinNoise(Time.time * currentSwaySpeed, _swayOffset);
            float sine = Mathf.Sin(Time.time * currentSwaySpeed + _swayOffset);
            
            float angle = (noise + sine) * 0.5f * currentSwayAmount * _windDirection;
            
            transform.localRotation = _initialRotation * Quaternion.Euler(0, 0, angle);
        }

        private void ScheduleNextGust()
        {
            _timeSinceLastGust = 0f;
            _nextGustTime = Random.Range(_minGustInterval, _maxGustInterval);
        }

        /// <summary>
        /// Activates intense wind effects during Overclock mode.
        /// </summary>
        public void SetOverclockState(bool active)
        {
            _isOverclocked = active;
        }

        /// <summary>
        /// Sets the direction of the wind.
        /// </summary>
        /// <param name="direction">1 for right, -1 for left</param>
        public void SetWindDirection(float direction)
        {
            _windDirection = Mathf.Sign(direction);
        }
    }
}
