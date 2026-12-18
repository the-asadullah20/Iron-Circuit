using UnityEngine;
using System.Collections.Generic;

namespace IronCircuit.Effects
{
    public enum DamagePopupType
    {
        Normal,
        Heavy,
        Special,
        Parry,
        Block,
        Combo
    }

    /// <summary>
    /// Self-contained high-performance floating damage numbers.
    /// Uses Camera World-To-Screen OnGUI rendering with ZERO TextMeshPro dependencies,
    /// permanently eliminating the Unity TMP Importer modal popup!
    /// </summary>
    public class DamageNumberPopup : MonoBehaviour
    {
        public static DamageNumberPopup Instance { get; private set; }

        private struct PopupItem
        {
            public Vector3 worldPos;
            public string text;
            public Color color;
            public int fontSize;
            public float timeRemaining;
            public float totalLife;
        }

        private List<PopupItem> _activePopups = new List<PopupItem>();
        private Camera _mainCam;
        private GUIStyle _style;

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

        private void Start()
        {
            _mainCam = Camera.main;
        }

        private void Update()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                var item = _activePopups[i];
                item.timeRemaining -= Time.deltaTime;
                // Float up slowly
                item.worldPos += Vector3.up * 1.8f * Time.deltaTime;

                if (item.timeRemaining <= 0f)
                {
                    _activePopups.RemoveAt(i);
                }
                else
                {
                    _activePopups[i] = item;
                }
            }
        }

        public void SpawnDamage(Vector3 position, float damage, DamagePopupType type)
        {
            if (_activePopups.Count > 15) _activePopups.RemoveAt(0);

            string txt = damage.ToString("0");
            Color col = Color.white;
            int sz = 20;

            switch (type)
            {
                case DamagePopupType.Normal:
                    txt = damage.ToString("0");
                    col = Color.white;
                    sz = 22;
                    break;
                case DamagePopupType.Heavy:
                    txt = $"{damage:0}!";
                    col = new Color(1f, 0.85f, 0.1f); // Bright yellow
                    sz = 28;
                    break;
                case DamagePopupType.Special:
                    txt = damage.ToString("0");
                    col = new Color(0.9f, 0.2f, 1f); // Neon purple
                    sz = 30;
                    break;
                case DamagePopupType.Block:
                    txt = damage > 0 ? damage.ToString("0") : "0";
                    col = new Color(0.4f, 0.8f, 1f); // Guard cyan
                    sz = 18;
                    break;
                case DamagePopupType.Parry:
                    txt = "0";
                    col = new Color(0.1f, 1f, 0.8f);
                    sz = 22;
                    break;
                case DamagePopupType.Combo:
                    txt = damage.ToString("0");
                    col = new Color(1f, 0.5f, 0.1f);
                    sz = 24;
                    break;
            }

            Vector3 spawnPos = position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.2f, 0.6f), 0f);
            _activePopups.Add(new PopupItem
            {
                worldPos = spawnPos,
                text = txt,
                color = col,
                fontSize = sz,
                timeRemaining = 0.85f,
                totalLife = 0.85f
            });
        }

        public void SpawnCustom(Vector3 position, string text, Color color, int fontSize = 28)
        {
            if (_activePopups.Count > 15) _activePopups.RemoveAt(0);
            _activePopups.Add(new PopupItem
            {
                worldPos = position,
                text = text,
                color = color,
                fontSize = fontSize,
                timeRemaining = 1.2f,
                totalLife = 1.2f
            });
        }

        private void OnGUI()
        {
            if (_activePopups.Count == 0) return;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            foreach (var item in _activePopups)
            {
                Vector3 screenPos = _mainCam.WorldToScreenPoint(item.worldPos);
                if (screenPos.z < 0) continue; // Behind camera

                float guiY = Screen.height - screenPos.y;
                float alpha = Mathf.Clamp01(item.timeRemaining / (item.totalLife * 0.4f));

                _style.fontSize = item.fontSize;

                // Draw black shadow for crisp clarity
                _style.normal.textColor = new Color(0f, 0f, 0f, alpha);
                GUI.Label(new Rect(screenPos.x - 79, guiY - 19, 160, 40), item.text, _style);
                GUI.Label(new Rect(screenPos.x - 81, guiY - 21, 160, 40), item.text, _style);

                // Draw bright colored text
                _style.normal.textColor = new Color(item.color.r, item.color.g, item.color.b, alpha);
                GUI.Label(new Rect(screenPos.x - 80, guiY - 20, 160, 40), item.text, _style);
            }
        }
    }
}
