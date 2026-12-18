using System.Collections;
using UnityEngine;

/// <summary>
/// Manages the flow of a single fight, including best-of-three rounds, 
/// the round timer, and determining the winner.
/// </summary>
public class RoundManager : MonoBehaviour
{
    [Header("Round Settings")]
    [SerializeField] private int _roundsToWin = 2;
    [SerializeField] private float _roundTimeLimit = 60f;
    [SerializeField] private float _endRoundDelay = 2f;

    [Header("Fighter References")]
    [SerializeField] private HealthSystem _playerHealth;
    [SerializeField] private HealthSystem _enemyHealth;

    // State Tracking
    private int _playerRoundsWon = 0;
    private int _enemyRoundsWon = 0;
    private float _timeRemaining;
    private bool _isRoundActive = false;
    private bool _isMatchOver = false;

    // Events
    public delegate void RoundAction();
    public event RoundAction OnRoundStart;

    public delegate void RoundEndAction(int playerWins, int enemyWins);
    public event RoundEndAction OnRoundEnd;

    public delegate void MatchEndAction(bool playerWon);
    public event MatchEndAction OnMatchEnd;

    public delegate void TimerUpdateAction(float timeRemaining);
    public event TimerUpdateAction OnTimerUpdate;

    private void OnEnable()
    {
        if (_playerHealth != null) _playerHealth.OnKO += HandlePlayerKO;
        if (_enemyHealth != null) _enemyHealth.OnKO += HandleEnemyKO;
    }

    private void OnDisable()
    {
        if (_playerHealth != null) _playerHealth.OnKO -= HandlePlayerKO;
        if (_enemyHealth != null) _enemyHealth.OnKO -= HandleEnemyKO;
    }

    private void Update()
    {
        if (_isRoundActive && !_isMatchOver)
        {
            _timeRemaining -= Time.deltaTime;
            
            if (_timeRemaining <= 0)
            {
                _timeRemaining = 0;
                HandleTimeUp();
            }

            OnTimerUpdate?.Invoke(_timeRemaining);
        }
    }

    /// <summary>
    /// Starts the match, called by the GameManager when the scene is loaded and ready.
    /// </summary>
    public void StartMatch()
    {
        _playerRoundsWon = 0;
        _enemyRoundsWon = 0;
        _isMatchOver = false;
        
        StartCoroutine(StartNewRoundCoroutine());
    }

    private IEnumerator StartNewRoundCoroutine()
    {
        yield return new WaitForSeconds(1f); // Brief delay before start

        float groundY = -1.35f;
        var playerCtrl = FindFirstObjectByType<PlayerController>();
        if (playerCtrl != null) playerCtrl.ResetForNextRound(new Vector3(-3.2f, groundY, 0f));
        else if (_playerHealth != null) _playerHealth.ResetHealth();

        var enemyCtrl = FindFirstObjectByType<EnemyAIController>();
        if (enemyCtrl != null) enemyCtrl.ResetForNextRound(new Vector3(3.2f, groundY, 0f));
        else if (_enemyHealth != null) _enemyHealth.ResetHealth();

        _timeRemaining = _roundTimeLimit;
        _isRoundActive = true;

        OnRoundStart?.Invoke();
    }

    private void HandlePlayerKO()
    {
        if (!_isRoundActive) return;
        _enemyRoundsWon++;
        EndRound();
    }

    private void HandleEnemyKO()
    {
        if (!_isRoundActive) return;
        _playerRoundsWon++;
        EndRound();
    }

    private void HandleTimeUp()
    {
        if (!_isRoundActive) return;

        // Compare HP to determine winner
        float playerHp = _playerHealth != null ? _playerHealth.currentHealth : 0;
        float enemyHp = _enemyHealth != null ? _enemyHealth.currentHealth : 0;

        if (playerHp > enemyHp)
        {
            _playerRoundsWon++;
        }
        else if (enemyHp > playerHp)
        {
            _enemyRoundsWon++;
        }
        // If tied, no one gets a point, or handle tiebreaker if needed.

        EndRound();
    }

    private void EndRound()
    {
        _isRoundActive = false;
        OnRoundEnd?.Invoke(_playerRoundsWon, _enemyRoundsWon);

        if (_playerRoundsWon >= _roundsToWin)
        {
            _isMatchOver = true;
            StartCoroutine(EndMatchCoroutine(true));
        }
        else if (_enemyRoundsWon >= _roundsToWin)
        {
            _isMatchOver = true;
            StartCoroutine(EndMatchCoroutine(false));
        }
        else
        {
            StartCoroutine(ResetRoundCoroutine());
        }
    }

    private IEnumerator ResetRoundCoroutine()
    {
        yield return new WaitForSeconds(_endRoundDelay);
        StartCoroutine(StartNewRoundCoroutine());
    }

    private IEnumerator EndMatchCoroutine(bool playerWon)
    {
        yield return new WaitForSeconds(_endRoundDelay);
        OnMatchEnd?.Invoke(playerWon);
    }
}
