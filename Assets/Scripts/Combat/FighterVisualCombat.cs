using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IronCircuit.Audio;

namespace IronCircuit.Combat
{
    /// <summary>
    /// Master 2D Action-Sprite Combat Animation Controller for Iron Circuit fighters.
    /// Replaces artificial procedural limb overlays with authentic, hand-drawn anime action pose sprites
    /// generated specifically for Kade Ferris and each Boss Archetype:
    /// - Punch Pose: Full forward arm/fist extension with kinetic energy
    /// - Kick Pose: High roundhouse/stomp kick with dynamic strike trail
    /// - Sword/Blade Slash Pose: Dynamic katana arc and two-handed blade slash
    /// - Physical Hit Reactions: Dynamic torso recoil and knockback
    /// - Subtle Dizzy Stars: Compact anime stun stars orbiting forehead
    /// - Braced Guard Stance & Evasive Dodge Slips
    /// </summary>
    public class FighterVisualCombat : MonoBehaviour
    {
        [Header("Weapon & Fighter Configuration")]
        public Color bladeColor = new Color(0f, 0.95f, 1f, 1f);
        public Color fistColor = new Color(0.2f, 0.85f, 1f, 1f);
        public bool isPlayer = true;
        public float limbScaleFactor = 1.0f;

        // Core Components
        private SpriteRenderer _bodySprite;
        private Transform _bodyTransform;

        // Action Sprites
        private Sprite _idleSprite;
        private Sprite _punchSprite;
        private Sprite _heavyPunchSprite;
        private Sprite _kickSprite;
        private Sprite _jumpKickSprite;
        private Sprite _swordSprite;
        private Sprite _thrustSprite;
        private Sprite _slamSprite;

        // Subtle Dizzy Stars
        private GameObject _dizzyStarsContainer;
        private Transform[] _stars;
        private Coroutine _dizzyRoutine;

        // Coroutines
        private Coroutine _combatActionRoutine;
        private Coroutine _hitReactionRoutine;

        // Visual State
        private Color _originalColor = Color.white;
        private bool _isGuarding = false;

        // Sprite Cache
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        private void Awake()
        {
            _bodySprite = GetComponent<SpriteRenderer>();
            _bodyTransform = transform;

            if (_bodySprite != null)
            {
                _originalColor = _bodySprite.color;
                if (_bodySprite.sprite != null)
                {
                    _idleSprite = _bodySprite.sprite;
                }
            }
        }

        private void Start()
        {
            LoadFighterActionSprites();
        }

        public void ApplyFighterColors()
        {
            // Maintained for API compatibility
        }

