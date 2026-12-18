using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

namespace IronCircuit.UI
{
    /// <summary>
    /// PREMIUM animated loading screen shown during scene transitions.
    /// Auto-creates its own Canvas and persists across scenes.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        private static LoadingScreen _instance;
        public static LoadingScreen Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("LoadingScreen");
                    _instance = go.AddComponent<LoadingScreen>();
                    DontDestroyOnLoad(go);
                    _instance.Initialize();
                }
                return _instance;
            }
        }

        [Header("UI Elements")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private Image _progressBar;
        [SerializeField] private RectTransform _gearIcon;
        [SerializeField] private TextMeshProUGUI _tipText;

        [Header("Settings")]
        [SerializeField] private float _minimumDisplayTime = 1.5f;
        [SerializeField] private float _fadeDuration = 0.5f;
        [SerializeField] private float _gearRotationSpeed = 90f;

        private readonly string[] _tips = new string[]
        {
            "Tip: Block just before an attack connects to perform a Parry!",
            "Tip: Each opponent has a unique Tell before their special attack.",
            "Tip: Fill the Overclock meter by landing consecutive hits.",
            "Tip: Dash through your opponent to reposition for a counter-attack.",
            "Tip: Heavy attacks deal more damage but leave you vulnerable.",
            "Tip: Watch for the visual cue before Warden Sable's Counter Stance.",
            "Tip: Combos deal increasing damage with each successive hit.",
            "Tip: New abilities unlock as you progress through the Circuit.",
            "Tip: The Circuit never stops. Keep fighting.",
            "Tip: Sometimes patience beats aggression. Study your opponent."
        };

        private Coroutine _loadingCoroutine;
        private bool _isShowing = false;

        private void Initialize()
        {
            if (_canvasGroup == null)
            {
                Canvas canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 999;
                gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                gameObject.AddComponent<GraphicRaycaster>();

                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;

                GameObject overlay = new GameObject("Overlay");
                overlay.transform.SetParent(transform, false);
                Image overlayImg = overlay.AddComponent<Image>();
                overlayImg.color = new Color(0.05f, 0.05f, 0.05f, 1f);
                RectTransform overlayRect = overlay.GetComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.sizeDelta = Vector2.zero;

                GameObject title = new GameObject("TitleText");
                title.transform.SetParent(transform, false);
                _titleText = title.AddComponent<TextMeshProUGUI>();
                _titleText.alignment = TextAlignmentOptions.Center;
                _titleText.fontSize = 72;
                _titleText.color = Color.white;
                RectTransform titleRect = title.GetComponent<RectTransform>();
                titleRect.anchorMin = new Vector2(0.5f, 0.6f);
                titleRect.anchorMax = new Vector2(0.5f, 0.6f);
                titleRect.sizeDelta = new Vector2(800, 100);

                GameObject barBg = new GameObject("ProgressBarBg");
                barBg.transform.SetParent(transform, false);
                Image barBgImg = barBg.AddComponent<Image>();
                barBgImg.color = new Color(0.2f, 0.2f, 0.2f, 1f);
                RectTransform barBgRect = barBg.GetComponent<RectTransform>();
                barBgRect.anchorMin = new Vector2(0.5f, 0.4f);
                barBgRect.anchorMax = new Vector2(0.5f, 0.4f);
                barBgRect.sizeDelta = new Vector2(600, 4);

                GameObject barFill = new GameObject("ProgressBarFill");
                barFill.transform.SetParent(barBg.transform, false);
                _progressBar = barFill.AddComponent<Image>();
                _progressBar.color = new Color(0f, 1f, 0.8f, 1f);
                RectTransform barFillRect = barFill.GetComponent<RectTransform>();
                barFillRect.anchorMin = new Vector2(0, 0);
                barFillRect.anchorMax = new Vector2(1, 1);
                barFillRect.sizeDelta = Vector2.zero;
                _progressBar.type = Image.Type.Filled;
                _progressBar.fillMethod = Image.FillMethod.Horizontal;
                _progressBar.fillAmount = 0f;

                GameObject gear = new GameObject("GearIcon");
                gear.transform.SetParent(transform, false);
                Image gearImg = gear.AddComponent<Image>();
                gearImg.color = new Color(0f, 1f, 0.8f, 1f);
                _gearIcon = gear.GetComponent<RectTransform>();
                _gearIcon.anchorMin = new Vector2(0.9f, 0.1f);
                _gearIcon.anchorMax = new Vector2(0.9f, 0.1f);
                _gearIcon.sizeDelta = new Vector2(50, 50);

                GameObject tip = new GameObject("TipText");
                tip.transform.SetParent(transform, false);
                _tipText = tip.AddComponent<TextMeshProUGUI>();
                _tipText.alignment = TextAlignmentOptions.Center;
                _tipText.fontSize = 24;
                _tipText.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                RectTransform tipRect = tip.GetComponent<RectTransform>();
                tipRect.anchorMin = new Vector2(0.5f, 0.1f);
                tipRect.anchorMax = new Vector2(0.5f, 0.1f);
                tipRect.sizeDelta = new Vector2(800, 50);
            }
        }

        private void Update()
        {
            if (_isShowing && _gearIcon != null)
            {
                _gearIcon.Rotate(Vector3.forward, -_gearRotationSpeed * Time.deltaTime);
            }
        }

        /// <summary>
        /// Shows the loading screen with a specific title.
        /// </summary>
        public void ShowLoading(string title)
        {
            Initialize();
            
            if (_loadingCoroutine != null) StopCoroutine(_loadingCoroutine);
            
            _titleText.text = title.ToUpper();
            _tipText.text = _tips[Random.Range(0, _tips.Length)];
            _progressBar.fillAmount = 0f;
            _isShowing = true;
            
            _canvasGroup.blocksRaycasts = true;
            _loadingCoroutine = StartCoroutine(ShowRoutine());
        }

        /// <summary>
        /// Hides the loading screen.
        /// </summary>
        public void HideLoading()
        {
            if (_loadingCoroutine != null) StopCoroutine(_loadingCoroutine);
            _loadingCoroutine = StartCoroutine(HideRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            float elapsed = 0f;
            while (elapsed < _fadeDuration)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / _fadeDuration);
                yield return null;
            }
            _canvasGroup.alpha = 1f;

            elapsed = 0f;
            while (elapsed < _minimumDisplayTime)
            {
                elapsed += Time.deltaTime;
                _progressBar.fillAmount = Mathf.Lerp(0f, 1f, elapsed / _minimumDisplayTime);
                yield return null;
            }
            _progressBar.fillAmount = 1f;
        }

        private IEnumerator HideRoutine()
        {
            _progressBar.fillAmount = 1f;
            _isShowing = false;
            
            float elapsed = 0f;
            while (elapsed < _fadeDuration)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / _fadeDuration);
                yield return null;
            }
            
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
        }
    }
}
