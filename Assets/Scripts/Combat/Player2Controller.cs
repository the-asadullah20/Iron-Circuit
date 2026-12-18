using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// Controller for Player 2 in local multiplayer (2v2) mode.
/// Uses Arrow Keys for movement and Numpad/alternate keys for combat.
/// Mirrors PlayerController functionality with different keybindings.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(SpriteRenderer))]
[RequireComponent(typeof(HealthSystem), typeof(ComboManager), typeof(OverclockMeter))]
public class Player2Controller : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Horizontal movement speed")]
    [SerializeField] private float _moveSpeed = 5f;
    [Tooltip("Force applied during dash")]
    [SerializeField] private float _dashForce = 10f;
    [Tooltip("Cooldown between dashes in seconds")]
    [SerializeField] private float _dashCooldown = 1f;

    [Header("Progression Unlocks")]
    [Tooltip("Unlocked after defeating Rourke — allows attacking during dash")]
    public bool hasDashAttack = false;
    [Tooltip("Unlocked after defeating Osei — extends combo cap to 4")]
    public bool hasExtendedCombo = false;
    [Tooltip("Parry timing window in seconds (default 0.15s, widened to 0.25s after Calder)")]
    public float parryWindow = 0.15f;

    // ============================================================
    // PLAYER 2 CONTROLS:
    //   Movement:     Arrow Keys (Left/Right)
    //   Light Attack: Numpad 1  OR  Right Ctrl
    //   Heavy Attack: Numpad 2  OR  Right Shift
    //   Special:      Numpad 3  OR  Right Alt (when Overclock active)
    //   Block:        Numpad 0  OR  Return/Enter (hold)
    //   Dash:         Numpad Enter  OR  Backslash
    // ============================================================

    private Rigidbody2D _rb;
    private Animator _anim;
    private SpriteRenderer _sprite;

    private HealthSystem _healthSystem;
    private ComboManager _comboManager;
    private OverclockMeter _overclockMeter;

    private float _lastDashTime = -10f;
    private bool _isDashing;
    private bool _isAttacking;
    private float _blockStartTime;

    // Animation parameter constants (shared with Player 1)
    private const string ANIM_MOVE = "Speed";
    private const string ANIM_ATTACK_LIGHT = "AttackLight";
    private const string ANIM_ATTACK_HEAVY = "AttackHeavy";
    private const string ANIM_ATTACK_SPECIAL = "AttackSpecial";
    private const string ANIM_ATTACK_DASH = "AttackDash";
    private const string ANIM_BLOCK = "IsBlocking";
    private const string ANIM_DASH = "Dash";

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _anim = GetComponent<Animator>();
        _sprite = GetComponent<SpriteRenderer>();

        _healthSystem = GetComponent<HealthSystem>();
        _comboManager = GetComponent<ComboManager>();
        _overclockMeter = GetComponent<OverclockMeter>();

        // Apply combo cap based on unlock state
        _comboManager.maxComboCount = hasExtendedCombo ? 4 : 3;
    }

    private void Update()
    {
        // Don't process input if dead or mid-attack
        if (_healthSystem.IsDead || _isAttacking)
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
            return;
        }

        HandleMovement();
        HandleDash();
        HandleCombat();
    }

    /// <summary>
    /// Handles Player 2 movement using Arrow Keys.
    /// </summary>
    private void HandleMovement()
    {
        if (_isDashing || _healthSystem.isBlocking) return;

        // Arrow keys for Player 2 movement
        float moveInput = 0f;
        try
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed) moveInput -= 1f;
                if (kb.rightArrowKey.isPressed) moveInput += 1f;
            }
        }
        catch { }

        if (moveInput == 0f)
        {
            try
            {
                if (Input.GetKey(KeyCode.LeftArrow)) moveInput = -1f;
                else if (Input.GetKey(KeyCode.RightArrow)) moveInput = 1f;
            }
            catch { }
        }

        _rb.linearVelocity = new Vector2(moveInput * _moveSpeed, _rb.linearVelocity.y);
        if (_anim != null && _anim.runtimeAnimatorController != null) _anim.SetFloat(ANIM_MOVE, Mathf.Abs(moveInput));

        // Flip sprite based on movement direction
        if (moveInput > 0) _sprite.flipX = false;
        else if (moveInput < 0) _sprite.flipX = true;
    }

    /// <summary>
    /// Handles Player 2 dash using Numpad Enter or Backslash.
    /// </summary>
    private void HandleDash()
    {
        bool dashPressed = Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Backslash);

        if (dashPressed && Time.time >= _lastDashTime + _dashCooldown && !_healthSystem.isBlocking)
        {
            StartCoroutine(DashRoutine());
        }
    }

    private IEnumerator DashRoutine()
    {
        _isDashing = true;
        _lastDashTime = Time.time;
        if (_anim != null && _anim.runtimeAnimatorController != null) _anim.SetTrigger(ANIM_DASH);

        float direction = _sprite.flipX ? -1f : 1f;
        _rb.linearVelocity = new Vector2(direction * _dashForce, _rb.linearVelocity.y);

        float dashDuration = 0.2f;
        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            // Check for dash attack (if unlocked)
            bool attackDuringDash = Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.RightControl) ||
                                   Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.RightShift);

            if (hasDashAttack && attackDuringDash)
            {
                if (_anim != null && _anim.runtimeAnimatorController != null) _anim.SetTrigger(ANIM_ATTACK_DASH);
                break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        _isDashing = false;
    }

    /// <summary>
    /// Handles Player 2 combat inputs (attacks and blocking).
    /// </summary>
    private void HandleCombat()
    {
        // === BLOCKING (Numpad 0 or Enter/Return) ===
        bool blockDown = false;
        bool blockUp = false;
        try
        {
            blockDown = Input.GetKeyDown(KeyCode.Keypad0) || Input.GetKeyDown(KeyCode.Return);
            blockUp = Input.GetKeyUp(KeyCode.Keypad0) || Input.GetKeyUp(KeyCode.Return);
        }
        catch { }

        if (blockDown)
        {
            _healthSystem.isBlocking = true;
            _blockStartTime = Time.time;
            if (_anim != null && _anim.runtimeAnimatorController != null) _anim.SetBool(ANIM_BLOCK, true);
        }
        else if (blockUp)
        {
            _healthSystem.isBlocking = false;
            _healthSystem.isParrying = false;
            if (_anim != null && _anim.runtimeAnimatorController != null) _anim.SetBool(ANIM_BLOCK, false);
        }

        // Active Parry Window check
        if (_healthSystem.isBlocking)
        {
            _healthSystem.isParrying = (Time.time - _blockStartTime) <= parryWindow;
            _rb.linearVelocity = Vector2.zero;
            return;
        }

        // === ATTACK INPUTS ===
        bool lightAttack = false;
        bool heavyAttack = false;
        bool specialAttack = false;
        try
        {
            lightAttack = Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.RightControl);
            heavyAttack = Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.RightShift);
            specialAttack = Input.GetKeyDown(KeyCode.Keypad3) || Input.GetKeyDown(KeyCode.RightAlt);
        }
        catch { }

        if (lightAttack)
        {
            PerformAttack(ANIM_ATTACK_LIGHT);
        }
        else if (heavyAttack)
        {
            PerformAttack(ANIM_ATTACK_HEAVY);
        }
        else if (specialAttack && _overclockMeter.IsOverclocked)
        {
            PerformAttack(ANIM_ATTACK_SPECIAL);
        }
    }

    private void PerformAttack(string animTrigger)
    {
        if (_isAttacking) return;
        _isAttacking = true;
        _rb.linearVelocity = Vector2.zero;
        if (_anim != null && _anim.runtimeAnimatorController != null)
            _anim.SetTrigger(animTrigger);
        StartCoroutine(LocalAttackRoutine(animTrigger));
    }

    private IEnumerator LocalAttackRoutine(string animTrigger)
    {
        float dir = _sprite != null && _sprite.flipX ? -1f : 1f;
        bool heavy = animTrigger == ANIM_ATTACK_HEAVY || animTrigger == ANIM_ATTACK_SPECIAL;
        var visual = GetComponent<IronCircuit.Combat.FighterVisualCombat>();
        if (visual != null)
        {
            if (heavy) visual.TriggerKatanaCleave(dir);
            else visual.TriggerPunch(dir, true, false);
        }
        IronCircuit.Audio.ProceduralAudio.PlaySwordSlash();
        yield return new WaitForSeconds(0.09f);

        Vector2 center = (Vector2)transform.position + new Vector2(dir * 1.4f, 0.15f);
        var hits = Physics2D.OverlapCircleAll(center, 1.35f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null || hits[i].transform == transform || hits[i].transform.IsChildOf(transform)) continue;
            var health = hits[i].GetComponent<HealthSystem>() ?? hits[i].GetComponentInParent<HealthSystem>();
            if (health == null || health == _healthSystem || health.IsDead) continue;
            health.TakeDamage(heavy ? 12f : 7f);
            IronCircuit.Effects.CombatSparks.Burst(center, new Color(0.9f, 0.92f, 0.95f), 5);
            break;
        }

        yield return new WaitForSeconds(0.16f);
        _isAttacking = false;
    }

    /// <summary>
    /// Called via Animation Event at the end of an attack animation.
    /// </summary>
    public void EndAttack()
    {
        _isAttacking = false;
    }
}
