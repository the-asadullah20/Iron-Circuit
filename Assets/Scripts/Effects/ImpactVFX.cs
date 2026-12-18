using UnityEngine;
using System.Collections;
using IronCircuit.Audio;

namespace IronCircuit.Effects
{
    /// <summary>
    /// High-octane procedural combat impact VFX engine.
    /// Spawns anime punch stars, expanding shockwave rings, kick arcs, critical bursts, and spark sprays.
    /// Fully autonomous, garbage-collected, and unscaled-time aware (renders during HitStop/SlowMo).
    /// </summary>
    public class ImpactVFX : MonoBehaviour
    {
        private static Sprite _shockwaveSprite;
        private static Sprite _punchStarSprite;
        private static Sprite _kickArcSprite;
        private static Sprite _sparkSprite;
        private static Material _additiveMat;

        private static void EnsureSprites()
        {
            if (_additiveMat == null)
            {
                var s = Shader.Find("Sprites/Default") 
                     ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                     ?? Shader.Find("Unlit/Color");
                if (s != null) _additiveMat = new Material(s);
            }

            if (_shockwaveSprite == null) _shockwaveSprite = CreateShockwaveTexture();
            if (_punchStarSprite == null) _punchStarSprite = CreatePunchStarTexture();
            if (_kickArcSprite == null) _kickArcSprite = CreateKickArcTexture();
            if (_sparkSprite == null) _sparkSprite = CreateSparkTexture();
        }

