using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using IronCircuit.Audio;
using IronCircuit.Combat;

namespace IronCircuit.UI
{
    /// <summary>
    /// Premium Cyberpunk Anime Combat HUD & Match Director for Iron Circuit.
    /// Handles:
    /// 1. Top Health Bars (Cyan Kade vs Opponent) with smooth damage trail
    /// 2. Overclock Meter & Match Timer
    /// 3. Ultra-Crisp Cinematic Pre-fight banter dialogue overlay with character portraits & drop-shadows
    /// 4. "ROUND 1 - FIGHT!" cinematic anime announcement
    /// 5. Controls Guide HUD
    /// 6. K.O. Victory screen with instant rematch
    /// Zero external UI prefab dependencies — works 100% reliably in any scene.
    /// </summary>
    public class ArenaCombatHUD : MonoBehaviour
    {
        public enum MatchState { StoryPrologue, Dialogue, IntroAnnouncement, Fighting, RoundEnd, StageWin, GameOver, GrandEnding }

        [Header("State")]
        public MatchState currentState = MatchState.StoryPrologue;

        [Header("Fighter References")]
        public HealthSystem playerHealth;
        public HealthSystem enemyHealth;
        public OverclockMeter playerOverclock;
        public PlayerController playerCtrl;
        public EnemyAIController enemyCtrl;

        private float _matchTimer = 99f;
        private float _playerTrailFill = 1f;
        private float _enemyTrailFill = 1f;
        private static bool _prologueSeenThisSession = false;
        private int _currentStage = 0;
        private bool _paused;
        private bool _resultRecorded;

        // Best 2-out-of-3 Rounds System
        private int _playerRoundsWon = 0;
        private int _enemyRoundsWon = 0;
        private int _currentRound = 1;
        private float _roundEndTimer = 0f;
        private string _roundAnnouncementTitle = "K. O.";
        private string _roundAnnouncementSubtitle = "";

        // Dialogue state
        private struct DialogueEntry
        {
            public string speaker;
            public string title;
            public Color speakerColor;
            public string text;
            public bool isPlayer;
        }

        private DialogueEntry[] _dialogueLines;
        private int _currentDialogueIndex = 0;
        private float _introTimer = 0f;
        private string _winnerText = "";
        private bool _gongPlayed = false;

        // Texture resources
        private Texture2D _whiteTex;
        private GUIStyle _speakerStyle;
        private GUIStyle _dialogueTextStyle;
        private GUIStyle _promptStyle;
        private GUIStyle _hugeAnnounceStyle;
        private GUIStyle _nameStyle;
        private GUIStyle _timerStyle;
        private GUIStyle _hudSmallStyle;
        private GUIStyle _storyTitleStyle;
        private GUIStyle _storyBodyStyle;
        private GUIStyle _endingTitleStyle;
        private GUIStyle _comboBadgeStyle;
        private GUIStyle _comboSubtitleStyle;
        private GUIStyle _shoutSpeakerStyle;
        private GUIStyle _shoutQuoteStyle;

        private void Awake()
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void Start()
        {
            FindFighters();
            _currentStage = GetCurrentStageIndex();
            ProceduralAudio.PlayStageBGM(SceneManager.GetActiveScene().name);
            SetupOpponentDialogue();
            FreezeFighters(true);

            if (_currentStage == 0 && !_prologueSeenThisSession)
            {
                currentState = MatchState.StoryPrologue;
                _prologueSeenThisSession = true;
            }
            else
            {
                currentState = MatchState.Dialogue;
            }

            _currentDialogueIndex = 0;
            _dialogueAutoTimer = 0f;
        }

        public int GetCurrentStageIndex()
        {
            string sceneName = SceneManager.GetActiveScene().name.ToUpper();
            string oppName = "";
            if (enemyCtrl != null)
            {
                oppName = enemyCtrl.gameObject.name.ToUpper();
                if (enemyCtrl.opponentData != null) oppName += " " + enemyCtrl.opponentData.opponentName.ToUpper();
            }
            string combined = (sceneName + " " + oppName).ToUpper();

            if (combined.Contains("SABLE") || combined.Contains("OVERSEER") || combined.Contains("FINAL"))
                return 3;
            if (combined.Contains("BRANDT") || combined.Contains("FURNACE"))
                return 2;
            if (combined.Contains("CALDER") || combined.Contains("CATWALK"))
                return 1;
            return 0;
        }

        private void SetupOpponentDialogue()
        {
            string oppName = "";
            if (enemyCtrl != null)
            {
                oppName = enemyCtrl.gameObject.name.ToUpper();
                if (enemyCtrl.opponentData != null) oppName += " " + enemyCtrl.opponentData.opponentName.ToUpper();
            }
            string sceneName = SceneManager.GetActiveScene().name.ToUpper();
            string combined = (oppName + " " + sceneName).ToUpper();

            if (combined.Contains("CALDER") || combined.Contains("CATWALK") || combined.Contains("STAGE2"))
            {
                _dialogueLines = new DialogueEntry[]
                {
                    new DialogueEntry { speaker = "VIRA CALDER", title = "THE SWIFT SHADOW", speakerColor = new Color(0f, 0.95f, 0.85f), text = "You survived Rourke, Ferris. But you're on my catwalks now—and gravity won't be your only enemy.", isPlayer = false },
                    new DialogueEntry { speaker = "KADE FERRIS", title = "CIRCUIT REBEL", speakerColor = new Color(0f, 0.9f, 1f), text = "Speed doesn't intimidate me, Calder. A blade moves faster than the wind.", isPlayer = true },
                    new DialogueEntry { speaker = "VIRA CALDER", title = "THE SWIFT SHADOW", speakerColor = new Color(0f, 0.95f, 0.85f), text = "Let's put that blade to the test! Try to keep up with my gale butterflies!", isPlayer = false }
                };
            }
            else if (combined.Contains("BRANDT") || combined.Contains("FURNACE") || combined.Contains("STAGE3"))
            {
                _dialogueLines = new DialogueEntry[]
                {
                    new DialogueEntry { speaker = "OTTO BRANDT", title = "FURNACE JUGGERNAUT", speakerColor = new Color(1f, 0.35f, 0.1f), text = "You wander into my smelter, little mechanic. My hydraulic pistons will grind you to molten slag!", isPlayer = false },
                    new DialogueEntry { speaker = "KADE FERRIS", title = "CIRCUIT REBEL", speakerColor = new Color(0f, 0.9f, 1f), text = "The hotter a machine burns, the faster its core cracks. Let's pull your engine apart, Brandt.", isPlayer = true },
                    new DialogueEntry { speaker = "OTTO BRANDT", title = "FURNACE JUGGERNAUT", speakerColor = new Color(1f, 0.35f, 0.1f), text = "ROAR! Burn in the furnace flames! I WILL CRUSH YOU INTO DUST!", isPlayer = false }
                };
            }
            else if (combined.Contains("OSEI") || combined.Contains("WORKSHOP"))
            {
                _dialogueLines = new DialogueEntry[]
                {
                    new DialogueEntry { speaker = "FINN OSEI", title = "OLD CREW", speakerColor = new Color(0.55f, 0.85f, 0.4f), text = "Debt doesn't care that we used to work the same conduit, Kade. Sable signed my name onto the report.", isPlayer = false },
                    new DialogueEntry { speaker = "KADE FERRIS", title = "CIRCUIT REBEL", speakerColor = new Color(0f, 0.9f, 1f), text = "Then fight me clean. Two blades, no armor to hide behind.", isPlayer = true },
                    new DialogueEntry { speaker = "FINN OSEI", title = "OLD CREW", speakerColor = new Color(0.55f, 0.85f, 0.4f), text = "Don't blink. I don't swing the way Rourke does.", isPlayer = false }
                };
            }
            else if (combined.Contains("PRIYA") || combined.Contains("BROADCAST"))
            {
                _dialogueLines = new DialogueEntry[]
                {
                    new DialogueEntry { speaker = "IRON PRIYA", title = "WARDEN'S CHAMPION", speakerColor = new Color(0.72f, 0.5f, 0.9f), text = "The Warden said you would arrive angry. Anger is a slow weapon.", isPlayer = false },
                    new DialogueEntry { speaker = "KADE FERRIS", title = "CIRCUIT REBEL", speakerColor = new Color(0f, 0.9f, 1f), text = "I'm not here to shout. I'm here to end the contract.", isPlayer = true },
                    new DialogueEntry { speaker = "IRON PRIYA", title = "WARDEN'S CHAMPION", speakerColor = new Color(0.72f, 0.5f, 0.9f), text = "Then show me you can wait, as well as strike.", isPlayer = false }
                };
            }
            else if (combined.Contains("SABLE") || combined.Contains("OVERSEER") || combined.Contains("FINAL") || combined.Contains("STAGE4"))
            {
                _dialogueLines = new DialogueEntry[]
                {
                    new DialogueEntry { speaker = "WARDEN SABLE", title = "THE OVERSEER", speakerColor = new Color(0.85f, 0.25f, 1f), text = "Impressive rebellion, Kade. But every rat in the Undercroft eventually realizes who built the maze.", isPlayer = false },
                    new DialogueEntry { speaker = "KADE FERRIS", title = "CIRCUIT REBEL", speakerColor = new Color(0f, 0.9f, 1f), text = "Your maze ends tonight, Sable. I'm tearing down the Iron Circuit with you.", isPlayer = true },
                    new DialogueEntry { speaker = "WARDEN SABLE", title = "THE OVERSEER", speakerColor = new Color(0.85f, 0.25f, 1f), text = "Such magnificent defiance. Let the execution begin—bleed for the crowd, Ferris!", isPlayer = false }
                };
            }
            else
            {
                // Default: Knuckle Rourke
                _dialogueLines = new DialogueEntry[]
                {
                    new DialogueEntry { speaker = "KNUCKLE ROURKE", title = "UNDERCROFT BRAWLER", speakerColor = new Color(1f, 0.42f, 0.12f), text = "Fresh meat from the scrap line? I've crushed heavier hydraulic scrap than you before breakfast, kid!", isPlayer = false },
                    new DialogueEntry { speaker = "KADE FERRIS", title = "CIRCUIT REBEL", speakerColor = new Color(0f, 0.9f, 1f), text = "Save the bravado, Rourke. Every piston in your arms telegraphs your punch a mile away.", isPlayer = true },
                    new DialogueEntry { speaker = "KNUCKLE ROURKE", title = "UNDERCROFT BRAWLER", speakerColor = new Color(1f, 0.42f, 0.12f), text = "HAH! Cocky mechanic! Let's see you dodge when my iron knuckle fractures your ribs!", isPlayer = false }
                };
            }
        }

