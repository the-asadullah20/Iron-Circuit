using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IronCircuit.Audio;

namespace IronCircuit.Combat
{
    /// <summary>
    /// Fighting-Game Character Voice Callout & Battle Cry System.
    /// Synchronizes unique character voice lines, procedural vocal battle audio,
    /// and dynamic anime manga shout banners across the screen during Super Moves.
    /// </summary>
    public class FighterVoiceSystem : MonoBehaviour
    {
        public static FighterVoiceSystem Instance { get; private set; }

        public static bool IsShouting => Instance != null && Instance._isShouting;
        public static string CurrentSpeaker => Instance != null ? Instance._currentSpeaker : "";
        public static string CurrentQuote => Instance != null ? Instance._currentQuote : "";
        public static Color BannerColor => Instance != null ? Instance._bannerColor : Color.cyan;
        public static float ShoutNormalizedTime => Instance != null ? Instance._shoutNormalizedTime : 0f;

        private bool _isShouting = false;
        private string _currentSpeaker = "";
        private string _currentQuote = "";
        private Color _bannerColor = Color.cyan;
        private float _shoutDuration = 1.9f;
        private float _shoutTimer = 0f;
        private float _shoutNormalizedTime = 0f;
        private Coroutine _shoutCoroutine;

        // Character voice quote banks
        private static readonly Dictionary<string, string[]> VoiceLines = new Dictionary<string, string[]>()
        {
            {
                "KADE", new string[]
                {
                    "AAAAAA! YOU'RE GONNA BE FINISHED!",
                    "OVERCLOCK MAXIMUM! TASTE MERIDIAN STEEL!",
                    "FULL BURST! BREAK THEIR LIMITS!"
                }
            },
            {
                "ROURKE", new string[]
                {
                    "I'LL CRUSH YOU INTO SCRAP METAL! DIE!",
                    "TITAN FIST! PULVERIZE EVERYTHING!",
                    "YOU CANNOT BREAK RAW STEEL, RUNNER!"
                }
            },
            {
                "CALDER", new string[]
                {
                    "TOO SLOW, RUNNER! SCATTER WITH THE GALE!",
                    "CYCLONE DANCE! DISSOLVE INTO MIST!",
                    "YOU CAN NEVER CATCH THE WIND!"
                }
            },
            {
                "BRANDT", new string[]
                {
                    "PRESSURE CRITICAL! BURN IN THE FURNACE!",
                    "VOLCANIC CRUSHER! TURN TO ASHES!",
                    "CAN YOU WITHSTAND 3000 DEGREES?!"
                }
            },
            {
                "SABLE", new string[]
                {
                    "BY ORDER OF THE OVERSEER... EXECUTION CONFIRMED!",
                    "ZERO HORIZON! SEVER THE DIGITAL THREAD!",
                    "RESISTANCE IS AN INEFFICIENCY. TERMINATE."
                }
            }
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (_isShouting)
            {
                _shoutTimer += Time.unscaledDeltaTime;
                _shoutNormalizedTime = Mathf.Clamp01(_shoutTimer / _shoutDuration);
                if (_shoutTimer >= _shoutDuration)
                {
                    _isShouting = false;
                }
            }
        }

        /// <summary>
        /// Triggers a unique voice battle cry and manga banner for a fighter.
        /// </summary>
        public static void TriggerBattleCry(string fighterName, Color bannerColor, string customQuote = null)
        {
            if (Instance == null)
            {
                var go = new GameObject("FighterVoiceSystem");
                Instance = go.AddComponent<FighterVoiceSystem>();
            }

            Instance.ExecuteBattleCry(fighterName, bannerColor, customQuote);
        }

        private void ExecuteBattleCry(string fighterName, Color color, string customQuote)
        {
            string key = fighterName != null ? fighterName.ToUpper().Trim() : "KADE";

            string speakerDisplayName = "KADE FERRIS";
            string matchedKey = "KADE";

            if (key.Contains("ROURKE"))
            {
                matchedKey = "ROURKE";
                speakerDisplayName = "ROURKE THE SCRAP TITAN";
            }
            else if (key.Contains("CALDER"))
            {
                matchedKey = "CALDER";
                speakerDisplayName = "CALDER THE GALE PHANTOM";
            }
            else if (key.Contains("BRANDT"))
            {
                matchedKey = "BRANDT";
                speakerDisplayName = "BRANDT THE FURNACE VANGUARD";
            }
            else if (key.Contains("SABLE"))
            {
                matchedKey = "SABLE";
                speakerDisplayName = "COMMANDER SABLE";
            }

            string selectedQuote;
            if (!string.IsNullOrEmpty(customQuote))
            {
                selectedQuote = customQuote;
            }
            else if (VoiceLines.ContainsKey(matchedKey))
            {
                string[] lines = VoiceLines[matchedKey];
                selectedQuote = lines[Random.Range(0, lines.Length)];
            }
            else
            {
                selectedQuote = "AAAAAA! YOU'RE GONNA BE FINISHED!";
            }

            _currentSpeaker = speakerDisplayName;
            _currentQuote = selectedQuote;
            _bannerColor = color;
            _shoutTimer = 0f;
            _shoutNormalizedTime = 0f;
            _isShouting = true;

            // Play voice synthesized audio
            ProceduralAudio.PlayBattleCry(matchedKey);
        }
    }
}
