using UnityEngine;

namespace IronCircuit.Effects
{
    /// <summary>
    /// Advanced fight camera that dynamically frames both fighters.
    /// Compatible with screen shake and special move camera overrides.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [Header("Targets")]
        [Tooltip("The player character transform.")]
        [SerializeField] private Transform _playerTarget;
        
        [Tooltip("The enemy character transform.")]
        [SerializeField] private Transform _enemyTarget;

        [Header("Dynamic Framing Settings")]
        [SerializeField] private float _minOrthoSize = 4f;
        [SerializeField] private float _maxOrthoSize = 6f;
        [SerializeField] private float _smoothSpeed = 5f;
        
        [Tooltip("Offset bias towards the player (e.g., 0.6 = 60% towards player).")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float _playerBias = 0.6f;

        [Header("Camera Bounds")]
        [SerializeField] private float _minX = -10f;
        [SerializeField] private float _maxX = 10f;
        [SerializeField] private float _minY = 0f;
        [SerializeField] private float _maxY = 5f;

        private Camera _cam;
        private Vector3 _velocity = Vector3.zero;
        private float _sizeVelocity = 0f;
        private Vector3 _basePosition;
        
        private Transform _overrideTarget;
        private bool _isCutsceneMode = false;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _basePosition = transform.position;
        }

        private void LateUpdate()
        {
            if (_isCutsceneMode && _overrideTarget != null)
            {
                HandleCutsceneTracking();
            }
            else if (_playerTarget != null && _enemyTarget != null)
            {
                HandleFightTracking();
            }

            // Apply camera shake vibration offset on top of tracking without contaminating base position!
            transform.position = _basePosition + ScreenShake.CurrentShakeOffset;
        }

        private void HandleFightTracking()
        {
            // Stable Fighting Game Framing:
            // Y is firmly anchored to the arena deck (0.2f) so the floor NEVER bobs or distorts!
            Vector3 diff = _enemyTarget.position - _playerTarget.position;
            Vector3 midpoint = _playerTarget.position + (diff * (1f - _playerBias));
            
            float targetX = Mathf.Clamp(midpoint.x, -2.5f, 2.5f);
            float targetY = 0.2f; // Locked arena height
            Vector3 targetPosition = new Vector3(targetX, targetY, _basePosition.z);

            _basePosition = Vector3.SmoothDamp(_basePosition, targetPosition, ref _velocity, 0.12f);

            // Stable fixed camera framing: no disorienting zoom pulses
            _cam.orthographicSize = Mathf.SmoothDamp(_cam.orthographicSize, 5.2f, ref _sizeVelocity, 0.15f);
        }

        private void HandleCutsceneTracking()
        {
            Vector3 targetPosition = new Vector3(_overrideTarget.position.x, _overrideTarget.position.y + 1f, _basePosition.z);
            
            targetPosition.x = Mathf.Clamp(targetPosition.x, _minX, _maxX);
            targetPosition.y = Mathf.Clamp(targetPosition.y, _minY, _maxY);

            _basePosition = Vector3.SmoothDamp(_basePosition, targetPosition, ref _velocity, 1f / _smoothSpeed);
        }

        /// <summary>
        /// Forces the camera to look at a specific target (e.g. during a cutscene).
        /// </summary>
        public void LookAt(Transform target, float duration)
        {
            _isCutsceneMode = true;
            _overrideTarget = target;
            
            // The duration parameter could be used to auto-return after a delay if needed.
            // For now, it stays in cutscene mode until ReturnToFight is called.
        }

        /// <summary>
        /// Returns the camera to normal dynamic fight tracking.
        /// </summary>
        public void ReturnToFight()
        {
            _isCutsceneMode = false;
            _overrideTarget = null;
        }
    }
}
