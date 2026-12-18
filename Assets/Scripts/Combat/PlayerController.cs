using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using IronCircuit.Audio;
using IronCircuit.Effects;
using IronCircuit.Combat;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
[RequireComponent(typeof(HealthSystem), typeof(ComboManager), typeof(OverclockMeter))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 6.5f;
    [SerializeField] private float _jumpForce = 8.5f;
    [SerializeField] private float _dashForce = 14f;
    [SerializeField] private float _dashCooldown = 0.6f;

    [Header("Progression Unlocks")]
    public bool hasDashAttack = false;
    public bool hasExtendedCombo = false;
    public float parryWindow = 0.18f;

    [Header("State")]
    public bool isIntroFrozen = false; // Frozen during dialogue / intro

    private Rigidbody2D _rb;
    private SpriteRenderer _sprite;
    private HealthSystem _healthSystem;
    private ComboManager _comboManager;
    private OverclockMeter _overclockMeter;
    private AttackHitbox _hitbox;

    private float _lastDashTime = -10f;
    private bool _isDashing;
    private bool _isAttacking;
    public enum ControlScheme
    {
        ArrowsMove_WASDCombat, // Scheme 1 (Default): Arrows = Move/Jump/Block | A = Punch, S = Kick, D = Katana | A+S+D = Super
        WASDMove_MouseCombat   // Scheme 2: WASD = Move/Jump/Block | J = Punch, K = Kick, L = Katana | J+K+L = Super
    }

    public static ControlScheme ActiveScheme = ControlScheme.ArrowsMove_WASDCombat;

    private bool _isHurt;
    private int _comboStep = 0;
    private float _lastAttackTime = -10f;
    private bool _isGrounded;
    private bool _canDoubleJump = true;
    private float _coyoteTimer = 0f;
    private float _jumpBufferTimer = 0f;
    private float _attackStartTime;
    private Coroutine _attackRoutine;
    public bool isDizzy => false;
    private Transform _enemyTransform;
    private EnemyAIController _enemyCtrl;
    private IronCircuit.Combat.FighterVisualCombat _visualCombat;

    private float _moveAxis;
    private float _blockStartTime = -10f;
    private bool _wasBlocking;
    private IronCircuit.UI.ArenaCombatHUD _hud;
    private static readonly Collider2D[] GroundHits = new Collider2D[8];
    private static readonly Collider2D[] SwingHits = new Collider2D[16];

    private bool _punchHandRight = false;
    private int _swordCycle = 0;
    private bool _kickHeavyStep = false;
    private float _lastAInputTime = -10f;
    private float _lastSInputTime = -10f;
    private float _lastDInputTime = -10f;
    private float _lastJInputTime = -10f;
    private float _lastKInputTime = -10f;
    private float _lastIInputTime = -10f;
    private float _lastLInputTime = -10f;
    private float _lastDodgeTime = -10f;

    public bool IsAttacking => _isAttacking;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sprite = GetComponent<SpriteRenderer>();
        _healthSystem = GetComponent<HealthSystem>();
        _comboManager = GetComponent<ComboManager>();
        _overclockMeter = GetComponent<OverclockMeter>();
        _hitbox = GetComponentInChildren<AttackHitbox>();

        _visualCombat = GetComponent<IronCircuit.Combat.FighterVisualCombat>() ?? gameObject.AddComponent<IronCircuit.Combat.FighterVisualCombat>();
        _visualCombat.isPlayer = true;
        _visualCombat.bladeColor = new Color(0f, 0.95f, 1f, 1f);

        if (_comboManager != null)
        {
            _comboManager.maxComboCount = 99;
        }

        // Frictionless physics so fighters never stick to walls or snag on each other + solid snappy gravity
        FighterPhysics.ConfigureBody(_rb, 3f);

        // Ensure collider is smooth vertical CapsuleCollider2D to glide over opponent without corner snags
        var boxCol = GetComponent<BoxCollider2D>();
        if (boxCol != null && GetComponent<CapsuleCollider2D>() == null)
        {
            Vector2 sz = boxCol.size;
            Vector2 off = boxCol.offset;
            Destroy(boxCol);
            var cap = gameObject.AddComponent<CapsuleCollider2D>();
            cap.size = sz;
            cap.offset = off;
            cap.direction = CapsuleDirection2D.Vertical;
            cap.sharedMaterial = FighterPhysics.Frictionless;
        }
    }

    private void Start()
    {
        FindEnemy();
        if (_healthSystem != null)
        {
            _healthSystem.maxHealth = 220f;
            _healthSystem.ResetHealth();
            _healthSystem.OnDamaged += OnPlayerDamaged;
            _healthSystem.OnKO += OnPlayerKO;
        }
    }

    private void OnDestroy()
    {
        if (_healthSystem != null)
        {
            _healthSystem.OnDamaged -= OnPlayerDamaged;
            _healthSystem.OnKO -= OnPlayerKO;
        }
    }

    private void FindEnemy()
    {
        if (_enemyTransform != null && _enemyCtrl != null) return;
        var enemyObj = GameObject.FindGameObjectWithTag("Enemy") ?? GameObject.Find("Enemy");
        if (enemyObj != null)
        {
            _enemyTransform = enemyObj.transform;
            _enemyCtrl = enemyObj.GetComponent<EnemyAIController>();

            // Never allow fighters to stack vertically on top of each other!
            var myCol = GetComponent<Collider2D>();
            var oppCol = enemyObj.GetComponent<Collider2D>();
            if (myCol != null && oppCol != null)
            {
                Physics2D.IgnoreCollision(myCol, oppCol, true);
            }
        }
    }

    private void Update()
    {
        if (_enemyTransform == null) FindEnemy();

        // TAB key instant Control Scheme toggle
        try
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleControlScheme();
            }
        }
        catch { }
        try
        {
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                ToggleControlScheme();
            }
        }
        catch { }

        if (isIntroFrozen)
        {
            if (_hud == null) _hud = FindFirstObjectByType<IronCircuit.UI.ArenaCombatHUD>();
            if (_hud != null && _hud.currentState == IronCircuit.UI.ArenaCombatHUD.MatchState.Fighting)
            {
                isIntroFrozen = false;
            }
            else
            {
                _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
                return;
            }
        }

        if (_healthSystem.IsDead)
        {
            _rb.linearVelocity = Vector2.zero;
            float koDir = _sprite.flipX ? 1f : -1f;
            transform.localRotation = Quaternion.Euler(0, 0, koDir * 85f);
            return;
        }

        if (isGrappled)
        {
            if (_enemyCtrl == null || _enemyCtrl.currentState != EnemyAIController.AIState.SpecialMove)
            {
                isGrappled = false;
                transform.localRotation = Quaternion.identity;
                _isHurt = false;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
        }

        CheckGrounded();
        UpdateTimers();
        UpdateFacing();

        // Safety timeout watchdog for attacks (allows full 0.85s grapple sequence to finish)
        if (_isAttacking && Time.time - _attackStartTime > 1.25f)
        {
            _isAttacking = false;
        }

        _moveAxis = GetHorizontalInput();
        HandleDash();
        HandleCombat();
        transform.localScale = Vector3.one;
    }

    private void FixedUpdate()
    {
        if (_rb == null || _healthSystem == null) return;
        CheckGrounded();

        if (isIntroFrozen || isGrappled || _healthSystem.IsDead)
        {
            _rb.linearVelocity = new Vector2(0f, isGrappled || _healthSystem.IsDead ? 0f : _rb.linearVelocity.y);
            ClampBody();
            return;
        }

        if (!_isDashing && !_isAttacking && !_isHurt && !_healthSystem.isBlocking)
            _rb.linearVelocity = new Vector2(_moveAxis * _moveSpeed, _rb.linearVelocity.y);
        else if (_healthSystem.isBlocking && !_isDashing)
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);

        if (!_isDashing && _rb.position.y > -1.30f && _rb.linearVelocity.y <= 0.45f)
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Min(_rb.linearVelocity.y, -6.5f));

        HandleJump();
        ClampBody();
    }

    private void ClampBody()
    {
        Vector2 p = _rb.position;
        float x = Mathf.Clamp(p.x, -5.8f, 5.8f);
        float y = Mathf.Clamp(p.y, -1.35f, 1.8f);
        if (y >= 1.8f && _rb.linearVelocity.y > 0f)
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
        if (y <= -1.35f && _rb.linearVelocity.y < 0f)
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
        if (!Mathf.Approximately(x, p.x))
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        if (x != p.x || y != p.y)
            _rb.position = new Vector2(x, y);
    }

    private void UpdateTimers()
    {
        if (_isGrounded)
        {
            _coyoteTimer = 0.15f;
            _canDoubleJump = true;
        }
        else
        {
            _coyoteTimer -= Time.deltaTime;
        }

        if (GetJumpDown())
        {
            _jumpBufferTimer = 0.15f;
        }
        else
        {
            _jumpBufferTimer -= Time.deltaTime;
        }
    }

    private void UpdateFacing()
    {
        if (_isAttacking || _isHurt) return;

        float moveInput = GetHorizontalInput();
        if (Mathf.Abs(moveInput) > 0.05f)
        {
            _sprite.flipX = moveInput < 0f;
        }
        else if (_enemyTransform != null)
        {
            _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        }

        UpdateHitboxDirection(_sprite.flipX ? -1f : 1f);
    }

    private void CheckGrounded()
    {
        Vector2 feetPos = new Vector2(transform.position.x, transform.position.y - 1.15f);
        int count = Physics2D.OverlapCircleNonAlloc(feetPos, 0.45f, GroundHits);
        bool touchingSolid = false;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = GroundHits[i];
            if (col != null && col.gameObject != gameObject && !col.isTrigger && !col.transform.IsChildOf(transform))
            {
                touchingSolid = true;
                break;
            }
        }

        _isGrounded = touchingSolid || transform.position.y <= -1.30f;
    }

    private void HandleMovement()
    {
        if (_isDashing || _healthSystem.isBlocking) return;

        float moveInput = GetHorizontalInput();
        _rb.linearVelocity = new Vector2(moveInput * _moveSpeed, _rb.linearVelocity.y);
    }

    private void HandleJump()
    {
        if (_isDashing || _healthSystem.isBlocking) return;
        if (_jumpBufferTimer <= 0f) return;

        if (_isGrounded || _coyoteTimer > 0f)
        {
            ExecuteJump();
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            return;
        }

        if (!_isGrounded && _canDoubleJump)
        {
            _canDoubleJump = false;
            ExecuteJump();
            _jumpBufferTimer = 0f;
            ProceduralAudio.PlayDash();
        }
    }

    private void ExecuteJump()
    {
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _jumpForce);
        _isGrounded = false;
        ProceduralAudio.PlayWhoosh();
    }

    private void HandleDash()
    {
        if (GetDashDown() && Time.time >= _lastDashTime + _dashCooldown && !_healthSystem.isBlocking)
        {
            StartCoroutine(DashRoutine());
        }
    }

    private IEnumerator DashRoutine()
    {
        _isDashing = true;
        _lastDashTime = Time.time;
        ProceduralAudio.PlayDash();

        float direction = _sprite.flipX ? -1f : 1f;
        _rb.linearVelocity = new Vector2(direction * _dashForce, _rb.linearVelocity.y);

        _sprite.color = new Color(0.6f, 0.9f, 1f, 0.85f);

        float dashDuration = 0.18f;
        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            if (GetLightAttackDown() || GetHeavyAttackDown() || GetKickAttackDown()) break;
            elapsed += Time.deltaTime;
            yield return null;
        }

        _sprite.color = Color.white;
        _isDashing = false;
    }

    private void HandleCombat()
    {
        // 1. TOP PRIORITY: A + S + D or J + K + I Simultaneous Tekken Super Move Input
        if (IsSuperComboInput())
        {
            PerformSpecialAttack();
            return;
        }

        // Dedicated Special Attack / Command Grab: [W] in Scheme 1, [U] / [O] / [Keypad3] in Scheme 2
        if (GetSpecialAttackDown())
        {
            PerformSpecialAttack();
            return;
        }

        // 2. Defensive Blocking & Guard
        bool isBlocking = IsBlockHeld();
        if (isBlocking && !_wasBlocking) _blockStartTime = Time.time;
        _wasBlocking = isBlocking;
        _healthSystem.isBlocking = isBlocking;
        _healthSystem.isParrying = isBlocking && (Time.time - _blockStartTime) <= parryWindow;

        if (isBlocking)
        {
            _sprite.color = new Color(0.5f, 0.85f, 1f); // Electric guard tint
            _visualCombat?.TriggerBlock(true);
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);

            // Counter Attack: Striking directly out of block!
            if (GetLightAttackDown() || GetHeavyAttackDown() || GetKickAttackDown())
            {
                PerformCounterAttack();
                return;
            }

            // Guard Dodge Evasion: Pressing move direction while holding guard
            float move = GetHorizontalInput();
            if (Mathf.Abs(move) > 0.35f && Time.time >= _lastDodgeTime + 0.40f)
            {
                PerformDodge(Mathf.Sign(move));
                return;
            }

            return;
        }
        else
        {
            _visualCombat?.TriggerBlock(false);
            if (_sprite.color != Color.white && !_isHurt) _sprite.color = Color.white;
        }

        if (_isAttacking || _isHurt) return;

        // 3. Airborne Jump Attacks
        if (!_isGrounded)
        {
            if (GetLightAttackDown() || GetHeavyAttackDown() || GetKickAttackDown())
            {
                PerformJumpAttack();
                return;
            }
        }

        // 4. Ground Combat Moves: Punch [A], Kick [S], Katana [D]
        if (GetPunchAttackDown())
        {
            PerformPunchAttack();
        }
        else if (GetKickAttackDown())
        {
            PerformKickAttack();
        }
        else if (GetSwordAttackDown())
        {
            PerformSwordAttack();
        }
    }

    // ==========================================
    // ATTACK SYSTEM & HIT FRAME ENGINE
    // ==========================================

    private void PerformPunchAttack()
    {
        if (_enemyTransform != null) _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        float dir = _sprite.flipX ? -1f : 1f;
        UpdateHitboxDirection(dir);

        _punchHandRight = !_punchHandRight; // Alternates Left Jab / Right Cross
        _isAttacking = true;
        _attackStartTime = Time.time;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(PunchAttackRoutine(dir, _punchHandRight));
    }

    private void PerformSwordAttack()
    {
        if (_enemyTransform != null) _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        float dir = _sprite.flipX ? -1f : 1f;
        UpdateHitboxDirection(dir);

        _swordCycle = (_swordCycle + 1) % 3; // Cycles Horizontal Slash (0) -> Overhead Cleave (1) -> Rising Uppercut (2)
        _isAttacking = true;
        _attackStartTime = Time.time;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(SwordAttackRoutine(dir, _swordCycle));
    }

    private void PerformKickAttack()
    {
        if (_enemyTransform != null) _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        float dir = _sprite.flipX ? -1f : 1f;
        UpdateHitboxDirection(dir);

        _kickHeavyStep = !_kickHeavyStep; // Alternates Snap Kick / Heavy Roundhouse
        _isAttacking = true;
        _attackStartTime = Time.time;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(KickAttackRoutine(dir, _kickHeavyStep));
    }

    private void PerformCounterAttack()
    {
        _healthSystem.isBlocking = false;
        _visualCombat?.TriggerBlock(false);

        if (_enemyTransform != null) _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        float dir = _sprite.flipX ? -1f : 1f;
        UpdateHitboxDirection(dir);

        _isAttacking = true;
        _attackStartTime = Time.time;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(CounterAttackRoutine(dir));
    }

    private void PerformDodge(float dir)
    {
        _lastDodgeTime = Time.time;
        _isAttacking = true;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(DodgeRoutine(dir));
    }

    private void PerformJumpAttack()
    {
        if (_enemyTransform != null) _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        float dir = _sprite.flipX ? -1f : 1f;
        UpdateHitboxDirection(dir);

        _isAttacking = true;
        _attackStartTime = Time.time;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(JumpAttackRoutine(dir));
    }

    private void PerformSpecialAttack()
    {
        if (_overclockMeter != null && !_overclockMeter.IsOverclocked && _overclockMeter.MeterPercent >= 0.5f)
        {
            _overclockMeter.TryActivateBurst();
        }

        if (_enemyTransform != null) _sprite.flipX = transform.position.x > _enemyTransform.position.x;
        float dir = _sprite.flipX ? -1f : 1f;
        UpdateHitboxDirection(dir);

        _isAttacking = true;
        _attackStartTime = Time.time;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);

        float dist = _enemyTransform != null ? Mathf.Abs(transform.position.x - _enemyTransform.position.x) : 99f;
        if (dist <= 3.4f && _enemyCtrl != null && !_enemyCtrl.isGrappled && _enemyCtrl.currentState != EnemyAIController.AIState.KO)
        {
            // Check if opponent defends against the special move!
            bool opponentDefended = _enemyCtrl.TryDefendSpecial(dir);
            if (opponentDefended)
            {
                // Cinematic Guard Deflect Clash!
                _attackRoutine = StartCoroutine(CinematicBlockedSpecialRoutine(dir));
            }
            else
            {
                // Undefended close special: The iconic Aerial Lift & Somersault Ground Slam!
                _attackRoutine = StartCoroutine(TekkenGrappleThrowRoutine(dir));
            }
        }
        else
        {
            // Mid/long range: High-Speed Overclock Katana Rush!
            _attackRoutine = StartCoroutine(OverclockKatanaThrustRoutine(dir));
        }
    }

    // ==========================================
    // ATTACK COROUTINES & HIT FRAMES
    // ==========================================

    private IEnumerator PunchAttackRoutine(float direction, bool isRightHand)
    {
        // 1. Audio
        if (isRightHand) ProceduralAudio.PlayHeavyPunch();
        else ProceduralAudio.PlayLightPunch();

        // 2. Articulated Anatomical Gauntlet Punch (Shoulder -> Elbow -> Forearm -> Fist)
        _visualCombat?.TriggerPunch(direction, isRightHand, isRightHand);

        // Gentle forward step (natural foot plant, not sliding across screen!)
        _rb.linearVelocity = new Vector2(direction * 1.2f, _rb.linearVelocity.y);

        float damage = isRightHand ? 9f : 7f;
        if (_overclockMeter != null && _overclockMeter.IsOverclocked) damage *= _overclockMeter.damageMultiplier;

        // Hit frame timing: strikes precisely at full arm extension (0.06s - 0.08s)
        yield return new WaitForSeconds(isRightHand ? 0.08f : 0.06f);

        Vector3 punchPos = transform.position + new Vector3(direction * 1.4f, 0.15f, 0f);
        ImpactVFX.SpawnPunchImpact(punchPos, isRightHand ? new Color(1f, 0.85f, 0.2f) : new Color(0.2f, 0.9f, 1f), isRightHand ? 1.4f : 1.1f);

        ExecuteHitFrame(isRightHand ? AttackHitbox.AttackType.Heavy : AttackHitbox.AttackType.Light, direction, damage, isRightHand, false);

        yield return new WaitForSeconds(isRightHand ? 0.14f : 0.10f);

        _isAttacking = false;
        _attackRoutine = null;
    }

    private IEnumerator SwordAttackRoutine(float direction, int swordStep)
    {
        ProceduralAudio.PlaySwordSlash();

        // 3 Distinct Katana Trajectories: Horizontal Slash, Overhead Cleave, Rising Uppercut
        if (swordStep == 0)
        {
            _visualCombat?.TriggerKatanaSlash(direction, false);
        }
        else if (swordStep == 1)
        {
            _visualCombat?.TriggerKatanaCleave(direction);
        }
        else
        {
            _visualCombat?.TriggerKatanaRising(direction);
        }

        Vector3 slashPos = transform.position + new Vector3(direction * 1.6f, 0.1f, 0f);
        KatanaSlashVFX.SpawnSlash(slashPos, direction, swordStep > 0 ? AttackHitbox.AttackType.Heavy : AttackHitbox.AttackType.Light);

        // Natural step forward
        _rb.linearVelocity = new Vector2(direction * 1.5f, _rb.linearVelocity.y);

        float damage = (swordStep == 0) ? 14f : 16f;
        if (_overclockMeter != null && _overclockMeter.IsOverclocked) damage *= _overclockMeter.damageMultiplier;

        // Hit frame syncs with blade crossing impact point
        yield return new WaitForSeconds(0.08f);
        ExecuteHitFrame(swordStep > 0 ? AttackHitbox.AttackType.Heavy : AttackHitbox.AttackType.Light, direction, damage, swordStep > 0, false);

        yield return new WaitForSeconds(swordStep > 0 ? 0.16f : 0.12f);

        _isAttacking = false;
        _attackRoutine = null;
    }

    private IEnumerator KickRoutine(float direction, bool isCrit)
    {
        return KickAttackRoutine(direction, isCrit);
    }

    private IEnumerator KickAttackRoutine(float direction, bool isHeavy)
    {
        ProceduralAudio.PlayKickAttackAudio();
        // Articulated Leg Rig: Hip lift, knee chamber at waist, shin extension, boot strike
        _visualCombat?.TriggerKick(direction, isHeavy);

        // Natural step plant
        _rb.linearVelocity = new Vector2(direction * 1.4f, _rb.linearVelocity.y);

        float damage = isHeavy ? 12f : 10f;
        if (_overclockMeter != null && _overclockMeter.IsOverclocked) damage *= _overclockMeter.damageMultiplier;

        // Hit frame syncs with knee snapping straight
        yield return new WaitForSeconds(isHeavy ? 0.08f : 0.06f);

        Vector3 kickPos = transform.position + new Vector3(direction * 1.5f, -0.1f, 0f);
        ImpactVFX.SpawnKickImpact(kickPos, new Color(0.1f, 0.95f, 1f), isHeavy ? 1.5f : 1.2f);

        ExecuteHitFrame(AttackHitbox.AttackType.Light, direction, damage, isHeavy, true);

        yield return new WaitForSeconds(isHeavy ? 0.15f : 0.11f);

        _isAttacking = false;
        _attackRoutine = null;
    }

    private IEnumerator CounterAttackRoutine(float direction)
    {
        // Counter strike: Screen flash gold, instant dash thrust, critical damage!
        ScreenFlash.FlashGold(0.14f);
        ScreenShake.Instance?.ShakeLight();
        ProceduralAudio.PlayCriticalAttackAudio();
        ProceduralAudio.PlaySwordSlash();

        _visualCombat?.TriggerKatanaSlash(direction, true);

        Vector3 slashPos = transform.position + new Vector3(direction * 1.8f, 0.1f, 0f);
        KatanaSlashVFX.SpawnSlash(slashPos, direction, AttackHitbox.AttackType.Heavy);
        ImpactVFX.SpawnCriticalBurst(slashPos);

        _rb.linearVelocity = new Vector2(direction * 10f, 0f);
        transform.localRotation = Quaternion.Euler(0, 0, direction * -30f);

        float damage = 30f;
        if (_overclockMeter != null && _overclockMeter.IsOverclocked) damage *= _overclockMeter.damageMultiplier;

        ExecuteHitFrame(AttackHitbox.AttackType.Heavy, direction, damage, true, false);

        yield return new WaitForSeconds(0.22f);

        transform.localRotation = Quaternion.identity;
        _isAttacking = false;
        _attackRoutine = null;
    }

    private IEnumerator DodgeRoutine(float direction)
    {
        _healthSystem.isInvulnerable = true;
        _visualCombat?.TriggerDodge(direction);
        ProceduralAudio.PlayDash();

        _rb.linearVelocity = new Vector2(direction * 8.5f, _rb.linearVelocity.y);
        _sprite.color = new Color(0.6f, 0.95f, 1f, 0.8f);

        yield return new WaitForSeconds(0.22f);

        _sprite.color = Color.white;
        _healthSystem.isInvulnerable = false;
        _isAttacking = false;
        _attackRoutine = null;
    }

    private IEnumerator JumpAttackRoutine(float direction)
    {
        ProceduralAudio.PlayKickAttackAudio();
        _visualCombat?.TriggerJumpKick(direction);

        // Powerful downward dive kick
        _rb.linearVelocity = new Vector2(direction * 7.5f, -8.5f);
        transform.localRotation = Quaternion.Euler(0, 0, direction * -35f);

        float timeout = 0.35f;
        while (timeout > 0f && !_isGrounded)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        // Landing impact
        Vector3 landPos = transform.position + new Vector3(direction * 0.8f, -0.2f, 0f);
        ImpactVFX.SpawnKickImpact(landPos, new Color(0f, 0.95f, 1f), 1.6f);
        ScreenShake.Instance?.ShakeLight();

        float damage = 20f;
        if (_overclockMeter != null && _overclockMeter.IsOverclocked) damage *= _overclockMeter.damageMultiplier;
        ExecuteHitFrame(AttackHitbox.AttackType.Heavy, direction, damage, true, true);

        transform.localRotation = Quaternion.identity;
        _isAttacking = false;
        _attackRoutine = null;
    }

    /// <summary>
    /// Tekken-Style 5-Hit Cinematic Super Move triggered by [A + S + D] close to the opponent.
    /// Features character voice cry, manga shout banner, gauntlet flurry, roundhouse launch,
    /// twin katana aerial slices, and an overclock ground cleave slam with dizzy stun!
    /// </summary>
    private IEnumerator CinematicTekkenSuperRoutine(float direction)
    {
        try
        {
            // 1. VOICE LINE CALLOUT & BANNER SHOUT
            FighterVoiceSystem.TriggerBattleCry("KADE", new Color(0f, 0.95f, 1f));

            // 2. CINEMATIC FOCUS & HITSTOP DILATION
            ScreenFlash.FlashGold(0.18f);
            ScreenShake.Instance?.ShakeLight();
            ProceduralAudio.PlayGrappleLatchAudio();

            float groundY = -1.35f;
            _rb.linearVelocity = Vector2.zero;

            // Anchor both fighters to ground deck
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            if (_enemyTransform != null)
            {
                _enemyTransform.position = new Vector3(transform.position.x + direction * 1.15f, groundY, _enemyTransform.position.z);
                if (_enemyCtrl != null) _enemyCtrl.BeGrappled(transform);
            }

            // Brief dramatic slow-motion focus
            Time.timeScale = 0.55f;
            yield return new WaitForSecondsRealtime(0.20f);
            Time.timeScale = 1.0f;

            Vector3 hitPos = transform.position + new Vector3(direction * 1.1f, 0.15f, 0f);

            // === HIT 1: Left Gauntlet Jab ===
            _visualCombat?.TriggerPunch(direction, false, false);
            ProceduralAudio.PlayLightPunch();
            ImpactVFX.SpawnPunchImpact(hitPos, new Color(0.2f, 0.95f, 1f), 1.3f);
            if (_enemyCtrl != null && _enemyCtrl.healthSystem != null)
            {
                _enemyCtrl.healthSystem.TakeDamage(4f);
                _enemyCtrl.GetComponent<IronCircuit.Combat.FighterVisualCombat>()?.TriggerHitReaction(direction, false);
            }
            _comboManager?.RegisterHit();
            yield return new WaitForSeconds(0.12f);

            // === HIT 2: Right Cyber Gauntlet Gut Punch ===
            _visualCombat?.TriggerPunch(direction, true, true);
            ProceduralAudio.PlayHeavyPunch();
            ImpactVFX.SpawnPunchImpact(hitPos + Vector3.up * 0.1f, new Color(1f, 0.85f, 0.2f), 1.5f);
            if (_enemyCtrl != null && _enemyCtrl.healthSystem != null)
            {
                _enemyCtrl.healthSystem.TakeDamage(5f);
                _enemyCtrl.GetComponent<IronCircuit.Combat.FighterVisualCombat>()?.TriggerHitReaction(direction, false);
            }
            _comboManager?.RegisterHit();
            yield return new WaitForSeconds(0.14f);

            // === HIT 3: High Roundhouse Launching Kick ===
            _visualCombat?.TriggerKick(direction, true);
            ProceduralAudio.PlayKickAttackAudio();
            ImpactVFX.SpawnKickImpact(hitPos + Vector3.up * 0.3f, new Color(0f, 0.95f, 1f), 1.6f);
            if (_enemyCtrl != null && _enemyCtrl.healthSystem != null)
            {
                _enemyCtrl.healthSystem.TakeDamage(5f);
                _enemyCtrl.GetComponent<IronCircuit.Combat.FighterVisualCombat>()?.TriggerHitReaction(direction, false);
                if (_enemyTransform != null) _enemyTransform.position += new Vector3(direction * 0.25f, 0.85f, 0f);
            }
            _comboManager?.RegisterHit();
            yield return new WaitForSeconds(0.15f);

            // === HIT 4: Katana Draw & Twin Blade Cross Slice ===
            _visualCombat?.TriggerKatanaSlash(direction, false);
            ProceduralAudio.PlaySwordSlash();
            KatanaSlashVFX.SpawnSlash(hitPos + Vector3.up * 0.5f, direction, AttackHitbox.AttackType.Special);
            if (_enemyCtrl != null && _enemyCtrl.healthSystem != null)
            {
                _enemyCtrl.healthSystem.TakeDamage(6f);
                _enemyCtrl.GetComponent<IronCircuit.Combat.FighterVisualCombat>()?.TriggerHitReaction(direction, false);
            }
            _comboManager?.RegisterHit();
            yield return new WaitForSeconds(0.16f);

            // === HIT 5: Overclock Ground-Cleave Finisher Slam! ===
            _visualCombat?.TriggerKatanaSlash(direction, true);
            ProceduralAudio.PlayGroundSlamAudio();
            ProceduralAudio.PlayCriticalAttackAudio();
            ScreenShake.Instance?.ShakeSlam();
            ScreenFlash.FlashRed(0.25f);

            Vector3 groundImpactPos = new Vector3(transform.position.x + direction * 1.1f, groundY, 0f);
            ImpactVFX.SpawnShockwave(groundImpactPos, new Color(0f, 0.95f, 1f), 4.6f, 0.32f);
            ImpactVFX.SpawnCriticalBurst(groundImpactPos);

            float finisherDamage = 8f;
            if (_overclockMeter != null && _overclockMeter.IsOverclocked) finisherDamage *= _overclockMeter.damageMultiplier;

            if (_enemyCtrl != null)
            {
                _enemyCtrl.BeSlammed(groundImpactPos, finisherDamage);
            }

            _comboManager?.RegisterHit();
            _overclockMeter?.AddMeter(35f);

            yield return new WaitForSeconds(0.26f);
        }
        finally
        {
            Time.timeScale = 1.0f;
            transform.localRotation = Quaternion.identity;
            transform.position = new Vector3(transform.position.x, -1.35f, transform.position.z);
            if (_enemyTransform != null && _enemyCtrl != null && _enemyCtrl.isGrappled)
            {
                _enemyCtrl.isGrappled = false;
                _enemyCtrl.transform.localRotation = Quaternion.identity;
                _enemyTransform.position = new Vector3(_enemyTransform.position.x, -1.35f, _enemyTransform.position.z);
                if (_enemyCtrl.currentState != EnemyAIController.AIState.KO)
                {
                    _enemyCtrl.ChangeState(EnemyAIController.AIState.Idle);
                }
            }
            _isAttacking = false;
            _attackRoutine = null;
        }
    }

    /// <summary>
    /// Iconic Tekken Aerial Lift & Somersault Ground Slam:
    /// Kade latches onto the opponent, delivers a cyber gut strike, lifts them high into the air,
    /// somersaults 180° mid-air, and drives them down head-first into the concrete deck!
    /// </summary>
    private IEnumerator TekkenGrappleThrowRoutine(float direction)
    {
        try
        {
            // 1. VOICE LINE CALLOUT & BANNER SHOUT
            FighterVoiceSystem.TriggerBattleCry("KADE", new Color(0f, 0.95f, 1f));

            // 2. LATCH ONTO OPPONENT
            ProceduralAudio.PlayGrappleLatchAudio();
            HitStop.LightHit();
            ScreenShake.Instance?.ShakeLight();
            ScreenFlash.FlashGold(0.18f);

            float groundY = -1.35f;
            _rb.linearVelocity = Vector2.zero;

            // Snap into grapple position
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            if (_enemyTransform != null)
            {
                transform.position = new Vector3(_enemyTransform.position.x - direction * 0.95f, groundY, transform.position.z);
                _enemyTransform.position = new Vector3(_enemyTransform.position.x, groundY, _enemyTransform.position.z);
                if (_enemyCtrl != null) _enemyCtrl.BeGrappled(transform);
            }

            Vector3 hitPos = transform.position + new Vector3(direction * 1.0f, 0.15f, 0f);

            // Swift gut strike before launching into the air!
            _visualCombat?.TriggerPunch(direction, true, true);
            ProceduralAudio.PlayHeavyPunch();
            ImpactVFX.SpawnPunchImpact(hitPos, new Color(1f, 0.85f, 0.2f), 1.5f);
            if (_enemyCtrl != null && _enemyCtrl.healthSystem != null)
            {
                _enemyCtrl.healthSystem.TakeDamage(6f);
                _enemyCtrl.GetComponent<IronCircuit.Combat.FighterVisualCombat>()?.TriggerHitReaction(direction, false);
            }
            _comboManager?.RegisterHit();

            yield return new WaitForSeconds(0.14f);

            // 3. AERIAL LIFT & 180° SOMERSAULT FLIP: Soar up high into the air!
            ProceduralAudio.PlayWhoosh();
            float jumpHeight = 3.6f;
            float startY = groundY;
            float apexY = startY + jumpHeight;

            float liftTime = 0.34f;
            float elapsed = 0f;
            while (elapsed < liftTime)
            {
                float t = elapsed / liftTime;
                float curY = Mathf.Lerp(startY, apexY, Mathf.Sin(t * Mathf.PI * 0.5f));
                transform.position = new Vector3(transform.position.x + direction * 1.5f * Time.deltaTime, curY, transform.position.z);

                float flipAngle = Mathf.Lerp(0f, 180f, t) * direction;
                transform.localRotation = Quaternion.Euler(0, 0, flipAngle);

                if (_enemyTransform != null)
                {
                    _enemyTransform.position = transform.position + new Vector3(direction * 0.45f, 0.55f, 0f);
                    _enemyTransform.localRotation = Quaternion.Euler(0, 0, -flipAngle);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Trigger authentic Slam action sprite (Kade_Slam) at apex descent!
            _visualCombat?.TriggerSlam(direction);

            // 4. EARTH-SHATTERING GROUND SLAM! Drive opponent head-first into the concrete deck!
            float slamTime = 0.12f;
            elapsed = 0f;
            while (elapsed < slamTime)
            {
                float t = elapsed / slamTime;
                float curY = Mathf.Lerp(apexY, startY, t * t);
                transform.position = new Vector3(transform.position.x, curY, transform.position.z);
                if (_enemyTransform != null)
                {
                    _enemyTransform.position = transform.position + new Vector3(direction * 0.65f, 0f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = new Vector3(transform.position.x, startY, transform.position.z);
            transform.localRotation = Quaternion.identity;

            // Hold devastating Ground Slam impact pose!
            _visualCombat?.TriggerSlam(direction);

            // Ground Impact FX & Sound!
            Vector3 slamImpactPos = transform.position + new Vector3(direction * 0.85f, 0f, 0f);
            ProceduralAudio.PlayGroundSlamAudio();
            ProceduralAudio.PlayCriticalAttackAudio();
            ScreenShake.Instance?.ShakeSlam();
            ScreenFlash.FlashRed(0.35f);

            ImpactVFX.SpawnShockwave(slamImpactPos, new Color(0f, 0.95f, 1f), 4.8f, 0.32f);
            ImpactVFX.SpawnPunchImpact(slamImpactPos, new Color(1f, 0.85f, 0.1f), 2.5f);
            ImpactVFX.SpawnCriticalBurst(slamImpactPos);

            // Apply slam finisher damage to enemy
            float slamDmg = 34f;
            if (_overclockMeter != null && _overclockMeter.IsOverclocked) slamDmg *= _overclockMeter.damageMultiplier;

            if (_enemyCtrl != null)
            {
                _enemyCtrl.BeSlammed(slamImpactPos, slamDmg);
            }

            _comboManager?.RegisterHit();
            _overclockMeter?.AddMeter(35f);

            yield return new WaitForSeconds(0.24f);
        }
        finally
        {
            float groundY = -1.35f;
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            transform.localRotation = Quaternion.identity;
            _rb.linearVelocity = Vector2.zero;

            if (_enemyTransform != null && _enemyCtrl != null && _enemyCtrl.isGrappled)
            {
                _enemyCtrl.isGrappled = false;
                _enemyTransform.position = new Vector3(_enemyTransform.position.x, groundY, _enemyTransform.position.z);
                _enemyTransform.localRotation = Quaternion.identity;
                if (_enemyCtrl.currentState != EnemyAIController.AIState.KO)
                {
                    _enemyCtrl.ChangeState(EnemyAIController.AIState.Idle);
                }
            }

            _isAttacking = false;
            _attackRoutine = null;
        }
    }

    /// <summary>
    /// Triggered when the opponent anticipates and blocks the player's Special Move!
    /// The opponent raises a fortified guard, absorbs the hits with metallic block clangs and chip damage,
    /// and parries the final strike, pushing the player back into neutral and counter-attacking!
    /// </summary>
    private IEnumerator CinematicBlockedSpecialRoutine(float direction)
    {
        try
        {
            FighterVoiceSystem.TriggerBattleCry("KADE", new Color(0f, 0.95f, 1f));
            ScreenFlash.FlashGold(0.12f);
            ScreenShake.Instance?.ShakeLight();

            float groundY = -1.35f;
            _rb.linearVelocity = Vector2.zero;
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);

            Vector3 hitPos = transform.position + new Vector3(direction * 1.2f, 0.15f, 0f);

            // === BLOCKED HIT 1: Left Gauntlet Strike ===
            _visualCombat?.TriggerPunch(direction, false, false);
            ProceduralAudio.PlayLightPunch();
            ProceduralAudio.PlayBlock();
            ImpactVFX.SpawnShockwave(hitPos, new Color(0.4f, 0.8f, 1f), 1.2f, 0.10f);
            _enemyCtrl?.healthSystem?.TakeDamage(2f);
            DamageNumberPopup.Instance?.SpawnDamage(hitPos, 2f, DamagePopupType.Block);
            yield return new WaitForSeconds(0.11f);

            // === BLOCKED HIT 2: Right Gauntlet Smash ===
            _visualCombat?.TriggerPunch(direction, true, true);
            ProceduralAudio.PlayHeavyPunch();
            ProceduralAudio.PlayBlock();
            ImpactVFX.SpawnShockwave(hitPos, new Color(0.4f, 0.8f, 1f), 1.4f, 0.10f);
            _enemyCtrl?.healthSystem?.TakeDamage(2f);
            DamageNumberPopup.Instance?.SpawnDamage(hitPos, 2f, DamagePopupType.Block);
            yield return new WaitForSeconds(0.12f);

            // === BLOCKED HIT 3: Roundhouse Kick ===
            _visualCombat?.TriggerKick(direction, true);
            ProceduralAudio.PlayKickAttackAudio();
            ProceduralAudio.PlayBlock();
            ImpactVFX.SpawnShockwave(hitPos, new Color(0.4f, 0.8f, 1f), 1.5f, 0.12f);
            _enemyCtrl?.healthSystem?.TakeDamage(2f);
            DamageNumberPopup.Instance?.SpawnDamage(hitPos, 2f, DamagePopupType.Block);
            yield return new WaitForSeconds(0.13f);

            // === BLOCKED HIT 4: Katana Slash ===
            _visualCombat?.TriggerKatanaSlash(direction, false);
            ProceduralAudio.PlaySwordSlash();
            ProceduralAudio.PlayBlock();
            KatanaSlashVFX.SpawnSlash(hitPos, direction, AttackHitbox.AttackType.Light);
            _enemyCtrl?.healthSystem?.TakeDamage(3f);
            DamageNumberPopup.Instance?.SpawnDamage(hitPos, 3f, DamagePopupType.Block);
            yield return new WaitForSeconds(0.14f);

            // === HIT 5: PARRIED / DEFLECTED FINISHER! ===
            _visualCombat?.TriggerKatanaCleave(direction);
            ProceduralAudio.PlaySwordSlash();
            ProceduralAudio.PlayBlock();
            ProceduralAudio.PlayGong();
            ScreenShake.Instance?.ShakeHeavy();
            ScreenFlash.FlashGold(0.20f);

            ImpactVFX.SpawnCriticalBurst(hitPos);
            _enemyCtrl?.healthSystem?.TakeDamage(3f);
            DamageNumberPopup.Instance?.SpawnCustom(hitPos + Vector3.up * 0.5f, "GUARD DEFLECT!", new Color(0.3f, 0.9f, 1f), 24);

            // Player is pushed back into neutral by the boss's defensive deflection!
            _rb.linearVelocity = new Vector2(-direction * 5.5f, 1.2f);

            yield return new WaitForSeconds(0.24f);

            // Boss immediately retaliates after deflecting the special!
            if (_enemyCtrl != null && _enemyCtrl.currentState != EnemyAIController.AIState.KO)
            {
                _enemyCtrl.ChangeState(EnemyAIController.AIState.Idle);
                _enemyCtrl.PerformArmoredCounter();
            }
        }
        finally
        {
            transform.localRotation = Quaternion.identity;
            transform.position = new Vector3(transform.position.x, -1.35f, transform.position.z);
            _isAttacking = false;
            _attackRoutine = null;
        }
    }

    private IEnumerator OverclockKatanaThrustRoutine(float direction)
    {
        // High-Speed Overclock Katana Rush
        FighterVoiceSystem.TriggerBattleCry("KADE", new Color(0f, 0.95f, 1f));
        ScreenFlash.FlashCyan(0.12f);
        ProceduralAudio.PlayWhoosh();
        ProceduralAudio.PlaySwordSlash();
        ProceduralAudio.PlayHeavyPunch();

        _visualCombat?.TriggerKatanaSlash(direction, true);

        Vector3 slashPos = transform.position + new Vector3(direction * 1.8f, 0.15f, 0f);
        KatanaSlashVFX.SpawnSlash(slashPos, direction, AttackHitbox.AttackType.Special);
        ImpactVFX.SpawnCriticalBurst(slashPos);

        // Fast forward thrust
        _rb.linearVelocity = new Vector2(direction * 7.5f, 0f);

        Quaternion startRot = Quaternion.identity;
        Quaternion superRot = Quaternion.Euler(0, 0, direction * -20f);
        transform.localRotation = superRot;

        float damage = 22f;
        if (_overclockMeter != null && _overclockMeter.IsOverclocked) damage *= _overclockMeter.damageMultiplier;

        ExecuteHitFrame(AttackHitbox.AttackType.Special, direction, damage, true, false);

        yield return new WaitForSeconds(0.20f);

        transform.localRotation = startRot;
        _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
        _isAttacking = false;
        _attackRoutine = null;
    }

    // ==========================================
    // UNIFIED HIT FRAME IMPACT RESOLUTION
    // ==========================================
    private void ExecuteHitFrame(AttackHitbox.AttackType type, float direction, float damage, bool isCrit, bool isKick)
    {
        Vector2 sweepCenter = (Vector2)transform.position + new Vector2(direction * 1.5f, 0.1f);
        int hitCount = Physics2D.OverlapBoxNonAlloc(sweepCenter, new Vector2(3.2f, 2.6f), 0f, SwingHits);
        bool hitConnected = false;
        bool wasBlocked = false;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = SwingHits[i];
            if (col != null && col.gameObject != gameObject && !col.transform.IsChildOf(transform))
            {
                var targetHealth = col.GetComponent<HealthSystem>() ?? col.GetComponentInParent<HealthSystem>();
                if (targetHealth != null && !targetHealth.IsDead && targetHealth != _healthSystem)
                {
                    if (targetHealth.isParrying)
                    {
                        ProceduralAudio.PlayParry();
                        IronCircuit.Save.CampaignSave.RecordParry();
                        IronCircuit.Effects.CombatSparks.Burst(sweepCenter, new Color(0.85f, 0.95f, 1f), 8);
                        HitStop.HeavyHit();
                        ScreenShake.Instance?.ShakeLight();
                        _rb.linearVelocity = new Vector2(-direction * 2.4f, _rb.linearVelocity.y);
                        DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, 0f, DamagePopupType.Parry);
                        _isAttacking = false;
                        break;
                    }

                    wasBlocked = targetHealth.isBlocking;
                    targetHealth.TakeDamage(damage);
                    hitConnected = true;

                    if (wasBlocked)
                    {
                        ProceduralAudio.PlaySwordClash();
                        IronCircuit.Effects.CombatSparks.Burst(sweepCenter, new Color(1f, 0.86f, 0.55f), 6);
                        HitStop.LightHit();
                        ScreenShake.Instance?.ShakeLight();
                        _rb.linearVelocity = new Vector2(-direction * 2.2f, _rb.linearVelocity.y);
                        DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, damage * 0.2f, DamagePopupType.Block);
                    }
                    else
                    {
                        var enemyRb = col.GetComponent<Rigidbody2D>() ?? col.GetComponentInParent<Rigidbody2D>();
                        if (enemyRb != null)
                        {
                            float kb = isCrit ? 9.5f : (type == AttackHitbox.AttackType.Heavy ? 7.5f : 4.5f);
                            enemyRb.linearVelocity = new Vector2(direction * kb, isKick ? 3.0f : 2.0f);
                        }

                        // ==========================================
                        // AESTHETIC HIT TIERS & ATTACK-SPECIFIC AUDIO
                        // ==========================================
                        if (isCrit)
                        {
                            // CRITICAL HIT:
                            // 👊 → screen flash → impact particles → stronger shake → slow motion
                            ScreenFlash.FlashCritical(0.18f);
                            HitStop.CritHit();
                            ScreenShake.Instance?.Shake(0.35f, 0.24f);
                            SlowMotionManager.Instance?.DoSlowMotion(0.2f, 0.25f);
                            ImpactVFX.SpawnCriticalBurst(sweepCenter);
                            ProceduralAudio.PlayCriticalAttackAudio();
                            DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, damage, DamagePopupType.Special);
                        }
                        else if (type == AttackHitbox.AttackType.Heavy)
                        {
                            // HEAVY PUNCH:
                            // 👊 → freeze 0.08 sec → 💥 → camera shake → particles → sound
                            HitStop.HeavyHit(); // EXACT 0.08s freeze!
                            ScreenShake.Instance?.ShakeHeavy();
                            ScreenFlash.FlashGold(0.12f);
                            ImpactVFX.SpawnShockwave(sweepCenter, new Color(1f, 0.8f, 0.1f), 2.8f, 0.2f);
                            ImpactVFX.SpawnPunchImpact(sweepCenter, new Color(1f, 0.5f, 0.1f), 1.5f);
                            ProceduralAudio.PlayHeavyAttackAudio();
                            DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, damage, DamagePopupType.Heavy);
                        }
                        else if (isKick)
                        {
                            // KICK:
                            HitStop.LightHit();
                            ScreenShake.Instance?.ShakeLight();
                            ImpactVFX.SpawnKickImpact(sweepCenter, new Color(0.2f, 0.85f, 1f), 1.4f);
                            ProceduralAudio.PlayKickAttackAudio();
                            DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, damage, DamagePopupType.Combo);
                        }
                        else
                        {
                            // NORMAL PUNCH / LIGHT ATTACK:
                            // 👊 → 💥
                            HitStop.LightHit();
                            ScreenShake.Instance?.ShakeLight();
                            ImpactVFX.SpawnPunchImpact(sweepCenter, new Color(0f, 0.95f, 1f), 1.1f);
                            ProceduralAudio.PlayLightAttackAudio();
                            DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, damage, DamagePopupType.Normal);
                        }

                        _comboManager?.RegisterHit();
                        _overclockMeter?.AddMeter(type == AttackHitbox.AttackType.Heavy ? 16f : 9f);
                    }
                    break;
                }
            }
        }
    }

    // ==========================================
    // DAMAGE & KO HANDLERS
    // ==========================================
    private void OnPlayerDamaged()
    {
        if (_healthSystem.IsDead) return;
        _comboManager?.ResetCombo();
        _visualCombat?.TriggerHitReaction(_sprite.flipX ? 1f : -1f, false);
        StartCoroutine(PlayerHurtRoutine());
    }

    private IEnumerator PlayerHurtRoutine()
    {
        _isHurt = true;
        ScreenFlash.FlashRed(0.12f);
        ScreenShake.Instance?.ShakeLight();
        ProceduralAudio.PlayLightPunch();

        float dir = _sprite.flipX ? 1f : -1f;
        transform.localRotation = Quaternion.Euler(0, 0, dir * 24f);

        _sprite.color = new Color(1f, 0.35f, 0.35f);
        yield return new WaitForSeconds(0.12f);
        _sprite.color = Color.white;
        transform.localRotation = Quaternion.identity;
        _isHurt = false;
    }

    private void OnPlayerKO()
    {
        _comboManager?.ResetCombo();
        _visualCombat?.TriggerHitReaction(_sprite.flipX ? 1f : -1f, true);
        ScreenFlash.FlashRed(0.35f);
        ScreenShake.Instance?.ShakeKO();
        ProceduralAudio.PlayKO();
        HitStop.KOHit();
        float dir = _sprite.flipX ? 1f : -1f;
        transform.localRotation = Quaternion.Euler(0, 0, dir * 85f);
        _rb.linearVelocity = Vector2.zero;
    }

    public void EnterDizzy(float duration)
    {
        // Dizziness removed per user request
    }

    public bool isGrappled = false;
    private Coroutine _grappleVictimRoutine;

    public void BeGrappled(Transform grabber)
    {
        isGrappled = true;
        _isAttacking = false;
        _isDashing = false;
        _healthSystem.isBlocking = false;
        if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
        if (_grappleVictimRoutine != null) { StopCoroutine(_grappleVictimRoutine); _grappleVictimRoutine = null; }
        _rb.linearVelocity = Vector2.zero;
        _isHurt = true;
    }

    public void BeSlammed(Vector3 groundPos, float damage)
    {
        transform.position = new Vector3(groundPos.x, -1.35f, 0f);
        float dirX = _sprite != null && _sprite.flipX ? 1f : -1f;
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 35f);
        _healthSystem?.TakeDamage(damage);
        if (_grappleVictimRoutine != null) StopCoroutine(_grappleVictimRoutine);
        _grappleVictimRoutine = StartCoroutine(PlayerSlamRecoveryRoutine());
    }

    private IEnumerator PlayerSlamRecoveryRoutine()
    {
        try
        {
            _isHurt = true;
            _visualCombat?.TriggerHitReaction(_sprite != null && _sprite.flipX ? 1f : -1f, true);
            yield return new WaitForSeconds(0.24f);
        }
        finally
        {
            transform.localRotation = Quaternion.identity;
            transform.position = new Vector3(transform.position.x, -1.35f, 0f);
            isGrappled = false;
            _isHurt = false;
            _grappleVictimRoutine = null;
        }
    }

    public void ResetForNextRound(Vector3 startPos)
    {
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }

        _isAttacking = false;
        _isHurt = false;
        _isDashing = false;
        isIntroFrozen = false;
        transform.position = startPos;
        transform.localRotation = Quaternion.identity;
        if (_sprite != null)
        {
            _sprite.color = Color.white;
            _sprite.flipX = false; // Always face right toward opponent at round start
        }
        if (_rb != null) _rb.linearVelocity = Vector2.zero;
        if (_healthSystem != null) _healthSystem.ResetHealth();
        _visualCombat?.ResetVisuals();
    }

    private void UpdateHitboxDirection(float dir)
    {
        if (_hitbox != null)
        {
            float offsetX = Mathf.Abs(_hitbox.transform.localPosition.x);
            _hitbox.transform.localPosition = new Vector3(dir * (offsetX > 0.1f ? offsetX : 1.2f), _hitbox.transform.localPosition.y, 0f);
        }
    }

    // ==========================================
    // ROCK-SOLID CONTROL SCHEME INPUT ENGINE
    // Scheme 1 (Default): Arrows Move/Jump/Block | A = Light, S = Heavy, D = Kick, W = Special
    // Scheme 2: WASD Move/Jump/Block | J/LMB = Light, K/RMB = Heavy, I = Kick, U = Special
    // Press [TAB] to toggle instantly!
    // ==========================================
    private float GetHorizontalInput()
    {
        float val = 0f;

        if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
        {
            // Arrow Keys ONLY for movement! A and D are 100% reserved for Combat!
            try
            {
                if (Input.GetKey(KeyCode.LeftArrow)) val -= 1f;
                if (Input.GetKey(KeyCode.RightArrow)) val += 1f;
            }
            catch { }

            try
            {
                var kb = Keyboard.current;
                if (kb != null && val == 0f)
                {
                    if (kb.leftArrowKey.isPressed) val -= 1f;
                    if (kb.rightArrowKey.isPressed) val += 1f;
                }
            }
            catch { }
        }
        else
        {
            // WASD Movement
            try
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) val -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) val += 1f;
            }
            catch { }

            try
            {
                var kb = Keyboard.current;
                if (kb != null && val == 0f)
                {
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) val -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) val += 1f;
                }
            }
            catch { }
        }

        return val;
    }

    private bool GetJumpDown()
    {
        // SPACE is universal jump across all schemes!
        try
        {
            if (Input.GetKeyDown(KeyCode.Space)) return true;
            if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow)) return true;
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) return true;
            }
        }
        catch { }

        try
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame) return true;
                if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
                {
                    if (kb.upArrowKey.wasPressedThisFrame) return true;
                }
                else
                {
                    if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) return true;
                }
            }
        }
        catch { }

        return false;
    }

    private bool GetDashDown()
    {
        try
        {
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || 
                Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Q)) return true;
        }
        catch { }

        try
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || 
                               kb.eKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)) return true;
        }
        catch { }

        return false;
    }

    public bool GetPunchAttackDown()
    {
        if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
        {
            // Scheme 1: A key is Punch (J is mirror, LMB also works)
            try
            {
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0)) return true;
            }
            catch { }

            try
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

                var kb = Keyboard.current;
                if (kb != null && (kb.aKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)) return true;
            }
            catch { }
        }
        else
        {
            // Scheme 2: J or LMB is Punch
            try
            {
                if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.F)) return true;
            }
            catch { }

            try
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

                var kb = Keyboard.current;
                if (kb != null && (kb.jKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)) return true;
            }
            catch { }
        }

        return false;
    }

    public bool GetKickAttackDown()
    {
        if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
        {
            // Scheme 1: S key is Kick (K is mirror, MMB also works)
            try
            {
                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.I) || Input.GetMouseButtonDown(2)) return true;
            }
            catch { }

            try
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.middleButton.wasPressedThisFrame) return true;

                var kb = Keyboard.current;
                if (kb != null && (kb.sKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)) return true;
            }
            catch { }
        }
        else
        {
            // Scheme 2: K or MMB is Kick
            try
            {
                if (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.I) || Input.GetMouseButtonDown(2) || Input.GetKeyDown(KeyCode.C)) return true;
            }
            catch { }

            try
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.middleButton.wasPressedThisFrame) return true;

                var kb = Keyboard.current;
                if (kb != null && (kb.kKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)) return true;
            }
            catch { }
        }

        return false;
    }

    public bool GetSwordAttackDown()
    {
        if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
        {
            // Scheme 1: D key is Katana Slash (L is mirror, RMB also works)
            try
            {
                if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.L) || Input.GetMouseButtonDown(1)) return true;
            }
            catch { }

            try
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.rightButton.wasPressedThisFrame) return true;

                var kb = Keyboard.current;
                if (kb != null && (kb.dKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame)) return true;
            }
            catch { }
        }
        else
        {
            // Scheme 2: L or RMB is Katana Slash
            try
            {
                if (Input.GetKeyDown(KeyCode.L) || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.R)) return true;
            }
            catch { }

            try
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.rightButton.wasPressedThisFrame) return true;

                var kb = Keyboard.current;
                if (kb != null && (kb.lKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame)) return true;
            }
            catch { }
        }

        return false;
    }

    private bool GetLightAttackDown() => GetPunchAttackDown();
    private bool GetHeavyAttackDown() => GetSwordAttackDown();

    private bool GetSpecialAttackDown()
    {
        try
        {
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Q) || 
                Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.O) || 
                Input.GetKeyDown(KeyCode.Keypad0) || Input.GetKeyDown(KeyCode.Keypad3)) return true;
        }
        catch { }

        try
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.fKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame || 
                               kb.eKey.wasPressedThisFrame || kb.uKey.wasPressedThisFrame || kb.oKey.wasPressedThisFrame || 
                               kb.numpad0Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)) return true;
        }
        catch { }

        return false;
    }

    public bool IsSuperComboInput()
    {
        // 1. Check A + S + D keys (Scheme 1 Tekken Super Move)
        bool aHeld = Input.GetKey(KeyCode.A);
        bool sHeld = Input.GetKey(KeyCode.S);
        bool dHeld = Input.GetKey(KeyCode.D);

        // 2. Check J + K + I or J + K + L keys (Scheme 2 Tekken Super Move)
        bool jHeld = Input.GetKey(KeyCode.J);
        bool kHeld = Input.GetKey(KeyCode.K);
        bool iHeld = Input.GetKey(KeyCode.I) || Input.GetKey(KeyCode.L);

        try
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed) aHeld = true;
                if (kb.sKey.isPressed) sHeld = true;
                if (kb.dKey.isPressed) dHeld = true;

                if (kb.jKey.isPressed) jHeld = true;
                if (kb.kKey.isPressed) kHeld = true;
                if (kb.iKey.isPressed || kb.lKey.isPressed) iHeld = true;
            }
        }
        catch { }

        // Track frame timestamps for 180ms input buffer
        if (Input.GetKeyDown(KeyCode.A)) _lastAInputTime = Time.time;
        if (Input.GetKeyDown(KeyCode.S)) _lastSInputTime = Time.time;
        if (Input.GetKeyDown(KeyCode.D)) _lastDInputTime = Time.time;

        if (Input.GetKeyDown(KeyCode.J)) _lastJInputTime = Time.time;
        if (Input.GetKeyDown(KeyCode.K)) _lastKInputTime = Time.time;
        if (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.L)) _lastIInputTime = Time.time;

        // A + S + D simultaneous or tightly buffered together
        if (aHeld && sHeld && dHeld) return true;
        if (Time.time - _lastAInputTime < 0.18f && Time.time - _lastSInputTime < 0.18f && Time.time - _lastDInputTime < 0.18f) return true;

        // J + K + I / J + K + L simultaneous or tightly buffered together
        if (jHeld && kHeld && iHeld) return true;
        if (Time.time - _lastJInputTime < 0.18f && Time.time - _lastKInputTime < 0.18f && Time.time - _lastIInputTime < 0.18f) return true;

        // Single key special shortcuts (W in Scheme 1, U in Scheme 2)
        if (GetSpecialAttackDown()) return true;

        return false;
    }

    private bool IsBlockHeld()
    {
        // L key is universal block
        try { if (Input.GetKey(KeyCode.L)) return true; } catch { }
        try { if (Keyboard.current != null && Keyboard.current.lKey.isPressed) return true; } catch { }

        if (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat)
        {
            // Scheme 1: Down Arrow, Left Shift, or Left Ctrl is Guard
            try { if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.LeftShift)) return true; } catch { }
            try { if (Keyboard.current != null && (Keyboard.current.downArrowKey.isPressed || Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.leftShiftKey.isPressed)) return true; } catch { }
        }
        else
        {
            // Scheme 2: S key is Guard / Crouch Block
            try { if (Input.GetKey(KeyCode.S)) return true; } catch { }
            try { if (Keyboard.current != null && Keyboard.current.sKey.isPressed) return true; } catch { }
        }

        return false;
    }

    public static void ToggleControlScheme()
    {
        ActiveScheme = (ActiveScheme == ControlScheme.ArrowsMove_WASDCombat) ?
            ControlScheme.WASDMove_MouseCombat : ControlScheme.ArrowsMove_WASDCombat;
        ProceduralAudio.PlayLightPunch();
    }
}

