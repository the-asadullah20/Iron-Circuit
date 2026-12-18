using UnityEngine;
using System.Collections;
using IronCircuit.AI;
using IronCircuit.Audio;
using IronCircuit.Effects;
using IronCircuit.Combat;
using IronCircuit.Save;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(HealthSystem))]
public class EnemyAIController : MonoBehaviour
{
    public enum AIState { Idle, Approach, Retreat, Attack, SpecialMove, Block, Hurt, KO }
    public enum BossArchetype { Rourke, Calder, Brandt, Sable, Osei, Priya }

    [Header("Data & Components")]
    public OpponentData opponentData;
    public HealthSystem healthSystem;
    public EnemyTellSystem tellSystem;

    [Header("State")]
    public AIState currentState;
    public BossArchetype bossType = BossArchetype.Rourke;
    public bool isIntroFrozen = false;
    public bool isGrappled = false;
    private Coroutine _grappleVictimRoutine;
    private IronCircuit.Combat.FighterVisualCombat _visualCombat;

    private Rigidbody2D _rb;
    private SpriteRenderer _sprite;
    private AttackHitbox _hitbox;
    private Transform _playerTransform;
    private PlayerController _playerCtrl;

    [SerializeField] private float _attackRange = 3.4f; // Increased attack reach
    private float _stateTimer;
    private float _rangedCooldownTimer = 2.0f;
    private float _superMoveCooldown = 8f;
    private float _locoX;
    private FightProfile _profile;
    private uint _rng = 1;
    private FightIntent _lastIntent = FightIntent.Approach;
    private int _intentRepeats;
    private float _attackSeenAt = -1f;
    private float _whiffUntil;
    private float _retreatUntil;
    private IronCircuit.UI.ArenaCombatHUD _hud;
    private readonly float[] _intentScores = new float[FightUtility.IntentCount];
    private Coroutine _attackRoutine;
    private bool _hasSuperArmor = false;
    private int _consecutiveHitsTaken = 0;
    private float _lastHitTime = 0f;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sprite = GetComponent<SpriteRenderer>();
        healthSystem = GetComponent<HealthSystem>();
        tellSystem = GetComponent<EnemyTellSystem>();
        _hitbox = GetComponentInChildren<AttackHitbox>();

        _visualCombat = GetComponent<IronCircuit.Combat.FighterVisualCombat>() ?? gameObject.AddComponent<IronCircuit.Combat.FighterVisualCombat>();
        _visualCombat.isPlayer = false;
        if (bossType == BossArchetype.Sable) _visualCombat.bladeColor = new Color(0.95f, 0.1f, 0.25f, 1f);
        else if (bossType == BossArchetype.Calder) _visualCombat.bladeColor = new Color(0.2f, 0.9f, 1f, 1f);
        else _visualCombat.bladeColor = new Color(1f, 0.6f, 0.15f, 1f);

        // Frictionless physics for smooth fluid movement + firm gravity
        FighterPhysics.ConfigureBody(_rb, 2.5f);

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
        FindPlayer();
        DetectBossArchetype();

        float baseHp = 280f;
        if (bossType == BossArchetype.Rourke) baseHp = 280f;
        else if (bossType == BossArchetype.Calder) baseHp = 300f;
        else if (bossType == BossArchetype.Brandt) baseHp = 340f;
        else if (bossType == BossArchetype.Osei) baseHp = 310f;
        else if (bossType == BossArchetype.Priya) baseHp = 350f;
        else if (bossType == BossArchetype.Sable) baseHp = 380f;

        if (_visualCombat != null)
        {
            _visualCombat.isPlayer = false;
            switch (bossType)
            {
                case BossArchetype.Rourke:
                    _visualCombat.fistColor = new Color(0.85f, 0.50f, 0.18f);
                    _visualCombat.bladeColor = new Color(1f, 0.60f, 0.15f);
                    _visualCombat.limbScaleFactor = 1.30f;
                    break;
                case BossArchetype.Calder:
                    _visualCombat.fistColor = new Color(0.15f, 0.95f, 0.85f);
                    _visualCombat.bladeColor = new Color(0.15f, 0.95f, 0.85f);
                    _visualCombat.limbScaleFactor = 1.05f;
                    break;
                case BossArchetype.Brandt:
                    _visualCombat.fistColor = new Color(1f, 0.35f, 0.08f);
                    _visualCombat.bladeColor = new Color(1f, 0.45f, 0.10f);
                    _visualCombat.limbScaleFactor = 1.35f;
                    break;
                case BossArchetype.Sable:
                    _visualCombat.fistColor = new Color(0.95f, 0.12f, 0.28f);
                    _visualCombat.bladeColor = new Color(0.95f, 0.12f, 0.28f);
                    _visualCombat.limbScaleFactor = 1.10f;
                    break;
                case BossArchetype.Osei:
                    _visualCombat.fistColor = new Color(0.55f, 0.85f, 0.45f);
                    _visualCombat.bladeColor = new Color(0.75f, 0.9f, 0.45f);
                    _visualCombat.limbScaleFactor = 1.0f;
                    break;
                case BossArchetype.Priya:
                    _visualCombat.fistColor = new Color(0.72f, 0.45f, 0.85f);
                    _visualCombat.bladeColor = new Color(0.82f, 0.55f, 0.95f);
                    _visualCombat.limbScaleFactor = 1.05f;
                    break;
            }
            _visualCombat.ApplyFighterColors();
        }

        if (opponentData != null)
        {
            baseHp = Mathf.Max(opponentData.maxHealth, baseHp);
        }

        healthSystem.maxHealth = baseHp;
        healthSystem.ResetHealth();

        healthSystem.OnDamaged += OnDamaged;
        healthSystem.OnKO += OnKO;

