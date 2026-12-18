using UnityEngine;
using IronCircuit.Audio;
using IronCircuit.Effects;

public class AttackHitbox : MonoBehaviour
{
    public enum AttackType { Light, Heavy, Special }

    [Header("Damage Settings")]
    public float lightDamage = 6f;
    public float heavyDamage = 14f;
    public float specialDamage = 22f;

    [Header("References")]
    [SerializeField] private BoxCollider2D _collider;
    [SerializeField] private OverclockMeter _overclockMeter;

    private AttackType _currentAttackType;

    private void Awake()
    {
        if (_collider == null) _collider = GetComponent<BoxCollider2D>();
        if (_collider != null) _collider.isTrigger = true;
        if (_overclockMeter == null) _overclockMeter = GetComponentInParent<OverclockMeter>();
        DeactivateHitbox();
    }

    /// <summary>
    /// Activates the hitbox with a specified attack type.
    /// </summary>
    private bool _hasHitThisSwing = false;

    public void ActivateHitbox(AttackType type)
    {
        _currentAttackType = type;
        _hasHitThisSwing = false;
        if (_collider != null) _collider.enabled = true;
    }

    /// <summary>
    /// Deactivates the hitbox.
    /// </summary>
    public void DeactivateHitbox()
    {
        if (_collider != null) _collider.enabled = false;
        _hasHitThisSwing = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHit(other);
    }

    private void TryHit(Collider2D other)
    {
        if (_hasHitThisSwing) return;

        // Don't damage ourselves or our parent
        if (transform.parent != null && (other.gameObject == transform.parent.gameObject || other.transform.IsChildOf(transform.parent))) 
            return;

        HealthSystem targetHealth = other.GetComponent<HealthSystem>() ?? other.GetComponentInParent<HealthSystem>();
        if (targetHealth != null && !targetHealth.IsDead)
        {
            _hasHitThisSwing = true;
            float baseDamage = GetDamageForType(_currentAttackType);
            
            // Apply overclock multiplier if applicable
            if (_overclockMeter != null && _overclockMeter.IsOverclocked)
            {
                baseDamage *= _overclockMeter.damageMultiplier;
            }

            // Target takes damage
            targetHealth.TakeDamage(baseDamage);

            // Audio & Impact feedback
            if (targetHealth.isParrying)
            {
                ProceduralAudio.PlayBlock();
            }
            else
            {
                if (_currentAttackType == AttackType.Heavy || _currentAttackType == AttackType.Special)
                {
                    ProceduralAudio.PlayHeavyPunch();
                    ScreenShake.Instance?.ShakeHeavy();
                    HitStop.HeavyHit();
                }
                else
                {
                    ProceduralAudio.PlayLightPunch();
                    ScreenShake.Instance?.ShakeLight();
                    HitStop.LightHit();
                }
            }

            // Floating damage numbers
            if (DamageNumberPopup.Instance != null)
            {
                DamagePopupType pType = targetHealth.isParrying ? DamagePopupType.Parry :
                    (targetHealth.isBlocking ? DamagePopupType.Block :
                    (_currentAttackType == AttackType.Heavy ? DamagePopupType.Heavy : DamagePopupType.Normal));
                
                DamageNumberPopup.Instance.SpawnDamage(
                    targetHealth.transform.position + Vector3.up * 1.5f,
                    baseDamage,
                    pType
                );
            }

            // Knockback impulse
            Rigidbody2D targetRb = other.GetComponent<Rigidbody2D>();
            if (targetRb != null)
            {
                float knockDir = Mathf.Sign(other.transform.position.x - transform.position.x);
                if (Mathf.Abs(knockDir) < 0.1f) knockDir = 1f;
                float force = (_currentAttackType == AttackType.Heavy || _currentAttackType == AttackType.Special) ? 7f : 3.5f;
                targetRb.linearVelocity = new Vector2(knockDir * force, targetRb.linearVelocity.y > 0 ? targetRb.linearVelocity.y : 1.5f);
            }

            // Combo & Overclock charging for attacker
            ComboManager attackerCombo = GetComponentInParent<ComboManager>();
            if (attackerCombo != null) attackerCombo.RegisterHit();

            if (_overclockMeter != null)
            {
                _overclockMeter.AddMeter(_currentAttackType == AttackType.Heavy ? 14f : 7f);
            }

            DeactivateHitbox(); // Hit once per activation
        }
    }

    public float GetDamageForType(AttackType type)
    {
        switch (type)
        {
            case AttackType.Light: return lightDamage;
            case AttackType.Heavy: return heavyDamage;
            case AttackType.Special: return specialDamage;
            default: return lightDamage;
        }
    }
}