        private void FindFighters()
        {
            if (playerCtrl == null)
            {
                var playerObj = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
                playerCtrl = playerObj != null ? playerObj.GetComponent<PlayerController>() : FindFirstObjectByType<PlayerController>();
            }
            if (playerCtrl != null)
            {
                if (playerHealth == null) playerHealth = playerCtrl.GetComponent<HealthSystem>();
                if (playerOverclock == null) playerOverclock = playerCtrl.GetComponent<OverclockMeter>();
            }

            if (enemyCtrl == null)
            {
                var enemyObj = GameObject.FindGameObjectWithTag("Enemy") ?? GameObject.Find("Enemy");
                enemyCtrl = enemyObj != null ? enemyObj.GetComponent<EnemyAIController>() : FindFirstObjectByType<EnemyAIController>();
            }
            if (enemyCtrl != null && enemyHealth == null)
            {
                enemyHealth = enemyCtrl.GetComponent<HealthSystem>();
            }
        }

        private void FreezeFighters(bool freeze)
        {
            if (playerCtrl != null) playerCtrl.isIntroFrozen = freeze;
            if (enemyCtrl != null) enemyCtrl.isIntroFrozen = freeze;
        }

        private void Update()
        {
            if (currentState == MatchState.Fighting && Input.GetKeyDown(KeyCode.Escape))
            {
                _paused = !_paused;
                Time.timeScale = _paused ? 0f : 1f;
            }
            if (_paused)
            {
                if (Input.GetKeyDown(KeyCode.M))
                {
                    _paused = false;
                    Time.timeScale = 1f;
                    SceneManager.LoadScene("MainMenu");
                }
                return;
            }

            // Health trail smoothing
            if (playerHealth != null)
            {
                float target = playerHealth.MaxHealth > 0 ? playerHealth.CurrentHealth / playerHealth.MaxHealth : 0f;
                _playerTrailFill = Mathf.Lerp(_playerTrailFill, target, Time.deltaTime * 3.5f);
            }
            if (enemyHealth != null)
            {
                float target = enemyHealth.MaxHealth > 0 ? enemyHealth.CurrentHealth / enemyHealth.MaxHealth : 0f;
                _enemyTrailFill = Mathf.Lerp(_enemyTrailFill, target, Time.deltaTime * 3.5f);
            }

            // State Machine
            switch (currentState)
            {
                case MatchState.StoryPrologue:
                    UpdateStoryPrologue();
                    break;
                case MatchState.Dialogue:
                    UpdateDialogue();
                    break;
                case MatchState.IntroAnnouncement:
                    UpdateIntroAnnouncement();
                    break;
                case MatchState.Fighting:
                    UpdateFighting();
                    break;
                case MatchState.RoundEnd:
                    UpdateRoundEnd();
                    break;
                case MatchState.StageWin:
                    UpdateStageWin();
                    break;
                case MatchState.GameOver:
                    UpdateGameOver();
                    break;
                case MatchState.GrandEnding:
                    UpdateGrandEnding();
                    break;
            }
        }

        private void UpdateStoryPrologue()
        {
            FreezeFighters(true);
            if (CheckPlayInput())
            {
                ProceduralAudio.PlayLightPunch();
                currentState = MatchState.Dialogue;
            }
        }

        private float _dialogueAutoTimer = 0f;

        private void UpdateDialogue()
        {
            FreezeFighters(true);

            _dialogueAutoTimer += Time.deltaTime;
            bool advance = CheckAdvanceInput() || CheckPlayInput() || _dialogueAutoTimer >= 5.5f;
            bool skip = CheckSkipInput();

            if (skip)
            {
                StartIntroAnnouncement();
                return;
            }

            if (advance)
            {
                _dialogueAutoTimer = 0f;
                _currentDialogueIndex++;
                ProceduralAudio.PlayLightPunch();
                if (_dialogueLines == null || _currentDialogueIndex >= _dialogueLines.Length)
                {
                    StartIntroAnnouncement();
                }
            }
        }

        private void StartIntroAnnouncement()
        {
            currentState = MatchState.IntroAnnouncement;
            _introTimer = 0f;
            _gongPlayed = false;
        }

        private void UpdateIntroAnnouncement()
        {
            FreezeFighters(true);
            _introTimer += Time.deltaTime;

            if (_introTimer >= 0.8f && !_gongPlayed)
            {
                _gongPlayed = true;
                ProceduralAudio.PlayGong();
            }

            if (_introTimer >= 1.8f)
            {
                currentState = MatchState.Fighting;
                FreezeFighters(false);
            }
        }