        /// <summary>
        /// Loads the character-specific action sprites for Kade or the active Boss.
        /// </summary>
        public void LoadFighterActionSprites()
        {
            if (_bodySprite == null) _bodySprite = GetComponent<SpriteRenderer>();
            if (_bodySprite != null && _bodySprite.sprite != null && _idleSprite == null)
            {
                _idleSprite = _bodySprite.sprite;
            }

            if (isPlayer)
            {
                if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Kade_Sprite.png", 320f);
                _punchSprite = LoadSprite("Assets/Art/Actions/Kade_Punch.png", 320f);
                _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Kade_HeavyPunch.png", 320f);
                _kickSprite = LoadSprite("Assets/Art/Actions/Kade_Kick.png", 320f);
                _jumpKickSprite = LoadSprite("Assets/Art/Actions/Kade_JumpKick.png", 320f);
                _swordSprite = LoadSprite("Assets/Art/Actions/Kade_Slash.png", 320f);
                _thrustSprite = LoadSprite("Assets/Art/Actions/Kade_Slash.png", 320f);
                _slamSprite = LoadSprite("Assets/Art/Actions/Kade_Slam.png", 320f);
            }
            else
            {
                // Boss detection
                var ai = GetComponent<EnemyAIController>();
                string bossName = gameObject.name.ToUpper();
                if (ai != null && ai.opponentData != null) bossName += " " + ai.opponentData.opponentName.ToUpper();
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToUpper();
                string combined = (bossName + " " + sceneName).ToUpper();

                if (combined.Contains("CALDER") || combined.Contains("CATWALK") || combined.Contains("STAGE2"))
                {
                    if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Calder_Sprite.png", 320f);
                    _punchSprite = LoadSprite("Assets/Art/Actions/Calder_Slash.png", 320f);
                    _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Calder_Thrust.png", 320f);
                    _kickSprite = LoadSprite("Assets/Art/Actions/Calder_Kick.png", 320f);
                    _jumpKickSprite = LoadSprite("Assets/Art/Actions/Calder_JumpKick.png", 320f);
                    _swordSprite = LoadSprite("Assets/Art/Actions/Calder_Slash.png", 320f);
                    _thrustSprite = LoadSprite("Assets/Art/Actions/Calder_Thrust.png", 320f);
                    _slamSprite = LoadSprite("Assets/Art/Actions/Calder_Slam.png", 320f);
                }
                else if (combined.Contains("BRANDT") || combined.Contains("FURNACE") || combined.Contains("STAGE3"))
                {
                    if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Brandt_Sprite.png", 320f);
                    _punchSprite = LoadSprite("Assets/Art/Actions/Brandt_Punch.png", 320f);
                    _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Brandt_Smash.png", 320f);
                    _kickSprite = LoadSprite("Assets/Art/Actions/Brandt_Kick.png", 320f);
                    _jumpKickSprite = LoadSprite("Assets/Art/Actions/Brandt_JumpKick.png", 320f);
                    _swordSprite = LoadSprite("Assets/Art/Actions/Brandt_Smash.png", 320f);
                    _thrustSprite = LoadSprite("Assets/Art/Actions/Brandt_Smash.png", 320f);
                    _slamSprite = LoadSprite("Assets/Art/Actions/Brandt_Slam.png", 320f);
                }
                else if (combined.Contains("OSEI") || combined.Contains("WORKSHOP"))
                {
                    if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Calder_Sprite.png", 320f);
                    _punchSprite = LoadSprite("Assets/Art/Actions/Calder_Slash.png", 320f);
                    _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Calder_Thrust.png", 320f);
                    _kickSprite = LoadSprite("Assets/Art/Actions/Calder_Kick.png", 320f);
                    _jumpKickSprite = LoadSprite("Assets/Art/Actions/Calder_JumpKick.png", 320f);
                    _swordSprite = LoadSprite("Assets/Art/Actions/Calder_Slash.png", 320f);
                    _thrustSprite = LoadSprite("Assets/Art/Actions/Calder_Thrust.png", 320f);
                    _slamSprite = LoadSprite("Assets/Art/Actions/Calder_Slam.png", 320f);
                }
                else if (combined.Contains("PRIYA") || combined.Contains("BROADCAST"))
                {
                    if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Sable_Sprite.png", 320f);
                    _punchSprite = LoadSprite("Assets/Art/Actions/Sable_Slash.png", 320f);
                    _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Sable_Thrust.png", 320f);
                    _kickSprite = LoadSprite("Assets/Art/Actions/Sable_Kick.png", 320f);
                    _jumpKickSprite = LoadSprite("Assets/Art/Actions/Sable_JumpKick.png", 320f);
                    _swordSprite = LoadSprite("Assets/Art/Actions/Sable_Slash.png", 320f);
                    _thrustSprite = LoadSprite("Assets/Art/Actions/Sable_Thrust.png", 320f);
                    _slamSprite = LoadSprite("Assets/Art/Actions/Sable_Slam.png", 320f);
                }
                else if (combined.Contains("SABLE") || combined.Contains("OVERSEER") || combined.Contains("STAGE4") || combined.Contains("FINAL"))
                {
                    if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Sable_Sprite.png", 320f);
                    _punchSprite = LoadSprite("Assets/Art/Actions/Sable_Slash.png", 320f);
                    _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Sable_Thrust.png", 320f);
                    _kickSprite = LoadSprite("Assets/Art/Actions/Sable_Kick.png", 320f);
                    _jumpKickSprite = LoadSprite("Assets/Art/Actions/Sable_JumpKick.png", 320f);
                    _swordSprite = LoadSprite("Assets/Art/Actions/Sable_Slash.png", 320f);
                    _thrustSprite = LoadSprite("Assets/Art/Actions/Sable_Thrust.png", 320f);
                    _slamSprite = LoadSprite("Assets/Art/Actions/Sable_Slam.png", 320f);
                }
                else
                {
                    // Rourke (Scrap Ring Titan)
                    if (_idleSprite == null) _idleSprite = LoadSprite("Assets/Art/Rourke_Sprite.png", 320f);
                    _punchSprite = LoadSprite("Assets/Art/Actions/Rourke_Punch.png", 320f);
                    _heavyPunchSprite = LoadSprite("Assets/Art/Actions/Rourke_Smash.png", 320f);
                    _kickSprite = LoadSprite("Assets/Art/Actions/Rourke_Kick.png", 320f);
                    _jumpKickSprite = LoadSprite("Assets/Art/Actions/Rourke_JumpKick.png", 320f);
                    _swordSprite = LoadSprite("Assets/Art/Actions/Rourke_Smash.png", 320f);
                    _thrustSprite = LoadSprite("Assets/Art/Actions/Rourke_Punch.png", 320f);
                    _slamSprite = LoadSprite("Assets/Art/Actions/Rourke_Slam.png", 320f);
                }
            }

            // Ensure body sprite defaults to idle
            if (_bodySprite != null && _idleSprite != null)
            {
                _bodySprite.sprite = _idleSprite;
            }
        }

