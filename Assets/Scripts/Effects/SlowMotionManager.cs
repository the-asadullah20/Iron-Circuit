using UnityEngine;
using System;
using System.Collections;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Singleton manager for dramatic slow-motion effects.
    /// Controls Time.timeScale and adjusts pitch and post-processing intensity.
    /// </summary>
    public class SlowMotionManager : MonoBehaviour
    {
        public static SlowMotionManager Instance { get; private set; }

        public event Action<float> OnSlowMotionStart;
        public event Action OnSlowMotionEnd;

        private float _defaultFixedDeltaTime;
        private bool _isSlowMotionActive = false;
        private Coroutine _slowMoCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            _defaultFixedDeltaTime = Time.fixedDeltaTime;
        }

        /// <summary>
        /// Initiates a slow-motion effect.
        /// </summary>
        /// <param name="slowFactor">The timescale multiplier (e.g., 0.1 for 10% speed).</param>
        /// <param name="duration">Duration in real-time seconds.</param>
        public void DoSlowMotion(float slowFactor, float duration)
        {
            if (_isSlowMotionActive) return; // Prevent stacking
            
            if (_slowMoCoroutine != null) StopCoroutine(_slowMoCoroutine);
            _slowMoCoroutine = StartCoroutine(SlowMotionRoutine(slowFactor, duration));
        }

        /// <summary>
        /// Helper for KO slow-mo (0.1x speed for 0.5s real-time).
        /// </summary>
        public void KOSlowMotion()
        {
            DoSlowMotion(0.1f, 0.5f);
        }

        /// <summary>
        /// Helper for Special Attack slow-mo (0.3x speed for 0.3s real-time).
        /// </summary>
        public void SpecialAttackSlowMotion()
        {
            DoSlowMotion(0.3f, 0.3f);
        }

        /// <summary>
        /// Helper for Parry slow-mo (0.2x speed for 0.15s real-time).
        /// </summary>
        public void ParrySlowMotion()
        {
            DoSlowMotion(0.2f, 0.15f);
        }

        private IEnumerator SlowMotionRoutine(float slowFactor, float duration)
        {
            _isSlowMotionActive = true;
            
            Time.timeScale = slowFactor;
            Time.fixedDeltaTime = _defaultFixedDeltaTime * slowFactor;
            
            OnSlowMotionStart?.Invoke(slowFactor);

            yield return new WaitForSecondsRealtime(duration);

            // Lerp back to normal speed over 0.2s real-time
            float recoveryTime = 0.2f;
            float elapsed = 0f;
            float startScale = Time.timeScale;

            while (elapsed < recoveryTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / recoveryTime;
                
                Time.timeScale = Mathf.Lerp(startScale, 1f, t);
                Time.fixedDeltaTime = _defaultFixedDeltaTime * Time.timeScale;
                
                yield return null;
            }

            Time.timeScale = 1f;
            Time.fixedDeltaTime = _defaultFixedDeltaTime;
            
            _isSlowMotionActive = false;
            OnSlowMotionEnd?.Invoke();
        }
    }
}
