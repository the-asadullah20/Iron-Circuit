using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IronCircuit.Save;

/// <summary>
/// Front door for Iron Circuit. Built in code because the menu scene is only a camera.
/// Local versus is two players on one keyboard. This project has no netcode, so there is
/// no online matchmaking and the button does not pretend otherwise.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    Font _font;
    GameObject _settingsRoot;
    Text _status;
    Slider _music;
    Slider _sfx;
    Slider _shake;
    int _difficultyIndex;
    int _qualityIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureOnMenuScene()
    {
        if (SceneManager.GetActiveScene().name != "MainMenu") return;
        if (FindFirstObjectByType<MainMenuUI>() == null)
            new GameObject("MainMenu").AddComponent<MainMenuUI>();
    }

    void Awake()
    {
        if (GameManager.Instance == null)
        {
            var manager = new GameObject("GameManager");
            manager.AddComponent<GameManager>();
        }
        if (ProgressionManager.Instance == null)
        {
            var progression = new GameObject("ProgressionManager");
            progression.AddComponent<ProgressionManager>();
        }
        CampaignSave.Load();
    }

    void Start()
    {
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (Camera.main != null)
        {
            Camera.main.orthographic = true;
            Camera.main.backgroundColor = new Color(0.07f, 0.07f, 0.08f);
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
        }
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
        }
        Build();
    }

    void Build()
    {
        var canvasGo = new GameObject("IronMenuCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var root = CreatePanel(canvasGo.transform, "Root");
        Stretch(root);
        var margin = root.gameObject.AddComponent<VerticalLayoutGroup>();
        margin.padding = new RectOffset(72, 72, 64, 64);
        margin.spacing = 14;
        margin.childAlignment = TextAnchor.UpperLeft;
        margin.childControlWidth = true;
        margin.childControlHeight = true;
        margin.childForceExpandHeight = false;

        var title = CreateText(root, "IRON CIRCUIT", 68, FontStyle.Bold, new Color(0.95f, 0.93f, 0.88f));
        title.GetComponent<LayoutElement>().preferredHeight = 82;
        var accentGo = new GameObject("AccentBar");
        accentGo.transform.SetParent(root, false);
        var accentImg = accentGo.AddComponent<Image>();
        accentImg.color = new Color(0.92f, 0.24f, 0.22f, 0.9f);
        accentGo.AddComponent<LayoutElement>().preferredHeight = 4;
        var sub = CreateText(root, "Four bosses. One contract. Local versus & story campaign.", 21, FontStyle.Normal, new Color(0.72f, 0.74f, 0.78f));
        sub.GetComponent<LayoutElement>().preferredHeight = 36;

        CreateButton(root, "Story", StartStory);
        bool hasSave = CampaignSave.HasProgress();
        var continueButton = CreateButton(root, hasSave ? "Continue" : "Continue  —  no save yet", ContinueStory);
        continueButton.interactable = hasSave;
        CreateButton(root, "Local Versus", StartLocalVersus);
        CreateButton(root, "Settings", ToggleSettings);
        CreateButton(root, "Exit", ExitGame);

        _status = CreateText(root, StatusLine(), 18, FontStyle.Italic, new Color(0.62f, 0.6f, 0.55f));
        _status.GetComponent<LayoutElement>().preferredHeight = 48;

        var controls = CreateText(root,
            "Story: arrow keys move, A punch, S kick, D sword. Hold Down Arrow to block. Shift dodges. Space jumps. Tab swaps schemes.\n" +
            "Local versus is offline, one keyboard. Player 1 uses WASD, J punch, K kick, L sword, and holds S to block. Player 2 uses arrows, numpad 1 and 2 to attack, and numpad 0 to block.",
            18, FontStyle.Normal, new Color(0.78f, 0.76f, 0.7f));
        controls.GetComponent<LayoutElement>().preferredHeight = 88;

        _settingsRoot = new GameObject("Settings");
        _settingsRoot.transform.SetParent(root, false);
        var settingsLayout = _settingsRoot.AddComponent<VerticalLayoutGroup>();
        settingsLayout.spacing = 8;
        settingsLayout.childControlWidth = true;
        settingsLayout.childControlHeight = true;
        settingsLayout.childForceExpandHeight = false;
        var settingsElement = _settingsRoot.AddComponent<LayoutElement>();
        settingsElement.preferredHeight = 360;

        _difficultyIndex = CampaignSave.Data.difficulty;
        _qualityIndex = CampaignSave.Data.quality;
        _music = AddSlider("Music", CampaignSave.Data.music);
        _sfx = AddSlider("Effects", CampaignSave.Data.sfx);
        _shake = AddSlider("Screen shake", CampaignSave.Data.shake);
        AddCycle("Difficulty", new[] { "Easy", "Normal", "Hard" }, _difficultyIndex, value => _difficultyIndex = value);
        string[] qualityNames = QualitySettings.names;
        if (qualityNames == null || qualityNames.Length == 0) qualityNames = new[] { "Default" };
        _qualityIndex = Mathf.Clamp(_qualityIndex, 0, qualityNames.Length - 1);
        AddCycle("Graphics", qualityNames, _qualityIndex, value => _qualityIndex = value);
        _settingsRoot.SetActive(false);

        var first = root.GetComponentInChildren<Button>();
        if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    string StatusLine()
    {
        var data = CampaignSave.Data;
        string stage = data.stageIndex <= 0 ? "Not started" : data.stageIndex >= CampaignSave.StageCount ? "Circuit cleared" : "Next fight: stage " + (data.stageIndex + 1);
        return stage + "   ·   Wins " + data.wins + "   ·   Losses " + data.losses;
    }

    void StartStory()
    {
        CommitSettings();
        GameManager.Instance.StartCampaign();
    }

    void ContinueStory()
    {
        CommitSettings();
        GameManager.Instance.ContinueCampaign();
    }

    void StartLocalVersus()
    {
        CommitSettings();
        GameManager.Instance.StartVersusMatch("Arena_ScrapRing");
    }

    void ToggleSettings()
    {
        bool show = !_settingsRoot.activeSelf;
        _settingsRoot.SetActive(show);
        if (!show) CommitSettings();
    }

    void CommitSettings()
    {
        if (_music == null) return;
        CampaignSave.Data.music = _music.value;
        CampaignSave.Data.sfx = _sfx.value;
        CampaignSave.Data.shake = _shake.value;
        CampaignSave.Data.difficulty = _difficultyIndex;
        CampaignSave.Data.quality = _qualityIndex;
        CampaignSave.Data.fullscreen = Screen.fullScreen;
        CampaignSave.Write();
        CampaignSave.Apply();
    }

    void PreviewAudio()
    {
        IronCircuit.Audio.ProceduralAudio.SetMusicVolume(_music.value);
        IronCircuit.Audio.ProceduralAudio.SetSfxVolume(_sfx.value);
        ScreenShake.UserScale = _shake.value;
    }

    void ExitGame()
    {
        CommitSettings();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    Slider AddSlider(string label, float value)
    {
        var row = new GameObject(label);
        row.transform.SetParent(_settingsRoot.transform, false);
        var layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        row.AddComponent<LayoutElement>().preferredHeight = 36;
        var text = CreateText(row.transform, label, 20, FontStyle.Normal, new Color(0.9f, 0.88f, 0.82f));
        text.GetComponent<LayoutElement>().preferredWidth = 220;
        var sliderGo = new GameObject(label + "Slider");
        sliderGo.transform.SetParent(row.transform, false);
        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;
        var bg = sliderGo.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.16f, 0.17f);
        var fillArea = new GameObject("Fill");
        fillArea.transform.SetParent(sliderGo.transform, false);
        var fill = fillArea.AddComponent<Image>();
        fill.color = new Color(0.78f, 0.62f, 0.32f);
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = bg;
        slider.onValueChanged.AddListener(_ => PreviewAudio());
        return slider;
    }

    Text AddCycle(string label, string[] options, int value, System.Action<int> changed)
    {
        int index = Mathf.Clamp(value, 0, options.Length - 1);
        var row = new GameObject(label);
        row.transform.SetParent(_settingsRoot.transform, false);
        var layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        row.AddComponent<LayoutElement>().preferredHeight = 44;
        var name = CreateText(row.transform, label, 20, FontStyle.Normal, new Color(0.9f, 0.88f, 0.82f));
        name.GetComponent<LayoutElement>().preferredWidth = 220;
        Text caption = null;
        var button = CreateButton(row.transform, options[index], () =>
        {
            index = (index + 1) % options.Length;
            changed(index);
            if (caption != null) caption.text = options[index];
        });
        caption = button.GetComponentInChildren<Text>();
        return caption;
    }

    Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = new Color(0.14f, 0.14f, 0.15f, 1f);
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(0.14f, 0.14f, 0.15f);
        colors.highlightedColor = new Color(0.24f, 0.22f, 0.18f);
        colors.pressedColor = new Color(0.78f, 0.62f, 0.32f);
        colors.selectedColor = new Color(0.22f, 0.2f, 0.16f);
        button.colors = colors;
        button.onClick.AddListener(action);
        var element = go.AddComponent<LayoutElement>();
        element.preferredHeight = 52;
        element.minHeight = 48;
        var text = CreateText(go.transform, label, 24, FontStyle.Bold, new Color(0.94f, 0.91f, 0.84f));
        Stretch(text.rectTransform);
        text.alignment = TextAnchor.MiddleLeft;
        text.rectTransform.offsetMin = new Vector2(18f, 0f);
        return button;
    }

    Text CreateText(Transform parent, string value, int size, FontStyle style, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<Text>();
        text.font = _font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        if (go.GetComponent<LayoutElement>() == null)
            go.AddComponent<LayoutElement>().preferredHeight = size + 12;
        return text;
    }

    static RectTransform CreatePanel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