        // ==========================================
        // COMBAT ATTACK TRIGGERS (ACTION SPRITE SWAP)
        // ==========================================

        public void TriggerPunch(float direction, bool isRightHand, bool isHeavy)
        {
            if (_bodySprite == null) return;
            if (_combatActionRoutine != null) StopCoroutine(_combatActionRoutine);
            _combatActionRoutine = StartCoroutine(PunchActionRoutine(direction, isRightHand, isHeavy));
        }

        private IEnumerator PunchActionRoutine(float dirX, bool isRightHand, bool isHeavy)
        {
            // 1. Anticipation: slight backward torso coil
            float coilAngle = dirX * (isHeavy ? 9f : 4f);
            transform.localRotation = Quaternion.Euler(0, 0, coilAngle);
            yield return new WaitForSeconds(isHeavy ? 0.05f : 0.03f);

            // 2. Strike: Switch to authentic Punch or Heavy Punch Action Sprite!
            if (isHeavy && _heavyPunchSprite != null)
            {
                _bodySprite.sprite = _heavyPunchSprite;
            }
            else if (_punchSprite != null)
            {
                _bodySprite.sprite = _punchSprite;
            }

            float strikeAngle = -dirX * (isHeavy ? 15f : 8f);
            transform.localRotation = Quaternion.Euler(0, 0, strikeAngle);

            // Hold strike pose for clear physical impact visibility
            yield return new WaitForSeconds(isHeavy ? 0.17f : 0.11f);

            // 3. Recovery: Return to Idle fighting stance
            RestoreIdleStance();
            _combatActionRoutine = null;
        }

        public void TriggerKick(float direction, bool isHeavy)
        {
            if (_bodySprite == null) return;
            if (_combatActionRoutine != null) StopCoroutine(_combatActionRoutine);
            _combatActionRoutine = StartCoroutine(KickActionRoutine(direction, isHeavy));
        }

        private IEnumerator KickActionRoutine(float dirX, bool isHeavy)
        {
            // 1. Anticipation chambering
            float chamberAngle = dirX * (isHeavy ? 8f : 5f);
            transform.localRotation = Quaternion.Euler(0, 0, chamberAngle);
            yield return new WaitForSeconds(isHeavy ? 0.05f : 0.03f);

            // 2. Strike: Switch to authentic Kick Action Sprite if available!
            if (_kickSprite != null) _bodySprite.sprite = _kickSprite;
            float kickAngle = -dirX * (isHeavy ? 14f : 9f);
            transform.localRotation = Quaternion.Euler(0, 0, kickAngle);

            // Hold high kick extension
            yield return new WaitForSeconds(isHeavy ? 0.16f : 0.12f);

            // 3. Recovery
            RestoreIdleStance();
            _combatActionRoutine = null;
        }

        public void TriggerJumpKick(float direction)
        {
            if (_bodySprite == null) return;
            if (_combatActionRoutine != null) StopCoroutine(_combatActionRoutine);
            _combatActionRoutine = StartCoroutine(JumpKickActionRoutine(direction));
        }

        private IEnumerator JumpKickActionRoutine(float dirX)
        {
            // Mid-air flying dropkick / dive kick pose
            if (_jumpKickSprite != null) _bodySprite.sprite = _jumpKickSprite;
            else if (_kickSprite != null) _bodySprite.sprite = _kickSprite;

            float strikeAngle = -dirX * 24f;
            transform.localRotation = Quaternion.Euler(0, 0, strikeAngle);

            yield return new WaitForSeconds(0.22f);

            RestoreIdleStance();
            _combatActionRoutine = null;
        }

        public void TriggerKatanaSlash(float direction, bool isHeavy)
        {
            TriggerKatanaSequence(direction, isHeavy, 0);
        }

        public void TriggerKatanaCleave(float direction)
        {
            TriggerKatanaSequence(direction, true, 1);
        }

        public void TriggerKatanaRising(float direction)
        {
            TriggerKatanaSequence(direction, true, 2);
        }

