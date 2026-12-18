using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton GameManager that manages campaign progress, scene transitions, and opponent selection.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Campaign State")]
    public int currentOpponentIndex = 0;
    public string currentDialogueId;
    
    [Header("Opponents Configuration")]
    [SerializeField] private OpponentData[] _opponents;
    
    // The sequence of 4 core boss fights
    private string[] _dialogueOrder = new string[] 
    {
        "Scene0_Opening", 
        "Fight0", 
        "Scene1_AfterRourke", 
        "Fight1", 
        "Scene2_AfterCalder", 
        "Fight2", 
        "Scene3_AfterBrandt", 
        "Scene7_BeforeSable", 
        "Fight3", 
        "Scene8_Ending"
    };

    private int _campaignStep = 0;
    private const string SAVE_KEY = "CampaignProgress";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [Header("Game Mode")]
    public bool isVersusMode = false;

    /// <summary>
    /// Starts a fresh campaign from the beginning.
    /// </summary>
    public void StartCampaign()
    {
        isVersusMode = false;
        _campaignStep = 0;
        currentOpponentIndex = 0;
        IronCircuit.Save.CampaignSave.ResetCampaign();
        UnityEngine.SceneManagement.SceneManager.LoadScene(IronCircuit.Save.CampaignSave.SceneForStage(0));
    }

    /// <summary>
    /// Loads campaign progress from PlayerPrefs.
    /// </summary>
    public void ContinueCampaign()
    {
        isVersusMode = false;
        IronCircuit.Save.CampaignSave.Load();
        int stage = Mathf.Clamp(IronCircuit.Save.CampaignSave.Data.stageIndex, 0, IronCircuit.Save.CampaignSave.StageCount - 1);
        currentOpponentIndex = stage;
        UnityEngine.SceneManagement.SceneManager.LoadScene(IronCircuit.Save.CampaignSave.SceneForStage(stage));
    }

    private void ProcessNextCampaignStep()
    {
        if (_campaignStep >= _dialogueOrder.Length)
        {
            // Reached the end
            SceneManager.LoadScene("MainMenu");
            return;
        }

        string nextStep = _dialogueOrder[_campaignStep];

        if (nextStep.StartsWith("Fight"))
        {
            LoadNextFight();
        }
        else
        {
            LoadDialogueScene(nextStep);
        }
    }

    /// <summary>
    /// Loads the arena scene for the current opponent.
    /// </summary>
    public void LoadNextFight()
    {
        OpponentData opponent = GetCurrentOpponent();
        if (opponent != null && !string.IsNullOrEmpty(opponent.arenaSceneName))
        {
            SceneManager.LoadScene(opponent.arenaSceneName);
        }
        else
        {
            Debug.LogError("Current opponent data or arena scene name is missing!");
        }
    }

    /// <summary>
    /// Starts a 2-Player local versus match in the specified arena.
    /// </summary>
    public void StartVersusMatch(string arenaScene = "Arena_ScrapRing")
    {
        isVersusMode = true;
        PlayerController.ActiveScheme = PlayerController.ControlScheme.WASDMove_MouseCombat;
        SceneManager.LoadScene(arenaScene);
    }

    /// <summary>
    /// Loads the Dialogue scene and sets the ID for the DialogueManager to pick up.
    /// </summary>
    public void LoadDialogueScene(string dialogueId)
    {
        currentDialogueId = dialogueId;
        SceneManager.LoadScene("Dialogue");
    }

    /// <summary>
    /// Called when the player wins a match. Advances the campaign.
    /// </summary>
    public void OnFightWon()
    {
        // Unlock progression upgrades if any
        ProgressionManager.Instance?.ApplyUnlocks(currentOpponentIndex, null, null, null); // Requires passing references appropriately in actual implementation

        currentOpponentIndex++;
        _campaignStep++;
        
        PlayerPrefs.SetInt(SAVE_KEY, _campaignStep);
        PlayerPrefs.Save();

        LoadDialogueScene(_dialogueOrder[_campaignStep]); // Ensure dialogue sequence follows
    }

    /// <summary>
    /// Called when the player loses a match. Shows retry/quit options.
    /// </summary>
    public void OnFightLost()
    {
        // Currently just reloading the main menu as a placeholder for a Retry/Quit screen
        Debug.Log("Fight lost! Returning to Main Menu.");
        SceneManager.LoadScene("MainMenu");
    }

    /// <summary>
    /// Returns the current OpponentData based on campaign progression.
    /// </summary>
    public OpponentData GetCurrentOpponent()
    {
        if (currentOpponentIndex >= 0 && currentOpponentIndex < _opponents.Length)
        {
            return _opponents[currentOpponentIndex];
        }
        return null;
    }

    /// <summary>
    /// Called by the DialogueManager when a dialogue sequence ends.
    /// </summary>
    public void OnDialogueSequenceEnded()
    {
        _campaignStep++;
        PlayerPrefs.SetInt(SAVE_KEY, _campaignStep);
        PlayerPrefs.Save();

        ProcessNextCampaignStep();
    }
}
