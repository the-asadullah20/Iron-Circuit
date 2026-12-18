using UnityEngine;
using System.Collections.Generic;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Singleton manager for handling visual effects on demand.
    /// Utilizes object pooling for performance.
    /// Premium Anime Neon-Noir aesthetic.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }

        [Header("Neon-Noir Palette")]
        public Color ColorOrange = new Color(1f, 0.42f, 0.21f); // #FF6B35
        public Color ColorBlue = new Color(0f, 0.83f, 1f);     // #00D4FF
        public Color ColorRed = new Color(1f, 0.09f, 0.27f);   // #FF1744
        public Color ColorPurple = new Color(0.88f, 0.25f, 0.98f); // #E040FB

        [Header("Pool Settings")]
        [SerializeField] private int _poolSize = 20;
        public int PoolSize => _poolSize;

        // Simple pooling dictionaries
        private Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private GameObject GetPooledObject(string key)
        {
            if (!_pools.ContainsKey(key))
            {
                _pools[key] = new Queue<GameObject>();
            }

            if (_pools[key].Count > 0)
            {
                var obj = _pools[key].Dequeue();
                if (obj != null)
                {
                    obj.SetActive(true);
                    return obj;
                }
            }

            var newObj = new GameObject($"VFX_{key}");
            newObj.transform.SetParent(transform);
            return newObj;
        }

        private void ReturnToPool(string key, GameObject obj, float delay)
        {
            StartCoroutine(ReturnRoutine(key, obj, delay));
        }

        private System.Collections.IEnumerator ReturnRoutine(string key, GameObject obj, float delay)
        {
            yield return new WaitForSeconds(delay);
            obj.SetActive(false);
            if (_pools.ContainsKey(key))
            {
                _pools[key].Enqueue(obj);
            }
        }

        /// <summary>
        /// Spawns a burst of bright particles radiating outward.
        /// </summary>
        public void SpawnHitSparks(Vector3 position, Color color)
        {
            var obj = GetPooledObject("HitSparks");
            obj.transform.position = position;

            var ps = obj.GetComponent<ParticleSystem>();
            if (ps == null)
            {
                ps = obj.AddComponent<ParticleSystem>();
                var renderer = obj.GetComponent<ParticleSystemRenderer>();
                renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 2f;
                
                var main = ps.main;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = 0.3f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 25f);
                main.startSize = 0.1f;
                
                var emission = ps.emission;
                emission.rateOverTime = 0;
                emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 15, 20) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.1f;
            }

            var m = ps.main;
            m.startColor = color;
            ps.Play();

            ReturnToPool("HitSparks", obj, 0.5f);
        }

        /// <summary>
        /// Large shockwave ring + screen distortion feel.
        /// </summary>
        public void SpawnHeavyImpact(Vector3 position)
        {
            // Placeholder for premium heavy impact logic
            var obj = GetPooledObject("HeavyImpact");
            obj.transform.position = position;
            // Add custom scaling animation/distortion material logic here
            ReturnToPool("HeavyImpact", obj, 1f);
        }

        /// <summary>
        /// Fading ghost sprite at position.
        /// </summary>
        public void SpawnDashTrail(Vector3 position, Color color)
        {
            // Usually handled by AfterImageEffect, but provided here as requested
            var obj = GetPooledObject("DashTrail");
            obj.transform.position = position;
            var sr = obj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = obj.AddComponent<SpriteRenderer>();
            sr.color = new Color(color.r, color.g, color.b, 0.5f);
            ReturnToPool("DashTrail", obj, 0.3f);
        }

        /// <summary>
        /// MASSIVE burst: shockwave + sparks + screen flash.
        /// </summary>
        public void SpawnKOExplosion(Vector3 position)
        {
            SpawnHitSparks(position, ColorRed);
            SpawnHitSparks(position, ColorOrange);
            SpawnHeavyImpact(position);
            // Flash screen logic would go here
        }

        /// <summary>
        /// Bright white circular flash expanding outward.
        /// </summary>
        public void SpawnParryFlash(Vector3 position)
        {
            var obj = GetPooledObject("ParryFlash");
            obj.transform.position = position;
            // Setup parry flash visual
            ReturnToPool("ParryFlash", obj, 0.4f);
        }

        /// <summary>
        /// Persistent swirling energy particles around character.
        /// </summary>
        public void SpawnOverclockAura(Transform parent)
        {
            // Attach a looping particle system to the parent
        }

        /// <summary>
        /// Glowing line trail between points.
        /// </summary>
        public void SpawnNeonTrail(Vector3 from, Vector3 to, Color color)
        {
            var obj = GetPooledObject("NeonTrail");
            var lr = obj.GetComponent<LineRenderer>();
            if (lr == null)
            {
                lr = obj.AddComponent<LineRenderer>();
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startWidth = 0.1f;
                lr.endWidth = 0f;
            }
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startColor = color;
            lr.endColor = new Color(color.r, color.g, color.b, 0f);
            
            ReturnToPool("NeonTrail", obj, 0.2f);
        }

        /// <summary>
        /// Subtle dark particles (not gory, stylized).
        /// </summary>
        public void SpawnBloodSplatter(Vector3 position)
        {
            var obj = GetPooledObject("BloodSplatter");
            obj.transform.position = position;
            // Particle setup for dark stylish blood
            ReturnToPool("BloodSplatter", obj, 1f);
        }
    }
}
