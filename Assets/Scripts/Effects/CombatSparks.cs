using UnityEngine;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Small pooled spark burst for blade clashes and landings.
    /// Reuses a fixed set of renderers so hits do not allocate.
    /// </summary>
    public class CombatSparks : MonoBehaviour
    {
        const int PoolSize = 24;

        struct Spark
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Life;
            public float Duration;
            public Color Color;
        }

        static CombatSparks _instance;
        static Sprite _sprite;
        Spark[] _sparks;
        int _cursor;

        public static void Burst(Vector3 position, Color color, int count)
        {
            if (_instance == null)
            {
                var go = new GameObject("CombatSparks");
                _instance = go.AddComponent<CombatSparks>();
                DontDestroyOnLoad(go);
            }
            _instance.Emit(position, color, count);
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _sparks = new Spark[PoolSize];
            Sprite sprite = CreateSparkSprite();
            for (int i = 0; i < PoolSize; i++)
            {
                var spark = new GameObject("Spark");
                spark.transform.SetParent(transform, false);
                var renderer = spark.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 40;
                renderer.enabled = false;
                _sparks[i].Transform = spark.transform;
                _sparks[i].Renderer = renderer;
            }
        }

        void Emit(Vector3 position, Color color, int count)
        {
            count = Mathf.Clamp(count, 1, 8);
            for (int i = 0; i < count; i++)
            {
                ref Spark spark = ref _sparks[_cursor];
                _cursor = (_cursor + 1) % PoolSize;
                float angle = Random.Range(-70f, 70f) * Mathf.Deg2Rad;
                float speed = Random.Range(1.4f, 3.2f);
                spark.Velocity = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f) * speed;
                spark.Life = spark.Duration = Random.Range(0.08f, 0.16f);
                spark.Color = color;
                spark.Transform.position = position;
                spark.Transform.localScale = Vector3.one * Random.Range(0.35f, 0.7f);
                spark.Renderer.enabled = true;
                spark.Renderer.color = color;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (!_sparks[i].Renderer.enabled) continue;
                _sparks[i].Life -= dt;
                if (_sparks[i].Life <= 0f)
                {
                    _sparks[i].Renderer.enabled = false;
                    continue;
                }
                _sparks[i].Transform.position += _sparks[i].Velocity * dt;
                _sparks[i].Velocity *= 0.9f;
                Color c = _sparks[i].Color;
                c.a *= Mathf.Clamp01(_sparks[i].Life / _sparks[i].Duration);
                _sparks[i].Renderer.color = c;
            }
        }

        static Sprite CreateSparkSprite()
        {
            if (_sprite != null) return _sprite;
            const int s = 8;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pix = new Color[s * s];
            var center = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs(x - center) / center + Mathf.Abs(y - center) / center;
                    pix[x + y * s] = new Color(1f, 1f, 1f, Mathf.Clamp01(1.2f - d));
                }
            }
            tex.SetPixels(pix);
            tex.Apply(false, true);
            _sprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return _sprite;
        }
    }
}
