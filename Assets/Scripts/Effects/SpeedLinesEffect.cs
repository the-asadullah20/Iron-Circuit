using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Anime-style radial speed lines effect using UI images.
    /// Can be customized for dashes, special attacks, or Overclock.
    /// </summary>
    public class SpeedLinesEffect : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private int _lineCount = 20;
        [SerializeField] private float _rotationSpeed = 45f;
        
        private Canvas _canvas;
        private RectTransform _container;
        private List<Image> _lines = new List<Image>();
        private Coroutine _effectRoutine;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            // Create Canvas if not attached
            _canvas = GetComponent<Canvas>();
            if (_canvas == null)
            {
                _canvas = gameObject.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 50; // Below UI, above game
                gameObject.AddComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            }

            GameObject containerObj = new GameObject("LinesContainer");
            containerObj.transform.SetParent(transform, false);
            _container = containerObj.AddComponent<RectTransform>();
            _container.anchorMin = new Vector2(0.5f, 0.5f);
            _container.anchorMax = new Vector2(0.5f, 0.5f);
            _container.sizeDelta = Vector2.zero;

            for (int i = 0; i < _lineCount; i++)
            {
                GameObject lineObj = new GameObject($"Line_{i}");
                lineObj.transform.SetParent(_container, false);
                Image img = lineObj.AddComponent<Image>();
                img.color = new Color(1, 1, 1, 0); // Start hidden
                
                RectTransform rect = img.GetComponent<RectTransform>();
                // Thin rectangles
                rect.sizeDelta = new Vector2(Random.Range(200f, 600f), Random.Range(2f, 8f));
                rect.pivot = new Vector2(0, 0.5f); // Pivot at center
                
                // Position radially
                float angle = i * (360f / _lineCount) + Random.Range(-5f, 5f);
                rect.localRotation = Quaternion.Euler(0, 0, angle);
                
                // Offset from center
                float offset = Random.Range(300f, 500f);
                rect.anchoredPosition = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * offset;

                _lines.Add(img);
            }
        }

        private void Update()
        {
            if (_container != null && _lines.Count > 0 && _lines[0].color.a > 0)
            {
                // Slowly rotate the entire container
                _container.Rotate(Vector3.forward, _rotationSpeed * Time.deltaTime);

                // Add some jitter/flicker to lines
                foreach (var line in _lines)
                {
                    if (Random.value < 0.1f)
                    {
                        line.enabled = !line.enabled;
                    }
                    else
                    {
                        line.enabled = true;
                    }
                }
            }
        }

        /// <summary>
        /// Shows the speed lines effect.
        /// </summary>
        /// <param name="duration">Duration in seconds. Use 0 for continuous.</param>
        /// <param name="intensity">Alpha transparency (0 to 1).</param>
        /// <param name="color">Color tint of the lines.</param>
        public void ShowSpeedLines(float duration = 1f, float intensity = 0.8f, Color? color = null)
        {
            if (_effectRoutine != null) StopCoroutine(_effectRoutine);
            
            Color tint = color ?? Color.white;
            _effectRoutine = StartCoroutine(EffectRoutine(duration, intensity, tint));
        }

        public void HideSpeedLines()
        {
            if (_effectRoutine != null) StopCoroutine(_effectRoutine);
            _effectRoutine = StartCoroutine(FadeOut(0.3f));
        }

        private IEnumerator EffectRoutine(float duration, float intensity, Color color)
        {
            // Fade in
            float fadeTime = 0.2f;
            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(0f, intensity, elapsed / fadeTime);
                SetLinesColor(new Color(color.r, color.g, color.b, a));
                yield return null;
            }
            SetLinesColor(new Color(color.r, color.g, color.b, intensity));

            if (duration > 0)
            {
                yield return new WaitForSeconds(duration - fadeTime);
                yield return StartCoroutine(FadeOut(0.3f));
            }
        }

        private IEnumerator FadeOut(float duration)
        {
            if (_lines.Count == 0) yield break;
            
            Color startColor = _lines[0].color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(startColor.a, 0f, elapsed / duration);
                SetLinesColor(new Color(startColor.r, startColor.g, startColor.b, a));
                yield return null;
            }
            SetLinesColor(new Color(startColor.r, startColor.g, startColor.b, 0f));
            
            foreach (var line in _lines) line.enabled = true; // reset enabled state
        }

        private void SetLinesColor(Color c)
        {
            foreach (var line in _lines)
            {
                line.color = c;
            }
        }
    }
}
