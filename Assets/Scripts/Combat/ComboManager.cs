using UnityEngine;
using System;

/// <summary>
/// High-Octane Arcade Combo Manager for Iron Circuit.
/// Chains punches, kicks, sword strikes, and special moves into fluid scaling combos.
/// First hit registers 2x COMBO, scaling up with each consecutive strike.
/// Resets on timeout (1.4s) or when the fighter is hit.
/// </summary>
public class ComboManager : MonoBehaviour
{
    public static ComboManager PlayerInstance { get; private set; }

    [Header("Combo Settings")]
    public int maxComboCount = 99;
    public float comboWindowTime = 1.45f;
    
    [Header("Current State")]
    public int currentCombo = 0;
    public float lastHitTime = 0f;

    public event Action<int> OnComboChanged;

    public bool IsInCombo => currentCombo >= 2 && (Time.time - lastHitTime <= comboWindowTime);
    public float ComboTimerRatio => Mathf.Clamp01(1f - (Time.time - lastHitTime) / comboWindowTime);

    public string ComboTitle
    {
        get
        {
            if (currentCombo < 2) return "";
            if (currentCombo == 2) return "2x COMBO!";
            if (currentCombo == 3) return "3x HITS!";
            if (currentCombo == 4) return "4x BRUTAL!";
            if (currentCombo == 5) return "5x HYPER!";
            if (currentCombo < 8) return $"{currentCombo}x MEGA COMBO!";
            return $"{currentCombo}x ULTRA COMBO!";
        }
    }

    private void Awake()
    {
        if (CompareTag("Player") || gameObject.name.Contains("Player"))
        {
            PlayerInstance = this;
        }
    }

    private void Update()
    {
        if (currentCombo > 0 && Time.time > lastHitTime + comboWindowTime)
        {
            ResetCombo();
        }
    }

    /// <summary>
    /// Registers a successful hit, incrementing the combo counter.
    /// First hit awards 2x COMBO, followed by 3x, 4x, 5x, etc.
    /// </summary>
    public void RegisterHit()
    {
        if (currentCombo <= 0 || Time.time > lastHitTime + comboWindowTime)
        {
            currentCombo = 2; // First successful hit starts at 2x combo!
        }
        else
        {
            currentCombo = Mathf.Min(currentCombo + 1, maxComboCount);
        }

        lastHitTime = Time.time;
        OnComboChanged?.Invoke(currentCombo);
    }

    /// <summary>
    /// Resets the combo counter back to zero. Called when hit or window expires.
    /// </summary>
    public void ResetCombo()
    {
        if (currentCombo != 0)
        {
            currentCombo = 0;
            OnComboChanged?.Invoke(currentCombo);
        }
    }
}
