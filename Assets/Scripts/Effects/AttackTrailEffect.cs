using UnityEngine;

namespace IronCircuit.Effects
{
    public enum AttackType
    {
        Light,
        Heavy,
        Special
    }

    /// <summary>
    /// Creates glowing slash trail arcs during attacks (like anime sword slashes).
    /// Uses Unity's TrailRenderer component.
    /// </summary>
    public class AttackTrailEffect : MonoBehaviour
    {
        [Header("Trail Settings")]
        [SerializeField] private float _trailTime = 0.15f;
        [SerializeField] private float _startWidth = 0.5f;
        [SerializeField] private float _endWidth = 0.05f;
        [SerializeField] private Material _trailMaterial;

        private TrailRenderer _trailRenderer;

        private void Awake()
        {
            _trailRenderer = GetComponent<TrailRenderer>();
            if (_trailRenderer == null)
            {
                _trailRenderer = gameObject.AddComponent<TrailRenderer>();
            }

            _trailRenderer.time = _trailTime;
            _trailRenderer.startWidth = _startWidth;
            _trailRenderer.endWidth = _endWidth;
            
            if (_trailMaterial != null)
            {
                _trailRenderer.material = _trailMaterial;
            }
            else
            {
                _trailRenderer.material = new Material(Shader.Find("Sprites/Default"));
            }

            _trailRenderer.emitting = false;
        }

        /// <summary>
        /// Configures the trail color and width based on the attack type.
        /// </summary>
        /// <param name="type">The type of attack.</param>
        public void SetTrailForAttack(AttackType type)
        {
            Gradient gradient = new Gradient();
            
            Color startColor = Color.white;
            Color endColor = Color.white;
            
            switch (type)
            {
                case AttackType.Light:
                    // Thin white-blue trail
                    startColor = new Color(0.8f, 0.9f, 1f, 1f);
                    endColor = new Color(0f, 0.5f, 1f, 0f);
                    _trailRenderer.startWidth = _startWidth * 0.7f;
                    break;
                case AttackType.Heavy:
                    // Thick orange-red trail
                    startColor = new Color(1f, 0.5f, 0f, 1f);
                    endColor = new Color(1f, 0f, 0f, 0f);
                    _trailRenderer.startWidth = _startWidth * 1.5f;
                    break;
                case AttackType.Special:
                    // Wide bright neon trail
                    startColor = new Color(0.88f, 0.25f, 0.98f, 1f); // Neon purple
                    endColor = new Color(0f, 0.83f, 1f, 0f); // Electric blue
                    _trailRenderer.startWidth = _startWidth * 2f;
                    break;
            }

            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(startColor, 0.0f), new GradientColorKey(endColor, 1.0f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1.0f, 0.0f), new GradientAlphaKey(0.0f, 1.0f) }
            );

            _trailRenderer.colorGradient = gradient;
        }

        /// <summary>
        /// Begins emitting the weapon trail.
        /// </summary>
        public void EnableTrail()
        {
            _trailRenderer.emitting = true;
        }

        /// <summary>
        /// Stops emitting the weapon trail.
        /// </summary>
        public void DisableTrail()
        {
            _trailRenderer.emitting = false;
        }
    }
}
