using UnityEngine;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Adds a pulsing neon outline/glow to any sprite.
    /// Uses additive blending and a scaled-up behind-sprite.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class NeonGlowEffect : MonoBehaviour
    {
        [Header("Glow Settings")]
        [SerializeField] private Color _glowColor = new Color(1f, 0.42f, 0.21f); // Neon Orange
        [SerializeField] private float _glowIntensity = 1f;
        [SerializeField] private float _pulseSpeed = 2f;
        
        private SpriteRenderer _mainRenderer;
        private SpriteRenderer _glowRenderer;
        private GameObject _glowObject;
        private bool _isActive = false;
        private bool _isOverclocked = false;
        private bool _isTelegraphing = false;

        private void Awake()
        {
            _mainRenderer = GetComponent<SpriteRenderer>();

            // Create the glow child object programmatically
            _glowObject = new GameObject("NeonGlow");
            _glowObject.transform.SetParent(transform);
            _glowObject.transform.localPosition = Vector3.zero;
            _glowObject.transform.localScale = new Vector3(1.1f, 1.1f, 1f); // Slightly larger
            _glowObject.transform.localRotation = Quaternion.identity;

            _glowRenderer = _glowObject.AddComponent<SpriteRenderer>();
            // Standard additive material for glowing
            _glowRenderer.material = new Material(Shader.Find("Sprites/Default")); 
            _glowRenderer.sortingLayerID = _mainRenderer.sortingLayerID;
            _glowRenderer.sortingOrder = _mainRenderer.sortingOrder - 1; // Behind main sprite
            
            _glowObject.SetActive(false);
        }

        private void Update()
        {
            if (!_isActive) return;

            // Sync sprite in case of animation changes
            _glowRenderer.sprite = _mainRenderer.sprite;
            _glowRenderer.flipX = _mainRenderer.flipX;
            _glowRenderer.flipY = _mainRenderer.flipY;

            float currentSpeed = _pulseSpeed;
            Color currentColor = _glowColor;

            if (_isOverclocked)
            {
                currentSpeed *= 3f;
                currentColor = new Color(1f, 0.09f, 0.27f); // Bright Red
            }
            else if (_isTelegraphing)
            {
                currentColor = Color.yellow;
                currentSpeed *= 2f;
            }

            // Oscillate alpha between 0.3 and 1.0
            float alpha = Mathf.Lerp(0.3f, 1.0f, (Mathf.Sin(Time.time * currentSpeed) + 1f) / 2f);
            
            _glowRenderer.color = new Color(currentColor.r, currentColor.g, currentColor.b, alpha * _glowIntensity);
        }

        /// <summary>
        /// Turns on the neon glow effect.
        /// </summary>
        public void ActivateGlow()
        {
            _isActive = true;
            _glowObject.SetActive(true);
        }

        /// <summary>
        /// Turns off the neon glow effect.
        /// </summary>
        public void DeactivateGlow()
        {
            _isActive = false;
            _glowObject.SetActive(false);
        }

        /// <summary>
        /// Dynamically changes the base glow color.
        /// </summary>
        public void SetGlowColor(Color newColor)
        {
            _glowColor = newColor;
        }

        /// <summary>
        /// Sets whether the character is in Overclock mode.
        /// </summary>
        public void SetOverclockState(bool active)
        {
            _isOverclocked = active;
        }

        /// <summary>
        /// Sets whether the character is telegraphing a move.
        /// </summary>
        public void SetTelegraphState(bool active)
        {
            _isTelegraphing = active;
        }
    }
}
