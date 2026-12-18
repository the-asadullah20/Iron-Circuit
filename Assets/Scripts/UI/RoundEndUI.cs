using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Displays text events at the end of a round or match.
/// Animates text scaling and fades it out automatically.
/// </summary>
public class RoundEndUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private TextMeshProUGUI _resultText;
    [SerializeField] private TextMeshProUGUI _retryPromptText;

    [Header("System References")]
    [SerializeField] private RoundManager _roundManager;
    [SerializeField] private HealthSystem _playerHealth;
    [SerializeField] private HealthSystem _enemyHealth;

    [Header("Colors")]
    [SerializeField] private Color _winColor = new Color(1f, 0.4f, 0f); // Neon Orange
    [SerializeField] private Color _loseColor = new Color(0.6f, 0f, 0f); // Dark Red
    [SerializeField] private Color _neutralColor = Color.white;

    private void Start()
    {
        if (_panel != null) _panel.SetActive(false);
        if (_retryPromptText != null) _retryPromptText.gameObject.SetActive(false);

        if (_roundManager != null)
        {
            _roundManager.OnRoundStart += HandleRoundStart;
            _roundManager.OnRoundEnd += HandleRoundEnd;
            _roundManager.OnMatchEnd += HandleMatchEnd;
        }
        
        // Listen for KOs as a quick feedback before round logic fully completes
        if (_playerHealth != null) _playerHealth.OnKO += () => ShowText("KO!", _loseColor, 1.5f);
        if (_enemyHealth != null) _enemyHealth.OnKO += () => ShowText("KO!", _winColor, 1.5f);
    }

    private void OnDestroy()
    {
        if (_roundManager != null)
        {
            _roundManager.OnRoundStart -= HandleRoundStart;
            _roundManager.OnRoundEnd -= HandleRoundEnd;
            _roundManager.OnMatchEnd -= HandleMatchEnd;
        }
    }

    private void HandleRoundStart()
    {
        ShowText("FIGHT!", _neutralColor, 1.5f);
    }

    private void HandleRoundEnd(int playerWins, int enemyWins)
    {
        // Add specific round end logic if needed, but KO event usually handles the visual
    }

    private void HandleMatchEnd(bool playerWon)
    {
        if (playerWon)
        {
            ShowText("YOU WIN", _winColor, 4f);
        }
        else
        {
            ShowText("DEFEATED", _loseColor, 999f); // stays on screen
            if (_retryPromptText != null) _retryPromptText.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Displays large text with a scale animation.
    /// </summary>
    public void ShowText(string message, Color textColor, float duration)
    {
        if (_panel == null || _resultText == null) return;
        
        _panel.SetActive(true);
        _resultText.text = message;
        _resultText.color = textColor;

        StopAllCoroutines();
        StartCoroutine(AnimateTextRoutine(duration));
    }

    private IEnumerator AnimateTextRoutine(float duration)
    {
        _resultText.transform.localScale = Vector3.zero;

        // Pop in
        float t = 0;
        while (t < 0.2f)
        {
            t += Time.unscaledDeltaTime; // Use unscaled in case of hitstop
            _resultText.transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, t / 0.2f);
            yield return null;
        }

        // Wait
        yield return new WaitForSecondsRealtime(duration);

        // Hide
        if (_panel != null && duration < 100f) // Don't hide if it's meant to stay permanently (like Defeat)
        {
            _panel.SetActive(false);
        }
    }
}