        _rangedCooldownTimer = bossType == BossArchetype.Calder ? 2.4f : Random.Range(2.6f, 4.2f);
        _superMoveCooldown = Random.Range(7.5f, 10.5f);
        ChangeState(AIState.Idle);
    }

    private void DetectBossArchetype()
    {
        string oppName = gameObject.name.ToUpper();
        if (opponentData != null) oppName += " " + opponentData.opponentName.ToUpper();
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToUpper();
        string combined = (oppName + " " + sceneName).ToUpper();

        if (combined.Contains("CALDER") || combined.Contains("CATWALK") || combined.Contains("STAGE2"))
        {
            bossType = BossArchetype.Calder;
            _attackRange = 3.6f;
        }
        else if (combined.Contains("BRANDT") || combined.Contains("FURNACE") || combined.Contains("STAGE3"))
        {
            bossType = BossArchetype.Brandt;
            _attackRange = 4.0f;
        }
        else if (combined.Contains("OSEI") || combined.Contains("WORKSHOP"))
        {
            bossType = BossArchetype.Osei;
            _attackRange = 3.3f;
        }
        else if (combined.Contains("PRIYA") || combined.Contains("BROADCAST"))
        {
            bossType = BossArchetype.Priya;
            _attackRange = 3.5f;
        }
        else if (combined.Contains("SABLE") || combined.Contains("OVERSEER") || combined.Contains("STAGE4") || combined.Contains("FINAL"))
        {
            bossType = BossArchetype.Sable;
            _attackRange = 3.8f;
        }
        else
        {
            bossType = BossArchetype.Rourke;
            _attackRange = 3.4f;
        }

        _profile = FightUtility.ProfileFor(bossType, CampaignSave.Difficulty);
        _rng = (uint)(gameObject.name.GetHashCode() * 17 + 1);
    }

    private void OnDestroy()
    {
        if (healthSystem != null)
        {
            healthSystem.OnDamaged -= OnDamaged;
            healthSystem.OnKO -= OnKO;
        }
    }

    private void FindPlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player != null)
        {
            _playerTransform = player.transform;
            _playerCtrl = player.GetComponent<PlayerController>();

            // Never allow fighters to stack vertically on top of each other!
            var eCol = GetComponent<Collider2D>();
            var pCol = player.GetComponent<Collider2D>();
            if (eCol != null && pCol != null)
            {
                Physics2D.IgnoreCollision(eCol, pCol, true);
            }
        }
    }

    private void Update()
    {
        if (isIntroFrozen)
        {
            if (_hud == null) _hud = FindFirstObjectByType<IronCircuit.UI.ArenaCombatHUD>();
            if (_hud != null && _hud.currentState == IronCircuit.UI.ArenaCombatHUD.MatchState.Fighting)
            {
                isIntroFrozen = false;
            }
            else
            {
                _locoX = 0f;
                _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
                return;
            }
        }

        if (isGrappled)
        {
            if (_playerCtrl == null || !_playerCtrl.IsAttacking)
            {
                isGrappled = false;
                transform.localRotation = Quaternion.identity;
                if (currentState != AIState.KO) ChangeState(AIState.Idle);
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
        }

        if (currentState == AIState.KO)
        {
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
            return;
        }

        if (_playerTransform == null)
        {
            FindPlayer();
            return;
        }

        _rangedCooldownTimer -= Time.deltaTime;
        _superMoveCooldown -= Time.deltaTime;
        ObservePlayer();

        switch (currentState)
        {
            case AIState.Idle:
                UpdateIdle();
                break;
            case AIState.Approach:
                UpdateApproach();
                break;
            case AIState.Retreat:
                UpdateRetreat();
                break;
            case AIState.Block:
                UpdateBlock();
                break;
            case AIState.Attack:
            case AIState.SpecialMove:
                _stateTimer += Time.deltaTime;
                float maxAllowed = (currentState == AIState.SpecialMove) ? 3.5f : 2.2f;
                // Anti-Freeze Watchdog: if attack routine finished or hung, return to Idle
                if (_attackRoutine == null || _stateTimer > maxAllowed)
                {
                    _attackRoutine = null;
                    _hasSuperArmor = false;
                    transform.localRotation = Quaternion.identity;
                    ChangeState(AIState.Idle);
                }
                break;
            case AIState.Hurt:
                _stateTimer += Time.deltaTime;
                if (!isGrappled && _grappleVictimRoutine == null && _stateTimer > 0.35f)
                {
                    transform.localRotation = Quaternion.identity;
                    ChangeState(AIState.Idle);
                }
                else if (_grappleVictimRoutine != null && _stateTimer > 3.2f)
                {
                    // Watchdog: Dizzy / grapple routine hung or timed out
                    StopCoroutine(_grappleVictimRoutine);
                    _grappleVictimRoutine = null;
                    isGrappled = false;
                    transform.localRotation = Quaternion.identity;
                    if (_visualCombat != null) _visualCombat.StopDizziness();
                    ChangeState(AIState.Idle);
                }
                break;
        }

        // Anti-Tilt Watchdog: If in normal movement/idle states, ensure upright posture
        if (currentState != AIState.KO && currentState != AIState.Hurt && !isGrappled)
        {
            float zRot = Mathf.Abs(transform.localRotation.eulerAngles.z);
            if (zRot > 35f && zRot < 325f)
            {
                transform.localRotation = Quaternion.identity;
            }
        }

        if (currentState != AIState.KO)
            transform.localScale = Vector3.one;
    }

    private void FixedUpdate()
    {
        if (_rb == null) return;

        bool locomoting = currentState == AIState.Idle || currentState == AIState.Approach
            || currentState == AIState.Retreat || currentState == AIState.Block;
        if (locomoting && !isIntroFrozen && !isGrappled && currentState != AIState.KO)
            _rb.linearVelocity = new Vector2(_locoX, _rb.linearVelocity.y);

        if (!isGrappled && _grappleVictimRoutine == null && currentState != AIState.KO
            && _rb.position.y > -1.30f && _rb.linearVelocity.y <= 0.45f)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Min(_rb.linearVelocity.y, -6.5f));
        }

        Vector2 p = _rb.position;
        float x = Mathf.Clamp(p.x, -5.8f, 5.8f);
        float y = Mathf.Clamp(p.y, -1.35f, 1.8f);
        if (y >= 1.8f && _rb.linearVelocity.y > 0f) _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
        if (y <= -1.35f && _rb.linearVelocity.y < 0f) _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
        if (!Mathf.Approximately(x, p.x)) _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        if (x != p.x || y != p.y) _rb.position = new Vector2(x, y);
    }

    private void ObservePlayer()
    {
        bool attacking = _playerCtrl != null && _playerCtrl.IsAttacking;
        if (attacking)
        {
            if (_attackSeenAt < 0f) _attackSeenAt = Time.time;
        }
        else if (_attackSeenAt > 0f)
        {
            _whiffUntil = Time.time + 0.32f;
            _attackSeenAt = -1f;
        }
    }

    public float GetFacingDirection()
    {
        if (_playerTransform != null)
        {
            return transform.position.x > _playerTransform.position.x ? -1f : 1f;
        }
        return _sprite != null && _sprite.flipX ? 1f : -1f;
    }

    public void UpdateFacingTowardsPlayer()
    {
        if (_sprite == null) return;
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);
    }

    public void ChangeState(AIState newState)
    {
        currentState = newState;
        _stateTimer = 0f;

        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (currentState == AIState.Block)
        {
            healthSystem.isBlocking = true;
            _sprite.color = new Color(0.45f, 0.75f, 1f);
            _visualCombat?.TriggerBlock(true, dirX);
            ProceduralAudio.PlayBlock();
        }
        else if (currentState == AIState.Retreat)
        {
            healthSystem.isBlocking = false;
            _visualCombat?.TriggerBlock(false);
            _visualCombat?.TriggerDodge(dirX);
        }
        else if (currentState != AIState.SpecialMove && currentState != AIState.Hurt)
        {
            healthSystem.isBlocking = false;
            _visualCombat?.TriggerBlock(false);
            if (_sprite.color != Color.white) _sprite.color = Color.white;
        }
    }

    private void UpdateIdle()
    {
        _stateTimer += Time.deltaTime;
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        _locoX = 0f;
        float waitTime = _profile.ThinkSeconds;
        if (Time.time < _whiffUntil) waitTime = 0.06f;
        if (_stateTimer >= waitTime)
        {
            _whiffUntil = 0f;
            DecideNextAction();
        }
    }

    private void UpdateApproach()
    {
        if (_playerTransform == null) return;

        float distance = Mathf.Abs(transform.position.x - _playerTransform.position.x);
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (distance <= _attackRange || (Time.time < _whiffUntil && distance <= _attackRange + 0.35f))
        {
            _locoX = 0f;
            _whiffUntil = 0f;
            DecideNextAction();
        }
        else
        {
            float speed = bossType == BossArchetype.Calder || bossType == BossArchetype.Osei ? 6.1f
                : (bossType == BossArchetype.Brandt ? 4.6f : 5.3f);
            _locoX = dirX * speed;
        }
    }

    private void UpdateRetreat()
    {
        _stateTimer += Time.deltaTime;
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        float retreatSpeed = bossType == BossArchetype.Calder || bossType == BossArchetype.Osei ? 6.2f : 5.2f;
        _locoX = -dirX * retreatSpeed;

        if (_stateTimer >= 0.28f)
        {
            _locoX = 0f;
            _retreatUntil = Time.time + 0.8f;
            DecideNextAction();
        }
    }

    private void UpdateBlock()
    {
        _locoX = 0f;
        _stateTimer += Time.deltaTime;

        if (_stateTimer >= Random.Range(0.28f, 0.48f))
        {
            ChangeState(AIState.Idle);
            if (Random.value < 0.4f)
                PerformArmoredCounter();
        }
    }

    private void DecideNextAction()
    {
        if (_playerTransform == null) return;

        float distance = Mathf.Abs(transform.position.x - _playerTransform.position.x);
        var playerHealth = _playerCtrl != null ? _playerCtrl.GetComponent<HealthSystem>() : null;
        var facts = new FightFacts
        {
            Distance = distance,
            AttackRange = _attackRange,
            MyHealth01 = healthSystem != null && healthSystem.MaxHealth > 0f ? healthSystem.CurrentHealth / healthSystem.MaxHealth : 1f,
            TheirHealth01 = playerHealth != null && playerHealth.MaxHealth > 0f ? playerHealth.CurrentHealth / playerHealth.MaxHealth : 1f,
            PlayerAttacking = _playerCtrl != null && _playerCtrl.IsAttacking,
            PlayerAttackAge = _attackSeenAt > 0f ? Time.time - _attackSeenAt : 0f,
            PlayerWhiffed = Time.time < _whiffUntil,
            SpecialReady = _superMoveCooldown <= 0f,
            ProjectileReady = _rangedCooldownTimer <= 0f,
            RetreatCoolingDown = Time.time < _retreatUntil
        };

        FightUtility.Score(_profile, facts, _intentScores);
        FightIntent intent = FightUtility.Select(_intentScores, _lastIntent, _intentRepeats, _profile.Temperature, ref _rng);
        if (intent == _lastIntent) _intentRepeats++;
        else _intentRepeats = 0;
        _lastIntent = intent;
        ExecuteIntent(intent);
    }

    private void ExecuteIntent(FightIntent intent)
    {
        switch (intent)
        {
            case FightIntent.Retreat:
                ChangeState(AIState.Retreat);
                break;
            case FightIntent.Block:
                ChangeState(AIState.Block);
                break;
            case FightIntent.Special:
                PerformSuperMove();
                break;
            case FightIntent.Projectile:
                PerformRangedProjectileAttack();
                break;
            case FightIntent.JumpIn:
                PerformJumpKickAttack();
                break;
            case FightIntent.Grapple:
                PerformBossGrappleSlam();
                break;
            case FightIntent.Heavy:
                PerformArmoredHeavy();
                break;
            case FightIntent.Combo:
                PerformComboString();
                break;
            default:
                ChangeState(AIState.Approach);
                break;
        }
    }

    // ==========================================
    // RANGED PROJECTILE ATTACKS
    // ==========================================
    private void PerformRangedProjectileAttack()
    {
        ChangeState(AIState.Attack);
        _rangedCooldownTimer = bossType == BossArchetype.Calder ? Random.Range(1.0f, 1.8f) : Random.Range(2.8f, 4.2f);

        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(RangedAttackRoutine(dirX));
    }

    private IEnumerator RangedAttackRoutine(float dirX)
    {
        _hasSuperArmor = true; // Super armor during projectile cast
        Color orig = _sprite.color;
        _sprite.color = bossType == BossArchetype.Calder ? new Color(0.2f, 0.95f, 1f) : 
            (bossType == BossArchetype.Brandt ? new Color(1f, 0.4f, 0.1f) : new Color(1f, 0.7f, 0.2f));

        // Acrobatic wind-up lean
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 16f);
        if (bossType == BossArchetype.Calder)
        {
            _rb.linearVelocity = new Vector2(-dirX * 3.5f, 2.0f); // Graceful hop back
        }
        else
        {
            _rb.linearVelocity = Vector2.zero;
        }

        yield return new WaitForSeconds(0.16f);

        _sprite.color = orig;
        if (currentState == AIState.KO) { _hasSuperArmor = false; transform.localRotation = Quaternion.identity; yield break; }

        ProceduralAudio.PlayWhoosh();
        // Forward strike release pose
        transform.localRotation = Quaternion.Euler(0, 0, dirX * -18f);

        // Launch projectile based on Boss Archetype
        Vector3 spawnPos = transform.position + new Vector3(dirX * 1.5f, 0.15f, 0f);

        switch (bossType)
        {
            case BossArchetype.Rourke:
                // Ground Quake Shockwave along the deck
                spawnPos.y = -1.35f;
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, spawnPos, dirX, 9.5f, 18f);
                ProceduralAudio.PlayHeavyPunch();
                ScreenShake.Instance?.ShakeLight();
                break;

            case BossArchetype.Calder:
                // Gale Butterfly Blades (Twinned fluttering swarm)
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Butterfly, spawnPos + Vector3.up * 0.35f, dirX, 10.5f, 18f);
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Butterfly, spawnPos - Vector3.up * 0.35f, dirX, 9.2f, 18f);
                ProceduralAudio.PlayLightPunch();
                break;

            case BossArchetype.Brandt:
                // Molten Furnace Bomb
                spawnPos.y += 0.8f;
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Firebomb, spawnPos, dirX, 8.5f, 24f);
                ProceduralAudio.PlayHeavyPunch();
                ScreenShake.Instance?.ShakeLight();
                break;

            case BossArchetype.Sable:
                // Dimensional Void Slices
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, spawnPos, dirX, 12f, 24f);
                ProceduralAudio.PlayGong();
                break;
        }

        yield return new WaitForSeconds(0.18f);
        _hasSuperArmor = false;
        transform.localRotation = Quaternion.identity;
        _attackRoutine = null;
        ChangeState(AIState.Idle);
    }

    // ==========================================
    // MULTI-HIT CONTINUOUS COMBO STRINGS (Tekken Style)
    // ==========================================
    private void PerformComboString()
    {
        ChangeState(AIState.Attack);
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(ComboStringRoutine(dirX));
    }

    private IEnumerator ComboStringRoutine(float dirX)
    {
        // === HIT 1: Swift Light Strike / Jab ===
        _sprite.color = new Color(1f, 0.9f, 0.5f);
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 8f); // Natural wind-up coil
        yield return new WaitForSeconds(0.08f);
        _sprite.color = Color.white;
        if (currentState == AIState.Hurt || currentState == AIState.KO) { transform.localRotation = Quaternion.identity; yield break; }

        TriggerVisualBossAttack(dirX, 0, false);
        ProceduralAudio.PlaySwordSlash();
        _rb.linearVelocity = new Vector2(dirX * 1.5f, _rb.linearVelocity.y);

        // Strike impact pose
        transform.localRotation = Quaternion.Euler(0, 0, dirX * -12f);
        Vector3 arcPos1 = transform.position + new Vector3(dirX * 1.5f, 0.1f, 0f);
        BossAttackVFX.SpawnBossArc(arcPos1, dirX, bossType, AttackHitbox.AttackType.Light, 1.0f);
        ExecuteHitSweep(dirX, 6f, AttackHitbox.AttackType.Light, false);

        yield return new WaitForSeconds(0.09f);
        transform.localRotation = Quaternion.identity;

        if (currentState == AIState.Hurt || currentState == AIState.KO) yield break;

        // === HIT 2: Mid Hook / Kick ===
        _sprite.color = new Color(1f, 0.7f, 0.3f);
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 10f); // Chambering
        yield return new WaitForSeconds(0.09f);
        _sprite.color = Color.white;
        if (currentState == AIState.Hurt || currentState == AIState.KO) { transform.localRotation = Quaternion.identity; yield break; }

        TriggerVisualBossAttack(dirX, 1, false);
        ProceduralAudio.PlaySwordSlash();
        _rb.linearVelocity = new Vector2(dirX * 1.6f, _rb.linearVelocity.y);

        transform.localRotation = Quaternion.Euler(0, 0, dirX * -15f);
        Vector3 arcPos2 = transform.position + new Vector3(dirX * 1.6f, -0.1f, 0f);
        BossAttackVFX.SpawnBossArc(arcPos2, dirX, bossType, AttackHitbox.AttackType.Light, 1.2f);
        ExecuteHitSweep(dirX, 8f, AttackHitbox.AttackType.Light, false);

        yield return new WaitForSeconds(0.10f);
        transform.localRotation = Quaternion.identity;

        if (currentState == AIState.Hurt || currentState == AIState.KO) yield break;

        // === HIT 3: Heavy Finisher with SUPER ARMOR (Poise) ===
        _hasSuperArmor = true;
        _sprite.color = new Color(1f, 0.35f, 0.1f);
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 14f); // Heavy wind-up
        yield return new WaitForSeconds(0.12f);
        _sprite.color = Color.white;
        if (currentState == AIState.KO) { _hasSuperArmor = false; transform.localRotation = Quaternion.identity; yield break; }

        TriggerVisualBossAttack(dirX, 2, true);
        ProceduralAudio.PlaySwordSlash();
        ProceduralAudio.PlayHeavyPunch();
        _rb.linearVelocity = new Vector2(dirX * 2.2f, _rb.linearVelocity.y);

        transform.localRotation = Quaternion.Euler(0, 0, dirX * -20f);
        Vector3 arcPos3 = transform.position + new Vector3(dirX * 1.8f, 0.2f, 0f);
        BossAttackVFX.SpawnBossArc(arcPos3, dirX, bossType, AttackHitbox.AttackType.Heavy, 1.40f);
        ExecuteHitSweep(dirX, 10f, AttackHitbox.AttackType.Heavy, true);

        yield return new WaitForSeconds(0.18f);

        _hasSuperArmor = false;
        transform.localRotation = Quaternion.identity;
        _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
        _attackRoutine = null;
        ChangeState(AIState.Idle);
    }

    private void TriggerVisualBossAttack(float dirX, int step, bool isHeavy)
    {
        if (_visualCombat == null) return;
        switch (bossType)
        {
            case BossArchetype.Rourke:
                if (step == 0) _visualCombat.TriggerPunch(dirX, false, false);
                else if (step == 1) _visualCombat.TriggerKick(dirX, false);
                else if (step == 2) _visualCombat.TriggerPunch(dirX, true, true); // Rourke_Smash
                else if (step == 3) _visualCombat.TriggerJumpKick(dirX);           // Rourke_JumpKick
                else if (step == 4) _visualCombat.TriggerPunch(dirX, true, true);
                else _visualCombat.TriggerSlam(dirX);                              // Rourke_Slam
                break;
            case BossArchetype.Calder:
                if (step == 0) _visualCombat.TriggerKatanaSlash(dirX, false);      // Calder_Slash
                else if (step == 1) _visualCombat.TriggerKick(dirX, false);        // Calder_Kick
                else if (step == 2) _visualCombat.TriggerKatanaThrust(dirX);       // Calder_Thrust
                else if (step == 3) _visualCombat.TriggerJumpKick(dirX);           // Calder_JumpKick
                else if (step == 4) _visualCombat.TriggerKatanaCleave(dirX);
                else _visualCombat.TriggerSlam(dirX);                              // Calder_Slam
                break;
            case BossArchetype.Brandt:
                if (step == 0) _visualCombat.TriggerPunch(dirX, false, false);     // Brandt_Punch
                else if (step == 1) _visualCombat.TriggerKick(dirX, false);        // Brandt_Kick
                else if (step == 2) _visualCombat.TriggerPunch(dirX, true, true);  // Brandt_Smash
                else if (step == 3) _visualCombat.TriggerJumpKick(dirX);           // Brandt_JumpKick
                else if (step == 4) _visualCombat.TriggerPunch(dirX, true, true);
                else _visualCombat.TriggerSlam(dirX);                              // Brandt_Slam
                break;
            case BossArchetype.Sable:
                if (step == 0) _visualCombat.TriggerKatanaSlash(dirX, false);      // Sable_Slash
                else if (step == 1) _visualCombat.TriggerKick(dirX, false);        // Sable_Kick
                else if (step == 2) _visualCombat.TriggerKatanaThrust(dirX);       // Sable_Thrust
                else if (step == 3) _visualCombat.TriggerJumpKick(dirX);           // Sable_JumpKick
                else if (step == 4) _visualCombat.TriggerKatanaCleave(dirX);
                else _visualCombat.TriggerSlam(dirX);                              // Sable_Slam
                break;
        }
    }

    private void TriggerVisualBossAttack(float dirX, bool isHeavy)
    {
        TriggerVisualBossAttack(dirX, isHeavy ? 2 : 0, isHeavy);
    }

    // ==========================================
    // FLYING JUMP-KICK & DIVE ATTACK
    // ==========================================
    public void PerformJumpKickAttack()
    {
        ChangeState(AIState.Attack);
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(JumpKickAttackRoutine(dirX));
    }

    private IEnumerator JumpKickAttackRoutine(float dirX)
    {
        _hasSuperArmor = true;
        ProceduralAudio.PlayWhoosh();

        // 1. Jump up high into the air!
        _rb.linearVelocity = new Vector2(dirX * 3.5f, 9.5f);
        yield return new WaitForSeconds(0.20f);

        if (currentState == AIState.KO) { _hasSuperArmor = false; yield break; }

        // 2. Mid-air Flying Dropkick / Dive Kick!
        TriggerVisualBossAttack(dirX, 3, true); // Triggers JumpKick action sprite!
        ProceduralAudio.PlayKickAttackAudio();
        _rb.linearVelocity = new Vector2(dirX * 11.5f, -9.0f);

        float timeout = 0.40f;
        while (timeout > 0f && transform.position.y > -1.30f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        // Landing impact
        Vector3 landPos = transform.position + new Vector3(dirX * 1.5f, 0f, 0f);
        Color impactColor = bossType == BossArchetype.Calder ? new Color(0.1f, 0.95f, 1f) : 
            (bossType == BossArchetype.Brandt ? new Color(1f, 0.35f, 0.05f) : 
            (bossType == BossArchetype.Sable ? new Color(0.95f, 0.1f, 0.25f) : new Color(1f, 0.55f, 0.1f)));

        ImpactVFX.SpawnKickImpact(landPos, impactColor, 1.6f);
        ScreenShake.Instance?.ShakeLight();

        ExecuteHitSweep(dirX, 16f, AttackHitbox.AttackType.Heavy, true);

        yield return new WaitForSeconds(0.15f);
        _hasSuperArmor = false;
        transform.localRotation = Quaternion.identity;
        _attackRoutine = null;
        ChangeState(AIState.Idle);
    }

    // ==========================================
    // BOSS COMMAND GRAB & GROUND SLAM ("PATAKH KAR PHENKNA")
    // ==========================================
    public void PerformBossGrappleSlam()
    {
        ChangeState(AIState.SpecialMove);
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(BossGrappleSlamRoutine(dirX));
    }

    private IEnumerator BossGrappleSlamRoutine(float dirX)
    {
        _hasSuperArmor = true;
        float groundY = -1.35f;

        // 1. Dash in with battle cry!
        string bKey = bossType.ToString();
        Color auraColor = bossType == BossArchetype.Calder ? new Color(0.1f, 1f, 0.9f) : 
            (bossType == BossArchetype.Brandt ? new Color(1f, 0.25f, 0.05f) : 
            (bossType == BossArchetype.Sable ? new Color(1f, 0.05f, 0.35f) : new Color(1f, 0.55f, 0.05f)));

        FighterVoiceSystem.TriggerBattleCry(bKey, auraColor);
        ProceduralAudio.PlayGrappleLatchAudio();

        _rb.linearVelocity = new Vector2(dirX * 8.0f, 0f);
        float rushTime = 0.22f;
        float elapsed = 0f;
        bool caught = false;
        while (elapsed < rushTime)
        {
            elapsed += Time.deltaTime;
            if (_playerTransform != null && Mathf.Abs(transform.position.x - _playerTransform.position.x) <= 2.4f)
            {
                caught = true;
                break;
            }
            yield return null;
        }

        _rb.linearVelocity = Vector2.zero;

        if (caught && _playerCtrl != null && !_playerCtrl.isGrappled)
        {
            _playerCtrl.BeGrappled(transform);
            ScreenShake.Instance?.ShakeLight();
            ScreenFlash.FlashGold(0.18f);

            // Gut strike before lifting
            TriggerVisualBossAttack(dirX, 2, true);
            ProceduralAudio.PlayHeavyPunch();
            yield return new WaitForSeconds(0.12f);

            // Skyward launch & somersault
            ProceduralAudio.PlayWhoosh();
            float apexY = groundY + 3.8f;
            float liftTime = 0.32f;
            elapsed = 0f;
            while (elapsed < liftTime)
            {
                float t = elapsed / liftTime;
                float curY = Mathf.Lerp(groundY, apexY, Mathf.Sin(t * Mathf.PI * 0.5f));
                transform.position = new Vector3(transform.position.x + dirX * 1.5f * Time.deltaTime, curY, transform.position.z);
                float flip = Mathf.Lerp(0f, 180f, t) * dirX;
                transform.localRotation = Quaternion.Euler(0, 0, flip);

                if (_playerTransform != null)
                {
                    _playerTransform.position = transform.position + new Vector3(dirX * 0.45f, 0.55f, 0f);
                    _playerTransform.localRotation = Quaternion.Euler(0, 0, -flip);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Trigger authentic Slam action sprite!
            TriggerVisualBossAttack(dirX, 5, true); // Triggers Slam pose!

            // Earth-shattering slam down!
            float slamTime = 0.12f;
            elapsed = 0f;
            while (elapsed < slamTime)
            {
                float t = elapsed / slamTime;
                float curY = Mathf.Lerp(apexY, groundY, t * t);
                transform.position = new Vector3(transform.position.x, curY, transform.position.z);
                if (_playerTransform != null)
                {
                    _playerTransform.position = transform.position + new Vector3(dirX * 0.65f, 0f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            transform.localRotation = Quaternion.identity;

            // Seismic deck crater impact!
            Vector3 slamPos = transform.position + new Vector3(dirX * 0.85f, 0f, 0f);
            ProceduralAudio.PlayGroundSlamAudio();
            ProceduralAudio.PlayCriticalAttackAudio();
            ScreenShake.Instance?.ShakeSlam();
            ScreenFlash.FlashRed(0.35f);

            ImpactVFX.SpawnShockwave(slamPos, auraColor, 4.8f, 0.32f);
            ImpactVFX.SpawnPunchImpact(slamPos, new Color(1f, 0.85f, 0.1f), 2.5f);
            ImpactVFX.SpawnCriticalBurst(slamPos);

            _playerCtrl.BeSlammed(slamPos, 32f);
            DamageNumberPopup.Instance?.SpawnDamage(slamPos + Vector3.up * 0.5f, 32f, DamagePopupType.Special);

            yield return new WaitForSeconds(0.24f);
        }
        else
        {
            // Whiffed grab: perform heavy strike
            TriggerVisualBossAttack(dirX, 2, true);
            ExecuteHitSweep(dirX, 14f, AttackHitbox.AttackType.Heavy, true);
            yield return new WaitForSeconds(0.18f);
        }

        _hasSuperArmor = false;
        transform.localRotation = Quaternion.identity;
        _attackRoutine = null;
        ChangeState(AIState.Idle);
    }

    // ==========================================
    // ARMORED HEAVY ATTACK (Punishes light mashers!)
    // ==========================================
    private void PerformArmoredHeavy()
    {
        ChangeState(AIState.Attack);
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(ArmoredHeavyRoutine(dirX));
    }

    private IEnumerator ArmoredHeavyRoutine(float dirX)
    {
        _hasSuperArmor = true;
        _sprite.color = new Color(1f, 0.45f, 0.1f);
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 16f); // Heavy back swing

        yield return new WaitForSeconds(0.16f);
        _sprite.color = Color.white;
        if (currentState == AIState.KO) { _hasSuperArmor = false; transform.localRotation = Quaternion.identity; yield break; }

        TriggerVisualBossAttack(dirX, true);
        ProceduralAudio.PlaySwordSlash();
        ProceduralAudio.PlayHeavyPunch();
        _rb.linearVelocity = new Vector2(dirX * 2.4f, _rb.linearVelocity.y);

        // Strike pose
        transform.localRotation = Quaternion.Euler(0, 0, dirX * -22f);
        Vector3 arcPos = transform.position + new Vector3(dirX * 1.8f, 0.2f, 0f);
        BossAttackVFX.SpawnBossArc(arcPos, dirX, bossType, AttackHitbox.AttackType.Heavy, 1.45f);

        ExecuteHitSweep(dirX, 14f, AttackHitbox.AttackType.Heavy, true);

        yield return new WaitForSeconds(0.20f);
        _hasSuperArmor = false;
        transform.localRotation = Quaternion.identity;
        _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
        _attackRoutine = null;
        ChangeState(AIState.Idle);
    }

    // ==========================================
    // ARMORED COUNTER-STRIKE (From Guard)
    // ==========================================
    public void PerformArmoredCounter()
    {
        ChangeState(AIState.Attack);
        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(ArmoredCounterRoutine(dirX));
    }

    private IEnumerator ArmoredCounterRoutine(float dirX)
    {
        _hasSuperArmor = true;
        _sprite.color = new Color(1f, 0.65f, 0.15f);
        yield return new WaitForSeconds(0.06f);
        _sprite.color = Color.white;

        if (currentState == AIState.KO) { _hasSuperArmor = false; yield break; }

        ProceduralAudio.PlaySwordSlash();
        _rb.linearVelocity = new Vector2(dirX * 2.0f, _rb.linearVelocity.y);

        transform.localRotation = Quaternion.Euler(0, 0, dirX * -18f);
        Vector3 arcPos = transform.position + new Vector3(dirX * 1.7f, 0.1f, 0f);
        BossAttackVFX.SpawnBossArc(arcPos, dirX, bossType, AttackHitbox.AttackType.Heavy, 1.3f);

        ExecuteHitSweep(dirX, 12f, AttackHitbox.AttackType.Heavy, true);

        yield return new WaitForSeconds(0.16f);
        _hasSuperArmor = false;
        transform.localRotation = Quaternion.identity;
        _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
        _attackRoutine = null;
        ChangeState(AIState.Idle);
    }

    // ==========================================
    // HIT SWEEP EXECUTION HELPER
    // ==========================================
    private bool ExecuteHitSweep(float dirX, float damage, AttackHitbox.AttackType attackType, bool isKnockdown)
    {
        Vector2 sweepCenter = (Vector2)transform.position + new Vector2(dirX * 1.6f, 0.1f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(sweepCenter, new Vector2(3.8f, 3.2f), 0f);

        bool hitConnected = false;
        foreach (var col in hits)
        {
            if (col.gameObject != gameObject && !col.transform.IsChildOf(transform))
            {
                var targetHealth = col.GetComponent<HealthSystem>() ?? col.GetComponentInParent<HealthSystem>();
                if (targetHealth != null && !targetHealth.IsDead && targetHealth != healthSystem)
                {
                    Vector3 clashPoint = sweepCenter;
                    if (targetHealth.isParrying)
                    {
                        ProceduralAudio.PlayParry();
                        CombatSparks.Burst(clashPoint, new Color(0.85f, 0.95f, 1f), 8);
                        HitStop.HeavyHit();
                        ScreenShake.Instance?.ShakeLight();
                        _rb.linearVelocity = new Vector2(-dirX * 2.6f, _rb.linearVelocity.y);
                        DamageNumberPopup.Instance?.SpawnDamage(clashPoint, 0f, DamagePopupType.Parry);
                        break;
                    }

                    bool wasBlocked = targetHealth.isBlocking;
                    targetHealth.TakeDamage(damage);
                    hitConnected = true;
                    var pRb = col.GetComponent<Rigidbody2D>() ?? col.GetComponentInParent<Rigidbody2D>();

                    if (wasBlocked)
                    {
                        ProceduralAudio.PlaySwordClash();
                        CombatSparks.Burst(clashPoint, new Color(0.8f, 0.86f, 0.95f), 6);
                        HitStop.LightHit();
                        if (pRb != null) pRb.linearVelocity = new Vector2(dirX * 1.1f, pRb.linearVelocity.y);
                        DamageNumberPopup.Instance?.SpawnDamage(clashPoint, damage * 0.2f, DamagePopupType.Block);
                        break;
                    }

                    if (pRb != null)
                    {
                        float kb = isKnockdown ? 8.5f : 4.5f;
                        pRb.linearVelocity = new Vector2(dirX * kb, isKnockdown ? 3.0f : 1.5f);
                    }

                    // ==========================================
                    // WEAPON-SPECIFIC IMPACT VFX (Punch vs Sword vs Kick)
                    // ==========================================
                    if (bossType == BossArchetype.Rourke)
                    {
                        // Rourke: Fiery Brawler Punches
                        ImpactVFX.SpawnPunchImpact(sweepCenter, new Color(1f, 0.55f, 0.1f), 1.5f);
                        ProceduralAudio.PlayHeavyAttackAudio();
                    }
                    else if (bossType == BossArchetype.Calder)
                    {
                        // Calder: Acrobatic Wind Kicks
                        ImpactVFX.SpawnKickImpact(sweepCenter, new Color(0.1f, 0.95f, 1f), 1.4f);
                        ProceduralAudio.PlayKickAttackAudio();
                    }
                    else if (bossType == BossArchetype.Brandt)
                    {
                        // Brandt: Heavy Volcanic Hammer Punches
                        ImpactVFX.SpawnPunchImpact(sweepCenter, new Color(1f, 0.25f, 0.05f), 1.8f);
                        ImpactVFX.SpawnShockwave(sweepCenter, new Color(1f, 0.4f, 0.1f), 2.5f, 0.18f);
                        ProceduralAudio.PlayHeavyAttackAudio();
                    }
                    else if (bossType == BossArchetype.Sable || bossType == BossArchetype.Priya)
                    {
                        ProceduralAudio.PlaySwordSlash();
                        CombatSparks.Burst(sweepCenter, bossType == BossArchetype.Priya ? new Color(0.75f, 0.55f, 0.95f) : new Color(0.9f, 0.2f, 0.28f), 6);
                        ImpactVFX.SpawnShockwave(sweepCenter, new Color(0.85f, 0.05f, 0.2f), 1.6f, 0.12f);
                    }
                    else if (bossType == BossArchetype.Osei)
                    {
                        ProceduralAudio.PlaySwordSlash();
                        CombatSparks.Burst(sweepCenter, new Color(0.7f, 0.9f, 0.45f), 5);
                    }

                    // Floating Damage Number
                    if (DamageNumberPopup.Instance != null)
                    {
                        DamagePopupType dType = wasBlocked ? DamagePopupType.Block : 
                            (attackType == AttackHitbox.AttackType.Heavy ? DamagePopupType.Heavy : DamagePopupType.Normal);
                        DamageNumberPopup.Instance.SpawnDamage(sweepCenter, damage, dType);
                    }

                    if (attackType == AttackHitbox.AttackType.Heavy)
                    {
                        HitStop.HeavyHit();
                        ScreenShake.Instance?.ShakeHeavy();
                        ScreenFlash.FlashRed(0.12f);
                    }
                    else
                    {
                        HitStop.LightHit();
                        ScreenShake.Instance?.ShakeLight();
                    }
                    break;
                }
            }
        }

        return hitConnected;
    }

    // ==========================================
    // INSANE CINEMATIC SUPER MOVES (Unique to each Boss Archetype)
    // ==========================================
    private void PerformSuperMove()
    {
        ChangeState(AIState.SpecialMove);
        _superMoveCooldown = Random.Range(8.5f, 12f);

        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        if (_attackRoutine != null) StopCoroutine(_attackRoutine);
        _attackRoutine = StartCoroutine(SuperMoveRoutine(dirX));
    }

    private IEnumerator SuperMoveRoutine(float dirX)
    {
        _hasSuperArmor = true;

        try
        {
            float groundY = -1.35f;

            // 1. Roaring Cinematic Wind-up with Character Voice Cry, Screen Rumble & Signature Audio
            Color auraColor = bossType == BossArchetype.Calder ? new Color(0.1f, 1f, 0.9f) : 
                (bossType == BossArchetype.Brandt ? new Color(1f, 0.25f, 0.05f) : 
                (bossType == BossArchetype.Sable ? new Color(1f, 0.05f, 0.35f) : new Color(1f, 0.55f, 0.05f)));

            string bKey = bossType.ToString();
            FighterVoiceSystem.TriggerBattleCry(bKey, auraColor);
            ProceduralAudio.PlayGong();
            ScreenShake.Instance?.ShakeLight();

            transform.localRotation = Quaternion.Euler(0, 0, dirX * 18f); // Power charge stance

            float chargeTime = bossType == BossArchetype.Calder ? 0.20f : 0.30f;
            float elapsed = 0f;
            while (elapsed < chargeTime)
            {
                elapsed += Time.deltaTime;
                float pulse = Mathf.PingPong(elapsed * 18f, 1f);
                _sprite.color = Color.Lerp(Color.white, auraColor, pulse);
                yield return null;
            }

            _sprite.color = Color.white;
            if (currentState == AIState.KO) yield break;

            // 2. Boss-Specific Super Execution
            Vector3 slashPos = transform.position + new Vector3(dirX * 1.8f, 0.2f, 0f);
            float superDamage = 24f;

            if (bossType == BossArchetype.Rourke)
            {
                // ROURKE: Titan Supersonic Bull-Rush, Aerial Lift & Concrete Ground Slam!
                TriggerVisualBossAttack(dirX, 2, true);
                ProceduralAudio.PlayWhoosh();
                ProceduralAudio.PlaySwordSlash();

                float rushTime = 0.34f;
                float rushElapsed = 0f;
                bool caughtPlayer = false;
                _rb.linearVelocity = new Vector2(dirX * 9.5f, 0f);

                while (rushElapsed < rushTime)
                {
                    rushElapsed += Time.deltaTime;
                    if (_playerTransform != null)
                    {
                        float dist = Mathf.Abs(transform.position.x - _playerTransform.position.x);
                        if (dist <= 2.2f && _playerCtrl != null && !_playerCtrl.isGrappled)
                        {
                            caughtPlayer = true;
                            break;
                        }
                    }
                    yield return null;
                }

                _rb.linearVelocity = Vector2.zero;

                if (caughtPlayer && _playerCtrl != null)
                {
                    // LATCH ON!
                    _playerCtrl.BeGrappled(transform);
                    ProceduralAudio.PlayGrappleLatchAudio();
                    ScreenShake.Instance?.ShakeLight();
                    ScreenFlash.FlashGold(0.18f);

                    // AERIAL LIFT: Rourke grabs Kade, roars, and launches high into the air!
                    ProceduralAudio.PlayWhoosh();
                    float jumpHeight = 3.6f;
                    float startY = groundY;
                    float apexY = startY + jumpHeight;

                    float liftTime = 0.34f;
                    float liftElapsed = 0f;
                    while (liftElapsed < liftTime)
                    {
                        float t = liftElapsed / liftTime;
                        float curY = Mathf.Lerp(startY, apexY, Mathf.Sin(t * Mathf.PI * 0.5f));
                        transform.position = new Vector3(transform.position.x + dirX * 1.5f * Time.deltaTime, curY, transform.position.z);

                        float flipAngle = Mathf.Lerp(0f, 180f, t) * dirX;
                        transform.localRotation = Quaternion.Euler(0, 0, flipAngle);

                        if (_playerTransform != null)
                        {
                            _playerTransform.position = transform.position + new Vector3(dirX * 0.45f, 0.55f, 0f);
                            _playerTransform.localRotation = Quaternion.Euler(0, 0, -flipAngle);
                        }

                        liftElapsed += Time.deltaTime;
                        yield return null;
                    }

                    // EARTH-SHATTERING TITAN SLAM!
                    float slamTime = 0.12f;
                    float slamElapsed = 0f;
                    while (slamElapsed < slamTime)
                    {
                        float t = slamElapsed / slamTime;
                        float curY = Mathf.Lerp(apexY, startY, t * t);
                        transform.position = new Vector3(transform.position.x, curY, transform.position.z);
                        if (_playerTransform != null)
                        {
                            _playerTransform.position = transform.position + new Vector3(dirX * 0.65f, 0f, 0f);
                        }
                        slamElapsed += Time.deltaTime;
                        yield return null;
                    }

                    transform.position = new Vector3(transform.position.x, startY, transform.position.z);
                    transform.localRotation = Quaternion.identity;

                    // DEVASTATING GROUND IMPACT!
                    Vector3 slamPos = transform.position + new Vector3(dirX * 0.85f, 0f, 0f);
                    ProceduralAudio.PlayGroundSlamAudio();
                    ProceduralAudio.PlayHeavyPunch();
                    ScreenShake.Instance?.ShakeSlam();
                    ScreenFlash.FlashRed(0.35f);

                    ImpactVFX.SpawnShockwave(slamPos, new Color(1f, 0.45f, 0.1f), 4.6f, 0.32f);
                    ImpactVFX.SpawnPunchImpact(slamPos, new Color(1f, 0.75f, 0.15f), 2.6f);
                    ImpactVFX.SpawnCriticalBurst(slamPos);

                    _playerCtrl.BeSlammed(slamPos, 30f);
                    DamageNumberPopup.Instance?.SpawnDamage(slamPos + Vector3.up * 0.5f, 30f, DamagePopupType.Special);
                }
                else
                {
                    // Whiffed grab: Rourke slams the deck anyway, launching flame shockwave projectile!
                    transform.localRotation = Quaternion.Euler(0, 0, dirX * -25f);
                    ProceduralAudio.PlayGroundSlamAudio();
                    ScreenShake.Instance?.ShakeHeavy();
                    BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, new Vector3(transform.position.x + dirX * 1.5f, groundY, 0f), dirX, 10f, 16f);
                    ImpactVFX.SpawnShockwave(transform.position, new Color(1f, 0.55f, 0.1f), 3.5f, 0.25f);
                }
            }
            else if (bossType == BossArchetype.Calder)
            {
                // CALDER: Mirage Step + Gale Tempest Whirlwind
                TriggerVisualBossAttack(dirX, 1, true);
                ProceduralAudio.PlayDash();
                ProceduralAudio.PlayWhoosh();

                if (_playerTransform != null)
                {
                    transform.position = new Vector3(_playerTransform.position.x - dirX * 1.6f, groundY, transform.position.z);
                    slashPos = transform.position + new Vector3(dirX * 1.5f, 0.2f, 0f);
                }

                _rb.linearVelocity = new Vector2(dirX * 4.5f, 0f);
                transform.localRotation = Quaternion.Euler(0, 0, dirX * -20f);

                // Fan of 3 Gale Butterflies
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Butterfly, slashPos + Vector3.up * 0.4f, dirX, 10f, 12f);
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Butterfly, slashPos, dirX, 11f, 14f);
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Butterfly, slashPos - Vector3.up * 0.4f, dirX, 9.5f, 12f);
                BossAttackVFX.SpawnBossArc(slashPos, dirX, bossType, AttackHitbox.AttackType.Special, 2.0f);
                ImpactVFX.SpawnKickImpact(slashPos, new Color(0.1f, 0.95f, 1f), 1.8f);
                superDamage = 22f;
            }
            else if (bossType == BossArchetype.Brandt)
            {
                // BRANDT: Volcanic Steam Crusher (Dual ground shockwaves + Molten Firebomb)
                TriggerVisualBossAttack(dirX, 2, true);
                ProceduralAudio.PlayWhoosh();
                ProceduralAudio.PlayGroundSlamAudio();
                _rb.linearVelocity = new Vector2(dirX * 4.8f, 0f);
                transform.localRotation = Quaternion.Euler(0, 0, dirX * -26f);

                // Erupt ground shockwaves in both directions along the deck
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, new Vector3(transform.position.x + dirX * 1.6f, groundY, 0f), dirX, 9f, 16f);
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, new Vector3(transform.position.x - dirX * 1.6f, groundY, 0f), -dirX, 9f, 16f);
                // Molten Firebomb thrown in high arc
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Firebomb, transform.position + new Vector3(dirX * 1.2f, 0.8f, 0f), dirX, 8.0f, 18f);

                BossAttackVFX.SpawnBossArc(slashPos, dirX, bossType, AttackHitbox.AttackType.Special, 2.3f);
                ImpactVFX.SpawnShockwave(slashPos, new Color(1f, 0.35f, 0.05f), 3.2f, 0.24f);
                superDamage = 26f;
            }
            else if (bossType == BossArchetype.Sable)
            {
                // SABLE: Void Judgement Cut & Crimson Execution
                TriggerVisualBossAttack(dirX, 2, true);
                ProceduralAudio.PlaySwordSlash();
                ProceduralAudio.PlayGong();

                if (_playerTransform != null)
                {
                    transform.position = new Vector3(_playerTransform.position.x - dirX * 1.6f, groundY, transform.position.z);
                    slashPos = _playerTransform.position;
                }

                _rb.linearVelocity = Vector2.zero;
                transform.localRotation = Quaternion.Euler(0, 0, dirX * -15f);

                // 2 Void dimensional spatial cuts
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, slashPos + Vector3.up * 0.4f, dirX, 12f, 18f);
                BossSpecialProjectile.Spawn(BossSpecialProjectile.ProjectileType.Shockwave, slashPos - Vector3.up * 0.4f, -dirX, 12f, 18f);

                BossAttackVFX.SpawnBossArc(slashPos, dirX, bossType, AttackHitbox.AttackType.Special, 2.2f);
                ImpactVFX.SpawnCriticalBurst(slashPos);
                superDamage = 28f;
            }

            // Hit Detection for Calder, Brandt, and Sable
            if (bossType != BossArchetype.Rourke)
            {
                Vector2 sweepCenter = (Vector2)transform.position + new Vector2(dirX * 1.8f, 0.2f);
                Collider2D[] hits = Physics2D.OverlapBoxAll(sweepCenter, new Vector2(4.8f, 3.6f), 0f);

                foreach (var col in hits)
                {
                    if (col.gameObject != gameObject && !col.transform.IsChildOf(transform))
                    {
                        var targetHealth = col.GetComponent<HealthSystem>() ?? col.GetComponentInParent<HealthSystem>();
                        if (targetHealth != null && !targetHealth.IsDead && targetHealth != healthSystem)
                        {
                            targetHealth.TakeDamage(superDamage);

                            ProceduralAudio.PlayHeavyPunch();
                            ProceduralAudio.PlayCriticalAttackAudio();
                            HitStop.HeavyHit();
                            ScreenShake.Instance?.ShakeHeavy();
                            ScreenFlash.FlashRed(0.25f);

                            var pRb = col.GetComponent<Rigidbody2D>() ?? col.GetComponentInParent<Rigidbody2D>();
                            if (pRb != null)
                            {
                                pRb.linearVelocity = new Vector2(dirX * 10f, 3.8f);
                            }

                            DamageNumberPopup.Instance?.SpawnDamage(sweepCenter, superDamage, DamagePopupType.Special);
                            break;
                        }
                    }
                }
            }

            // Hold strike pose for 0.28s so player witnesses the devastating climax!
            yield return new WaitForSeconds(0.28f);

            transform.localRotation = Quaternion.identity;
            _hasSuperArmor = false;

            // Recovery window (vulnerable for 0.35s after super)
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
            yield return new WaitForSeconds(0.35f);
        }
        finally
        {
            _hasSuperArmor = false;
            transform.localRotation = Quaternion.identity;
            transform.position = new Vector3(transform.position.x, -1.35f, transform.position.z);
            _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);

            if (_playerTransform != null && _playerCtrl != null && _playerCtrl.isGrappled)
            {
                _playerCtrl.isGrappled = false;
                _playerTransform.position = new Vector3(_playerTransform.position.x, -1.35f, _playerTransform.position.z);
                _playerTransform.localRotation = Quaternion.identity;
            }

            _attackRoutine = null;
            if (currentState != AIState.KO)
            {
                ChangeState(AIState.Idle);
            }
        }
    }

    // ==========================================
    // ANTI-STUN-LOCK BREAKOUT & DAMAGE HANDLING
    // ==========================================
    private void OnDamaged()
    {
        if (currentState == AIState.KO || isGrappled || _grappleVictimRoutine != null) return;

        // 1. Super Armor / Poise Check:
        // When boss is charging or executing Heavy attacks, Ranged Special, or Super Move,
        // they have Super Armor! Light attacks will NOT interrupt them!
        if (_hasSuperArmor || currentState == AIState.SpecialMove)
        {
            StartCoroutine(ArmorFlashRoutine());
            ProceduralAudio.PlayBlock();
            return; // Continues attack without being flinched or stunlocked!
        }

        // 2. Guard Maintenance: If boss is blocking, absorb damage and maintain guard!
        if (currentState == AIState.Block || healthSystem.isBlocking)
        {
            ProceduralAudio.PlayBlock();
            // 60% chance to immediately execute an armored counter out of block!
            if (Random.value < 0.60f)
            {
                CancelInvoke();
                PerformArmoredCounter();
            }
            return;
        }

        // 3. Attack Trade: If the boss is already executing an attack, 50% chance to trade hits with poise!
        if (currentState == AIState.Attack && Random.value < 0.50f)
        {
            _hasSuperArmor = true;
            StartCoroutine(ArmorFlashRoutine());
            ProceduralAudio.PlayBlock();
            return;
        }

        // 4. Track consecutive hits taken (Anti-Infinite-Stun-Lock System)
        if (Time.time - _lastHitTime > 0.8f)
        {
            _consecutiveHitsTaken = 0;
        }
        _lastHitTime = Time.time;
        _consecutiveHitsTaken++;

        // If player lands 2 consecutive hits, immediately break out with auto-block & pushback!
        if (_consecutiveHitsTaken >= 2)
        {
            _consecutiveHitsTaken = 0;
            ExecuteAutoGuardBreakout();
            return;
        }

        // 5. Normal Hurt Reaction (Crisp 0.12s stun instead of long slog)
        float dirX = _playerTransform != null ? Mathf.Sign(transform.position.x - _playerTransform.position.x) : 1f;
        _rb.linearVelocity = new Vector2(dirX * 3.5f, 1.5f);
        _visualCombat?.TriggerHitReaction(dirX, false);

        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }

        ChangeState(AIState.Hurt);
        transform.localRotation = Quaternion.identity;
        CancelInvoke();
        Invoke(nameof(ReturnToIdle), 0.12f);
    }

    private void ExecuteAutoGuardBreakout()
    {
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }
        CancelInvoke();

        // Snap into Guard
        ChangeState(AIState.Block);
        ProceduralAudio.PlayBlock();
        HitStop.LightHit();
        ScreenShake.Instance?.ShakeLight();

        // Repel the player with high pushback
        if (_playerTransform != null)
        {
            var playerRb = _playerTransform.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                float pushDir = Mathf.Sign(_playerTransform.position.x - transform.position.x);
                playerRb.linearVelocity = new Vector2(pushDir * 7.5f, 2.8f);
            }
        }

        StartCoroutine(AutoGuardRoutine());
    }

    private IEnumerator AutoGuardRoutine()
    {
        Color orig = _sprite.color;
        _sprite.color = new Color(0.4f, 0.85f, 1f, 1f); // Electric barrier burst
        yield return new WaitForSeconds(0.14f);
        _sprite.color = orig;

        if (currentState == AIState.KO) yield break;

        // Immediate counter-attack!
        if (Random.value < 0.70f)
        {
            PerformArmoredCounter();
        }
        else
        {
            ChangeState(AIState.Retreat);
        }
    }

    private IEnumerator ArmorFlashRoutine()
    {
        Color orig = _sprite.color;
        _sprite.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        if (_sprite != null) _sprite.color = orig;
    }

    private void ReturnToIdle()
    {
        if (currentState != AIState.KO)
        {
            // 40% chance upon recovering from hurt to backstep and create space
            if (Random.value < 0.40f)
            {
                ChangeState(AIState.Retreat);
            }
            else
            {
                ChangeState(AIState.Idle);
            }
        }
    }

    private void OnKO()
    {
        ChangeState(AIState.KO);
        _hasSuperArmor = false;
        if (_attackRoutine != null) StopCoroutine(_attackRoutine);

        ProceduralAudio.PlayKO();
        HitStop.KOHit();
        ScreenShake.Instance?.ShakeKO();

        float dirX = _sprite.flipX ? -1f : 1f;
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 75f);
        _rb.linearVelocity = Vector2.zero;
    }

    private void UpdateHitboxDirection(float dir)
    {
        if (_hitbox != null)
        {
            float offsetX = Mathf.Abs(_hitbox.transform.localPosition.x);
            _hitbox.transform.localPosition = new Vector3(dir * (offsetX > 0.1f ? offsetX : 1.2f), _hitbox.transform.localPosition.y, 0f);
        }
    }

    public void BeGrappled(Transform grabber)
    {
        isGrappled = true;
        _hasSuperArmor = false;
        if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
        if (_grappleVictimRoutine != null) { StopCoroutine(_grappleVictimRoutine); _grappleVictimRoutine = null; }
        if (_visualCombat != null) _visualCombat.StopDizziness();
        CancelInvoke();
        _rb.linearVelocity = Vector2.zero;
        ChangeState(AIState.Hurt);
    }

    public void BeSlammed(Vector3 groundPos, float damage)
    {
        transform.position = new Vector3(groundPos.x, -1.35f, 0f);
        float dirX = _sprite != null && _sprite.flipX ? -1f : 1f;
        transform.localRotation = Quaternion.Euler(0, 0, dirX * 35f);
        healthSystem?.TakeDamage(damage);
        StartCoroutine(SlamRecoveryRoutine());
    }

    private IEnumerator SlamRecoveryRoutine()
    {
        yield return new WaitForSeconds(0.20f);
        transform.localRotation = Quaternion.identity;
        transform.position = new Vector3(transform.position.x, -1.35f, 0f);
        isGrappled = false;
        if (currentState != AIState.KO)
        {
            ChangeState(AIState.Idle);
            // Immediate aggressive counter after recovering from a slam!
            if (Random.value < 0.70f)
            {
                PerformArmoredCounter();
            }
        }
    }

    public void EnterDizzy(float duration)
    {
        // Dizziness removed per user request
    }

    /// <summary>
    /// Evaluates whether the boss blocks and parries the player's incoming special move.
    /// High-level bosses actively defend against super moves!
    /// </summary>
    public bool TryDefendSpecial(float playerDirX)
    {
        if (currentState == AIState.KO || isGrappled) return false;

        // If already blocking, guaranteed defense
        if (currentState == AIState.Block || healthSystem.isBlocking)
        {
            RaiseSpecialGuard(playerDirX);
            return true;
        }

        // Reflex defense chance based on boss archetype:
        // Rourke: 55%, Calder: 65%, Brandt: 75%, Sable: 85%
        float defenseChance = 0.55f;
        switch (bossType)
        {
            case BossArchetype.Rourke: defenseChance = 0.55f; break;
            case BossArchetype.Calder: defenseChance = 0.65f; break;
            case BossArchetype.Brandt: defenseChance = 0.75f; break;
            case BossArchetype.Sable: defenseChance = 0.85f; break;
        }

        // If boss is not in hurt recovery, they have sharp reflexes to defend!
        if (currentState != AIState.Hurt || Random.value < 0.40f)
        {
            if (Random.value < defenseChance)
            {
                RaiseSpecialGuard(playerDirX);
                return true;
            }
        }

        return false;
    }

    private void RaiseSpecialGuard(float playerDirX)
    {
        _hasSuperArmor = true;
        healthSystem.isBlocking = true;
        ChangeState(AIState.Block);

        float dirX = GetFacingDirection();
        _sprite.flipX = (dirX > 0f);
        UpdateHitboxDirection(dirX);

        ProceduralAudio.PlayBlock();
        ScreenShake.Instance?.ShakeLight();
        _visualCombat?.TriggerBlock(true, dirX);
    }

    public void ResetForNextRound(Vector3 startPos)
    {
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }
        if (_grappleVictimRoutine != null)
        {
            StopCoroutine(_grappleVictimRoutine);
            _grappleVictimRoutine = null;
        }
        if (_visualCombat != null) _visualCombat.StopDizziness();

        isGrappled = false;
        _hasSuperArmor = false;
        _consecutiveHitsTaken = 0;
        isIntroFrozen = false;
        transform.position = new Vector3(startPos.x, -1.35f, 0f);
        transform.localRotation = Quaternion.identity;
        if (_sprite != null)
        {
            _sprite.color = Color.white;
            FindPlayer();
            // Enemy is on right (startPos.x > 0), player on left: Enemy faces left toward player
            bool faceLeft = (_playerTransform == null || transform.position.x > _playerTransform.position.x);
            _sprite.flipX = faceLeft;
            UpdateHitboxDirection(faceLeft ? -1f : 1f);
        }
        if (_rb != null) _rb.linearVelocity = Vector2.zero;
        if (healthSystem != null) healthSystem.ResetHealth();
        _visualCombat?.ResetVisuals();
        ChangeState(AIState.Idle);
    }
}

