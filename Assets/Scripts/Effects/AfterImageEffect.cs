using UnityEngine;
using System.Collections.Generic;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Creates anime-style ghost/after-image trails during movement (e.g. dash).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AfterImageEffect : MonoBehaviour
    {
        [Header("After-Image Settings")]
        [SerializeField] private int _maxAfterImages = 5;
        [SerializeField] private float _spawnInterval = 0.05f;
        [SerializeField] private float _fadeTime = 0.3f;
        
        [Header("Colors")]
        [SerializeField] private Color _normalDashColor = new Color(0f, 0.83f, 1f); // Electric Blue #00D4FF
        [SerializeField] private Color _overclockDashColor = new Color(1f, 0.09f, 0.27f); // Red #FF1744

        private SpriteRenderer _mainRenderer;
        private List<AfterImageGhost> _pool;
        private bool _isActive;
        private float _timeSinceLastSpawn;
        private bool _isOverclocked;

        private class AfterImageGhost
        {
            public GameObject Object;
            public SpriteRenderer Renderer;
            public float Timer;
            public bool Active;
        }

        private void Awake()
        {
            _mainRenderer = GetComponent<SpriteRenderer>();
            _pool = new List<AfterImageGhost>();

            for (int i = 0; i < _maxAfterImages; i++)
            {
                var ghostObj = new GameObject($"AfterImage_{i}");
                ghostObj.transform.SetParent(transform.parent); // Same level as character
                ghostObj.SetActive(false);

                var sr = ghostObj.AddComponent<SpriteRenderer>();
                sr.sortingLayerID = _mainRenderer.sortingLayerID;
                sr.sortingOrder = _mainRenderer.sortingOrder - 1; // Behind character
                sr.material = new Material(Shader.Find("Sprites/Default")); // Basic material

                _pool.Add(new AfterImageGhost
                {
                    Object = ghostObj,
                    Renderer = sr,
                    Timer = 0f,
                    Active = false
                });
            }
        }

        private void Update()
        {
            // Process active ghosts fading out
            foreach (var ghost in _pool)
            {
                if (ghost.Active)
                {
                    ghost.Timer -= Time.deltaTime;
                    if (ghost.Timer <= 0f)
                    {
                        ghost.Active = false;
                        ghost.Object.SetActive(false);
                    }
                    else
                    {
                        // Calculate fade and shrink
                        float ratio = ghost.Timer / _fadeTime;
                        Color c = ghost.Renderer.color;
                        c.a = ratio;
                        ghost.Renderer.color = c;
                        
                        float scale = Mathf.Lerp(0.8f, 1.0f, ratio);
                        ghost.Object.transform.localScale = new Vector3(scale, scale, 1f);
                    }
                }
            }

            if (!_isActive) return;

            // Spawn new ghost based on interval
            _timeSinceLastSpawn += Time.deltaTime;
            if (_timeSinceLastSpawn >= _spawnInterval)
            {
                SpawnGhost();
                _timeSinceLastSpawn = 0f;
            }
        }

        private void SpawnGhost()
        {
            AfterImageGhost availableGhost = null;
            foreach (var ghost in _pool)
            {
                if (!ghost.Active)
                {
                    availableGhost = ghost;
                    break;
                }
            }

            if (availableGhost != null)
            {
                availableGhost.Active = true;
                availableGhost.Timer = _fadeTime;
                
                availableGhost.Object.transform.position = transform.position;
                availableGhost.Object.transform.rotation = transform.rotation;
                availableGhost.Object.transform.localScale = transform.localScale;
                
                availableGhost.Renderer.sprite = _mainRenderer.sprite;
                availableGhost.Renderer.flipX = _mainRenderer.flipX;
                availableGhost.Renderer.flipY = _mainRenderer.flipY;
                
                Color c = _isOverclocked ? _overclockDashColor : _normalDashColor;
                c.a = 1f;
                availableGhost.Renderer.color = c;
                
                availableGhost.Object.SetActive(true);
            }
        }

        /// <summary>
        /// Begins spawning after-images.
        /// </summary>
        public void StartTrail(bool overclocked = false)
        {
            _isActive = true;
            _isOverclocked = overclocked;
            _timeSinceLastSpawn = _spawnInterval; // Spawn one immediately
        }

        /// <summary>
        /// Stops spawning new after-images. Existing ones will fade normally.
        /// </summary>
        public void StopTrail()
        {
            _isActive = false;
        }
    }
}