        private void UpdateFighting()
        {
            _matchTimer -= Time.deltaTime;
            if (_matchTimer < 0f) _matchTimer = 0f;

            bool playerDead = playerHealth != null && (playerHealth.IsDead || playerHealth.CurrentHealth <= 0);
            bool enemyDead = enemyHealth != null && (enemyHealth.IsDead || enemyHealth.CurrentHealth <= 0);
            bool timeOut = _matchTimer <= 0f;

            if (playerDead || enemyDead || timeOut)
            {
                FreezeFighters(true);
                ProceduralAudio.PlayGong();

                string oppName = (enemyCtrl != null && enemyCtrl.opponentData != null) ? enemyCtrl.opponentData.opponentName.ToUpper() : "OPPONENT";

                if (enemyDead && !playerDead)
                {
                    _playerRoundsWon++;
                    _roundAnnouncementTitle = "K. O.";
                    _roundAnnouncementSubtitle = $"ROUND {_currentRound} WON BY KADE FERRIS!";
                }
                else if (playerDead && !enemyDead)
                {
                    _enemyRoundsWon++;
                    _roundAnnouncementTitle = "K. O.";
                    _roundAnnouncementSubtitle = $"ROUND {_currentRound} WON BY {oppName}!";
                }
                else if (timeOut)
                {
                    float pHP = playerHealth != null ? playerHealth.CurrentHealth : 0f;
                    float eHP = enemyHealth != null ? enemyHealth.CurrentHealth : 0f;
                    if (pHP > eHP)
                    {
                        _playerRoundsWon++;
                        _roundAnnouncementTitle = "TIME OVER";
                        _roundAnnouncementSubtitle = $"ROUND {_currentRound} WON BY KADE FERRIS!";
                    }
                    else if (eHP > pHP)
                    {
                        _enemyRoundsWon++;
                        _roundAnnouncementTitle = "TIME OVER";
                        _roundAnnouncementSubtitle = $"ROUND {_currentRound} WON BY {oppName}!";
                    }
                    else
                    {
                        _playerRoundsWon++;
                        _enemyRoundsWon++;
                        _roundAnnouncementTitle = "DRAW";
                        _roundAnnouncementSubtitle = "DOUBLE KNOCKOUT!";
                    }
                }
                else
                {
                    _playerRoundsWon++;
                    _enemyRoundsWon++;
                    _roundAnnouncementTitle = "DOUBLE K.O.";
                    _roundAnnouncementSubtitle = "BOTH FIGHTERS DOWN!";
                }

                // Check decisive match win (First to 2 rounds)
                if (_playerRoundsWon >= 2 && _playerRoundsWon > _enemyRoundsWon)
                {
                    if (_currentStage >= 3)
                    {
                        currentState = MatchState.GrandEnding;
                        if (!_resultRecorded)
                        {
                            IronCircuit.Save.CampaignSave.RecordVictory(_currentStage);
                            _resultRecorded = true;
                        }
                        ProceduralAudio.PlayGong();
                    }
                    else
                    {
                        currentState = MatchState.StageWin;
                        if (!_resultRecorded)
                        {
                            IronCircuit.Save.CampaignSave.RecordVictory(_currentStage);
                            _resultRecorded = true;
                        }
                        ProceduralAudio.PlayLightPunch();
                    }
                }
                else if (_enemyRoundsWon >= 2 && _enemyRoundsWon > _playerRoundsWon)
                {
                    _winnerText = $"{oppName} WINS!";
                    currentState = MatchState.GameOver;
                    if (!_resultRecorded)
                    {
                        IronCircuit.Save.CampaignSave.RecordDefeat();
                        _resultRecorded = true;
                    }
                }
                else
                {
                    // Transition to RoundEnd interval
                    currentState = MatchState.RoundEnd;
                    _roundEndTimer = 0f;
                }
            }
        }

        private void UpdateRoundEnd()
        {
            FreezeFighters(true);
            _roundEndTimer += Time.deltaTime;

            if (_roundEndTimer >= 2.3f)
            {
                _currentRound++;
                _matchTimer = 99f;
                ResetFightersForNextRound();
                StartIntroAnnouncement();
            }
        }

        private void ResetFightersForNextRound()
        {
            float groundY = -1.35f;
            if (playerCtrl != null) playerCtrl.ResetForNextRound(new Vector3(-3.2f, groundY, 0f));
            if (enemyCtrl != null) enemyCtrl.ResetForNextRound(new Vector3(3.2f, groundY, 0f));

            _playerTrailFill = 1f;
            _enemyTrailFill = 1f;
        }

        private void UpdateStageWin()
        {
            FreezeFighters(true);
            if (CheckAdvanceInput() || CheckPlayInput())
            {
                AdvanceToNextStage();
            }
        }

        private void AdvanceToNextStage()
        {
            ProceduralAudio.PlayLightPunch();
            switch (_currentStage)
            {
                case 0: SceneManager.LoadScene("Arena_Catwalks"); break;
                case 1: SceneManager.LoadScene("Arena_FurnaceDeck"); break;
                case 2: SceneManager.LoadScene("Arena_OverseersRing"); break;
                default:
                    Time.timeScale = 1f;
                    SceneManager.LoadScene("MainMenu");
                    break;
            }
        }

        private void UpdateGameOver()
        {
            FreezeFighters(true);
            if (CheckAdvanceInput() || CheckRestartInput() || CheckPlayInput())
            {
                RestartMatch();
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                Time.timeScale = 1f;
                _prologueSeenThisSession = false;
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void UpdateGrandEnding()
        {
            FreezeFighters(true);
            if (CheckRestartInput() || CheckPlayInput() || CheckSkipInput())
            {
                Time.timeScale = 1f;
                _prologueSeenThisSession = false;
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void DrawPauseMenu(float sw, float sh)
        {
            DrawRect(new Rect(0, 0, sw, sh), new Color(0.02f, 0.03f, 0.04f, 0.72f));
            float w = 420f;
            float h = 220f;
            float x = (sw - w) * 0.5f;
            float y = (sh - h) * 0.5f;
            DrawRect(new Rect(x, y, w, h), new Color(0.08f, 0.09f, 0.1f, 0.96f));
            GUI.Label(new Rect(x, y + 28f, w, 36f), "PAUSED", _storyTitleStyle);
            GUI.Label(new Rect(x + 24f, y + 90f, w - 48f, 70f), "Esc  resume\nM  main menu", _hudSmallStyle);
        }

        private void RestartMatch()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public bool CheckPlayInput()
        {
            try
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.pKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) return true;
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            }
            catch { }

            try
            {
                return Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            }
            catch { }
            return false;
        }

        private bool CheckAdvanceInput()
        {
            try
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) return true;
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            }
            catch { }

            try
            {
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            }
            catch { }
            return false;
        }

        private bool CheckSkipInput()
        {
            try
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            }
            catch { }

            try
            {
                return Input.GetKeyDown(KeyCode.Escape);
            }
            catch { }
            return false;
        }

        private bool CheckRestartInput()
        {
            try
            {
                var kb = Keyboard.current;
                if (kb != null && kb.rKey.wasPressedThisFrame) return true;
            }
            catch { }

            try
            {
                return Input.GetKeyDown(KeyCode.R);
            }
            catch { }
            return false;
        }

        // ==============================================================
        // ONGUI RENDER PIPELINE
        // ==============================================================

        private void InitStyles()
        {
            if (_speakerStyle != null) return;

            _speakerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };

