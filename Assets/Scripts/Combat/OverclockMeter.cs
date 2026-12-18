using UnityEngine;
using System;

public class OverclockMeter : MonoBehaviour
{
    [Header("Meter Settings")]
    public float maxMeter = 100f;
    public float currentMeter;
    public float burstDuration = 5f;
    public float damageMultiplier = 1.5f;
    [SerializeField] private float drainRate = 2f;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _overclockColor = Color.cyan;
    
    private Color _originalColor;

    public bool IsOverclocked { get; private set; }
    public float MeterPercent => currentMeter / maxMeter;

    public event Action<float> OnMeterChanged;
    public event Action OnOverclockActivated;
    public event Action OnOverclockDeactivated;

    private void Start()
    {
        if (_spriteRenderer != null) _originalColor = _spriteRenderer.color;
        currentMeter = 0f;
    }

    private void Update()
    {
        if (!IsOverclocked && currentMeter > 0)
        {
            // Drain slowly when not active
            currentMeter -= drainRate * Time.deltaTime;
            currentMeter = Mathf.Max(currentMeter, 0f);
            OnMeterChanged?.Invoke(MeterPercent);
        }
    }

    /// <summary>
    /// Adds meter energy based on actions (e.g., landing hits).
    /// </summary>
    /// <param name="amount">Amount of energy to add.</param>
    public void AddMeter(float amount)
    {
        if (IsOverclocked) return;

        currentMeter += amount;
        currentMeter = Mathf.Min(currentMeter, maxMeter);
        OnMeterChanged?.Invoke(MeterPercent);
    }

    /// <summary>
    /// Attempts to activate the overclock burst. Requires at least 50% meter.
    /// </summary>
    public void TryActivateBurst()
    {
        if (!IsOverclocked && MeterPercent >= 0.5f)
        {
            IsOverclocked = true;
            OnOverclockActivated?.Invoke();
            
            if (_spriteRenderer != null) _spriteRenderer.color = _overclockColor;

            Invoke(nameof(DeactivateBurst), burstDuration);
        }
    }

    private void DeactivateBurst()
    {
        IsOverclocked = false;
        currentMeter = 0f;
        OnMeterChanged?.Invoke(MeterPercent);
        OnOverclockDeactivated?.Invoke();

        if (_spriteRenderer != null) _spriteRenderer.color = _originalColor;
    }
}
