using UnityEngine;
using System.Collections;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Self-contained fullscreen flash and visual impact vibration system.
    /// Uses high-performance OnGUI drawing with zero external material or shader requirements.
    /// Provides instant anime-style white flashes, critical hit strobes, and damage flashes.
    /// </summary>
    public class ScreenFlash : MonoBehaviour
    {
        public static ScreenFlash Instance { get; private set; }

        private Texture2D _flashTexture;
        private Color _currentColor = Color.clear;
        private float _fadeDuration = 0.1f;
        private float _fadeTimer = 0f;
        private bool _isFlashing = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitTexture();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitTexture()
        {
            if (_flashTexture == null)
            {
                _flashTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _flashTexture.SetPixel(0, 0, Color.white);
                _flashTexture.Apply();
            }
        }

        public static void EnsureInstance()
        {
            if (Instance == null)
            {
                GameObject obj = new GameObject("ScreenFlash");
                Instance = obj.AddComponent<ScreenFlash>();
            }
        }

        /// <summary>
        /// Trigger a screen flash with custom color and duration.
        /// </summary>
        public static void Trigger(Color color, float duration = 0.1f)
        {
            EnsureInstance();
            Instance.StartFlash(color, duration);
        }

        /// <summary>
        /// Crisp white flash for hit frames and impacts.
        /// </summary>
        public static void FlashWhite(float duration = 0.08f)
        {
            Trigger(new Color(1f, 1f, 1f, 0.75f), duration);
        }

        /// <summary>
        /// Dramatic multi-color critical flash (neon cyan-white burst).
        /// </summary>
        public static void FlashCritical(float duration = 0.16f)
        {
            Trigger(new Color(0.9f, 0.95f, 1f, 0.92f), duration);
        }

        /// <summary>
        /// Red pulse when taking heavy damage.
        /// </summary>
        public static void FlashRed(float duration = 0.15f)
        {
            Trigger(new Color(1f, 0.15f, 0.2f, 0.65f), duration);
        }

        /// <summary>
        /// Golden solar flash for heavy finisher attacks.
        /// </summary>
        public static void FlashGold(float duration = 0.12f)
        {
            Trigger(new Color(1f, 0.85f, 0.2f, 0.8f), duration);
        }

        /// <summary>
        /// Cyber neon cyan pulse for special katana / overclock moves.
        /// </summary>
        public static void FlashCyan(float duration = 0.12f)
        {
            Trigger(new Color(0f, 0.95f, 1f, 0.75f), duration);
        }

        public void StartFlash(Color color, float duration)
        {
            InitTexture();
            _currentColor = color;
            _fadeDuration = Mathf.Max(0.02f, duration);
            _fadeTimer = _fadeDuration;
            _isFlashing = true;
        }

        private void Update()
        {
            if (_isFlashing)
            {
                _fadeTimer -= Time.unscaledDeltaTime;
                if (_fadeTimer <= 0f)
                {
                    _isFlashing = false;
                    _currentColor = Color.clear;
                }
            }
        }

        private void OnGUI()
        {
            if (!_isFlashing || _flashTexture == null) return;

            float alphaT = Mathf.Clamp01(_fadeTimer / _fadeDuration);
            // Ease out smooth fade
            float alpha = _currentColor.a * (alphaT * alphaT);

            GUI.depth = -2000; // Always top-most visual layer
            GUI.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _flashTexture);
            GUI.color = Color.white;
        }

        private void OnDestroy()
        {
            if (_flashTexture != null)
            {
                Destroy(_flashTexture);
            }
        }
    }
}
