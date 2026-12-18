using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles the pause state of the game, stopping time and showing a menu overlay.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The main container for the pause menu UI.")]
    [SerializeField] private GameObject _pausePanel;
    
    [Header("Buttons")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _restartButton;
    [SerializeField] private Button _quitButton;

    private bool _isPaused = false;

    private void Start()
    {
        if (_pausePanel != null)
        {
            _pausePanel.SetActive(false);
        }

        if (_resumeButton != null) _resumeButton.onClick.AddListener(ResumeGame);
        if (_restartButton != null) _restartButton.onClick.AddListener(RestartFight);
        if (_quitButton != null) _quitButton.onClick.AddListener(QuitToMenu);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    /// <summary>
    /// Pauses the game by setting Time.timeScale to 0.
    /// </summary>
    public void PauseGame()
    {
        _isPaused = true;
        Time.timeScale = 0f;
        if (_pausePanel != null)
        {
            _pausePanel.SetActive(true);
        }
    }

    /// <summary>
    /// Resumes the game by returning Time.timeScale to 1.
    /// </summary>
    public void ResumeGame()
    {
        _isPaused = false;
        Time.timeScale = 1f;
        if (_pausePanel != null)
        {
            _pausePanel.SetActive(false);
        }
    }

    /// <summary>
    /// Reloads the current scene to restart the fight.
    /// </summary>
    private void RestartFight()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Returns to the main menu. (Assumes scene 0 is Main Menu)
    /// </summary>
    private void QuitToMenu()
    {
        Time.timeScale = 1f;
        // Typically load index 0 or "MainMenu" scene
        SceneManager.LoadScene("MainMenu"); 
    }
}
