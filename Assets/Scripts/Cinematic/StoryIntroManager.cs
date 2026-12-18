using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;
using IronCircuit.Effects;

namespace IronCircuit.Cinematic
{
    [Serializable]
    public class IntroPanel
    {
        public Color backgroundColor;
        public string titleText;
        [TextArea(3, 5)]
        public string bodyText;
        public float displayDuration = 4f;
    }

    /// <summary>
    /// Manages the premium skippable story intro before the game starts.
    /// </summary>
    public class StoryIntroManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _bodyText;
        [SerializeField] private Text _skipText;
        [SerializeField] private GameObject _ironCircuitTitleLogo; // Optional epic text at end

        [Header("Intro Content")]
        [SerializeField] private IntroPanel[] _panels;
        
        [Header("Settings")]
        [SerializeField] private float _fadeDuration = 1f;
        [SerializeField] private float _typewriterSpeed = 0.05f;

        public event Action OnIntroComplete;

        private int _currentPanelIndex = 0;
        private bool _isSkipping = false;
        private Coroutine _sequenceCoroutine;

        private void Start()
        {
            if (_panels == null || _panels.Length == 0)
            {
                SetupDefaultPanels();
            }

            _titleText.text = "";
            _bodyText.text = "";
            _skipText.color = new Color(1, 1, 1, 0);
            if (_ironCircuitTitleLogo) _ironCircuitTitleLogo.SetActive(false);

            if (CinematicBars.Instance != null)
                CinematicBars.Instance.ShowBars(0.1f);

            _sequenceCoroutine = StartCoroutine(PlayIntroSequence());
            StartCoroutine(ShowSkipTextRoutine());
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) && !_isSkipping)
            {
                SkipIntro();
            }
        }

        private void SetupDefaultPanels()
        {
            _panels = new IntroPanel[]
            {
                new IntroPanel { backgroundColor = Color.black, titleText = "MERIDIAN SPIRE", bodyText = "In the vertical city of Meridian Spire, an AI called the Overseer controls everything.", displayDuration = 4f },
                new IntroPanel { backgroundColor = new Color(0.1f, 0.1f, 0.1f), titleText = "UNDERCROFT", bodyText = "Below the gleaming upper levels lies Undercroft — where workers are bound by decades-long labor contracts.", displayDuration = 4.5f },
                new IntroPanel { backgroundColor = new Color(0.3f, 0.1f, 0.0f), titleText = "THE CIRCUIT", bodyText = "The only escape is the Circuit — an illegal underground fighting ring where workers gamble their freedom.", displayDuration = 4.5f },
                new IntroPanel { backgroundColor = new Color(0.4f, 0.0f, 0.0f), titleText = "THE FRAME-UP", bodyText = "Kade Ferris, a reactor mechanic, was framed for a sabotage he didn't commit.", displayDuration = 4f },
                new IntroPanel { backgroundColor = new Color(0.8f, 0.3f, 0.0f), titleText = "IRON CIRCUIT", bodyText = "Now he must fight his way through the Circuit to clear his name, protect his sister, and expose the truth.", displayDuration = 5f }
            };
        }

        private IEnumerator PlayIntroSequence()
        {
            // Initial fade in from black is handled by background color of first panel
            _backgroundImage.color = Color.black;

            while (_currentPanelIndex < _panels.Length)
            {
                IntroPanel currentPanel = _panels[_currentPanelIndex];

                // Crossfade background color
                float elapsedBg = 0f;
                Color startBgColor = _backgroundImage.color;
                while (elapsedBg < _fadeDuration)
                {
                    elapsedBg += Time.deltaTime;
                    _backgroundImage.color = Color.Lerp(startBgColor, currentPanel.backgroundColor, elapsedBg / _fadeDuration);
                    yield return null;
                }

                _titleText.text = currentPanel.titleText;
                
                // Typewriter effect for body text
                _bodyText.text = "";
                foreach (char c in currentPanel.bodyText)
                {
                    _bodyText.text += c;
                    yield return new WaitForSeconds(_typewriterSpeed);
                }

                // Wait for remainder of display duration
                yield return new WaitForSeconds(currentPanel.displayDuration);
                
                _titleText.text = "";
                _bodyText.text = "";
                
                _currentPanelIndex++;
            }

            // Epic title reveal at the end
            if (_ironCircuitTitleLogo)
            {
                _ironCircuitTitleLogo.SetActive(true);
                // Scale punch animation could be added here
                yield return new WaitForSeconds(3f);
            }

            FinishIntro();
        }

        private IEnumerator ShowSkipTextRoutine()
        {
            yield return new WaitForSeconds(2f);
            float elapsed = 0f;
            while (elapsed < 1f)
            {
                elapsed += Time.deltaTime;
                _skipText.color = new Color(1, 1, 1, Mathf.Lerp(0f, 0.8f, elapsed / 1f));
                yield return null;
            }
        }

        private void SkipIntro()
        {
            if (_isSkipping) return;
            _isSkipping = true;
            
            if (_sequenceCoroutine != null)
            {
                StopCoroutine(_sequenceCoroutine);
            }

            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.TransitionToScene("MainMenu", TransitionType.Fade, 1f);
            }
            
            FinishIntro();
        }

        private void FinishIntro()
        {
            if (CinematicBars.Instance != null)
                CinematicBars.Instance.HideBars(0.5f);
                
            OnIntroComplete?.Invoke();
        }
    }
}
