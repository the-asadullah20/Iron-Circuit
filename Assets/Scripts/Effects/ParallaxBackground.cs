using UnityEngine;

/// <summary>
/// Creates an illusion of depth by moving background layers at different speeds relative to the camera.
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [Header("Layers & Settings")]
    [Tooltip("The background layers to move (ordered back to front).")]
    [SerializeField] private Transform[] _layers;
    [Tooltip("The speed multiplier for each layer (should match the array size).")]
    [SerializeField] private float[] _parallaxSpeeds;

    private Transform _cameraTransform;
    private Vector3 _lastCameraPosition;

    private void Start()
    {
        if (Camera.main != null)
        {
            _cameraTransform = Camera.main.transform;
            _lastCameraPosition = _cameraTransform.position;
        }
        else
        {
            Debug.LogWarning("ParallaxBackground: Main camera not found.");
        }

        if (_layers.Length != _parallaxSpeeds.Length)
        {
            Debug.LogError("ParallaxBackground: The number of layers and speeds do not match!");
        }
    }

    private void LateUpdate()
    {
        if (_cameraTransform == null) return;

        // Calculate how much the camera moved since last frame
        Vector3 deltaMovement = _cameraTransform.position - _lastCameraPosition;

        // Move each layer based on its assigned parallax speed
        for (int i = 0; i < _layers.Length; i++)
        {
            if (_layers[i] == null) continue;

            float parallaxSpeed = (i < _parallaxSpeeds.Length) ? _parallaxSpeeds[i] : 0f;
            Vector3 targetPosition = _layers[i].position + new Vector3(deltaMovement.x * parallaxSpeed, deltaMovement.y * parallaxSpeed, 0);
            
            _layers[i].position = targetPosition;
        }

        _lastCameraPosition = _cameraTransform.position;
    }
}