/// <summary>
/// Autonomous projectile system for Boss Ranged Special Attacks
/// (Quake Shockwave, Gale Butterflies, Molten Firebomb).
/// </summary>
public class BossSpecialProjectile : MonoBehaviour
{
    public enum ProjectileType { Shockwave, Butterfly, Firebomb }

    private static Sprite _shockwaveSprite;
    private static Sprite _butterflySprite;
    private static Sprite _firebombSprite;

    private ProjectileType _type;
    private float _direction;
    private float _speed;
    private float _damage;
    private float _lifetime = 3.5f;
    private float _timeAlive = 0f;
    private Vector3 _startPos;

    private static void LoadSpritesIfNeeded()
    {
        if (_shockwaveSprite == null) 
            _shockwaveSprite = Resources.Load<Sprite>("Art/Shockwave_Proj") 
                            ?? Resources.Load<Sprite>("Shockwave_Proj") 
                            ?? LoadSpriteFile("Assets/Art/Shockwave_Proj.png") 
                            ?? CreateFallbackSprite(new Color(1f, 0.6f, 0.2f));

        if (_butterflySprite == null) 
            _butterflySprite = Resources.Load<Sprite>("Art/Butterfly_Proj") 
                            ?? Resources.Load<Sprite>("Butterfly_Proj") 
                            ?? LoadSpriteFile("Assets/Art/Butterfly_Proj.png") 
                            ?? CreateFallbackSprite(new Color(0.2f, 0.95f, 1f));

        if (_firebombSprite == null) 
            _firebombSprite = Resources.Load<Sprite>("Art/Firebomb_Proj") 
                            ?? Resources.Load<Sprite>("Firebomb_Proj") 
                            ?? LoadSpriteFile("Assets/Art/Firebomb_Proj.png") 
                            ?? CreateFallbackSprite(new Color(1f, 0.35f, 0.05f));
    }

