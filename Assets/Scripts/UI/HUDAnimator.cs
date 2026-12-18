using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace IronCircuit.UI
{
    /// <summary>
    /// Animates the main battle HUD to give it a premium, dynamic feel.
    /// </summary>
    public class HUDAnimator : MonoBehaviour
    {
        [Header("HUD Elements")]
        [SerializeField] private RectTransform _playerHealthBar;
        [SerializeField] private RectTransform _enemyHealthBar;
        [SerializeField] private CanvasGroup _overclockMeter;
        [SerializeField] private RectTransform[] _roundPips;
        [SerializeField] private CanvasGroup _timerText;
        [SerializeField] private Image _playerHealthFill;

        [Header("Effect References")]
        [SerializeField] private Image _overclockFlash;
        [SerializeField] private TextMeshProUGUI _comboText;

        private Coroutine _lowHealthRoutine;

        public void AnimateFightStart()
        {
            StartCoroutine(FightStartSequence());
        }

        private IEnumerator FightStartSequence()
        {
            // Initial states
            _playerHealthBar.anchoredPosition += new Vector2(0, 200);
            _enemyHealthBar.anchoredPosition += new Vector2(0, 200);
            _overclockMeter.alpha = 0f;
            _timerText.alpha = 0f;
            foreach (var pip in _roundPips) pip.localScale = Vector3.zero;

            // Slide in health bars
            StartCoroutine(PremiumUIAnimations.SlideIn(_playerHealthBar, new Vector2(0, 200), 0.5f));
            yield return new WaitForSeconds(0.3f);
            StartCoroutine(PremiumUIAnimations.SlideIn(_enemyHealthBar, new Vector2(0, 200), 0.5f));

            yield return new WaitForSeconds(0.2f);
            
            // Fade in Overclock & Timer
            StartCoroutine(PremiumUIAnimations.FadeIn(_overclockMeter, 0.5f));
            StartCoroutine(PremiumUIAnimations.FadeIn(_timerText, 0.5f));

            // Punch scale pips
            foreach (var pip in _roundPips)
            {
                StartCoroutine(PremiumUIAnimations.BounceIn(pip, 0.4f));
                yield return new WaitForSeconds(0.1f);
            }
        }

        public void AnimateRoundEnd()
        {
            StartCoroutine(RoundEndSequence());
        }

        private IEnumerator RoundEndSequence()
        {
            StartCoroutine(PremiumUIAnimations.SlideOut(_playerHealthBar, new Vector2(0, 200), 0.5f));
            StartCoroutine(PremiumUIAnimations.SlideOut(_enemyHealthBar, new Vector2(0, 200), 0.5f));
            StartCoroutine(PremiumUIAnimations.FadeOut(_overclockMeter, 0.5f));
            StartCoroutine(PremiumUIAnimations.FadeOut(_timerText, 0.5f));
            
            foreach (var pip in _roundPips)
            {
                StartCoroutine(PremiumUIAnimations.PunchScale(pip, 0f, 0.3f));
            }
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>
        /// Call when health updates. Triggers pulse if below 25%.
        /// </summary>
        public void OnPlayerHealthUpdated(float normalizedHealth)
        {
            if (normalizedHealth <= 0.25f)
            {
                if (_lowHealthRoutine == null)
                    _lowHealthRoutine = StartCoroutine(PremiumUIAnimations.PulseColor(_playerHealthFill, Color.red, 4f));
            }
            else
            {
                if (_lowHealthRoutine != null)
                {
                    StopCoroutine(_lowHealthRoutine);
                    _lowHealthRoutine = null;
                    _playerHealthFill.color = Color.white; // or original color
                }
            }
        }

        /// <summary>
        /// Call when Overclock reaches 50%.
        /// </summary>
        public void OnOverclockReady()
        {
            if (_overclockFlash != null)
            {
                StartCoroutine(FlashEffect(_overclockFlash, 0.5f));
            }
        }

        /// <summary>
        /// Call on combo milestone (x3, x5, etc.).
        /// </summary>
        public void OnComboMilestone(int comboCount)
        {
            if (_comboText != null)
            {
                StartCoroutine(PremiumUIAnimations.PunchScale(_comboText.transform, 1.5f, 0.3f));
            }
        }

        private IEnumerator FlashEffect(Image img, float duration)
        {
            Color c = img.color;
            img.color = new Color(c.r, c.g, c.b, 1f);
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(1f, 0f, elapsed / duration);
                img.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }
            img.color = new Color(c.r, c.g, c.b, 0f);
        }
    }
}