        public void TriggerKatanaThrust(float direction)
        {
            if (_bodySprite == null) return;
            if (_combatActionRoutine != null) StopCoroutine(_combatActionRoutine);
            _combatActionRoutine = StartCoroutine(ThrustActionRoutine(direction));
        }

        private IEnumerator ThrustActionRoutine(float dirX)
        {
            float windupAngle = dirX * 10f;
            transform.localRotation = Quaternion.Euler(0, 0, windupAngle);
            yield return new WaitForSeconds(0.04f);

            if (_thrustSprite != null) _bodySprite.sprite = _thrustSprite;
            else if (_swordSprite != null) _bodySprite.sprite = _swordSprite;

            float strikeAngle = -dirX * 14f;
            transform.localRotation = Quaternion.Euler(0, 0, strikeAngle);

            yield return new WaitForSeconds(0.18f);

            RestoreIdleStance();
            _combatActionRoutine = null;
        }

        public void TriggerSlam(float direction)
        {
            if (_bodySprite == null) return;
            if (_combatActionRoutine != null) StopCoroutine(_combatActionRoutine);
            _combatActionRoutine = StartCoroutine(SlamActionRoutine(direction));
        }

        private IEnumerator SlamActionRoutine(float dirX)
        {
            if (_slamSprite != null) _bodySprite.sprite = _slamSprite;
            else if (_heavyPunchSprite != null) _bodySprite.sprite = _heavyPunchSprite;
            else if (_punchSprite != null) _bodySprite.sprite = _punchSprite;

            float slamAngle = -dirX * 26f;
            transform.localRotation = Quaternion.Euler(0, 0, slamAngle);

            yield return new WaitForSeconds(0.28f);

            RestoreIdleStance();
            _combatActionRoutine = null;
        }

        private void TriggerKatanaSequence(float direction, bool isHeavy, int trajectory)
        {
            if (_bodySprite == null) return;
            if (_combatActionRoutine != null) StopCoroutine(_combatActionRoutine);
            _combatActionRoutine = StartCoroutine(KatanaActionRoutine(direction, isHeavy, trajectory));
        }

        private IEnumerator KatanaActionRoutine(float dirX, bool isHeavy, int trajectory)
        {
            // 1. Sword draw / wind-up coil
            float windupAngle = dirX * (isHeavy ? 10f : 6f);
            transform.localRotation = Quaternion.Euler(0, 0, windupAngle);
            yield return new WaitForSeconds(isHeavy ? 0.05f : 0.03f);

            // 2. Strike: Switch to authentic Katana Slash Action Sprite if available!
            if (_swordSprite != null) _bodySprite.sprite = _swordSprite;

            float strikeAngle = -dirX * 12f;
            if (trajectory == 1) strikeAngle = -dirX * 18f; // Cleave downward
            else if (trajectory == 2) strikeAngle = -dirX * 8f;  // Uppercut rising
            transform.localRotation = Quaternion.Euler(0, 0, strikeAngle);

            // Hold slash follow-through
            yield return new WaitForSeconds(isHeavy ? 0.16f : 0.12f);

            // 3. Recovery
            RestoreIdleStance();
            _combatActionRoutine = null;
        }

        // ==========================================
        // DEFENSE & MOVEMENT ANIMATIONS
        // ==========================================

        public void TriggerBlock(bool active, float dirX = 1f)
        {
            _isGuarding = active;
            if (active)
            {
                if (_combatActionRoutine != null)
                {
                    StopCoroutine(_combatActionRoutine);
                    _combatActionRoutine = null;
                }
                RestoreIdleStance();
                transform.localRotation = Quaternion.Euler(0, 0, dirX * 6f);
                if (_bodySprite != null) _bodySprite.color = new Color(0.55f, 0.85f, 1f);
            }
            else
            {
                transform.localRotation = Quaternion.identity;
                if (_bodySprite != null) _bodySprite.color = _originalColor;
            }
        }

        public void TriggerDodge(float direction)
        {
            if (_combatActionRoutine != null)
            {
                StopCoroutine(_combatActionRoutine);
                _combatActionRoutine = null;
            }
            RestoreIdleStance();

            // Evasive slip backward
            transform.localRotation = Quaternion.Euler(0, 0, -direction * 12f);
            StartCoroutine(DodgeRecoveryRoutine());
        }

        private IEnumerator DodgeRecoveryRoutine()
        {
            yield return new WaitForSeconds(0.16f);
            transform.localRotation = Quaternion.identity;
        }

        // ==========================================
        // HIT REACTIONS & DIZZINESS
        // ==========================================

