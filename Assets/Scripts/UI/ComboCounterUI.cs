using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Displays and animates the combo counter when hits chain together.
/// Automatically hides after a period of inactivity.
/// </summary>
public class ComboCounterUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The text displaying the combo count number.")]
    [SerializeField] private TextMeshProUGUI _comboText;
    [Tooltip("The label text (e.g., 'COMBO').")]
    [SerializeField] private TextMeshProUGUI _comboLabel;
    [Tooltip("CanvasGroup used to fade the combo UI in and out.")]
    [SerializeField] private CanvasGroup _canvasGroup;

    [Header("System References")]
    [Tooltip("The combo manager that tracks hits.")]
    [SerializeField] private ComboManager _comboManager;

    [Header("Settings")]
    [Tooltip("Minimum combo count required to show the UI.")]
    [SerializeField] private int _minComboToShow = 2;
    [Tooltip("How long before the combo UI fades out.")]
    [SerializeField] private float _fadeDelay = 1.5f;
    [Tooltip("How fast the UI fades out.")]
    [SerializeField] private float _fadeSpeed = 5f;
    
    private float _lastHitTime = 0f;
    private Vector3 _originalScale;

    private void Start()
    {
        if (_comboManager != null)
        {
            _comboManager.OnComboChanged += HandleComboChanged;
        }

        if (_comboText != null)
        {
            _originalScale = _comboText.transform.localScale;
        }

        // Hide initially
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
        }
    }

    private void OnDestroy()
    {
        if (_comboManager != null)
        {
            _comboManager.OnComboChanged -= HandleComboChanged;
        }
    }

    private void Update()
    {
        if (_canvasGroup != null && _canvasGroup.alpha > 0)
        {
            // If time since last hit exceeds delay, fade out
            if (Time.time - _lastHitTime > _fadeDelay)
            {
                _canvasGroup.alpha = Mathf.Lerp(_canvasGroup.alpha, 0f, Time.deltaTime * _fadeSpeed);
            }
        }
    }

    /// <summary>
    /// Updates the combo UI and triggers punch animations.
    /// </summary>
    private void HandleComboChanged(int comboCount)
    {
        if (comboCount >= _minComboToShow)
        {
            _lastHitTime = Time.time;
            
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f; // Instantly visible
            }

            if (_comboText != null)
            {
                _comboText.text = comboCount.ToString();
                StopAllCoroutines();
                StartCoroutine(PunchTextRoutine(comboCount));
            }
        }
        else
        {
            // Reset timer to allow instant hide or let update fade it if combo drops to 0
            if (comboCount == 0 && _canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }
        }
    }

    /// <summary>
    /// Briefly scales the text up and down to create a punchy impact effect.
    /// Successive hits scale slightly more.
    /// </summary>
    private IEnumerator PunchTextRoutine(int comboCount)
    {
        if (_comboText == null) yield break;

        // Make scale slightly larger based on combo count (capped for sanity)
        float extraScale = Mathf.Clamp(comboCount * 0.05f, 0f, 0.5f);
        Vector3 targetScale = _originalScale * (1.5f + extraScale);

        // Scale up
        float t = 0f;
        while (t < 0.1f)
        {
            t += Time.deltaTime;
            _comboText.transform.localScale = Vector3.Lerp(_originalScale, targetScale, t / 0.1f);
            yield return null;
        }

        // Scale down
        t = 0f;
        while (t < 0.1f)
        {
            t += Time.deltaTime;
            _comboText.transform.localScale = Vector3.Lerp(targetScale, _originalScale, t / 0.1f);
            yield return null;
        }

        _comboText.transform.localScale = _originalScale;
    }
}
