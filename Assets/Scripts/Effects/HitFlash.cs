using System.Collections;
using UnityEngine;

/// <summary>
/// Provides a brief flash effect on a character sprite when they take damage.
/// Requires a SpriteRenderer.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class HitFlash : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The health system to listen to for damage events.")]
    [SerializeField] private HealthSystem _healthSystem;

    [Header("Settings")]
    [Tooltip("How long the flash stays active.")]
    [SerializeField] private float _flashDuration = 0.1f;
    [Tooltip("The color to flash (usually white or red).")]
    [SerializeField] private Color _flashColor = Color.white;

    private SpriteRenderer _spriteRenderer;
    private Material _originalMaterial;
    private Color _originalColor;
    private Coroutine _flashCoroutine;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _originalColor = _spriteRenderer.color;

        if (_healthSystem == null)
            _healthSystem = GetComponentInParent<HealthSystem>();
    }

    private void Start()
    {
        if (_healthSystem != null)
        {
            _healthSystem.OnDamaged += Flash;
        }
    }

    private void OnDestroy()
    {
        if (_healthSystem != null)
        {
            _healthSystem.OnDamaged -= Flash;
        }
    }

    /// <summary>
    /// Triggers the visual flash effect.
    /// </summary>
    public void Flash()
    {
        if (_flashCoroutine != null)
        {
            StopCoroutine(_flashCoroutine);
        }
        _flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        // Simple color flash approach (for more complex games, swap a material/shader)
        _spriteRenderer.color = _flashColor;
        
        yield return new WaitForSeconds(_flashDuration);
        
        _spriteRenderer.color = _originalColor;
    }
}
