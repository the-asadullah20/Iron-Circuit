using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Displays the pre-fight VS screen with sliding name animations.
/// Automatically hides after a short duration.
/// </summary>
public class FightIntroUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject _introPanel;
    [SerializeField] private TextMeshProUGUI _playerNameText;
    [SerializeField] private TextMeshProUGUI _opponentNameText;
    [SerializeField] private TextMeshProUGUI _arenaNameText;
    [SerializeField] private RectTransform _playerTextRect;
    [SerializeField] private RectTransform _opponentTextRect;

    [Header("Settings")]
    [Tooltip("Opponent data to retrieve name from.")]
    [SerializeField] private OpponentData _opponentData;
    [Tooltip("How long to wait before sliding out/hiding.")]
    [SerializeField] private float _displayDuration = 2f;
    [Tooltip("Speed of the sliding animation.")]
    [SerializeField] private float _slideSpeed = 5f;

    private void Start()
    {
        if (_playerNameText != null) _playerNameText.text = "Kade";
        if (_opponentNameText != null && _opponentData != null)
        {
            _opponentNameText.text = _opponentData.opponentName;
        }

        // Basic arena name handling (could be pulled from ArenaSetup dynamically)
        if (_arenaNameText != null) _arenaNameText.text = "THE SCRAP RING";

        StartCoroutine(IntroSequence());
    }

    /// <summary>
    /// Controls the sliding in, pausing, and hiding of the VS screen.
    /// </summary>
    private IEnumerator IntroSequence()
    {
        if (_introPanel == null) yield break;

        _introPanel.SetActive(true);

        Vector2 playerTarget = _playerTextRect.anchoredPosition;
        Vector2 opponentTarget = _opponentTextRect.anchoredPosition;

        // Start them off-screen
        _playerTextRect.anchoredPosition = new Vector2(-1000f, playerTarget.y);
        _opponentTextRect.anchoredPosition = new Vector2(1000f, opponentTarget.y);

        // Slide In
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * _slideSpeed;
            _playerTextRect.anchoredPosition = Vector2.Lerp(_playerTextRect.anchoredPosition, playerTarget, t);
            _opponentTextRect.anchoredPosition = Vector2.Lerp(_opponentTextRect.anchoredPosition, opponentTarget, t);
            yield return null;
        }

        // Wait
        yield return new WaitForSeconds(_displayDuration);

        // Slide Out / Hide (could just hide, but let's just deactivate for simplicity)
        _introPanel.SetActive(false);
    }
}