/// <summary>
/// Spawns spectacular glowing anime katana slash arcs for Kade and opponents with crackling lightning.
/// </summary>
public class KatanaSlashVFX : MonoBehaviour
{
    private static Sprite _cyanSlashSprite;
    private static Sprite _goldSlashSprite;
    private static Material _additiveSpriteMaterial;

    private static void LoadSpritesIfNeeded()
    {
        if (_cyanSlashSprite == null)
        {
            _cyanSlashSprite = Resources.Load<Sprite>("Art/KatanaSlash_Cyan") 
                            ?? Resources.Load<Sprite>("KatanaSlash_Cyan") 
                            ?? LoadSpriteFile("Assets/Art/KatanaSlash_Cyan.png") 
                            ?? CreateProceduralSlashSprite(new Color(0f, 0.95f, 1f, 1f));
        }
        if (_goldSlashSprite == null)
        {
            _goldSlashSprite = Resources.Load<Sprite>("Art/HeavySlash_Gold") 
                            ?? Resources.Load<Sprite>("HeavySlash_Gold") 
                            ?? LoadSpriteFile("Assets/Art/HeavySlash_Gold.png") 
                            ?? CreateProceduralSlashSprite(new Color(1f, 0.85f, 0.2f, 1f));
        }
        if (_additiveSpriteMaterial == null)
        {
            var shader = Shader.Find("Sprites/Default") 
                      ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                      ?? Shader.Find("Legacy Shaders/Particles/Additive")
                      ?? Shader.Find("Unlit/Color");
            if (shader != null)
            {
                _additiveSpriteMaterial = new Material(shader);
            }
        }
    }

