using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the visual novel style dialogue sequences between fights.
/// </summary>
public class DialogueManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image _leftPortrait;
    [SerializeField] private Image _rightPortrait;
    [SerializeField] private TMP_Text _speakerNameText;
    [SerializeField] private TMP_Text _dialogueText;
    [SerializeField] private GameObject _dialoguePanel;
    [SerializeField] private Image _backgroundImage;

    [Header("Audio")]
    [SerializeField] private AudioSource _talkBlipSource;

    private DialogueData _currentData;
    private int _currentLineIndex = 0;
    private bool _isTyping = false;
    private Coroutine _typewriterCoroutine;

    // Typewriter effect speed
    private float _typewriterDelay = 0.03f;

    public delegate void DialogueEndAction();
    public event DialogueEndAction OnDialogueEnd;

    private void Start()
    {
        // Attempt to load dialogue data if GameManager exists
        if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.currentDialogueId))
        {
            DialogueData dataToLoad = AllDialogueScenes.GetDialogueData(GameManager.Instance.currentDialogueId);
            if (dataToLoad != null)
            {
                StartDialogue(dataToLoad);
            }
            else
            {
                Debug.LogError("Failed to load dialogue data for ID: " + GameManager.Instance.currentDialogueId);
            }
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
        {
            AdvanceLine();
        }
    }

    /// <summary>
    /// Begins a dialogue sequence using the provided data.
    /// </summary>
    public void StartDialogue(DialogueData data)
    {
        _currentData = data;
        _currentLineIndex = 0;
        _dialoguePanel.SetActive(true);
        StartCoroutine(FadeIn());
        ShowLine();
    }

    /// <summary>
    /// Advances to the next line or skips the current typewriter effect.
    /// </summary>
    public void AdvanceLine()
    {
        if (_isTyping)
        {
            // Skip typing and show full line immediately
            StopCoroutine(_typewriterCoroutine);
            _dialogueText.text = _currentData.lines[_currentLineIndex].dialogueText;
            _isTyping = false;
        }
        else
        {
            _currentLineIndex++;
            if (_currentLineIndex < _currentData.lines.Length)
            {
                ShowLine();
            }
            else
            {
                EndDialogue();
            }
        }
    }

    private void ShowLine()
    {
        if (_currentLineIndex >= _currentData.lines.Length) return;

        DialogueData.DialogueLine line = _currentData.lines[_currentLineIndex];

        _speakerNameText.text = line.speakerName;
        
        // Highlight active portrait
        Color activeColor = Color.white;
        Color inactiveColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        if (line.isLeftSide)
        {
            _leftPortrait.color = activeColor;
            _rightPortrait.color = inactiveColor;
        }
        else
        {
            _leftPortrait.color = inactiveColor;
            _rightPortrait.color = activeColor;
        }

        if (_typewriterCoroutine != null)
        {
            StopCoroutine(_typewriterCoroutine);
        }
        _typewriterCoroutine = StartCoroutine(TypewriterEffect(line.dialogueText));
    }

    private IEnumerator TypewriterEffect(string text)
    {
        _isTyping = true;
        _dialogueText.text = "";
        
        foreach (char c in text.ToCharArray())
        {
            _dialogueText.text += c;
            if (_talkBlipSource != null && !_talkBlipSource.isPlaying)
            {
                _talkBlipSource.Play();
            }
            yield return new WaitForSeconds(_typewriterDelay);
        }
        
        _isTyping = false;
    }

    private void EndDialogue()
    {
        StartCoroutine(FadeOutAndNotify());
    }

    private IEnumerator FadeIn()
    {
        // Simple placeholder for fade in logic
        yield return null;
    }

    private IEnumerator FadeOutAndNotify()
    {
        _dialoguePanel.SetActive(false);
        // Simple placeholder for fade out logic
        yield return new WaitForSeconds(0.5f);
        
        OnDialogueEnd?.Invoke();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnDialogueSequenceEnded();
        }
    }
}