    private static Sprite CreateFallbackSprite(Color c)
    {
        int s = 64;
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Color[] px = new Color[s * s];
        Vector2 center = new Vector2(s * 0.5f, s * 0.5f);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (s * 0.45f);
                float a = Mathf.Clamp01(1f - d);
                px[y * s + x] = new Color(c.r, c.g, c.b, a);
            }
        }
        t.SetPixels(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 50f);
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

    public static void Spawn(ProjectileType type, Vector3 origin, float direction, float speed, float damage)
    {
        LoadSpritesIfNeeded();

        GameObject go = new GameObject($"BossProj_{type}");
        go.transform.position = origin;

        var proj = go.AddComponent<BossSpecialProjectile>();
        proj.Initialize(type, direction, speed, damage);
    }

    public void Initialize(ProjectileType type, float direction, float speed, float damage)
    {
        _type = type;
        _direction = direction;
        _speed = speed;
        _damage = damage;
        _startPos = transform.position;

        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 24; // Renders brightly above arena

        var shader = Shader.Find("Sprites/Default") 
                  ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                  ?? Shader.Find("Unlit/Color");
        if (shader != null) sr.material = new Material(shader);

        switch (type)
        {
            case ProjectileType.Shockwave:
                sr.sprite = _shockwaveSprite;
                sr.color = Color.white;
                transform.localScale = new Vector3(direction * 1.6f, 1.6f, 1f);
                break;
            case ProjectileType.Butterfly:
                sr.sprite = _butterflySprite;
                sr.color = new Color(0.2f, 0.95f, 1f, 1f); // Glowing cyan butterflies
                transform.localScale = new Vector3(direction * 1.8f, 1.8f, 1f);
                break;
            case ProjectileType.Firebomb:
                sr.sprite = _firebombSprite;
                sr.color = Color.white;
                transform.localScale = new Vector3(1.5f, 1.5f, 1f);
                break;
        }

        var col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.6f;
    }

    private void Update()
    {
        _timeAlive += Time.deltaTime;
        if (_timeAlive >= _lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (_type == ProjectileType.Shockwave)
        {
            // Glides along ground
            transform.position += new Vector3(_direction * _speed * Time.deltaTime, 0f, 0f);
        }
        else if (_type == ProjectileType.Butterfly)
        {
            // Fluttering wavy sin curve
            float wave = Mathf.Sin(_timeAlive * 12f) * 1.5f;
            transform.position += new Vector3(_direction * _speed * Time.deltaTime, wave * Time.deltaTime, 0f);
        }
        else if (_type == ProjectileType.Firebomb)
        {
            // Parabolic ballistic arc
            float x = _startPos.x + _direction * _speed * _timeAlive;
            float y = _startPos.y + (3.5f * _timeAlive) - (4.9f * _timeAlive * _timeAlive);
            transform.position = new Vector3(x, y, 0f);
            transform.Rotate(0f, 0f, _direction * -360f * Time.deltaTime);

            if (y <= -1.35f)
            {
                Explode();
                return;
            }
        }

        // Out of arena bounds
        if (Mathf.Abs(transform.position.x) > 7.0f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.gameObject.name == "Player")
        {
            var pHealth = other.GetComponent<HealthSystem>() ?? other.GetComponentInParent<HealthSystem>();
            if (pHealth != null && !pHealth.IsDead)
            {
                pHealth.TakeDamage(_damage);
                ProceduralAudio.PlayHeavyPunch();
                ScreenShake.Instance?.ShakeHeavy();

                var pRb = other.GetComponent<Rigidbody2D>();
                if (pRb != null)
                {
                    pRb.linearVelocity = new Vector2(_direction * 6f, 2.5f);
                }

                var pCtrl = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
                if (pCtrl != null && _type == ProjectileType.Firebomb)
                {
                    pCtrl.EnterDizzy(1.6f);
                }

                Explode();
            }
        }
    }

    private void Explode()
    {
        if (VFXManager.Instance != null)
        {
            Color sparkCol = _type == ProjectileType.Butterfly ? new Color(0f, 0.9f, 1f) : new Color(1f, 0.5f, 0.1f);
            VFXManager.Instance.SpawnHitSparks(transform.position, sparkCol);
        }
        if (_type == ProjectileType.Firebomb)
        {
            ImpactVFX.SpawnShockwave(transform.position, new Color(1f, 0.35f, 0.05f), 2.5f, 0.2f);
            ImpactVFX.SpawnPunchImpact(transform.position, new Color(1f, 0.6f, 0.1f), 1.8f);
        }
        ProceduralAudio.PlayLightPunch();
        Destroy(gameObject);
    }
}

