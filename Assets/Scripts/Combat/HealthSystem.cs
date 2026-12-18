using UnityEngine;
using System;
using System.Collections;

public class HealthSystem : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    
    [Header("State")]
    public bool isBlocking;
    public bool isParrying;
    public bool IsDead { get; private set; }

    [Header("Visual Feedback")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private float _invulnerabilityDuration = 0.2f;
    
    private bool _isInvulnerable;
    public bool isInvulnerable
    {
        get => _isInvulnerable;
        set => _isInvulnerable = value;
    }

    // Events
    public event Action<float> OnHealthChanged;
    public event Action OnKO;
    public event Action OnDamaged;
    public event Action OnParrySuccessful; // Specific to successful parry

    private void Start()
    {
        if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
        ResetHealth();
    }

    /// <summary>
    /// Applies damage to the entity, factoring in blocking, parrying, and invulnerability.
    /// </summary>
    /// <param name="amount">The raw damage amount.</param>
    public void TakeDamage(float amount)
    {
        if (IsDead || _isInvulnerable) return;

        if (isParrying)
        {
            // Parry completely negates damage
            OnParrySuccessful?.Invoke();
            // TODO: Optional stun logic for the attacker could be hooked up via this event
            return;
        }

        if (isBlocking)
        {
            // Block reduces damage by 80%
            amount *= 0.20f;
        }

        currentHealth -= amount;
        currentHealth = Mathf.Max(currentHealth, 0);
        
        OnHealthChanged?.Invoke(currentHealth / maxHealth);
        OnDamaged?.Invoke();

        if (currentHealth <= 0)
        {
            IsDead = true;
            OnKO?.Invoke();
        }
        else
        {
            StartCoroutine(InvulnerabilityRoutine());
        }
    }

    /// <summary>
    /// Resets the entity's health to maximum.
    /// </summary>
    public void ResetHealth()
    {
        currentHealth = maxHealth;
        IsDead = false;
        OnHealthChanged?.Invoke(1f);
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        _isInvulnerable = true;
        
        // Simple flashing effect
        if (_spriteRenderer != null)
        {
            Color original = _spriteRenderer.color;
            _spriteRenderer.color = new Color(1f, 0f, 0f, 0.5f);
            yield return new WaitForSeconds(_invulnerabilityDuration);
            _spriteRenderer.color = original;
        }
        else
        {
            yield return new WaitForSeconds(_invulnerabilityDuration);
        }

        _isInvulnerable = false;
    }
}
