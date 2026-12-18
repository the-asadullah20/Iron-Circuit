using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace IronCircuit.UI
{
    // Dummy class representing opponent data for compilation
    // (Assuming this exists somewhere as per user instructions)
    public class OpponentData : ScriptableObject
    {
        public string opponentName;
        public float maxHealth;
        public float moveSpeed;
        public float lightDamage;
        public float heavyDamage;
        public float specialDamage;
        public float aggression;
        public float tellDuration;
        public Color characterColor;
        public Sprite portrait;
    }

    /// <summary>
    /// Pre-fight character showcase screen (VS Screen).
    /// </summary>
    public class CharacterShowcaseUI : MonoBehaviour
    {
        [Header("Containers")]
        [SerializeField] private Transform _playerContainer;
        [SerializeField] private Transform _opponentContainer;
        [SerializeField] private CanvasGroup _mainCanvasGroup;

        [Header("VS Element")]
        [SerializeField] private Transform _vsTextTransform;
        [SerializeField] private TextMeshProUGUI _vsText;

        [Header("Player Info")]
        [SerializeField] private TextMeshProUGUI _playerNameText;
        [SerializeField] private Image _playerPowerBar;
        [SerializeField] private Image _playerSpeedBar;
        [SerializeField] private Image _playerAggroBar;

        [Header("Opponent Info")]
        [SerializeField] private TextMeshProUGUI _oppNameText;
        [SerializeField] private Image _oppPowerBar;
        [SerializeField] private Image _oppSpeedBar;
        [SerializeField] private Image _oppAggroBar;
        [SerializeField] private Image _oppPortrait;

        [Header("Arena Info")]
        [SerializeField] private TextMeshProUGUI _arenaNameText;

        private bool _canSkip = false;
        private Coroutine _showcaseRoutine;

        private void Update()
        {
            if (_canSkip && Input.anyKeyDown)
            {
                SkipShowcase();
            }
        }

        /// <summary>
        /// Sets up and starts the showcase animation.
        /// </summary>
        public void SetupShowcase(OpponentData opponent, string arenaName)
        {
            _mainCanvasGroup.alpha = 1f;
            _mainCanvasGroup.blocksRaycasts = true;
            _canSkip = false;
            
            // Setup Player
            _playerNameText.text = "KADE FERRIS";
            _playerPowerBar.fillAmount = 0.7f;
            _playerSpeedBar.fillAmount = 0.8f;
            _playerAggroBar.fillAmount = 0.6f;

            // Setup Opponent
            if (opponent != null)
            {
                _oppNameText.text = opponent.opponentName.ToUpper();
                _oppPowerBar.fillAmount = opponent.heavyDamage / 100f; // Mock calculation
                _oppSpeedBar.fillAmount = opponent.moveSpeed / 10f;
                _oppAggroBar.fillAmount = opponent.aggression;
                if (opponent.portrait != null)
                    _oppPortrait.sprite = opponent.portrait;
            }
            else
            {
                _oppNameText.text = "UNKNOWN";
            }

            _arenaNameText.text = arenaName;
            _vsTextTransform.localScale = Vector3.zero;

            if (_showcaseRoutine != null) StopCoroutine(_showcaseRoutine);
            _showcaseRoutine = StartCoroutine(ShowcaseSequence());
        }

        private IEnumerator ShowcaseSequence()
        {
            // Reset positions
            _playerContainer.localPosition = new Vector3(-1000, 0, 0);
            _opponentContainer.localPosition = new Vector3(1000, 0, 0);

            // Slide in
            // Assuming AudioManager exists per instructions
            // AudioManager.Instance?.PlaySFX("Whoosh");
            StartCoroutine(PremiumUIAnimations.SlideIn(_playerContainer, new Vector2(-1000, 0), 0.6f));
            StartCoroutine(PremiumUIAnimations.SlideIn(_opponentContainer, new Vector2(1000, 0), 0.6f));

            yield return new WaitForSeconds(0.6f);

            // Slam VS text
            // AudioManager.Instance?.PlaySFX("ImpactSlam");
            StartCoroutine(PremiumUIAnimations.BounceIn(_vsTextTransform, 0.4f));
            StartCoroutine(PremiumUIAnimations.ShakeUI(transform, 0.2f, 15f));

            yield return new WaitForSeconds(1f);
            _canSkip = true;

            yield return new WaitForSeconds(2f); // Total 3 seconds before auto-closing

            if (_mainCanvasGroup.alpha > 0)
            {
                SkipShowcase();
            }
        }

        /// <summary>
        /// Skips or ends the showcase, transitioning to the fight.
        /// </summary>
        public void SkipShowcase()
        {
            _canSkip = false;
            if (_showcaseRoutine != null) StopCoroutine(_showcaseRoutine);
            StartCoroutine(EndShowcaseRoutine());
        }

        private IEnumerator EndShowcaseRoutine()
        {
            // Flash effect could go here
            yield return StartCoroutine(PremiumUIAnimations.FadeOut(_mainCanvasGroup, 0.3f));
            _mainCanvasGroup.blocksRaycasts = false;
        }
    }
}