/// <summary>
/// Spawns spectacular glowing anime strike arcs and bursts for Bosses (Rourke, Calder, Brandt, Sable).
/// </summary>
public class BossAttackVFX : MonoBehaviour
{
    private static Sprite _rourkeArcSprite;
    private static Sprite _calderArcSprite;
    private static Sprite _brandtArcSprite;
    private static Sprite _sableArcSprite;
    private static Material _additiveSpriteMaterial;

    private static void LoadSpritesIfNeeded()
    {
        if (_rourkeArcSprite == null)
            _rourkeArcSprite = CreateProceduralArcSprite(new Color(1f, 0.65f, 0.1f), new Color(1f, 0.95f, 0.7f));
        if (_calderArcSprite == null)
            _calderArcSprite = CreateProceduralArcSprite(new Color(0.1f, 0.95f, 1f), new Color(0.8f, 1f, 1f));
        if (_brandtArcSprite == null)
            _brandtArcSprite = CreateProceduralArcSprite(new Color(1f, 0.35f, 0.05f), new Color(1f, 0.8f, 0.3f));
        if (_sableArcSprite == null)
            _sableArcSprite = CreateProceduralArcSprite(new Color(1f, 0.08f, 0.28f), new Color(0.95f, 0.6f, 0.95f));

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

    private static Sprite CreateProceduralArcSprite(Color mainColor, Color coreColor)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] colors = new Color[size * size];

