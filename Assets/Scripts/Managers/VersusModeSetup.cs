using UnityEngine;

/// <summary>
/// Automatically configures the match depending on whether 
/// Campaign (VS AI) or 2-Player Local Versus mode is selected in GameManager.
/// Place this component in any fight arena.
/// </summary>
public class VersusModeSetup : MonoBehaviour
{
    [Header("Fighter 2 (Opponent / Player 2)")]
    [Tooltip("The GameObject representing fighter 2 (Opponent in AI mode, Player 2 in Versus mode)")]
    [SerializeField] private GameObject _fighter2Object;

    private void Start()
    {
        ConfigureMatch();
    }

    /// <summary>
    /// Checks GameManager state and enables Player2Controller (for 2P) or EnemyAIController (for AI).
    /// </summary>
    public void ConfigureMatch()
    {
        if (_fighter2Object == null)
        {
            _fighter2Object = GameObject.Find("Enemy");
            if (_fighter2Object == null) return;
        }

        bool isVersus = GameManager.Instance != null && GameManager.Instance.isVersusMode;

        var aiController = _fighter2Object.GetComponent<EnemyAIController>();
        var tellSystem = _fighter2Object.GetComponent<EnemyTellSystem>();
        var p2Controller = _fighter2Object.GetComponent<Player2Controller>();

        if (isVersus)
        {
            // 2-Player Versus Mode:
            // Disable AI and Tell System, enable Player 2 controls
            if (aiController != null) aiController.enabled = false;
            if (tellSystem != null) tellSystem.enabled = false;

            if (p2Controller != null)
            {
                p2Controller.enabled = true;
            }
            else
            {
                // Add Player2Controller if not already attached
                _fighter2Object.AddComponent<Player2Controller>();
            }

            Debug.Log("<color=cyan>[VersusModeSetup]</color> Configured for 2-Player Local Versus! (P1: WASD+JK, P2: Arrows+Numpad)");
        }
        else
        {
            // Campaign Mode (VS AI):
            // Enable AI and Tell System, disable Player 2 controls
            if (aiController != null) aiController.enabled = true;
            if (tellSystem != null) tellSystem.enabled = true;
            if (p2Controller != null) p2Controller.enabled = false;

            Debug.Log("<color=green>[VersusModeSetup]</color> Configured for Campaign (VS Computer AI)!");
        }
    }
}
