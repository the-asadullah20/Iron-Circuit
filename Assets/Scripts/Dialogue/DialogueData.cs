using UnityEngine;

/// <summary>
/// Contains the data for a single dialogue scene.
/// </summary>
[CreateAssetMenu(fileName = "NewDialogue", menuName = "Iron Circuit/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    [System.Serializable]
    public class DialogueLine
    {
        public string speakerName;
        [TextArea(2, 5)]
        public string dialogueText;
        [Tooltip("True for left portrait, False for right portrait.")]
        public bool isLeftSide = true;
        [Tooltip("Optional override for character portrait.")]
        public string portraitOverride;
    }

    public string sceneId;
    public string sceneTitleText;
    public DialogueLine[] lines;
}
