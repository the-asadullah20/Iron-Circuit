using UnityEngine;
using IronCircuit.Audio;
using IronCircuit.UI;
using IronCircuit.Effects;

/// <summary>
/// Handles environment-specific setup when a fight scene loads.
/// Automatically self-heals by spawning ProceduralAudio, CombatHUD, DamageNumberPopup,
/// and HitStop if they are missing.
/// </summary>
public class ArenaSetup : MonoBehaviour
{
    [Header("Arena Details")]
    [Tooltip("The display name of the arena (e.g., 'Scrap Ring').")]
    [SerializeField] private string _arenaName = "Scrap Ring";
    public string ArenaName => _arenaName;
    [Tooltip("The music track key to play from AudioManager (e.g., 'arena_scrapring').")]
    [SerializeField] private string _musicTrackName;

    [Header("Visual Settings")]
    [Tooltip("The solid color of the camera background.")]
    [SerializeField] private Color _backgroundColor = new Color(0.04f, 0.04f, 0.07f);
    [Tooltip("Ambient light color applied to the scene.")]
    [SerializeField] private Color _ambientColor = Color.white;

    private void Awake()
    {
        // 1. Auto-spawn Procedural Audio Synthesizer (Instant SFX & Cyberpunk BGM)
        if (ProceduralAudio.Instance == null)
        {
            GameObject paObj = new GameObject("ProceduralAudio");
            paObj.AddComponent<ProceduralAudio>();
        }

        // 2. Auto-spawn HitStop
        if (FindFirstObjectByType<HitStop>() == null)
        {
            GameObject hs = new GameObject("HitStop");
            hs.AddComponent<HitStop>();
        }

        // 3. Auto-spawn Damage Popups
        if (DamageNumberPopup.Instance == null)
        {
            GameObject dnp = new GameObject("DamageNumberPopup");
            dnp.AddComponent<DamageNumberPopup>();
        }

        // 4. Auto-spawn In-Arena Combat HUD & Dialogue Director
        if (FindFirstObjectByType<ArenaCombatHUD>() == null)
        {
            GameObject hud = new GameObject("CombatHUD");
            hud.AddComponent<ArenaCombatHUD>();
        }

        // 5. Auto-spawn ScreenFlash for anime impact flashes
        ScreenFlash.EnsureInstance();

        // 6. Auto-spawn SlowMotionManager for critical hit bullet-time
        if (SlowMotionManager.Instance == null)
        {
            GameObject smObj = new GameObject("SlowMotionManager");
            smObj.AddComponent<SlowMotionManager>();
        }

        if (FindFirstObjectByType<ArenaStage>() == null)
        {
            var stage = new GameObject("ArenaStage");
            stage.AddComponent<ArenaStage>();
        }

        if (FindFirstObjectByType<VersusModeSetup>() == null)
            gameObject.AddComponent<VersusModeSetup>();
    }

    private void Start()
    {
        ApplyArenaSettings();
    }

    /// <summary>
    /// Applies camera colors, ambient lighting, and starts music.
    /// </summary>
    private void ApplyArenaSettings()
    {
        if (Camera.main != null)
        {
            Camera.main.backgroundColor = _backgroundColor;
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
        }

        RenderSettings.ambientLight = _ambientColor;

        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        ProceduralAudio.PlayStageBGM(sceneName);
    }
}
