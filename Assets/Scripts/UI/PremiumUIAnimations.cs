using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace IronCircuit.UI
{
    /// <summary>
    /// Utility class providing premium easing and animation routines for UI elements.
    /// Used across the UI system for consistent anime-noir aesthetic.
    /// </summary>
    public static class PremiumUIAnimations
    {
        public static IEnumerator PunchScale(Transform target, float punchScale = 1.3f, float duration = 0.2f)
        {
            Vector3 originalScale = target.localScale;
            Vector3 targetScale = originalScale * punchScale;
            float halfDuration = duration / 2f;
            
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / halfDuration;
                target.localScale = Vector3.LerpUnclamped(originalScale, targetScale, EaseOutBack(t));
                yield return null;
            }
            
            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / halfDuration;
                target.localScale = Vector3.Lerp(targetScale, originalScale, t); // simple linear return
                yield return null;
            }
            
            target.localScale = originalScale;
        }

        public static IEnumerator SlideIn(Transform target, Vector2 fromOffset, float duration = 0.5f)
        {
            Vector3 finalPos = target.localPosition;
            Vector3 startPos = finalPos + (Vector3)fromOffset;
            target.localPosition = startPos;
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                target.localPosition = Vector3.LerpUnclamped(startPos, finalPos, EaseOutBack(t));
                yield return null;
            }
            
            target.localPosition = finalPos;
        }

        public static IEnumerator SlideOut(Transform target, Vector2 toOffset, float duration = 0.5f)
        {
            Vector3 startPos = target.localPosition;
            Vector3 finalPos = startPos + (Vector3)toOffset;
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                target.localPosition = Vector3.Lerp(startPos, finalPos, EaseInOutCubic(t));
                yield return null;
            }
            
            target.localPosition = finalPos;
        }

        public static IEnumerator FadeIn(CanvasGroup group, float duration = 0.3f)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
                yield return null;
            }
            group.alpha = 1f;
        }

        public static IEnumerator FadeOut(CanvasGroup group, float duration = 0.3f)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
                yield return null;
            }
            group.alpha = 0f;
        }

        public static IEnumerator TypewriterText(TMP_Text textComponent, string fullText, float charDelay = 0.03f)
        {
            textComponent.text = "";
            for (int i = 0; i < fullText.Length; i++)
            {
                textComponent.text += fullText[i];
                yield return new WaitForSeconds(charDelay);
            }
        }

        public static IEnumerator ShakeUI(Transform target, float duration = 0.3f, float magnitude = 5f)
        {
            Vector3 originalPos = target.localPosition;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;
                target.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);
                yield return null;
            }
            
            target.localPosition = originalPos;
        }

        public static IEnumerator PulseColor(Graphic target, Color pulseColor, float speed = 2f)
        {
            Color originalColor = target.color;
            while (true)
            {
                float t = (Mathf.Sin(Time.time * speed) + 1f) / 2f;
                target.color = Color.Lerp(originalColor, pulseColor, t);
                yield return null;
            }
        }

        public static IEnumerator BounceIn(Transform target, float duration = 0.4f)
        {
            Vector3 finalScale = target.localScale;
            target.localScale = Vector3.zero;
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                target.localScale = Vector3.LerpUnclamped(Vector3.zero, finalScale, EaseOutElastic(t));
                yield return null;
            }
            
            target.localScale = finalScale;
        }

        public static IEnumerator GlowPulse(Image glowImage, float minAlpha = 0.3f, float maxAlpha = 1f, float speed = 2f)
        {
            while (true)
            {
                float t = (Mathf.Sin(Time.time * speed) + 1f) / 2f;
                Color c = glowImage.color;
                c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
                glowImage.color = c;
                yield return null;
            }
        }

        // Easing Functions
        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        private static float EaseInOutCubic(float x)
        {
            return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
        }

        private static float EaseOutElastic(float x)
        {
            const float c4 = (2f * Mathf.PI) / 3f;
            return x == 0f ? 0f : x == 1f ? 1f : Mathf.Pow(2f, -10f * x) * Mathf.Sin((x * 10f - 0.75f) * c4) + 1f;
        }
    }
}