        // ==========================================
        // PROCEDURAL SPRITE GENERATORS
        // ==========================================
        private static Sprite CreateShockwaveTexture()
        {
            int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color[] cols = new Color[sz * sz];
            Vector2 c = new Vector2(sz * 0.5f, sz * 0.5f);
            float rOut = sz * 0.46f;
            float rIn = sz * 0.32f;

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d >= rIn && d <= rOut)
                    {
                        float mid = (rIn + rOut) * 0.5f;
                        float t = 1f - Mathf.Abs(d - mid) / ((rOut - rIn) * 0.5f);
                        cols[y * sz + x] = new Color(1f, 1f, 1f, t * t);
                    }
                    else
                    {
                        cols[y * sz + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreatePunchStarTexture()
        {
            int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color[] cols = new Color[sz * sz];
            Vector2 c = new Vector2(sz * 0.5f, sz * 0.5f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float angle = Mathf.Atan2(p.y, p.x);
                    float d = p.magnitude;
                    // 8-pointed anime impact star
                    float r = (sz * 0.22f) + Mathf.Abs(Mathf.Cos(angle * 4f)) * (sz * 0.24f);
                    if (d < r)
                    {
                        float alpha = Mathf.Clamp01(1f - (d / r));
                        cols[y * sz + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        cols[y * sz + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateKickArcTexture()
        {
            int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color[] cols = new Color[sz * sz];
            Vector2 c = new Vector2(sz * 0.3f, sz * 0.5f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    float d = p.magnitude;
                    if (d >= sz * 0.25f && d <= sz * 0.48f && angle >= -60f && angle <= 60f)
                    {
                        float alpha = Mathf.Clamp01(1f - Mathf.Abs(d - (sz * 0.36f)) / (sz * 0.12f));
                        cols[y * sz + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        cols[y * sz + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSparkTexture()
        {
            int sz = 32;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color[] cols = new Color[sz * sz];
            Vector2 c = new Vector2(sz * 0.5f, sz * 0.5f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = Mathf.Abs(p.x) + Mathf.Abs(p.y); // Diamond shape
                    if (d < sz * 0.45f)
                    {
                        cols[y * sz + x] = new Color(1f, 1f, 1f, 1f - (d / (sz * 0.45f)));
                    }
                    else
                    {
                        cols[y * sz + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        }

        // ==========================================
        // PUBLIC SPAWN METHODS
        // ==========================================

        /// <summary>
        /// Spawns a blazing anime punch impact star with expanding burst ring.
        /// </summary>
        public static void SpawnPunchImpact(Vector3 pos, Color color, float scale = 1.0f)
        {
            EnsureSprites();
            GameObject obj = new GameObject("PunchImpact_VFX");
            obj.transform.position = pos;
            var vfx = obj.AddComponent<ImpactVFX>();
            vfx.StartCoroutine(vfx.PunchRoutine(color, scale));
            SpawnShockwave(pos, color, scale * 1.6f, 0.16f);
        }

        /// <summary>
        /// Spawns a dynamic kick crescent sweep with radial sparks.
        /// </summary>
        public static void SpawnKickImpact(Vector3 pos, Color color, float scale = 1.2f)
        {
            EnsureSprites();
            GameObject obj = new GameObject("KickImpact_VFX");
            obj.transform.position = pos;
            var vfx = obj.AddComponent<ImpactVFX>();
            vfx.StartCoroutine(vfx.KickRoutine(color, scale));
            SpawnShockwave(pos, color, scale * 1.8f, 0.18f);
        }

        /// <summary>
        /// Spawns expanding shockwave ring that ripples across the arena.
        /// </summary>
        public static void SpawnShockwave(Vector3 pos, Color color, float maxRadius = 2.0f, float duration = 0.2f)
        {
            EnsureSprites();
            GameObject obj = new GameObject("Shockwave_VFX");
            obj.transform.position = pos;
            var vfx = obj.AddComponent<ImpactVFX>();
            vfx.StartCoroutine(vfx.ShockwaveRoutine(color, maxRadius, duration));
        }

        /// <summary>
        /// Spawns a catastrophic Critical Hit burst: full screen flash, dual shockwaves, and subtle star burst!
        /// </summary>
        public static void SpawnCriticalBurst(Vector3 pos)
        {
            EnsureSprites();
            ScreenFlash.FlashCritical(0.16f);
            SpawnPunchImpact(pos, new Color(1f, 0.95f, 0.4f), 0.85f);
            SpawnShockwave(pos, new Color(0f, 0.95f, 1f), 3.0f, 0.22f);
            SpawnShockwave(pos, new Color(1f, 0.3f, 0.8f), 3.8f, 0.28f);
        }

        // ==========================================
        // INTERNAL ANIMATION COROUTINES
        // ==========================================
        private IEnumerator PunchRoutine(Color col, float scale)
        {
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = _punchStarSprite;
            sr.sortingOrder = 30;
            if (_additiveMat != null) sr.material = _additiveMat;
            sr.color = col;

            transform.localScale = Vector3.zero;
            transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));

            float duration = 0.16f;
            float elapsed = 0f;
            Vector3 targetScale = Vector3.one * (scale * 0.65f); // Subtle, compact anime star

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Quick pop in, then fade out
                if (t < 0.3f)
                {
                    transform.localScale = Vector3.Lerp(Vector3.zero, targetScale, t / 0.3f);
                }
                else
                {
                    transform.localScale = targetScale * (1f + (t - 0.3f) * 0.4f);
                    float alpha = 1f - ((t - 0.3f) / 0.7f);
                    sr.color = new Color(col.r, col.g, col.b, alpha);
                }
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator KickRoutine(Color col, float scale)
        {
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = _kickArcSprite;
            sr.sortingOrder = 30;
            if (_additiveMat != null) sr.material = _additiveMat;
            sr.color = col;

            transform.localScale = Vector3.one * (scale * 1.5f);
            transform.rotation = Quaternion.Euler(0, 0, Random.Range(-30f, 30f));

            float duration = 0.16f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.one * (scale * (1.5f + t * 0.8f));
                sr.color = new Color(col.r, col.g, col.b, 1f - t);
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator ShockwaveRoutine(Color col, float maxRadius, float duration)
        {
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = _shockwaveSprite;
            sr.sortingOrder = 28;
            if (_additiveMat != null) sr.material = _additiveMat;
            sr.color = col;

            transform.localScale = Vector3.zero;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.Sin(t * Mathf.PI * 0.5f); // Fast expand

                transform.localScale = Vector3.one * (maxRadius * ease);
                sr.color = new Color(col.r, col.g, col.b, (1f - ease) * col.a);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
