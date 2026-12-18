using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

namespace IronCircuit.Effects
{
    public enum TransitionType 
    { 
        Fade, 
        Glitch, 
        Wipe, 
        Flash, 
        CircleWipe 
    }

    /// <summary>
    /// Singleton for managing premium scene transitions.
    /// </summary>
    public class SceneTransitionManager : MonoBehaviour
    {
        public static SceneTransitionManager Instance { get; private set; }

        private Canvas _transitionCanvas;
        private Image _overlayImage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupCanvas();
        }

        private void SetupCanvas()
        {
            _transitionCanvas = new GameObject("TransitionCanvas").AddComponent<Canvas>();
            _transitionCanvas.transform.SetParent(transform);
            _transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _transitionCanvas.sortingOrder = 10000; // Above everything

            _transitionCanvas.gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            GameObject imgObj = new GameObject("OverlayImage");
            imgObj.transform.SetParent(_transitionCanvas.transform, false);
            
            _overlayImage = imgObj.AddComponent<Image>();
            _overlayImage.color = new Color(0, 0, 0, 0); // Transparent by default
            _overlayImage.raycastTarget = false;

            RectTransform rect = imgObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
        }

        /// <summary>
        /// Transitions to a new scene using the specified effect.
        /// </summary>
        public void TransitionToScene(string sceneName, TransitionType type, float duration = 1f)
        {
            StartCoroutine(TransitionRoutine(sceneName, type, duration));
        }

        private IEnumerator TransitionRoutine(string sceneName, TransitionType type, float duration)
        {
            _overlayImage.raycastTarget = true;

            // PLAY OUT TRANSITION
            yield return StartCoroutine(PlayOutTransition(type, duration / 2f));

            // LOAD SCENE
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            // PLAY IN TRANSITION
            yield return StartCoroutine(PlayInTransition(type, duration / 2f));

            _overlayImage.raycastTarget = false;
        }

        private IEnumerator PlayOutTransition(TransitionType type, float duration)
        {
            float elapsed = 0f;
            
            switch (type)
            {
                case TransitionType.Fade:
                    _overlayImage.color = new Color(0, 0, 0, 0);
                    while (elapsed < duration)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        _overlayImage.color = new Color(0, 0, 0, Mathf.Lerp(0f, 1f, elapsed / duration));
                        yield return null;
                    }
                    break;
                case TransitionType.Glitch:
                    // Cyberpunk glitch: rapid color toggle
                    float glitchTime = 0.3f;
                    while (elapsed < glitchTime)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        int rand = Random.Range(0, 3);
                        _overlayImage.color = rand == 0 ? Color.cyan : (rand == 1 ? Color.magenta : Color.black);
                        yield return new WaitForSecondsRealtime(0.05f);
                    }
                    _overlayImage.color = Color.black;
                    break;
                case TransitionType.Flash:
                    _overlayImage.color = new Color(1, 1, 1, 0);
                    while (elapsed < duration)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        _overlayImage.color = new Color(1, 1, 1, Mathf.Lerp(0f, 1f, elapsed / duration));
                        yield return null;
                    }
                    break;
                default:
                    // Fallback to fade
                    _overlayImage.color = Color.black;
                    yield return new WaitForSecondsRealtime(duration);
                    break;
            }
        }

        private IEnumerator PlayInTransition(TransitionType type, float duration)
        {
            float elapsed = 0f;
            
            switch (type)
            {
                case TransitionType.Fade:
                    _overlayImage.color = Color.black;
                    while (elapsed < duration)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        _overlayImage.color = new Color(0, 0, 0, Mathf.Lerp(1f, 0f, elapsed / duration));
                        yield return null;
                    }
                    break;
                case TransitionType.Glitch:
                    _overlayImage.color = Color.black;
                    while (elapsed < duration)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        _overlayImage.color = new Color(0, 0, 0, Mathf.Lerp(1f, 0f, elapsed / duration));
                        yield return null;
                    }
                    break;
                case TransitionType.Flash:
                    _overlayImage.color = Color.white;
                    while (elapsed < duration)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        _overlayImage.color = new Color(1, 1, 1, Mathf.Lerp(1f, 0f, elapsed / duration));
                        yield return null;
                    }
                    break;
                default:
                    // Fallback to fade
                    _overlayImage.color = new Color(0, 0, 0, 0);
                    yield return null;
                    break;
            }
            
            _overlayImage.color = new Color(0, 0, 0, 0);
        }
    }
}
