using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

namespace IronCircuit.UI
{
    /// <summary>
    /// Premium post-match result screen for both Victory and Defeat.
    /// </summary>
    public class FightResultScreen : MonoBehaviour
    {
        [Header("Containers & Canvas")]
        [SerializeField] private CanvasGroup _mainCanvasGroup;
        [SerializeField] private Image _bgOverlay;

        [Header("Text Elements")]
        [SerializeField] private TextMeshProUGUI _resultTitleText;
        [SerializeField] private CanvasGroup _statsGroup;
        [SerializeField] private TextMeshProUGUI _statsText;
        [SerializeField] private CanvasGroup _continueTextGroup;

        [Header("Buttons (Defeat Only)")]
        [SerializeField] private CanvasGroup _buttonGroup;
        [SerializeField] private Button _retryBtn;
        [SerializeField] private Button _quitBtn;

        [Header("Effects")]
        [SerializeField] private ParticleSystem _victoryParticles;

        private bool _canContinue = false;
        private bool _isVictory = false;

        private void Start()
        {
            if (_retryBtn) _retryBtn.onClick.AddListener(OnRetryClicked);
            if (_quitBtn) _quitBtn.onClick.AddListener(OnQuitClicked);
        }

        private void Update()
        {
            if (_canContinue && _isVictory && Input.anyKeyDown)
            {
                // Proceed to next screen/scene
                _canContinue = false;
                Debug.Log("Proceeding to next match or screen...");
                // GameManager.Instance.ContinueCampaign();
            }
        }

        /// <summary>
        /// Displays the Victory screen with stats.
        /// </summary>
        public void ShowVictory(float damageDealt, int highestCombo, float timeTaken)
        {
            _mainCanvasGroup.alpha = 1f;
            _mainCanvasGroup.blocksRaycasts = true;
            _isVictory = true;
            
            // Format stats
            _statsText.text = $"<color=#00FFCC>TOTAL DAMAGE:</color> {damageDealt:F0}\n" +
                              $"<color=#00FFCC>HIGHEST COMBO:</color> {highestCombo}\n" +
                              $"<color=#00FFCC>TIME:</color> {timeTaken:F1}s";

            StartCoroutine(VictoryRoutine());
        }

        /// <summary>
        /// Displays the Defeat screen.
        /// </summary>
        public void ShowDefeat()
        {
            _mainCanvasGroup.alpha = 1f;
            _mainCanvasGroup.blocksRaycasts = true;
            _isVictory = false;

            StartCoroutine(DefeatRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            // Darken background
            _bgOverlay.color = new Color(0, 0, 0, 0.8f);
            
            _resultTitleText.text = "VICTORY";
            _resultTitleText.color = new Color(1f, 0.5f, 0f, 1f); // Neon Orange
            _resultTitleText.transform.localScale = Vector3.zero;

            _statsGroup.alpha = 0f;
            _continueTextGroup.alpha = 0f;
            _buttonGroup.alpha = 0f;
            _buttonGroup.interactable = false;
            _buttonGroup.blocksRaycasts = false;

            yield return new WaitForSeconds(0.5f);

            // Slam text
            StartCoroutine(PremiumUIAnimations.BounceIn(_resultTitleText.transform, 0.6f));
            StartCoroutine(PremiumUIAnimations.ShakeUI(transform, 0.3f, 15f));

            if (_victoryParticles) _victoryParticles.Play();

            yield return new WaitForSeconds(1f);

            // Fade in stats
            StartCoroutine(PremiumUIAnimations.FadeIn(_statsGroup, 0.5f));
            
            yield return new WaitForSeconds(1f);

            // Fade in continue
            StartCoroutine(PremiumUIAnimations.FadeIn(_continueTextGroup, 0.5f));
            StartCoroutine(PremiumUIAnimations.PulseColor(_continueTextGroup.GetComponent<TextMeshProUGUI>(), new Color(1,1,1,0.5f), 3f));

            _canContinue = true;
        }

        private IEnumerator DefeatRoutine()
        {
            // Dark red background
            _bgOverlay.color = new Color(0.2f, 0, 0, 0.8f);

            _resultTitleText.text = "DEFEATED";
            _resultTitleText.color = new Color(0.6f, 0f, 0f, 1f); // Dark Red, no glow
            _resultTitleText.canvasRenderer.SetAlpha(0f);
            _resultTitleText.transform.localScale = Vector3.one;

            _statsGroup.alpha = 0f;
            _continueTextGroup.alpha = 0f;
            _buttonGroup.alpha = 0f;
            
            yield return new WaitForSeconds(0.5f);

            // Slow fade in
            _resultTitleText.CrossFadeAlpha(1f, 1.5f, false);
            
            yield return new WaitForSeconds(1.5f);

            // Fade in buttons
            _buttonGroup.interactable = true;
            _buttonGroup.blocksRaycasts = true;
            StartCoroutine(PremiumUIAnimations.FadeIn(_buttonGroup, 0.5f));
        }

        private void OnRetryClicked()
        {
            // Reload current scene
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnQuitClicked()
        {
            // Return to main menu
            SceneManager.LoadScene(0); // Assuming 0 is menu
        }
    }
}