        Vector2 center = new Vector2(size * 0.35f, size * 0.5f);
        float rOuter = size * 0.48f;
        float rInner = size * 0.26f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int idx = y * size + x;
                Vector2 pos = new Vector2(x, y);
                float dist = Vector2.Distance(pos, center);
                float angle = Mathf.Atan2(pos.y - center.y, pos.x - center.x) * Mathf.Rad2Deg;

                if (dist >= rInner && dist <= rOuter && angle >= -80f && angle <= 80f)
                {
                    float edgeT = Mathf.Cos(angle * Mathf.Deg2Rad * (90f / 80f));
                    float radialT = 1f - Mathf.Abs((dist - (rInner + rOuter) * 0.5f) / ((rOuter - rInner) * 0.5f));
                    float alpha = Mathf.Clamp01(radialT * edgeT * 2.8f);
                    Color c = Color.Lerp(mainColor, coreColor, radialT * radialT);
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

    public static void SpawnBossArc(Vector3 position, float direction, EnemyAIController.BossArchetype archetype, AttackHitbox.AttackType type, float customScale = 1f)
    {
        LoadSpritesIfNeeded();

        GameObject arcObj = new GameObject($"BossArc_{archetype}_{type}");
        arcObj.transform.position = position;

        var vfx = arcObj.AddComponent<BossAttackVFX>();
        vfx.PlayArc(direction, archetype, type, customScale);
    }

    public void PlayArc(float direction, EnemyAIController.BossArchetype archetype, AttackHitbox.AttackType type, float customScale)
    {
        StartCoroutine(ArcRoutine(direction, archetype, type, customScale));
    }

    private IEnumerator ArcRoutine(float direction, EnemyAIController.BossArchetype archetype, AttackHitbox.AttackType type, float customScale)
    {
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 24;
        if (_additiveSpriteMaterial != null) sr.material = _additiveSpriteMaterial;

        Sprite selectedSprite = _rourkeArcSprite;
        Color baseColor = new Color(1f, 0.65f, 0.1f);

        switch (archetype)
        {
            case EnemyAIController.BossArchetype.Rourke:
                selectedSprite = _rourkeArcSprite;
                baseColor = type == AttackHitbox.AttackType.Heavy ? new Color(1f, 0.35f, 0.05f) : new Color(1f, 0.7f, 0.15f);
                break;
            case EnemyAIController.BossArchetype.Calder:
                selectedSprite = _calderArcSprite;
                baseColor = type == AttackHitbox.AttackType.Heavy ? new Color(0.05f, 0.8f, 0.95f) : new Color(0.15f, 1f, 0.9f);
                break;
            case EnemyAIController.BossArchetype.Brandt:
                selectedSprite = _brandtArcSprite;
                baseColor = type == AttackHitbox.AttackType.Heavy ? new Color(0.95f, 0.18f, 0.02f) : new Color(1f, 0.45f, 0.05f);
                break;
            case EnemyAIController.BossArchetype.Sable:
                selectedSprite = _sableArcSprite;
                baseColor = type == AttackHitbox.AttackType.Heavy ? new Color(0.85f, 0.02f, 0.22f) : new Color(1f, 0.1f, 0.4f);
                break;
        }

        sr.sprite = selectedSprite;
        sr.color = baseColor;

        bool isHeavy = type == AttackHitbox.AttackType.Heavy;
        bool isSpecial = type == AttackHitbox.AttackType.Special;

        float baseAngle = isHeavy ? (direction > 0 ? -45f : 45f) : (direction > 0 ? 20f : -20f);
        float targetAngle = isHeavy ? (direction > 0 ? 60f : -60f) : (direction > 0 ? -40f : 40f);

        float scaleMultiplier = (isSpecial ? 3.8f : (isHeavy ? 2.8f : 2.0f)) * customScale;
        Vector3 startScale = new Vector3(direction * scaleMultiplier * 0.65f, scaleMultiplier * 0.65f, 1f);
        Vector3 targetScale = new Vector3(direction * scaleMultiplier * 1.3f, scaleMultiplier * 1.3f, 1f);

        transform.localScale = startScale;
        transform.rotation = Quaternion.Euler(0, 0, baseAngle);

        float duration = isSpecial ? 0.32f : (isHeavy ? 0.22f : 0.14f);
        float elapsed = 0f;

        Vector3 startPos = transform.position;
        Vector3 endPos = startPos + new Vector3(direction * 0.75f, 0f, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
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
