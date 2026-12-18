using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Simulates post-processing effects using UI overlays for a premium feel
    /// in environments where URP Post-Processing volumes might not be easily accessible.
    /// </summary>
    public class PostProcessingController : MonoBehaviour
    {
        public static PostProcessingController Instance { get; private set; }

        private Canvas _ppCanvas;
        
        private Image _vignetteImage;
        private Image _colorGradeImage;
        private Image _hurtFlashImage;
        
        // Chromatic aberration simulation images
        private Image _caRed;
        private Image _caGreen;
        private Image _caBlue;

        private Coroutine _hurtFlashRoutine;
        private Coroutine _caRoutine;
        
        private bool _isLowHealthPulsing = false;
        private Coroutine _lowHealthRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupCanvasAndOverlays();
        }

        private void SetupCanvasAndOverlays()
        {
            _ppCanvas = new GameObject("PostProcessingCanvas").AddComponent<Canvas>();
            _ppCanvas.transform.SetParent(transform);
            _ppCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _ppCanvas.sortingOrder = 999; // High but below scene transitions

            CanvasScaler scaler = _ppCanvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            // Chromatic Aberration Setup
            _caRed = CreateOverlayImage("CA_Red", new Color(1, 0, 0, 0));
            _caGreen = CreateOverlayImage("CA_Green", new Color(0, 1, 0, 0));
            _caBlue = CreateOverlayImage("CA_Blue", new Color(0, 0, 1, 0));

            // Color Grading Setup
            _colorGradeImage = CreateOverlayImage("ColorGrading", new Color(1, 1, 1, 0));
            
            // Vignette & Hurt Setup
            _vignetteImage = CreateOverlayImage("Vignette", new Color(0, 0, 0, 0));
            _hurtFlashImage = CreateOverlayImage("HurtFlash", new Color(1, 0, 0, 0));
        }

        private Image CreateOverlayImage(string name, Color defaultColor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(_ppCanvas.transform, false);
            
            Image img = obj.AddComponent<Image>();
            img.color = defaultColor;
            img.raycastTarget = false;

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            
            return img;
        }

        /// <summary>
        /// Sets the vignette intensity (dark edges).
        /// </summary>
        public void SetVignette(float intensity)
        {
            Color c = _vignetteImage.color;
            c.a = Mathf.Clamp01(intensity);
            _vignetteImage.color = c;
        }

        /// <summary>
        /// Simulates chromatic aberration by briefly offsetting color channels.
        /// </summary>
        public void DoAberration(float duration = 0.1f)
        {
            if (_caRoutine != null) StopCoroutine(_caRoutine);
            _caRoutine = StartCoroutine(AberrationRoutine(duration));
        }

        private IEnumerator AberrationRoutine(float duration)
        {
            float maxOffset = 15f;
            
            _caRed.color = new Color(1, 0, 0, 0.3f);
            _caGreen.color = new Color(0, 1, 0, 0.3f);
            _caBlue.color = new Color(0, 0, 1, 0.3f);

            _caRed.rectTransform.anchoredPosition = new Vector2(-maxOffset, 0);
            _caBlue.rectTransform.anchoredPosition = new Vector2(maxOffset, 0);
            
            yield return new WaitForSeconds(duration);
            
            _caRed.color = new Color(1, 0, 0, 0f);
            _caGreen.color = new Color(0, 1, 0, 0f);
            _caBlue.color = new Color(0, 0, 1, 0f);
            
            _caRed.rectTransform.anchoredPosition = Vector2.zero;
            _caBlue.rectTransform.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Applies a full-screen color tint for specific arenas.
        /// </summary>
        public void SetColorGrade(Color tintColor, float intensity)
        {
            tintColor.a = intensity;
            _colorGradeImage.color = tintColor;
        }

        /// <summary>
        /// Flashes the screen red to indicate heavy damage.
        /// </summary>
        public void DoHurtFlash(float duration = 0.15f)
        {
            if (_hurtFlashRoutine != null) StopCoroutine(_hurtFlashRoutine);
            _hurtFlashRoutine = StartCoroutine(HurtFlashRoutine(duration));
        }

        private IEnumerator HurtFlashRoutine(float duration)
        {
            _hurtFlashImage.color = new Color(1, 0, 0, 0.4f);
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(0.4f, 0f, elapsed / duration);
                _hurtFlashImage.color = new Color(1, 0, 0, a);
                yield return null;
            }
            
            _hurtFlashImage.color = new Color(1, 0, 0, 0f);
        }

        /// <summary>
        /// Toggles a pulsing red vignette effect for low health.
        /// </summary>
        public void SetLowHealthEffect(bool active)
        {
            if (active && !_isLowHealthPulsing)
            {
                _isLowHealthPulsing = true;
                if (_lowHealthRoutine != null) StopCoroutine(_lowHealthRoutine);
                _lowHealthRoutine = StartCoroutine(LowHealthRoutine());
            }
            else if (!active && _isLowHealthPulsing)
            {
                _isLowHealthPulsing = false;
                if (_lowHealthRoutine != null) StopCoroutine(_lowHealthRoutine);
                _vignetteImage.color = new Color(0, 0, 0, 0); // Reset or return to default vignette
            }
        }

        private IEnumerator LowHealthRoutine()
        {
            while (_isLowHealthPulsing)
            {
                float pulse = Mathf.PingPong(Time.time * 2f, 0.3f);
                _vignetteImage.color = new Color(0.8f, 0, 0, pulse + 0.1f);
                yield return null;
            }
        }
    }
}