            _dialogueTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                richText = true,
                clipping = TextClipping.Clip
            };

            _promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                richText = true
            };

            _hugeAnnounceStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 56,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            _nameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _nameStyle.normal.textColor = Color.white;

            _timerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _timerStyle.normal.textColor = new Color(1f, 0.9f, 0.3f);

            _hudSmallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _hudSmallStyle.normal.textColor = new Color(0.85f, 0.95f, 1f, 0.9f);

            _storyTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _storyTitleStyle.normal.textColor = new Color(0f, 0.95f, 1f);

            _storyBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                richText = true,
                clipping = TextClipping.Clip
            };
            _storyBodyStyle.normal.textColor = new Color(0.92f, 0.95f, 0.98f);

            _endingTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 38,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _endingTitleStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);

            _comboBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _comboBadgeStyle.normal.textColor = new Color(1f, 0.85f, 0.1f);

            _comboSubtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _comboSubtitleStyle.normal.textColor = new Color(0.2f, 0.95f, 1f);

            _shoutSpeakerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };

            _shoutQuoteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _shoutQuoteStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            InitStyles();

            float sw = Screen.width;
            float sh = Screen.height;

            if (currentState == MatchState.StoryPrologue)
            {
                DrawStoryPrologue(sw, sh);
                return;
            }

            DrawHealthBars(sw, sh);
            // Small subtle combo counter widget
            DrawComboCounter(sw, sh);

            if (currentState == MatchState.Dialogue)
            {
                DrawDialogueBox(sw, sh);
            }
            else if (currentState == MatchState.IntroAnnouncement)
            {
                DrawIntroAnnouncement(sw, sh);
            }
            else if (currentState == MatchState.Fighting)
            {
                DrawControlsHUD(sw, sh);
                if (_paused) DrawPauseMenu(sw, sh);
            }
            else if (currentState == MatchState.RoundEnd)
            {
                DrawRoundEndScreen(sw, sh);
                DrawControlsHUD(sw, sh);
            }
            else if (currentState == MatchState.StageWin)
            {
                DrawStageWinScreen(sw, sh);
            }
            else if (currentState == MatchState.GrandEnding)
            {
                DrawGrandEndingScreen(sw, sh);
            }
            else if (currentState == MatchState.GameOver)
            {
                DrawGameOverScreen(sw, sh);
            }
        }

        private void DrawHealthBars(float sw, float sh)
        {
            float barW = sw * 0.38f;
            float barH = 22f;
            float topY = 24f;

            // 1. Player Health Bar (Left)
            float pFill = playerHealth != null && playerHealth.MaxHealth > 0 ? playerHealth.CurrentHealth / playerHealth.MaxHealth : 1f;
            Rect pBgRect = new Rect(24, topY, barW, barH);
            DrawRect(new Rect(pBgRect.x - 2, pBgRect.y - 2, pBgRect.width + 4, pBgRect.height + 4), new Color(0.0f, 0.85f, 1f, 0.6f));
            DrawRect(pBgRect, new Color(0.08f, 0.08f, 0.12f, 0.95f));
            DrawRect(new Rect(pBgRect.x, pBgRect.y, barW * _playerTrailFill, barH), new Color(1f, 0.6f, 0.1f, 0.9f));
            DrawRect(new Rect(pBgRect.x, pBgRect.y, barW * pFill, barH), new Color(0.0f, 0.85f, 1f, 1f));
            GUI.Label(new Rect(26, topY - 22, 250, 20), "<b>KADE FERRIS</b>  " + Mathf.CeilToInt(playerHealth != null ? playerHealth.CurrentHealth : 100) + " HP", _nameStyle);

            // Overclock meter
            float ocFill = playerOverclock != null ? playerOverclock.MeterPercent : 0f;
            Rect ocRect = new Rect(24, topY + barH + 6, barW * 0.68f, 10f);
            DrawRect(new Rect(ocRect.x - 1, ocRect.y - 1, ocRect.width + 2, ocRect.height + 2), new Color(0.3f, 0.3f, 0.4f, 0.8f));
            DrawRect(ocRect, new Color(0.05f, 0.05f, 0.08f, 0.9f));
            Color ocColor = (playerOverclock != null && playerOverclock.IsOverclocked) ? new Color(1f, 0.85f, 0.1f) : new Color(0.1f, 0.9f, 0.5f);
            DrawRect(new Rect(ocRect.x, ocRect.y, ocRect.width * ocFill, ocRect.height), ocColor);
            string ocText = (playerOverclock != null && playerOverclock.IsOverclocked) ? "BURST ACTIVE!" : (ocFill >= 0.5f ? "OVERCLOCK READY [W/U]" : "OVERCLOCK");
            GUI.Label(new Rect(ocRect.x + 4, ocRect.y - 2, 200, 14), ocText, _hudSmallStyle);

            // Player Round Victory Pips (Best 2-of-3)
            for (int i = 0; i < 2; i++)
            {
                float pipX = 24 + barW - 36 + (i * 18);
                float pipY = topY + barH + 6;
                bool won = _playerRoundsWon > i;
                Color pipBorder = won ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(0.0f, 0.85f, 1f, 0.4f);
                Color pipBg = won ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(0.08f, 0.10f, 0.15f, 0.9f);
                DrawRect(new Rect(pipX - 1, pipY - 1, 15, 11), pipBorder);
                DrawRect(new Rect(pipX, pipY, 13, 9), pipBg);
            }

            // 2. Enemy Health Bar (Right)
            float eFill = enemyHealth != null && enemyHealth.MaxHealth > 0 ? enemyHealth.CurrentHealth / enemyHealth.MaxHealth : 1f;
            float eX = sw - barW - 24;
            Rect eBgRect = new Rect(eX, topY, barW, barH);
            DrawRect(new Rect(eBgRect.x - 2, eBgRect.y - 2, eBgRect.width + 4, eBgRect.height + 4), new Color(1f, 0.3f, 0.2f, 0.6f));
            DrawRect(eBgRect, new Color(0.08f, 0.08f, 0.12f, 0.95f));
            float eTrailW = barW * _enemyTrailFill;
            DrawRect(new Rect(eBgRect.x + (barW - eTrailW), eBgRect.y, eTrailW, barH), new Color(1f, 0.7f, 0.2f, 0.9f));
            float eActiveW = barW * eFill;
            DrawRect(new Rect(eBgRect.x + (barW - eActiveW), eBgRect.y, eActiveW, barH), new Color(0.95f, 0.2f, 0.2f, 1f));
            string enemyDisplayName = (enemyCtrl != null && enemyCtrl.opponentData != null) ? enemyCtrl.opponentData.opponentName.ToUpper() : "OPPONENT";
            GUI.Label(new Rect(eX + barW - 320, topY - 22, 320, 20), Mathf.CeilToInt(enemyHealth != null ? enemyHealth.CurrentHealth : 120) + $" HP  <b>{enemyDisplayName}</b>", new GUIStyle(_nameStyle) { alignment = TextAnchor.MiddleRight });

            // Enemy Round Victory Pips (Best 2-of-3)
            for (int i = 0; i < 2; i++)
            {
                float pipX = eX + 6 + (i * 18);
                float pipY = topY + barH + 6;
                bool won = _enemyRoundsWon > i;
                Color pipBorder = won ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(1f, 0.3f, 0.2f, 0.4f);
                Color pipBg = won ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(0.15f, 0.08f, 0.08f, 0.9f);
                DrawRect(new Rect(pipX - 1, pipY - 1, 15, 11), pipBorder);
                DrawRect(new Rect(pipX, pipY, 13, 9), pipBg);
            }

            // 3. Center Timer & Round
            Rect centerRect = new Rect(sw * 0.5f - 50, topY - 10, 100, 45);
            DrawRect(new Rect(centerRect.x - 2, centerRect.y - 2, centerRect.width + 4, centerRect.height + 4), new Color(0.8f, 0.65f, 0.1f, 0.5f));
            DrawRect(centerRect, new Color(0.04f, 0.04f, 0.06f, 0.95f));
            GUI.Label(centerRect, Mathf.CeilToInt(_matchTimer).ToString("00"), _timerStyle);

            string roundBadge = (_playerRoundsWon == 1 && _enemyRoundsWon == 1) ? "FINAL ROUND" : $"ROUND {_currentRound}";
            GUIStyle roundBadgeStyle = new GUIStyle(_hudSmallStyle) { alignment = TextAnchor.MiddleCenter };
            roundBadgeStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(sw * 0.5f - 70, topY + 38, 140, 16), roundBadge, roundBadgeStyle);
        }

        private void DrawDialogueBox(float sw, float sh)
        {
            if (_dialogueLines == null || _currentDialogueIndex >= _dialogueLines.Length) return;

            DialogueEntry entry = _dialogueLines[_currentDialogueIndex];

            float boxW = Mathf.Clamp(sw * 0.88f, 720f, 1080f);
            float boxH = 168f;
            float boxX = (sw - boxW) * 0.5f;
            float boxY = sh - boxH - 22f;

            // 1. Sleek Cyber Glass Outer Glow Border (2px)
            DrawRect(new Rect(boxX - 2, boxY - 2, boxW + 4, boxH + 4), entry.speakerColor * 0.9f);

            // 2. High-Contrast Deep Obsidian Glass Background
            DrawRect(new Rect(boxX, boxY, boxW, boxH), new Color(0.02f, 0.03f, 0.06f, 0.96f));

            // 3. Top Cyber Accent Line
            DrawRect(new Rect(boxX, boxY, boxW, 3f), entry.speakerColor);

            // 4. Subtle translucent header band
            DrawRect(new Rect(boxX, boxY + 3, boxW, 26f), new Color(1f, 1f, 1f, 0.03f));

            // 5. Port Size
            float portSize = 104f;

            // 6. Left Portrait: Kade Ferris
            float kadeX = boxX + 18f;
            float kadeY = boxY + 30f;
            Color kadeBorderColor = entry.isPlayer ? new Color(0f, 0.9f, 1f, 1f) : new Color(0.25f, 0.35f, 0.45f, 0.4f);
            DrawRect(new Rect(kadeX - 2, kadeY - 2, portSize + 4, portSize + 4), kadeBorderColor);
            DrawRect(new Rect(kadeX, kadeY, portSize, portSize), new Color(0.05f, 0.07f, 0.10f, 1f));

            Sprite kadeSprite = playerCtrl != null ? playerCtrl.GetComponent<SpriteRenderer>()?.sprite : null;
            if (kadeSprite != null && kadeSprite.texture != null)
            {
                GUI.color = entry.isPlayer ? Color.white : new Color(0.45f, 0.52f, 0.62f, 0.60f);
                Rect uv = new Rect(0.18f, 0.50f, 0.64f, 0.48f);
                GUI.DrawTextureWithTexCoords(new Rect(kadeX, kadeY, portSize, portSize), kadeSprite.texture, uv);
                GUI.color = Color.white;
            }

            // 7. Right Portrait: Opponent
            float oppX = boxX + boxW - portSize - 18f;
            float oppY = boxY + 30f;
            Color oppBorderColor = !entry.isPlayer ? entry.speakerColor : new Color(0.25f, 0.35f, 0.45f, 0.4f);
            DrawRect(new Rect(oppX - 2, oppY - 2, portSize + 4, portSize + 4), oppBorderColor);
            DrawRect(new Rect(oppX, oppY, portSize, portSize), new Color(0.05f, 0.07f, 0.10f, 1f));

            Sprite oppSprite = enemyCtrl != null ? enemyCtrl.GetComponent<SpriteRenderer>()?.sprite : null;
            if (oppSprite != null && oppSprite.texture != null)
            {
                GUI.color = !entry.isPlayer ? Color.white : new Color(0.45f, 0.52f, 0.62f, 0.60f);
                Rect uv = new Rect(0.18f, 0.50f, 0.64f, 0.48f);
                GUI.DrawTextureWithTexCoords(new Rect(oppX, oppY, portSize, portSize), oppSprite.texture, uv);
                GUI.color = Color.white;
            }

            // 8. Cyber Speaker Title Badge
            float badgeW = 340f;
            float badgeH = 26f;
            float badgeX = entry.isPlayer ? (boxX + 18f) : (boxX + boxW - badgeW - 18f);
            float badgeY = boxY - 13f;

            DrawRect(new Rect(badgeX - 1, badgeY - 1, badgeW + 2, badgeH + 2), entry.speakerColor);
            DrawRect(new Rect(badgeX, badgeY, badgeW, badgeH), new Color(0.04f, 0.06f, 0.11f, 1f));

            string icon = entry.isPlayer ? "⚡ " : "⚔️ ";
            _speakerStyle.normal.textColor = entry.speakerColor;
            GUI.Label(new Rect(badgeX + 12, badgeY + 2, badgeW - 24, badgeH), $"{icon}<b>{entry.speaker}</b> <color=#94A3B8>| {entry.title}</color>", _speakerStyle);

            // 9. Dialogue Line Text Area (Generous padding, perfectly centered between the 2 portraits)
            float textX = boxX + portSize + 36f;
            float textW = boxW - (portSize * 2f) - 72f;
            float textY = boxY + 28f;
            float textH = 92f;

            // Single crisp render: NO duplicate offset calls to prevent word-wrap collision!
            _dialogueTextStyle.normal.textColor = new Color(0.96f, 0.98f, 1f, 1f);
            GUI.Label(new Rect(textX, textY, textW, textH), entry.text, _dialogueTextStyle);

            // 10. Horizontal separator line above footer
            DrawRect(new Rect(textX, boxY + boxH - 32f, textW, 1f), new Color(0.2f, 0.3f, 0.45f, 0.4f));

            // 11. Dialogue Counter & Footer Prompts
            string counterText = $"<color=#00E5FF><b>[{_currentDialogueIndex + 1}/{_dialogueLines.Length}]</b></color>";
            GUI.Label(new Rect(textX, boxY + boxH - 26f, 120, 20), counterText, _hudSmallStyle);

            _promptStyle.normal.textColor = new Color(1f, 0.84f, 0.32f, 0.95f);
            GUI.Label(new Rect(boxX + boxW - 380, boxY + boxH - 26, 360, 20), "<b>[SPACE / ENTER] ADVANCE ▸</b>   |   [ESC] SKIP", _promptStyle);
        }

        private void DrawIntroAnnouncement(float sw, float sh)
        {
            Rect center = new Rect(0, sh * 0.38f, sw, 90f);
            string roundTitle = (_playerRoundsWon == 1 && _enemyRoundsWon == 1) ? "FINAL ROUND" : $"ROUND {_currentRound}";

            if (_introTimer < 0.9f)
            {
                _hugeAnnounceStyle.normal.textColor = Color.black;
                GUI.Label(new Rect(center.x + 3, center.y + 3, center.width, center.height), roundTitle, _hugeAnnounceStyle);
                _hugeAnnounceStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
                GUI.Label(center, roundTitle, _hugeAnnounceStyle);
            }
            else
            {
                _hugeAnnounceStyle.normal.textColor = Color.black;
                GUI.Label(new Rect(center.x + 3, center.y + 3, center.width, center.height), "F I G H T !", _hugeAnnounceStyle);
                _hugeAnnounceStyle.normal.textColor = new Color(0f, 0.95f, 1f);
                GUI.Label(center, "F I G H T !", _hugeAnnounceStyle);
            }
        }

        private void DrawRoundEndScreen(float sw, float sh)
        {
            Rect center = new Rect(0, sh * 0.32f, sw, 80f);
            _hugeAnnounceStyle.normal.textColor = Color.black;
            GUI.Label(new Rect(center.x + 3, center.y + 3, center.width, center.height), _roundAnnouncementTitle, _hugeAnnounceStyle);
            _hugeAnnounceStyle.normal.textColor = new Color(1f, 0.25f, 0.2f);
            GUI.Label(center, _roundAnnouncementTitle, _hugeAnnounceStyle);

            Rect subRect = new Rect(0, sh * 0.44f, sw, 35f);
            GUIStyle subStyle = new GUIStyle(_nameStyle)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter
            };
            subStyle.normal.textColor = new Color(1f, 0.9f, 0.3f);
            GUI.Label(subRect, _roundAnnouncementSubtitle, subStyle);

            Rect scoreRect = new Rect(0, sh * 0.52f, sw, 30f);
            GUIStyle scoreStyle = new GUIStyle(_hudSmallStyle)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleCenter
            };
            scoreStyle.normal.textColor = new Color(0.85f, 0.95f, 1f);
            string opp = (enemyCtrl != null && enemyCtrl.opponentData != null) ? enemyCtrl.opponentData.opponentName.ToUpper() : "OPPONENT";
            GUI.Label(scoreRect, $"ROUND SCORE:  KADE [{_playerRoundsWon}]  —  [{_enemyRoundsWon}] {opp}", scoreStyle);

            Rect nextRect = new Rect(0, sh * 0.58f, sw, 25f);
            GUIStyle nextStyle = new GUIStyle(_hudSmallStyle)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };
            nextStyle.normal.textColor = new Color(0f, 0.85f, 1f, 0.9f);
            GUI.Label(nextRect, "GET READY FOR NEXT ROUND...", nextStyle);
        }

        private void DrawControlsHUD(float sw, float sh)
        {
            float w = Mathf.Clamp(sw * 0.94f, 780f, 1180f);
            float h = 30f;
            float x = (sw - w) * 0.5f;
            float y = sh - h - 12f;

            Rect bannerRect = new Rect(x, y, w, h);
            DrawRect(new Rect(x - 1, y - 1, w + 2, h + 2), new Color(0.0f, 0.85f, 1f, 0.6f));
            DrawRect(bannerRect, new Color(0.02f, 0.03f, 0.07f, 0.94f));

            if (Event.current.type == EventType.MouseDown && bannerRect.Contains(Event.current.mousePosition))
            {
                PlayerController.ToggleControlScheme();
                Event.current.Use();
            }

            bool isWASDCombat = (PlayerController.ActiveScheme == PlayerController.ControlScheme.ArrowsMove_WASDCombat);

            string schemeTag = isWASDCombat 
                ? "<color=#00E5FF><b>CONTROLS:</b></color> <color=#FFD700>[ARROWS] Move/Jump</color> | <color=#94A3B8>[Down] Guard</color> | <color=#00F5D4>[A] Punch</color> | <color=#FFCC00>[S] Kick</color> | <color=#FF9500>[D] Katana</color> | <color=#00F5D4>[J/K/L] Mirror</color>"
                : "<color=#00E5FF><b>CONTROLS:</b></color> <color=#FFD700>[A/D] Move</color> | <color=#FFD700>[W/Space] Jump</color> | <color=#94A3B8>[S] Guard</color> | <color=#00F5D4>[J/LMB] Punch</color> | <color=#FFCC00>[K] Kick</color> | <color=#FF9500>[L/RMB] Katana</color>";

            GUIStyle hudStyle = new GUIStyle(_hudSmallStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13
            };
            GUI.Label(bannerRect, schemeTag, hudStyle);
        }

        private void DrawStoryPrologue(float sw, float sh)
        {
            // Fullscreen dark backdrop with subtle cyber atmosphere
            DrawRect(new Rect(0, 0, sw, sh), new Color(0.01f, 0.02f, 0.05f, 0.99f));

            float boxW = Mathf.Clamp(sw * 0.94f, 850f, 1300f);
            float boxH = Mathf.Clamp(sh * 0.90f, 540f, 720f);
            float boxX = (sw - boxW) * 0.5f;
            float boxY = (sh - boxH) * 0.5f;

            // Outer cyan glow & cyber frame
            DrawRect(new Rect(boxX - 2, boxY - 2, boxW + 4, boxH + 4), new Color(0f, 0.9f, 1f, 0.85f));
            DrawRect(new Rect(boxX, boxY, boxW, boxH), new Color(0.03f, 0.05f, 0.09f, 0.98f));

            // Integrated Header Bar (Full width, no clipped external badges!)
            float headerH = 68f;
            DrawRect(new Rect(boxX, boxY, boxW, headerH), new Color(0.05f, 0.08f, 0.15f, 1f));
            DrawRect(new Rect(boxX, boxY + headerH - 2f, boxW, 2f), new Color(0f, 0.9f, 1f, 0.9f));

            GUIStyle mainTitleStyle = new GUIStyle(_storyTitleStyle)
            {
                fontSize = 32,
                alignment = TextAnchor.MiddleCenter
            };
            mainTitleStyle.normal.textColor = new Color(0f, 0.95f, 1f);
            GUI.Label(new Rect(boxX, boxY + 8, boxW, 34), "⚡ <b>THE IRON CIRCUIT</b> ⚡", mainTitleStyle);

            GUIStyle subTitleStyle = new GUIStyle(_storyTitleStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            };
            subTitleStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(boxX, boxY + 42, boxW, 22), "— STORY PROLOGUE // MERIDIAN SPIRE & THE UNDERCROFT —", subTitleStyle);

            // Two-column spacious layout
            float colW = (boxW - 90f) * 0.5f;
            float col1X = boxX + 35f;
            float col2X = col1X + colW + 20f;
            float contentY = boxY + headerH + 20f;
            float contentH = boxH - headerH - 85f;

            // Column 1 Card: Setting & Sabotage
            DrawRect(new Rect(col1X - 2, contentY - 2, colW + 4, contentH + 4), new Color(0f, 0.5f, 0.7f, 0.35f));
            DrawRect(new Rect(col1X, contentY, colW, contentH), new Color(0.02f, 0.04f, 0.08f, 0.95f));

            string col1Text = 
                "<size=17><b><color=#00E5FF>📍 THE SETTING: THE UNDERCROFT</color></b></size>\n\n" +
                "Deep beneath the gleaming towers of Meridian Spire lies the toxic Undercroft. Wealth and clean power flow straight upward to the corporate oligarchy, while radioactive exhaust, unpayable debt contracts, and brutal forced labor flow down onto the working class.\n\n\n" +
                "<size=17><b><color=#FF9500>⚠️ THE SABOTAGE & THE FRAME-UP</color></b></size>\n\n" +
                "Kade Ferris, an elite conduit technician, caught syndicate enforcers deliberately sabotaging Reactor 7 to trigger artificial energy price gouging.\n\n" +
                "When Kade refused a bribe to forge the safety inspection logs, the syndicate triggered a localized explosion—killing his crew and pinning the catastrophe squarely on him.";

            GUI.Label(new Rect(col1X + 20, contentY + 16, colW - 40, contentH - 32), col1Text, _storyBodyStyle);

            // Column 2 Card: Stakes & Mission Objective
            DrawRect(new Rect(col2X - 2, contentY - 2, colW + 4, contentH + 4), new Color(0.8f, 0.4f, 0.1f, 0.35f));
            DrawRect(new Rect(col2X, contentY, colW, contentH), new Color(0.02f, 0.04f, 0.08f, 0.95f));

            string col2Text = 
                "<size=17><b><color=#FF3B30>⛓️ THE STAKES & THE CONTRACT</color></b></size>\n\n" +
                "To save his younger sister from indenture and clear a counterfeit 10-million credit judgment, Kade has only one chance: enter the brutal, unregulated cage gauntlet known as <b>THE IRON CIRCUIT</b>.\n\n\n" +
                "<size=17><b><color=#00F5D4>⚔️ YOUR MISSION OBJECTIVE</color></b></size>\n\n" +
                "Battle through the Circuit's six fighters:\n" +
                "  • <b>Knuckle Rourke</b> — heavy, slow, readable\n" +
                "  • <b>Vira Calder</b> — fast, keeps her distance\n" +
                "  • <b>Otto Brandt</b> — grappler, long reach\n" +
                "  • <b>Finn Osei</b> — dual blades, short combos\n" +
                "  • <b>Iron Priya</b> — patient, punishes whiffs\n" +
                "  • <b>Warden Sable</b> — the final read\n\n" +
                "Expose the truth to the city, shatter the debt syndicate, and <b>WIN BACK YOUR FREEDOM!</b>";

            GUI.Label(new Rect(col2X + 20, contentY + 16, colW - 40, contentH - 32), col2Text, _storyBodyStyle);

            // Bottom Full-Width Action Prompt Bar
            float barY = boxY + boxH - 52f;
            float barH = 42f;
            DrawRect(new Rect(boxX + 20, barY, boxW - 40, barH), new Color(0.08f, 0.12f, 0.22f, 0.98f));
            DrawRect(new Rect(boxX + 20, barY, boxW - 40, 2), new Color(1f, 0.85f, 0.25f, 0.8f));

            GUIStyle promptCenter = new GUIStyle(_promptStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18
            };
            promptCenter.normal.textColor = new Color(1f, 0.90f, 0.3f);
            GUI.Label(new Rect(boxX + 20, barY, boxW - 40, barH), "► <b>PRESS [ P ] OR [ ENTER / SPACE ] TO ENTER THE GAUNTLET</b> ◄", promptCenter);
        }

        private void DrawStageWinScreen(float sw, float sh)
        {
            DrawRect(new Rect(0, 0, sw, sh), new Color(0f, 0f, 0f, 0.88f));

            float boxW = Mathf.Clamp(sw * 0.84f, 720f, 960f);
            float boxH = 340f;
            float boxX = (sw - boxW) * 0.5f;
            float boxY = (sh - boxH) * 0.5f;

            // Border & glass
            DrawRect(new Rect(boxX - 2, boxY - 2, boxW + 4, boxH + 4), new Color(0f, 0.95f, 0.65f, 0.9f));
            DrawRect(new Rect(boxX, boxY, boxW, boxH), new Color(0.02f, 0.04f, 0.07f, 0.98f));

            // Stage Title
            string stageTitle = $"STAGE {_currentStage + 1} CLEARED!";
            GUI.Label(new Rect(boxX, boxY + 16, boxW, 38), stageTitle, _storyTitleStyle);

            string opp = (enemyCtrl != null && enemyCtrl.opponentData != null) ? enemyCtrl.opponentData.opponentName.ToUpper() : "CHAMPION";
            GUIStyle subStyle = new GUIStyle(_storyTitleStyle) { fontSize = 18 };
            subStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
            GUI.Label(new Rect(boxX, boxY + 56, boxW, 24), $"— {opp} HAS BEEN DEFEATED —", subStyle);

            DrawRect(new Rect(boxX + 30, boxY + 86, boxW - 60, 1), new Color(0.2f, 0.35f, 0.45f, 0.6f));

            // Narrative Transition Text
            string nextNarrative = "";
            string nextOpponentPrompt = "";

            if (_currentStage == 0)
            {
                nextNarrative = 
                    "Knuckle Rourke collapses onto the iron scrap. The undercroft crowd erupts in astonishment!\n\n" +
                    "Dez steps forward from the shadow of the cranes:\n" +
                    "<i>'Not bad for a mechanic, Ferris. But Warden Sable has already dispatched <b>Vira Calder</b> to intercept you on the Sky Catwalks. She attacks with razor-swift gale butterflies and moves like lightning. Watch your step!'</i>";
                nextOpponentPrompt = "STAGE 2: VIRA CALDER (THE CATWALKS)";
            }
            else if (_currentStage == 1)
            {
                nextNarrative = 
                    "Calder's cyber boosters overheat and sputter into white smoke as she yields the catwalk!\n\n" +
                    "<i>'You're faster than you look, runner,' Calder pants. 'But nobody survives the Furnace Deck. <b>Otto Brandt's</b> hydraulic crushers and molten bombs will grind your blade and bones into slag.'</i>\n\n" +
                    "Kade kicks open the reinforced blast doors into the burning core.";
                nextOpponentPrompt = "STAGE 3: OTTO BRANDT (FURNACE DECK)";
            }
            else if (_currentStage == 2)
            {
                nextNarrative =
                    "Brandt's frame hits the deck and the steam vents blow open a service stair.\n\n" +
                    "Dez catches Kade at the landing. <i>'Finn Osei is in the old workshop. He signed the report, but he swings like someone who wants to lose. Don't give him an easy read.'</i>";
                nextOpponentPrompt = "STAGE 4: FINN OSEI (OLD WORKSHOP)";
            }
            else if (_currentStage == 3)
            {
                nextNarrative =
                    "Osei drops both blades and steps back. <i>'Priya is next. She waits. If you mash, she will take the round.'</i>\n\n" +
                    "The broadcast pit's lights come up one row at a time.";
                nextOpponentPrompt = "STAGE 5: IRON PRIYA (BROADCAST PIT)";
            }
            else if (_currentStage == 4)
            {
                nextNarrative =
                    "Priya lowers her guard and nods once. The private lift to the Overseer's ring unlocks.\n\n" +
                    "<b>Warden Sable</b> is the last contract between Kade and the city.";
                nextOpponentPrompt = "FINAL STAGE: WARDEN SABLE";
            }

            GUI.Label(new Rect(boxX + 36, boxY + 98, boxW - 72, 140), nextNarrative, _storyBodyStyle);

            // Action Button
            DrawRect(new Rect(boxX + 24, boxY + boxH - 52, boxW - 48, 38), new Color(0.06f, 0.12f, 0.16f, 0.95f));
            DrawRect(new Rect(boxX + 24, boxY + boxH - 52, boxW - 48, 1), new Color(0f, 0.95f, 0.65f, 0.6f));

            GUIStyle nextBtnStyle = new GUIStyle(_promptStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16
            };
            nextBtnStyle.normal.textColor = new Color(0f, 0.95f, 0.85f);
            GUI.Label(new Rect(boxX + 24, boxY + boxH - 52, boxW - 48, 38), $"► <b>PRESS [ SPACE ] OR [ P ] TO ADVANCE TO {nextOpponentPrompt}</b> ◄", nextBtnStyle);
        }

        private void DrawGrandEndingScreen(float sw, float sh)
        {
            DrawRect(new Rect(0, 0, sw, sh), new Color(0.01f, 0.02f, 0.04f, 0.98f));

            float boxW = Mathf.Clamp(sw * 0.88f, 760f, 1040f);
            float boxH = Mathf.Clamp(sh * 0.84f, 500f, 620f);
            float boxX = (sw - boxW) * 0.5f;
            float boxY = (sh - boxH) * 0.5f;

            // Radiant gold & cyan border
            DrawRect(new Rect(boxX - 3, boxY - 3, boxW + 6, boxH + 6), new Color(1f, 0.84f, 0.2f, 0.9f));
            DrawRect(new Rect(boxX, boxY, boxW, boxH), new Color(0.02f, 0.04f, 0.07f, 0.98f));

            // Top Gold Cyber Line
            DrawRect(new Rect(boxX, boxY, boxW, 4f), new Color(1f, 0.85f, 0.2f));

            // Header Title
            GUI.Label(new Rect(boxX, boxY + 20, boxW, 44), "★ <b>KADE FERRIS IS FREE!</b> ★", _endingTitleStyle);

            GUIStyle subEnd = new GUIStyle(_endingTitleStyle) { fontSize = 20 };
            subEnd.normal.textColor = new Color(0f, 0.95f, 0.85f);
            GUI.Label(new Rect(boxX, boxY + 64, boxW, 26), "THE IRON CIRCUIT HAS BEEN OVERTHROWN", subEnd);

            DrawRect(new Rect(boxX + 40, boxY + 98, boxW - 80, 1), new Color(0.3f, 0.45f, 0.6f, 0.6f));

            // Grand Ending Narrative Script
            string endingNarrative = 
                "<b><color=#FFD700>THE FALL OF WARDEN SABLE:</color></b>\n" +
                "Warden Sable falls to her knees on the polished marble floor of the Overseer's Spire. Her cyber-link is overridden by Kade's maintenance terminal, broadcasting the decrypted reactor logs and forged contracts across every giant billboard in Meridian Spire!\n\n" +
                "<b><color=#00E5FF>JUSTICE ACROSS THE UNDERCROFT:</color></b>\n" +
                "The corporate monopoly is broken. City authorities arrive as Sable is taken into custody. Every fraudulent debt contract in the Undercroft is officially declared <b>NULL AND VOID</b>, liberating hundreds of trapped workers!\n\n" +
                "<b><color=#00F5D4>FREEDOM UNDER THE MORNING SUN:</color></b>\n" +
                "Kade Ferris steps out through the shattered blast gates of the Spire into the warm morning sunlight and fresh mountain breeze of the upper city. His younger sister runs through the crowd and throws her arms around him, smiling with tears in her eyes.\n\n" +
                "The debt is erased. The conspiracy is dead. The Iron Circuit is shattered forever.\n\n" +
                "<b><color=#FFE600>KADE FERRIS HAS WON HIS FREEDOM.</color></b>";

            GUI.Label(new Rect(boxX + 36, boxY + 112, boxW - 72, boxH - 180), endingNarrative, _storyBodyStyle);

            // Bottom Prompt Bar
            DrawRect(new Rect(boxX + 24, boxY + boxH - 52, boxW - 48, 40), new Color(0.08f, 0.12f, 0.18f, 0.95f));
            DrawRect(new Rect(boxX + 24, boxY + boxH - 52, boxW - 48, 1), new Color(1f, 0.85f, 0.2f, 0.6f));

            GUIStyle endPromptStyle = new GUIStyle(_promptStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16
            };
            endPromptStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(boxX + 24, boxY + boxH - 52, boxW - 48, 40), "► <b>PRESS [ R ] OR [ ENTER ] TO PLAY AGAIN FROM START</b>   |   <b>[ ESC ] EXIT GAME</b> ◄", endPromptStyle);
        }

        private void DrawGameOverScreen(float sw, float sh)
        {
            DrawRect(new Rect(0, 0, sw, sh), new Color(0.08f, 0.01f, 0.01f, 0.88f));

            Rect koRect = new Rect(0, sh * 0.24f, sw, 80f);
            _hugeAnnounceStyle.normal.textColor = new Color(1f, 0.2f, 0.2f);
            GUI.Label(koRect, "D E F E A T E D", _hugeAnnounceStyle);

            Rect winRect = new Rect(0, sh * 0.38f, sw, 40f);
            GUIStyle winStyle = new GUIStyle(_nameStyle)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter
            };
            winStyle.normal.textColor = new Color(1f, 0.8f, 0.8f);
            string opp = (enemyCtrl != null && enemyCtrl.opponentData != null) ? enemyCtrl.opponentData.opponentName : "The Opponent";
            GUI.Label(winRect, $"Kade was knocked down by {opp}. The debt remains unpaid.", winStyle);

            Rect rematchRect = new Rect(0, sh * 0.50f, sw, 35f);
            GUIStyle remStyle = new GUIStyle(_hudSmallStyle)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter
            };
            remStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
            GUI.Label(rematchRect, "Press [SPACE] or [R] to retry this stage    [M] Main menu", remStyle);
        }

        private void DrawComboCounter(float sw, float sh)
        {
            var combo = ComboManager.PlayerInstance;
            if (combo == null && playerCtrl != null) combo = playerCtrl.GetComponent<ComboManager>();
            if (combo == null || !combo.IsInCombo || combo.currentCombo < 2) return;

            float pulse = Mathf.Sin(Time.time * 20f) * 1.5f;
            float boxW = 165f;
            float boxH = 42f;
            float boxX = 26f;
            float boxY = 78f;

            Rect outerRect = new Rect(boxX - 1, boxY - 1, boxW + 2 + pulse, boxH + 2);
            Color comboBorder = combo.currentCombo >= 5 ? new Color(1f, 0.25f, 0.45f, 0.95f) : new Color(1f, 0.85f, 0.15f, 0.90f);
            DrawRect(outerRect, comboBorder);
            DrawRect(new Rect(boxX, boxY, boxW + pulse, boxH), new Color(0.04f, 0.05f, 0.09f, 0.94f));

            // Clean, small combo counter text
            string comboTitle = combo.ComboTitle;
            GUI.Label(new Rect(boxX + 10, boxY + 3, boxW - 16, 22), $"<color=#FFE600><b>{combo.currentCombo}x</b></color> <color=#FFFFFF>HITS!</color>", _comboBadgeStyle);
            GUI.Label(new Rect(boxX + 12, boxY + 23, boxW - 16, 15), $"<color=#00F5D4>{comboTitle}</color>", _comboSubtitleStyle);

            // Timer gauge bar
            float barW = (boxW - 20) * combo.ComboTimerRatio;
            DrawRect(new Rect(boxX + 10, boxY + boxH - 3, boxW - 20, 2), new Color(0.2f, 0.25f, 0.35f, 0.5f));
            DrawRect(new Rect(boxX + 10, boxY + boxH - 3, barW, 2), comboBorder);
        }

        private void DrawVoiceShoutBanner(float sw, float sh)
        {
            if (!FighterVoiceSystem.IsShouting) return;

            float t = FighterVoiceSystem.ShoutNormalizedTime;
            float bannerW = Mathf.Clamp(sw * 0.88f, 680f, 1020f);
            float bannerH = 76f;
            float bannerX = (sw - bannerW) * 0.5f;
            float bannerY = sh * 0.36f;

            // Entrance punch animation: expands quickly then settles
            float scale = t < 0.15f ? Mathf.Lerp(1.10f, 1.0f, t / 0.15f) : 1.0f;
            float adjW = bannerW * scale;
            float adjH = bannerH * scale;
            float adjX = (sw - adjW) * 0.5f;
            float adjY = bannerY - (adjH - bannerH) * 0.5f;

            Color bannerCol = FighterVoiceSystem.BannerColor;

            // Outer Speed-Line Cyber Border
            DrawRect(new Rect(adjX - 4, adjY - 4, adjW + 8, adjH + 8), bannerCol * 0.8f);
            DrawRect(new Rect(adjX, adjY, adjW, adjH), new Color(0.02f, 0.03f, 0.07f, 0.97f));
            DrawRect(new Rect(adjX, adjY, adjW, 3f), bannerCol);
            DrawRect(new Rect(adjX, adjY + adjH - 3f, adjW, 3f), bannerCol);

            // Speaker Tag badge
            Rect speakerRect = new Rect(adjX + 24, adjY + 8, adjW - 48, 22);
            _shoutSpeakerStyle.normal.textColor = bannerCol;
            GUI.Label(speakerRect, $"⚡ <b>{FighterVoiceSystem.CurrentSpeaker.ToUpper()}</b>", _shoutSpeakerStyle);

            // Voice Quote Line
            Rect quoteRect = new Rect(adjX + 24, adjY + 30, adjW - 48, 38);
            // Drop shadow
            _shoutQuoteStyle.normal.textColor = Color.black;
            GUI.Label(new Rect(quoteRect.x + 2, quoteRect.y + 2, quoteRect.width, quoteRect.height), $"\"{FighterVoiceSystem.CurrentQuote}\"", _shoutQuoteStyle);
            // Sharp foreground
            _shoutQuoteStyle.normal.textColor = Color.white;
            GUI.Label(quoteRect, $"\"{FighterVoiceSystem.CurrentQuote}\"", _shoutQuoteStyle);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = oldColor;
        }
    }
}
