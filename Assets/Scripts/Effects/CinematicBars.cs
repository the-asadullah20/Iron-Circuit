using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Creates and animates cinematic letterbox bars.
    /// </summary>
    public class CinematicBars : MonoBehaviour
    {
        public static CinematicBars Instance { get; private set; }

        [Header("Settings")]
        [Tooltip("Percentage of the screen height for each bar (e.g., 0.1 for 10%).")]
        [SerializeField] private float _barHeight = 0.1f;

        private GameObject _topBar;
        private GameObject _bottomBar;
        private RectTransform _topRect;
        private RectTransform _bottomRect;
        private Canvas _canvas;
        
        private Coroutine _animationCoroutine;
        private bool _barsActive = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupCanvasAndBars();
        }

        private void SetupCanvasAndBars()
        {
            _canvas = new GameObject("CinematicBarsCanvas").AddComponent<Canvas>();
            _canvas.transform.SetParent(transform);
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 9999; 
            
            CanvasScaler scaler = _canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            _canvas.gameObject.AddComponent<GraphicRaycaster>();

            _topBar = CreateBar("TopBar", true);
            _bottomBar = CreateBar("BottomBar", false);

            _topRect = _topBar.GetComponent<RectTransform>();
            _bottomRect = _bottomBar.GetComponent<RectTransform>();

            // Hide initially
            UpdateBarPositions(0f);
        }

        private GameObject CreateBar(string name, bool isTop)
        {
            GameObject barObj = new GameObject(name);
            barObj.transform.SetParent(_canvas.transform, false);
            
            Image img = barObj.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;

            RectTransform rect = barObj.GetComponent<RectTransform>();
            rect.anchorMin = isTop ? new Vector2(0, 1) : new Vector2(0, 0);
            rect.anchorMax = isTop ? new Vector2(1, 1) : new Vector2(1, 0);
            rect.pivot = isTop ? new Vector2(0.5f, 1) : new Vector2(0.5f, 0);
            
            // Height is a percentage of reference resolution height (1080)
            rect.sizeDelta = new Vector2(0, 1080 * _barHeight);
            
            return barObj;
        }

        /// <summary>
        /// Slides the bars in to create a cinematic letterbox effect.
        /// </summary>
        public void ShowBars(float duration = 0.5f)
        {
            if (_barsActive) return;
            _barsActive = true;
            
            if (_animationCoroutine != null) StopCoroutine(_animationCoroutine);
            _animationCoroutine = StartCoroutine(AnimateBars(1f, duration));
        }

        /// <summary>
        /// Slides the bars out to remove the letterbox effect.
        /// </summary>
        public void HideBars(float duration = 0.5f)
        {
            if (!_barsActive) return;
            _barsActive = false;

            if (_animationCoroutine != null) StopCoroutine(_animationCoroutine);
            _animationCoroutine = StartCoroutine(AnimateBars(0f, duration));
        }

        private IEnumerator AnimateBars(float targetProgress, float duration)
        {
            float startProgress = _topRect.anchoredPosition.y == 0 ? 1f : 0f;
            if (_topRect.anchoredPosition.y < 0 && targetProgress == 1f) startProgress = 0f; // Simplified check
            
            // We use 0 as hidden, 1 as shown
            // Hidden anchoredY = sizeDelta.y (for top), -sizeDelta.y (for bottom)
            // Shown anchoredY = 0

            float elapsed = 0f;
            
            // Current actual progress calculation
            float currentProgress = 1f - Mathf.Abs(_topRect.anchoredPosition.y) / _topRect.sizeDelta.y;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                
                // Smooth ease in out
                t = t * t * (3f - 2f * t);

                float p = Mathf.Lerp(currentProgress, targetProgress, t);
                UpdateBarPositions(p);

                yield return null;
            }

            UpdateBarPositions(targetProgress);
        }

        private void UpdateBarPositions(float progress)
        {
            // progress: 0 = hidden, 1 = fully shown
            float hiddenOffsetTop = _topRect.sizeDelta.y;
            float hiddenOffsetBottom = -_bottomRect.sizeDelta.y;

            _topRect.anchoredPosition = new Vector2(0, Mathf.Lerp(hiddenOffsetTop, 0, progress));
            _bottomRect.anchoredPosition = new Vector2(0, Mathf.Lerp(hiddenOffsetBottom, 0, progress));
        }
    }
}
