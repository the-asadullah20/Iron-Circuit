using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

namespace IronCircuit.UI
{
    /// <summary>
    /// Displays unlocked skills in a premium anime-noir style overlay.
    /// </summary>
    public class SkillDisplayUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TextMeshProUGUI _headerText;
        [SerializeField] private Image _skillIconBg;
        [SerializeField] private TextMeshProUGUI _skillIconText;
        [SerializeField] private TextMeshProUGUI _skillNameText;
        [SerializeField] private TextMeshProUGUI _skillDescText;
        [SerializeField] private TextMeshProUGUI _continueText;
        [SerializeField] private Image _glowOverlay;

        [Header("Settings")]
        [SerializeField] private float _autoHideDelay = 5f;

        private bool _canClose = false;
        private Coroutine _displayRoutine;

        private class SkillData
        {
            public string Name;
            public string Description;
            public Color IconColor;
            public string IconChar;
        }

        private readonly List<SkillData> _skills = new List<SkillData>
        {
            new SkillData { Name = "DASH ATTACK", Description = "Close distance fast with a powerful rushing strike", IconColor = new Color(1f, 0.5f, 0f), IconChar = "D" },
            new SkillData { Name = "ENHANCED PARRY", Description = "Your parry window is wider — react to any attack", IconColor = Color.cyan, IconChar = "P" },
            new SkillData { Name = "EXTENDED OVERCLOCK", Description = "Overclock Burst lasts longer, dealing more damage", IconColor = Color.red, IconChar = "O" },
            new SkillData { Name = "4-HIT COMBO", Description = "Chain four consecutive hits for devastating damage", IconColor = Color.yellow, IconChar = "C" }
        };

        private void Update()
        {
            if (_canClose && Input.anyKeyDown)
            {
                CloseSkillDisplay();
            }
        }

        /// <summary>
        /// Shows the skill unlock screen for the given index.
        /// </summary>
        public void ShowSkillUnlock(int skillIndex)
        {
            if (skillIndex < 0 || skillIndex >= _skills.Count) return;

            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canClose = false;

            if (_displayRoutine != null) StopCoroutine(_displayRoutine);
            _displayRoutine = StartCoroutine(DisplaySequence(_skills[skillIndex]));
        }

        private IEnumerator DisplaySequence(SkillData skill)
        {
            // Reset visuals
            _headerText.alpha = 0f;
            _skillIconBg.transform.localScale = Vector3.zero;
            _skillNameText.text = "";
            _skillDescText.text = "";
            _continueText.alpha = 0f;
            _glowOverlay.color = new Color(skill.IconColor.r, skill.IconColor.g, skill.IconColor.b, 0f);

            _skillIconBg.color = skill.IconColor;
            _skillIconText.text = skill.IconChar;

            // Dramatic reveal sequence
            yield return new WaitForSeconds(0.5f);

            // Icon slams in
            StartCoroutine(PremiumUIAnimations.BounceIn(_skillIconBg.transform, 0.5f));
            StartCoroutine(PremiumUIAnimations.ShakeUI(transform, 0.2f, 10f));
            yield return new WaitForSeconds(0.3f);

            // Header glow pulse
            _headerText.alpha = 1f;
            StartCoroutine(PremiumUIAnimations.PulseColor(_headerText, Color.white, 3f));

            // Typewriter text
            StartCoroutine(PremiumUIAnimations.TypewriterText(_skillNameText, skill.Name, 0.05f));
            yield return new WaitForSeconds(0.5f);
            
            StartCoroutine(PremiumUIAnimations.TypewriterText(_skillDescText, skill.Description, 0.02f));
            yield return new WaitForSeconds(1f);

            // Glow pulse and continue text
            StartCoroutine(PremiumUIAnimations.GlowPulse(_glowOverlay, 0.1f, 0.3f, 1.5f));
            _continueText.alpha = 1f;
            StartCoroutine(PremiumUIAnimations.PulseColor(_continueText, new Color(1f,1f,1f,0.3f), 4f));

            _canClose = true;

            // Auto close after delay
            yield return new WaitForSeconds(_autoHideDelay);
            if (_canvasGroup.alpha > 0)
            {
                CloseSkillDisplay();
            }
        }

        private void CloseSkillDisplay()
        {
            _canClose = false;
            if (_displayRoutine != null) StopCoroutine(_displayRoutine);
            StartCoroutine(PremiumUIAnimations.FadeOut(_canvasGroup, 0.4f));
            _canvasGroup.blocksRaycasts = false;
        }
    }
}
