using UnityEngine;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Enhances each arena's illustrated backdrop with grounded 2.5D depth:
    /// - Keeps the real stage artwork visible and subtly separates it from foreground fighters
    /// - Adds camera-reactive parallax to the backdrop so the stage feels alive
    /// - Adds dynamic grounded contact shadows beneath both fighters
    /// - Adds subtle stage-matched atmospheric haze, edge vignette, and floating motes
    /// </summary>
    public class ArenaStage : MonoBehaviour
    {
        private struct StageMood
        {
            public Color BackdropTint;
            public Color HazeColor;
            public Color MoteColor;
            public Color CameraColor;
            public float MoteRiseSpeed;
        }

        private Transform _backdrop;
        private Vector3 _backdropBasePos;
        private Camera _cam;
        private Transform _player;
        private Transform _enemy;
        private Transform _playerShadow;
        private Transform _enemyShadow;
        private SpriteRenderer _playerShadowSr;
        private SpriteRenderer _enemyShadowSr;
        private StageMood _mood;

        private const int MoteCount = 18;
        private Transform[] _motes;
        private SpriteRenderer[] _moteSrs;
        private Vector3[] _moteVel;
        private float[] _motePhase;

        private static Sprite _softCircleSprite;
        private static Sprite _gradientSprite;

        private void Start()
        {
            _cam = Camera.main;
            _mood = GetMoodForScene(gameObject.scene.name);

            if (_cam != null)
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = _mood.CameraColor;
            }

            SetupBackdrop();
            SetupAtmosphericDepth();
            SetupFighterShadows();
            SetupAmbientMotes();
        }

        private void LateUpdate()
        {
            // 1. Subtle camera-reactive parallax on the background
            if (_backdrop != null && _cam != null)
            {
                Vector3 camPos = _cam.transform.position;
                _backdrop.position = new Vector3(
                    _backdropBasePos.x - camPos.x * 0.08f,
                    _backdropBasePos.y - camPos.y * 0.04f,
                    _backdropBasePos.z
                );
            }

            // 2. Grounded contact shadows track fighters cleanly
            if (_player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
                if (p != null) _player = p.transform;
            }
            if (_enemy == null)
            {
                var e = GameObject.FindGameObjectWithTag("Enemy") ?? GameObject.Find("Enemy");
                if (e != null) _enemy = e.transform;
            }

            UpdateShadow(_player, _playerShadow, _playerShadowSr);
            UpdateShadow(_enemy, _enemyShadow, _enemyShadowSr);

            // 3. Gentle ambient motes
            UpdateMotes();
        }

        private void SetupBackdrop()
        {
            var renderers = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || sr.sprite == null) continue;
                string n = (sr.gameObject.name + " " + sr.sprite.name).ToUpperInvariant();
                bool isFighter = sr.GetComponent<PlayerController>() != null
                    || sr.GetComponent<EnemyAIController>() != null
                    || (sr.transform.parent != null && (sr.transform.parent.GetComponent<PlayerController>() != null || sr.transform.parent.GetComponent<EnemyAIController>() != null));

                if (!isFighter && (n.Contains("BG") || n.Contains("BACKGROUND") || sr.bounds.size.x > 11f))
                {
                    sr.enabled = true;
                    sr.color = _mood.BackdropTint;
                    sr.sortingOrder = -20;
                    _backdrop = sr.transform;
                    _backdropBasePos = _backdrop.position;
                    break;
                }
            }
        }

        private void SetupAtmosphericDepth()
        {
            // Subtle horizon haze behind fighters so characters read crisply against detailed backgrounds
            var hazeGo = new GameObject("StageHorizonHaze");
            hazeGo.transform.SetParent(transform, false);
            hazeGo.transform.position = new Vector3(0f, -0.8f, 2f);
            hazeGo.transform.localScale = new Vector3(26f, 4.8f, 1f);
            var hazeSr = hazeGo.AddComponent<SpriteRenderer>();
            hazeSr.sprite = GetVerticalGradientSprite();
            hazeSr.color = _mood.HazeColor;
            hazeSr.sortingOrder = -5;

            // Subtle dark floor grounding band at the bottom edge
            var floorGlow = new GameObject("StageFloorDepth");
            floorGlow.transform.SetParent(transform, false);
            floorGlow.transform.position = new Vector3(0f, -3.1f, 1f);
            floorGlow.transform.localScale = new Vector3(26f, 3.4f, 1f);
            var floorSr = floorGlow.AddComponent<SpriteRenderer>();
            floorSr.sprite = GetVerticalGradientSprite();
            floorSr.color = new Color(0.02f, 0.02f, 0.03f, 0.55f);
            floorSr.sortingOrder = -4;
        }

        private void SetupFighterShadows()
        {
            Sprite shadowSprite = GetSoftCircleSprite();

            var pGo = new GameObject("PlayerContactShadow");
            pGo.transform.SetParent(transform, false);
            _playerShadow = pGo.transform;
            _playerShadowSr = pGo.AddComponent<SpriteRenderer>();
            _playerShadowSr.sprite = shadowSprite;
            _playerShadowSr.color = new Color(0f, 0f, 0f, 0.45f);
            _playerShadowSr.sortingOrder = 2;

            var eGo = new GameObject("EnemyContactShadow");
            eGo.transform.SetParent(transform, false);
            _enemyShadow = eGo.transform;
            _enemyShadowSr = eGo.AddComponent<SpriteRenderer>();
            _enemyShadowSr.sprite = shadowSprite;
            _enemyShadowSr.color = new Color(0f, 0f, 0f, 0.45f);
            _enemyShadowSr.sortingOrder = 2;
        }

        private static void UpdateShadow(Transform fighter, Transform shadow, SpriteRenderer sr)
        {
            if (shadow == null || sr == null) return;
            if (fighter == null)
            {
                sr.enabled = false;
                return;
            }

            sr.enabled = true;
            const float groundFootY = -2.42f;
            float heightAboveGround = Mathf.Max(0f, fighter.position.y - (-1.35f));
            float scaleFactor = Mathf.Clamp(1f - heightAboveGround * 0.16f, 0.45f, 1f);
            shadow.position = new Vector3(fighter.position.x, groundFootY, 0f);
            shadow.localScale = new Vector3(1.55f * scaleFactor, 0.34f * scaleFactor, 1f);
            sr.color = new Color(0f, 0f, 0f, 0.46f * scaleFactor);
        }

        private void SetupAmbientMotes()
        {
            Sprite moteSprite = GetSoftCircleSprite();
            _motes = new Transform[MoteCount];
            _moteSrs = new SpriteRenderer[MoteCount];
            _moteVel = new Vector3[MoteCount];
            _motePhase = new float[MoteCount];

            for (int i = 0; i < MoteCount; i++)
            {
                var go = new GameObject($"StageMote_{i}");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(Random.Range(-7f, 7f), Random.Range(-2.5f, 3.5f), 0f);
                float size = Random.Range(0.04f, 0.11f);
                go.transform.localScale = new Vector3(size, size, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = moteSprite;
                sr.color = _mood.MoteColor;
                sr.sortingOrder = 3;

                _motes[i] = go.transform;
                _moteSrs[i] = sr;
                _moteVel[i] = new Vector3(Random.Range(-0.22f, 0.22f), _mood.MoteRiseSpeed * Random.Range(0.6f, 1.3f), 0f);
                _motePhase[i] = Random.Range(0f, Mathf.PI * 2f);
            }
        }

        private void UpdateMotes()
        {
            if (_motes == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i] == null) continue;
                Vector3 pos = _motes[i].position + _moteVel[i] * dt;
                pos.x += Mathf.Sin(t * 1.4f + _motePhase[i]) * 0.12f * dt;

                if (pos.y > 4.0f) pos.y = -2.6f;
                else if (pos.y < -2.6f) pos.y = 4.0f;
                if (pos.x > 7.5f) pos.x = -7.5f;
                else if (pos.x < -7.5f) pos.x = 7.5f;

                _motes[i].position = pos;

                Color c = _mood.MoteColor;
                c.a = _mood.MoteColor.a * (0.55f + 0.45f * Mathf.Sin(t * 2.2f + _motePhase[i]));
                _moteSrs[i].color = c;
            }
        }

        private static StageMood GetMoodForScene(string sceneName)
        {
            string s = (sceneName ?? "").ToUpperInvariant();
            if (s.Contains("CATWALK"))
            {
                return new StageMood
                {
                    BackdropTint = new Color(0.84f, 0.89f, 0.96f, 1f),
                    HazeColor = new Color(0.06f, 0.14f, 0.20f, 0.34f),
                    MoteColor = new Color(0.45f, 0.90f, 1f, 0.32f),
                    CameraColor = new Color(0.03f, 0.05f, 0.08f, 1f),
                    MoteRiseSpeed = 0.28f
                };
            }
            if (s.Contains("FURNACE"))
            {
                return new StageMood
                {
                    BackdropTint = new Color(0.92f, 0.84f, 0.80f, 1f),
                    HazeColor = new Color(0.22f, 0.08f, 0.04f, 0.36f),
                    MoteColor = new Color(1f, 0.52f, 0.16f, 0.45f),
                    CameraColor = new Color(0.06f, 0.03f, 0.02f, 1f),
                    MoteRiseSpeed = 0.65f
                };
            }
            if (s.Contains("OVERSEER"))
            {
                return new StageMood
                {
                    BackdropTint = new Color(0.88f, 0.86f, 0.92f, 1f),
                    HazeColor = new Color(0.14f, 0.05f, 0.12f, 0.32f),
                    MoteColor = new Color(1f, 0.35f, 0.30f, 0.35f),
                    CameraColor = new Color(0.04f, 0.03f, 0.06f, 1f),
                    MoteRiseSpeed = 0.32f
                };
            }
            // Scrap Ring default
            return new StageMood
            {
                BackdropTint = new Color(0.88f, 0.86f, 0.84f, 1f),
                HazeColor = new Color(0.14f, 0.10f, 0.07f, 0.32f),
                MoteColor = new Color(1f, 0.78f, 0.45f, 0.32f),
                CameraColor = new Color(0.04f, 0.04f, 0.05f, 1f),
                MoteRiseSpeed = 0.24f
            };
        }

        private static Sprite GetSoftCircleSprite()
        {
            if (_softCircleSprite != null) return _softCircleSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(d));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _softCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _softCircleSprite;
        }

        private static Sprite GetVerticalGradientSprite()
        {
            if (_gradientSprite != null) return _gradientSprite;
            const int h = 32;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            var pixels = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                float a = Mathf.Sin(t * Mathf.PI);
                pixels[y * 2] = new Color(1f, 1f, 1f, a);
                pixels[y * 2 + 1] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _gradientSprite = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 2f);
            return _gradientSprite;
        }
    }
}
