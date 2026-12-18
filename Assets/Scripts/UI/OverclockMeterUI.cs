using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the Overclock Meter UI, which acts as a special meter.
/// Transitions colors based on charge level and flashes when active.
/// </summary>
public class OverclockMeterUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The main fill image for the meter.")]
    [SerializeField] private Image _meterFillImage;
    [Tooltip("Marker indicating the 50% threshold for activation.")]
    [SerializeField] private Image _thresholdMarker;
    [Tooltip("Glow effect activated when meter is >= 50%.")]
    [SerializeField] private GameObject _glowEffect;
    [Tooltip("Label displaying meter status.")]
    [SerializeField] private TextMeshProUGUI _meterLabel;

    [Header("System References")]
    [Tooltip("The overclock system to monitor.")]
    [SerializeField] private OverclockMeter _overclockMeter;

    [Header("Colors")]
    [SerializeField] private Color _lowColor = Color.gray;
    [SerializeField] private Color _highColor = new Color(1f, 0.27f, 0f); // Orange-Red
    [SerializeField] private Color _burstColor = Color.red;

    private Coroutine _pulseCoroutine;
    private bool _isBursting = false;

    private void Start()
    {
        if (_overclockMeter != null)
        {
            _overclockMeter.OnMeterChanged += HandleMeterChanged;
            _overclockMeter.OnOverclockActivated += HandleOverclockActivated;
            _overclockMeter.OnOverclockDeactivated += HandleOverclockDeactivated;
            
            // Init state
            HandleMeterChanged(_overclockMeter.MeterPercent);
        }

        if (_meterLabel != null)
        {
            _meterLabel.text = "OVERCLOCK";
        }
    }

    private void OnDestroy()
    {
        if (_overclockMeter != null)
        {
            _overclockMeter.OnMeterChanged -= HandleMeterChanged;
            _overclockMeter.OnOverclockActivated -= HandleOverclockActivated;
            _overclockMeter.OnOverclockDeactivated -= HandleOverclockDeactivated;
        }
    }

    /// <summary>
    /// Updates the meter fill and colors based on charge.
    /// </summary>
    private void HandleMeterChanged(float normalizedMeter)
    {
        if (_meterFillImage != null)
        {
            _meterFillImage.fillAmount = normalizedMeter;

            if (!_isBursting)
            {
                if (normalizedMeter >= 0.5f)
                {
                    _meterFillImage.color = _highColor;
                    if (_glowEffect != null) _glowEffect.SetActive(true);
                }
                else
                {
                    _meterFillImage.color = _lowColor;
                    if (_glowEffect != null) _glowEffect.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Handles the visual changes when overclock is activated.
    /// </summary>
    private void HandleOverclockActivated()
    {
        _isBursting = true;
        if (_meterLabel != null)
        {
            _meterLabel.text = "OVERCLOCK ACTIVE!";
            _meterLabel.color = _burstColor;
        }
        
        if (_glowEffect != null) _glowEffect.SetActive(true);

        if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
        _pulseCoroutine = StartCoroutine(PulseRoutine());
    }

    /// <summary>
    /// Restores standard visuals when overclock ends.
    /// </summary>
    private void HandleOverclockDeactivated()
    {
        _isBursting = false;
        if (_meterLabel != null)
        {
            _meterLabel.text = "OVERCLOCK";
            _meterLabel.color = Color.white;
        }

        if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
        
        // Ensure color resets
        if (_overclockMeter != null)
        {
            HandleMeterChanged(_overclockMeter.MeterPercent);
        }
    }

    /// <summary>
    /// Pulses the color during active burst.
    /// </summary>
    private IEnumerator PulseRoutine()
    {
        while (_isBursting)
        {
            float pingPong = Mathf.PingPong(Time.time * 5f, 1f);
            if (_meterFillImage != null)
            {
                _meterFillImage.color = Color.Lerp(_highColor, _burstColor, pingPong);
            }
            yield return null;
        }
    }
}
