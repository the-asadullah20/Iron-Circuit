using UnityEngine;
using System.Collections;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Handles dramatic camera effects during special attacks and knockouts.
    /// Operates on the main camera without requiring Cinemachine dependencies.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SpecialMoveCamera : MonoBehaviour
    {
        [Header("Camera Settings")]
        [Tooltip("The camera used for the special effects.")]
        [SerializeField] private Camera _mainCamera;
        
        [Tooltip("Speed of the smooth lerp.")]
        [SerializeField] private float _lerpSpeed = 10f;
        public float LerpSpeed { get => _lerpSpeed; set => _lerpSpeed = value; }
        
        [Header("Effect Multipliers")]
        [SerializeField] private float _koZoomMultiplier = 0.6f;
        [SerializeField] private float _specialZoomMultiplier = 0.7f;
        [SerializeField] private float _tiltAngle = 1.5f;

        private float _defaultOrthoSize;
        private Vector3 _defaultPosition;
        private Quaternion _defaultRotation;

        private bool _isEffectActive = false;
        private Coroutine _currentSequence;

        private void Awake()
        {
            if (_mainCamera == null) _mainCamera = GetComponent<Camera>();
        }

        private void Start()
        {
            _defaultOrthoSize = _mainCamera.orthographicSize;
            _defaultPosition = _mainCamera.transform.localPosition;
            _defaultRotation = _mainCamera.transform.localRotation;
        }

        /// <summary>
        /// Smoothly zooms the camera to a focus point.
        /// </summary>
        public void ZoomIn(Vector3 focusPoint, float duration)
        {
            if (_currentSequence != null) StopCoroutine(_currentSequence);
            _currentSequence = StartCoroutine(ZoomRoutine(focusPoint, _defaultOrthoSize * _specialZoomMultiplier, _tiltAngle, duration));
        }

        /// <summary>
        /// Returns the camera to its default position and size.
        /// </summary>
        public void ZoomOut(float duration)
        {
            if (_currentSequence != null) StopCoroutine(_currentSequence);
            _currentSequence = StartCoroutine(ZoomRoutine(_defaultPosition, _defaultOrthoSize, 0f, duration));
        }

        /// <summary>
        /// Executes a dramatic slow zoom with tilt for a Knockout.
        /// </summary>
        public void KOCameraSequence(Vector3 focusPoint)
        {
            if (_currentSequence != null) StopCoroutine(_currentSequence);
            _currentSequence = StartCoroutine(KORoutine(focusPoint));
        }

        /// <summary>
        /// Executes a quick zoom in, hold, and zoom out for a special attack.
        /// </summary>
        public void SpecialAttackZoom(Vector3 focusPoint)
        {
            if (_currentSequence != null) StopCoroutine(_currentSequence);
            _currentSequence = StartCoroutine(SpecialAttackRoutine(focusPoint));
        }

        private IEnumerator ZoomRoutine(Vector3 targetPos, float targetSize, float targetZRotation, float duration)
        {
            _isEffectActive = true;
            float elapsed = 0f;

            Vector3 startPos = _mainCamera.transform.localPosition;
            float startSize = _mainCamera.orthographicSize;
            Quaternion startRot = _mainCamera.transform.localRotation;
            Quaternion targetRot = Quaternion.Euler(0, 0, targetZRotation);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                
                // Smooth step
                t = t * t * (3f - 2f * t);

                _mainCamera.transform.localPosition = Vector3.Lerp(startPos, targetPos, t);
                _mainCamera.orthographicSize = Mathf.Lerp(startSize, targetSize, t);
                _mainCamera.transform.localRotation = Quaternion.Lerp(startRot, targetRot, t);

                yield return null;
            }

            _mainCamera.transform.localPosition = targetPos;
            _mainCamera.orthographicSize = targetSize;
            _mainCamera.transform.localRotation = targetRot;
            
            if (targetSize == _defaultOrthoSize)
                _isEffectActive = false;
        }

        private IEnumerator KORoutine(Vector3 focusPoint)
        {
            _isEffectActive = true;

            // Shake and Zoom (Combining offset here or deferring to a screen shake script)
            yield return StartCoroutine(ZoomRoutine(focusPoint, _defaultOrthoSize * _koZoomMultiplier, _tiltAngle, 0.5f));
            
            // Hold
            yield return new WaitForSecondsRealtime(1.0f);
            
            // Zoom Out
            yield return StartCoroutine(ZoomRoutine(_defaultPosition, _defaultOrthoSize, 0f, 0.5f));
            
            _isEffectActive = false;
        }

        private IEnumerator SpecialAttackRoutine(Vector3 focusPoint)
        {
            _isEffectActive = true;

            // Quick zoom in
            yield return StartCoroutine(ZoomRoutine(focusPoint, _defaultOrthoSize * _specialZoomMultiplier, _tiltAngle, 0.2f));
            
            // Hold
            yield return new WaitForSecondsRealtime(0.3f);
            
            // Zoom out
            yield return StartCoroutine(ZoomRoutine(_defaultPosition, _defaultOrthoSize, 0f, 0.2f));
            
            _isEffectActive = false;
        }
    }
}