    private static Sprite LoadSpriteFile(string path)
    {
        try
        {
            string fileNameOnly = System.IO.Path.GetFileName(path);
            string streamingPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Art", fileNameOnly);
            if (!System.IO.File.Exists(streamingPath))
            {
                streamingPath = System.IO.Path.Combine(Application.streamingAssetsPath, fileNameOnly);
            }
            if (System.IO.File.Exists(streamingPath))
            {
                byte[] bytes = System.IO.File.ReadAllBytes(streamingPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    tex.filterMode = FilterMode.Bilinear;
                    return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }

            if (System.IO.File.Exists(path))
            {
                byte[] bytes = System.IO.File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    tex.filterMode = FilterMode.Bilinear;
                    return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }
        }
        catch { }
        return null;
    }

    private static Sprite CreateProceduralSlashSprite(Color mainColor)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] colors = new Color[size * size];

        Vector2 center = new Vector2(size * 0.35f, size * 0.5f);
        float rOuter = size * 0.46f;
        float rInner = size * 0.28f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int idx = y * size + x;
                Vector2 pos = new Vector2(x, y);
                float dist = Vector2.Distance(pos, center);
                float angle = Mathf.Atan2(pos.y - center.y, pos.x - center.x) * Mathf.Rad2Deg;

                if (dist >= rInner && dist <= rOuter && angle >= -75f && angle <= 75f)
                {
                    float edgeT = Mathf.Cos(angle * Mathf.Deg2Rad * (90f / 75f));
                    float radialT = 1f - Mathf.Abs((dist - (rInner + rOuter) * 0.5f) / ((rOuter - rInner) * 0.5f));
                    float alpha = Mathf.Clamp01(radialT * edgeT * 2.5f);
                    Color c = Color.Lerp(mainColor, Color.white, radialT * radialT * 0.85f);
                    colors[idx] = new Color(c.r, c.g, c.b, alpha);
                }
                else
                {
                    colors[idx] = Color.clear;
                }
            }
        }
        tex.SetPixels(colors);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static void SpawnSlash(Vector3 position, float direction, AttackHitbox.AttackType type)
    {
        LoadSpritesIfNeeded();

        GameObject slashObj = new GameObject("KatanaSlash_Arc");
        slashObj.transform.position = position;

        var vfx = slashObj.AddComponent<KatanaSlashVFX>();
        vfx.PlaySlash(direction, type);
    }

    public void PlaySlash(float direction, AttackHitbox.AttackType type)
    {
        StartCoroutine(SlashRoutine(direction, type));
    }

    private System.Collections.IEnumerator SlashRoutine(float direction, AttackHitbox.AttackType type)
    {
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 25; // Renders prominently in front of all fighters
        if (_additiveSpriteMaterial != null) sr.material = _additiveSpriteMaterial;

        bool isHeavy = type == AttackHitbox.AttackType.Heavy;
        bool isSpecial = type == AttackHitbox.AttackType.Special;

        sr.sprite = isHeavy ? (_goldSlashSprite ?? _cyanSlashSprite) : _cyanSlashSprite;
        if (isSpecial) sr.sprite = _cyanSlashSprite;

        float baseAngle = isHeavy ? (direction > 0 ? -40f : 40f) : (direction > 0 ? 15f : -15f);
        float targetAngle = isHeavy ? (direction > 0 ? 55f : -55f) : (direction > 0 ? -35f : 35f);

        float scaleMultiplier = isSpecial ? 3.4f : (isHeavy ? 2.8f : 2.2f);
        Vector3 startScale = new Vector3(direction * scaleMultiplier * 0.6f, scaleMultiplier * 0.6f, 1f);
        Vector3 targetScale = new Vector3(direction * scaleMultiplier * 1.35f, scaleMultiplier * 1.35f, 1f);

        transform.localScale = startScale;
        transform.rotation = Quaternion.Euler(0, 0, baseAngle);

        Color baseColor = isHeavy ? new Color(1f, 0.52f, 0.05f, 1f) : 
            (isSpecial ? new Color(0.92f, 0.25f, 1f, 1f) : new Color(0f, 0.85f, 1f, 1f));
        sr.color = baseColor;

        float duration = isHeavy ? 0.22f : 0.15f;
        float elapsed = 0f;

        Vector3 startPos = transform.position;
        Vector3 endPos = startPos + new Vector3(direction * 0.8f, 0f, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);

            transform.position = Vector3.Lerp(startPos, endPos, easeOut);
            transform.localScale = Vector3.Lerp(startScale, targetScale, easeOut);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(baseAngle, targetAngle, easeOut));

            float alpha = 1f - (t * t);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

            yield return null;
        }

        Destroy(gameObject);
    }
}
