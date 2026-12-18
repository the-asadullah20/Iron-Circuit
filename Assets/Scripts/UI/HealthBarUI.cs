using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the health bar UI for a character, including damage trail effects and red flashes on hit.
/// Uses an industrial-noir aesthetic with a dark background and neon accent fill.
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The main foreground fill of the health bar.")]
    [SerializeField] private Image _healthFillImage;
    [Tooltip("The delayed damage trail fill that catches up slowly.")]
    [SerializeField] private Image _healthDamageFillImage;
    [Tooltip("The name label of the character.")]
    [SerializeField] private TextMeshProUGUI _nameLabel;

    [Header("Character References")]
    [Tooltip("The health system to track.")]
    [SerializeField] private HealthSystem _healthSystem;
    [Tooltip("The opponent data to pull the name from (leave null for player).")]
    [SerializeField] private OpponentData _opponentData;

    [Header("Settings")]
    [Tooltip("How fast the main health bar smoothly updates.")]
    [SerializeField] private float _healthLerpSpeed = 10f;
    [Tooltip("How fast the damage trail catches up to the current health.")]
    [SerializeField] private float _damageTrailSpeed = 5f;
    [Tooltip("Delay before the damage trail starts dropping.")]
    [SerializeField] private float _damageTrailDelay = 0.5f;

    private float _targetFillAmount = 1f;
    private float _currentTrailFillAmount = 1f;
    private float _trailDelayTimer = 0f;
    private Color _originalFillColor;

    private void Start()
    {
        // Setup initial values
        if (_healthSystem != null)
        {
            _healthSystem.OnHealthChanged += HandleHealthChanged;
            _healthSystem.OnDamaged += HandleDamaged;
        }

        if (_healthFillImage != null)
        {
            _originalFillColor = _healthFillImage.color;
        }

        // Set name label
        if (_nameLabel != null)
        {
            _nameLabel.text = (_opponentData != null) ? _opponentData.opponentName : "Kade";
        }
    }

    private void OnDestroy()
    {
        // Clean up events
        if (_healthSystem != null)
        {
            _healthSystem.OnHealthChanged -= HandleHealthChanged;
            _healthSystem.OnDamaged -= HandleDamaged;
        }
    }

    private void Update()
    {
        if (_healthFillImage == null || _healthDamageFillImage == null) return;

        // Smoothly lerp main health bar
        _healthFillImage.fillAmount = Mathf.Lerp(_healthFillImage.fillAmount, _targetFillAmount, Time.deltaTime * _healthLerpSpeed);

        // Handle damage trail
        if (_trailDelayTimer > 0)
        {
            _trailDelayTimer -= Time.deltaTime;
        }
        else
        {
            _currentTrailFillAmount = Mathf.Lerp(_currentTrailFillAmount, _targetFillAmount, Time.deltaTime * _damageTrailSpeed);
            _healthDamageFillImage.fillAmount = _currentTrailFillAmount;
        }
    }

    /// <summary>
    /// Called when the health value changes.
    /// </summary>
    private void HandleHealthChanged(float normalizedHealth)
    {
        _targetFillAmount = Mathf.Clamp01(normalizedHealth);
        _trailDelayTimer = _damageTrailDelay;
    }

    /// <summary>
    /// Called when the character takes damage to trigger visual feedback.
    /// </summary>
    private void HandleDamaged()
    {
        StopAllCoroutines();
        StartCoroutine(FlashRedRoutine());
    }

    /// <summary>
    /// Briefly flashes the health bar red.
    /// </summary>
    private IEnumerator FlashRedRoutine()
    {
        if (_healthFillImage != null)
        {
            _healthFillImage.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            _healthFillImage.color = _originalFillColor;
        }
    }
}
