using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the visual round indicators (pips) that show how many rounds each fighter has won.
/// </summary>
public class RoundPipUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The pips showing player round wins (usually 2).")]
    [SerializeField] private Image[] _playerPips;
    [Tooltip("The pips showing enemy round wins (usually 2).")]
    [SerializeField] private Image[] _enemyPips;

    [Header("System References")]
    [Tooltip("The RoundManager that tracks round wins.")]
    [SerializeField] private RoundManager _roundManager;

    [Header("Settings")]
    [Tooltip("Color applied to a pip when the round is won.")]
    [SerializeField] private Color _wonColor = new Color(1f, 0.4f, 0f); // Neon Orange
    [Tooltip("Color applied to a pip when the round is not yet won.")]
    [SerializeField] private Color _emptyColor = new Color(0.2f, 0.2f, 0.2f); // Dark Grey

    private void Start()
    {
        if (_roundManager != null)
        {
            _roundManager.OnRoundEnd += HandleRoundEnd;
        }

        // Initial setup
        UpdatePips(0, 0);
    }

    private void OnDestroy()
    {
        if (_roundManager != null)
        {
            _roundManager.OnRoundEnd -= HandleRoundEnd;
        }
    }

    /// <summary>
    /// Triggered when a round ends to update the UI pips.
    /// </summary>
    private void HandleRoundEnd(int playerWins, int enemyWins)
    {
        UpdatePips(playerWins, enemyWins);
    }

    /// <summary>
    /// Colors the pips based on the number of won rounds.
    /// </summary>
    public void UpdatePips(int playerWins, int enemyWins)
    {
        // Update Player Pips
        if (_playerPips != null)
        {
            for (int i = 0; i < _playerPips.Length; i++)
            {
                if (_playerPips[i] != null)
                {
                    _playerPips[i].color = (i < playerWins) ? _wonColor : _emptyColor;
                }
            }
        }

        // Update Enemy Pips
        if (_enemyPips != null)
        {
            for (int i = 0; i < _enemyPips.Length; i++)
            {
                if (_enemyPips[i] != null)
                {
                    _enemyPips[i].color = (i < enemyWins) ? _wonColor : _emptyColor;
                }
            }
        }
    }
}
