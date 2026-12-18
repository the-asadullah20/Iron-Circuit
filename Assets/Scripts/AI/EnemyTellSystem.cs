using UnityEngine;
using System;
using System.Collections;

public class EnemyTellSystem : MonoBehaviour
{
    [Header("Settings")]
    public float tellDuration = 1.0f;
    public bool isTelegraphing;
    public bool isCounterStance; // Used for Sable

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _tellColor = Color.yellow;
    [SerializeField] private Color _counterColor = new Color(1f, 0.5f, 0f);

    public event Action OnTellStart;
    public event Action OnTellEnd;

    private Coroutine _tellCoroutine;

    /// <summary>
    /// Starts the telegraph visual effect before a special attack.
    /// </summary>
    public void StartTell()
    {
        if (isTelegraphing) return;
        
        isTelegraphing = true;
        OnTellStart?.Invoke();
        
        _tellCoroutine = StartCoroutine(TellRoutine());
    }

    private IEnumerator TellRoutine()
    {
        Color originalColor = _spriteRenderer != null ? _spriteRenderer.color : Color.white;
        Color targetColor = isCounterStance ? _counterColor : _tellColor;

        float elapsed = 0f;
        while (elapsed < tellDuration)
        {
            if (_spriteRenderer != null)
            {
                // Flashing effect
                float lerp = Mathf.PingPong(Time.time * 10f, 1f);
                _spriteRenderer.color = Color.Lerp(originalColor, targetColor, lerp);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (_spriteRenderer != null) _spriteRenderer.color = originalColor;
        
        isTelegraphing = false;
        OnTellEnd?.Invoke();
    }

    /// <summary>
    /// Forcefully interrupts the tell (e.g. if the enemy is stunned).
    /// </summary>
    public void InterruptTell()
    {
        if (!isTelegraphing) return;

        if (_tellCoroutine != null) StopCoroutine(_tellCoroutine);
        if (_spriteRenderer != null) _spriteRenderer.color = Color.white; // Reset to default

        isTelegraphing = false;
        isCounterStance = false;
    }
}