        public void TriggerHitReaction(float direction, bool isKnockdown)
        {
            if (_combatActionRoutine != null)
            {
                StopCoroutine(_combatActionRoutine);
                _combatActionRoutine = null;
            }
            RestoreIdleStance();

            if (_hitReactionRoutine != null) StopCoroutine(_hitReactionRoutine);
            _hitReactionRoutine = StartCoroutine(HitReactionRoutine(direction, isKnockdown));
        }

        private IEnumerator HitReactionRoutine(float dirX, bool isKnockdown)
        {
            // Rapid Torso recoil backward
            float snapAngle = dirX * (isKnockdown ? 22f : 12f);
            transform.localRotation = Quaternion.Euler(0, 0, snapAngle);

            // Red impact flash
            if (_bodySprite != null) _bodySprite.color = new Color(1f, 0.4f, 0.4f);

            yield return new WaitForSeconds(isKnockdown ? 0.22f : 0.11f);

            transform.localRotation = Quaternion.identity;
            if (_bodySprite != null && !_isGuarding) _bodySprite.color = _originalColor;
            _hitReactionRoutine = null;
        }

        public void ResetVisuals()
        {
            if (_combatActionRoutine != null)
            {
                StopCoroutine(_combatActionRoutine);
                _combatActionRoutine = null;
            }
            if (_hitReactionRoutine != null)
            {
                StopCoroutine(_hitReactionRoutine);
                _hitReactionRoutine = null;
            }
            StopDizziness();
            RestoreIdleStance();
            if (_bodySprite != null) _bodySprite.color = _originalColor;
            transform.localRotation = Quaternion.identity;
        }

        public void StartDizziness(float duration = 0f)
        {
            // Dizziness removed per user request
        }

        public void StopDizziness()
        {
            transform.localRotation = Quaternion.identity;
        }

        private void RestoreIdleStance()
        {
            if (_bodySprite != null && _idleSprite != null)
                _bodySprite.sprite = _idleSprite;
            if (!_isGuarding)
                transform.localRotation = Quaternion.identity;
        }

        // ==========================================
        // UNIVERSAL SPRITE LOADER (Build & Editor Compatible)
        // ==========================================
        public static Sprite LoadSprite(string path, float pixelsPerUnit = 320f)
        {
            if (string.IsNullOrEmpty(path)) return null;

            if (_spriteCache.TryGetValue(path, out var cached) && cached != null)
            {
                return cached;
            }

            // 1. Resources.Load (Works everywhere in Standalone .exe Builds & Editor!)
            try
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                Sprite resSp = Resources.Load<Sprite>("Actions/" + fileName) 
                            ?? Resources.Load<Sprite>("Art/" + fileName) 
                            ?? Resources.Load<Sprite>(fileName);

                if (resSp != null)
                {
                    _spriteCache[path] = resSp;
                    return resSp;
                }
            }
            catch { }

#if UNITY_EDITOR
            // 2. Unity Editor AssetDatabase
            try
            {
                var assetSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (assetSprite != null)
                {
                    _spriteCache[path] = assetSprite;
                    return assetSprite;
                }
            }
            catch { }
#endif

            // 3. StreamingAssets Folder (Direct File Delivery for Standalone Builds)
            try
            {
                string fileNameOnly = System.IO.Path.GetFileName(path);
                string[] streamingPaths = new string[]
                {
                    System.IO.Path.Combine(Application.streamingAssetsPath, "Actions", fileNameOnly),
                    System.IO.Path.Combine(Application.streamingAssetsPath, "Art", fileNameOnly),
                    System.IO.Path.Combine(Application.streamingAssetsPath, fileNameOnly)
                };

                foreach (var sPath in streamingPaths)
                {
                    if (System.IO.File.Exists(sPath))
                    {
                        byte[] bytes = System.IO.File.ReadAllBytes(sPath);
                        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (tex.LoadImage(bytes))
                        {
                            tex.filterMode = FilterMode.Bilinear;
                            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
                            _spriteCache[path] = sp;
                            return sp;
                        }
                    }
                }
            }
            catch { }

            // 4. Raw Relative File Paths
            try
            {
                string fullPath = path;
                if (!System.IO.File.Exists(fullPath))
                {
                    fullPath = System.IO.Path.Combine(Application.dataPath, "..", path);
                }
                if (System.IO.File.Exists(fullPath))
                {
                    byte[] bytes = System.IO.File.ReadAllBytes(fullPath);
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (tex.LoadImage(bytes))
                    {
                        tex.filterMode = FilterMode.Bilinear;
                        Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
                        _spriteCache[path] = sp;
                        return sp;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[FighterVisualCombat] Could not load sprite from {path}: {ex.Message}");
            }

            return null;
        }
    }
}
