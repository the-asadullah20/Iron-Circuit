#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using IronCircuit.Effects;
using IronCircuit.UI;
using IronCircuit.Cinematic;

/// <summary>
/// One-click automated setup for Iron Circuit / Chain of 6th.
/// Creates all 6 OpponentData ScriptableObjects with exact GDD stats,
/// creates all campaign scenes, and configures Build Settings.
/// Access via top menu: "Iron Circuit" -> ...
/// </summary>
public static class IronCircuitSetup
{
    private const string SO_FOLDER = "Assets/ScriptableObjects/OpponentStats";
    private const string SCENES_FOLDER = "Assets/Scenes";

    [MenuItem("Iron Circuit/1. Generate All 6 Opponent Assets", false, 1)]
    public static void GenerateOpponentAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
        if (!AssetDatabase.IsValidFolder(SO_FOLDER))
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "OpponentStats");

        // 1. Rourke
        CreateOpponentAsset("Rourke", "Knuckle Rourke", 80f, 3.5f, 4f, 10f, 15f, 0.9f, 1.5f,
            "Haymaker", "Arena_ScrapRing", new Color(0.85f, 0.35f, 0.2f),
            "First fight. All-in aggression, heavy haymakers, very slow telegraphed attacks. Easy to punish.");

        // 2. Calder
        CreateOpponentAsset("Calder", "Vira Calder (Swift)", 70f, 6.0f, 3f, 7f, 12f, 0.6f, 1.0f,
            "Flurry Kick", "Arena_Catwalks", new Color(0.2f, 0.75f, 0.85f),
            "Fast, agile, hit-and-run tactics. Repositions frequently. Requires good parry timing.");

        // 3. Brandt
        CreateOpponentAsset("Brandt", "Otto Brandt", 120f, 2.5f, 5f, 14f, 20f, 0.5f, 1.2f,
            "Piston Grab", "Arena_FurnaceDeck", new Color(0.95f, 0.5f, 0.1f),
            "Heavy grappler. High health, devastating damage if he lands a special. Patient spacing required.");

        // 4. Osei
        CreateOpponentAsset("Osei", "Finn Osei", 85f, 5.0f, 4f, 9f, 16f, 0.7f, 0.7f,
            "Dual Blade Blitz", "Arena_OldWorkshop", new Color(0.4f, 0.8f, 0.3f),
            "Former co-worker. Acrobatic dual-wielding fighter with fast combo chains and shorter tell windows.");

        // 5. Priya
        CreateOpponentAsset("Priya", "Iron Priya", 100f, 4.5f, 5f, 11f, 18f, 0.6f, 0.8f,
            "Iron Palm", "Arena_BroadcastPit", new Color(0.75f, 0.2f, 0.8f),
            "The Warden's Champion. Disciplined all-rounder who balances aggressive strikes with patient blocks.");

        // 6. Sable (Final Boss)
        CreateOpponentAsset("Sable", "Warden Sable", 110f, 4.5f, 5f, 12f, 20f, 0.4f, 0.5f,
            "Counter Stance", "Arena_OverseersRing", new Color(0.95f, 0.15f, 0.25f),
            "Final Boss. Cold, calculating, and patient. Periodically activates Counter Stance — attacks during stance stun player.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Iron Circuit Setup", 
            "All 6 Opponents successfully created in:\n" + SO_FOLDER + "\n\n1. Rourke\n2. Calder\n3. Brandt\n4. Osei\n5. Priya\n6. Warden Sable", 
            "Awesome!");
    }

    private static void CreateOpponentAsset(string fileName, string name, float hp, float speed, 
        float lightDmg, float heavyDmg, float specialDmg, float aggression, float tellDuration, 
        string specialType, string arenaScene, Color color, string description)
    {
        string path = $"{SO_FOLDER}/{fileName}.asset";
        OpponentData data = AssetDatabase.LoadAssetAtPath<OpponentData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<OpponentData>();
            AssetDatabase.CreateAsset(data, path);
        }

        data.opponentName = name;
        data.maxHealth = hp;
        data.moveSpeed = speed;
        data.lightDamage = lightDmg;
        data.heavyDamage = heavyDmg;
        data.specialDamage = specialDmg;
        data.aggression = aggression;
        data.tellDuration = tellDuration;
        data.specialAttackType = specialType;
        data.arenaSceneName = arenaScene;
        data.characterColor = color;
        data.description = description;

        EditorUtility.SetDirty(data);
    }

    [MenuItem("Iron Circuit/2. Create All 8 Scenes & Setup Build List", false, 2)]
    public static void CreateAllScenes()
    {
        if (!AssetDatabase.IsValidFolder(SCENES_FOLDER))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        string[] sceneNames = new string[]
        {
            "MainMenu",
            "Dialogue",
            "Arena_ScrapRing",
            "Arena_Catwalks",
            "Arena_FurnaceDeck",
            "Arena_OldWorkshop",
            "Arena_BroadcastPit",
            "Arena_OverseersRing"
        };

        var buildScenes = new EditorBuildSettingsScene[sceneNames.Length];

        for (int i = 0; i < sceneNames.Length; i++)
        {
            string scenePath = $"{SCENES_FOLDER}/{sceneNames[i]}.unity";
            if (!File.Exists(scenePath))
            {
                Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(newScene, scenePath);
            }
            buildScenes[i] = new EditorBuildSettingsScene(scenePath, true);
        }

        EditorBuildSettings.scenes = buildScenes;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Iron Circuit Setup",
            "All 8 Scenes created and added to Build Settings!\n\n0: MainMenu\n1: Dialogue\n2: Arena_ScrapRing\n3: Arena_Catwalks\n4: Arena_FurnaceDeck\n5: Arena_OldWorkshop\n6: Arena_BroadcastPit\n7: Arena_OverseersRing",
            "Great!");
    }

    [MenuItem("Iron Circuit/3. Fight vs 1. Knuckle Rourke (Scrap Ring)", false, 3)]
    public static void BuildFightRourke()
    {
        BuildFightInternal("Arena_ScrapRing", "Assets/Art/ScrapRing_BG.png", "Rourke", "Assets/Art/Rourke_Sprite.png", 120f, "The Scrap Ring");
    }

    [MenuItem("Iron Circuit/4. Fight vs 2. Vira Calder (The Catwalks)", false, 4)]
    public static void BuildFightCalder()
    {
        BuildFightInternal("Arena_Catwalks", "Assets/Art/Catwalks_BG.png", "Calder", "Assets/Art/Calder_Sprite.png", 100f, "The Catwalks");
    }

    [MenuItem("Iron Circuit/5. Fight vs 3. Otto Brandt (Furnace Deck)", false, 5)]
    public static void BuildFightBrandt()
    {
        BuildFightInternal("Arena_FurnaceDeck", "Assets/Art/FurnaceDeck_BG.png", "Brandt", "Assets/Art/Brandt_Sprite.png", 150f, "Furnace Deck");
    }

    [MenuItem("Iron Circuit/6. Fight vs 4. Warden Sable (FINAL BOSS - Overseer's Ring)", false, 6)]
    public static void BuildFightSable()
    {
        BuildFightInternal("Arena_OverseersRing", "Assets/Art/OverseersRing_BG.png", "Sable", "Assets/Art/Sable_Sprite.png", 140f, "Overseer's Ring");
    }

    public static void BuildFightInternal(string sceneName, string bgPath, string opponentId, string opponentSpritePath, float opponentHp, string arenaTitle)
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
            EditorUtility.DisplayDialog("Stopping Play Mode", "Play Mode was active! It has now been stopped. Please click again to build!", "OK");
            return;
        }

        string scenePath = $"{SCENES_FOLDER}/{sceneName}.unity";
        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.name != sceneName)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        // 1. Ensure Art Assets & Sprites
        Sprite kadeSprite = LoadSprite("Assets/Art/Kade_Sprite.png", 320f);
        Sprite enemySprite = LoadSprite(opponentSpritePath, 320f);
        Sprite bgSprite = LoadSprite(bgPath, 100f);
        Sprite squareSprite = LoadSprite("Assets/Art/Square.png", 32f);

        // Clear existing objects except camera & lights
        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (var obj in rootObjects)
        {
            if (obj.GetComponent<Camera>() == null && obj.GetComponent<UnityEngine.Rendering.Universal.Light2D>() == null)
            {
                Object.DestroyImmediate(obj);
            }
        }

        // Ensure Enemy tag is in TagManager
        EnsureTag("Enemy");

        // 2. Setup Background & Environment
        if (bgSprite != null)
        {
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.position = new Vector3(0, 0.2f, 5); // Behind fighters
            bgObj.transform.localScale = new Vector3(1.35f, 1.35f, 1); // Covers entire camera
            var bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = bgSprite;
            bgSr.sortingOrder = -10; // Behind everything
        }

        GameObject arenaRoot = new GameObject("ArenaRoot");
        var arenaSetup = arenaRoot.AddComponent<ArenaSetup>();
        arenaRoot.AddComponent<WeatherSystem>();

        // Shared frictionless material so characters slide smoothly across each other and never snag
        PhysicsMaterial2D frictionlessMat = new PhysicsMaterial2D("FighterFrictionless") { friction = 0f, bounciness = 0f };

        // Ground Platform (Invisible Collider so characters walk on the painted floor)
        GameObject ground = new GameObject("Ground");
        ground.transform.position = new Vector3(0, -3.2f, 0);
        ground.transform.localScale = new Vector3(26, 0.5f, 1);
        var groundSr = ground.AddComponent<SpriteRenderer>();
        groundSr.sprite = squareSprite;
        groundSr.enabled = false; // Invisible! No ugly boxes cutting through
        var gCol = ground.AddComponent<BoxCollider2D>();
        gCol.sharedMaterial = frictionlessMat;

        // Left & Right Arena Walls (tight boundaries so characters never leave the screen!)
        GameObject leftWall = new GameObject("LeftWall");
        leftWall.transform.position = new Vector3(-6.4f, 0f, 0);
        leftWall.transform.localScale = new Vector3(1.5f, 14, 1);
        var lCol = leftWall.AddComponent<BoxCollider2D>();
        lCol.sharedMaterial = frictionlessMat;

        GameObject rightWall = new GameObject("RightWall");
        rightWall.transform.position = new Vector3(6.4f, 0f, 0);
        rightWall.transform.localScale = new Vector3(1.5f, 14, 1);
        var rCol = rightWall.AddComponent<BoxCollider2D>();
        rCol.sharedMaterial = frictionlessMat;

        // 3. Setup Player (Kade Ferris - Anime Fighter)
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(-3.2f, -1.35f, 0);
        player.transform.localScale = Vector3.one;

        var playerSr = player.AddComponent<SpriteRenderer>();
        playerSr.sprite = kadeSprite;
        playerSr.color = Color.white; // True anime colors
        playerSr.sortingOrder = 5;

        var playerRb = player.AddComponent<Rigidbody2D>();
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
        playerRb.gravityScale = 3f;
        playerRb.sharedMaterial = frictionlessMat;

        // Rounded CapsuleCollider2D prevents snagging or catching on opponent when jumping over!
        var playerCol = player.AddComponent<CapsuleCollider2D>();
        playerCol.size = new Vector2(1.2f, 3.2f);
        playerCol.direction = CapsuleDirection2D.Vertical;
        playerCol.sharedMaterial = frictionlessMat;

        // Player Hitbox Child (Created FIRST so PlayerController finds it in Awake!)
        GameObject playerHitbox = new GameObject("AttackHitbox");
        playerHitbox.transform.SetParent(player.transform);
        playerHitbox.transform.localPosition = new Vector3(1.2f, 0f, 0);
        var pHitCol = playerHitbox.AddComponent<BoxCollider2D>();
        pHitCol.isTrigger = true;
        pHitCol.size = new Vector2(1.8f, 2.5f);
        playerHitbox.AddComponent<AttackHitbox>();

        player.AddComponent<HealthSystem>();
        player.AddComponent<ComboManager>();
        player.AddComponent<OverclockMeter>();
        player.AddComponent<PlayerController>();
        player.AddComponent<HitFlash>();

        // 4. Setup Opponent
        GameObject enemy = new GameObject("Enemy");
        enemy.tag = "Enemy";
        enemy.transform.position = new Vector3(3.2f, -1.35f, 0);
        enemy.transform.localScale = Vector3.one;

        var enemySr = enemy.AddComponent<SpriteRenderer>();
        enemySr.sprite = enemySprite;
        enemySr.color = Color.white; // True anime colors
        enemySr.sortingOrder = 5;

        var enemyRb = enemy.AddComponent<Rigidbody2D>();
        enemyRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        enemyRb.constraints = RigidbodyConstraints2D.FreezeRotation;
        enemyRb.gravityScale = 3f;
        enemyRb.sharedMaterial = frictionlessMat;

        // Rounded CapsuleCollider2D allows fighters to slide smoothly past each other
        var enemyCol = enemy.AddComponent<CapsuleCollider2D>();
        enemyCol.size = new Vector2(1.4f, 3.2f);
        enemyCol.direction = CapsuleDirection2D.Vertical;
        enemyCol.sharedMaterial = frictionlessMat;

        // Enemy Hitbox Child (Created FIRST so EnemyAIController finds it in Awake!)
        GameObject enemyHitbox = new GameObject("AttackHitbox");
        enemyHitbox.transform.SetParent(enemy.transform);
        enemyHitbox.transform.localPosition = new Vector3(-1.2f, 0f, 0);
        var eHitCol = enemyHitbox.AddComponent<BoxCollider2D>();
        eHitCol.isTrigger = true;
        eHitCol.size = new Vector2(1.8f, 2.5f);
        enemyHitbox.AddComponent<AttackHitbox>();

        var enemyHealth = enemy.AddComponent<HealthSystem>();
        enemyHealth.maxHealth = opponentHp;

        var ai = enemy.AddComponent<EnemyAIController>();
        var opponentData = AssetDatabase.LoadAssetAtPath<OpponentData>($"Assets/ScriptableObjects/OpponentStats/{opponentId}.asset");
        if (opponentData != null)
        {
            SerializedObject so = new SerializedObject(ai);
            var opProp = so.FindProperty("opponentData");
            if (opProp != null) opProp.objectReferenceValue = opponentData;
            so.ApplyModifiedProperties();
        }

        enemy.AddComponent<EnemyTellSystem>();
        enemy.AddComponent<HitFlash>();

        // Player 2 component for 2-Player mode (disabled by default)
        var p2 = enemy.AddComponent<Player2Controller>();
        p2.enabled = false;

        // 5. Audio, HitStop, Damage Popups & Combat HUD
        GameObject audioObj = new GameObject("ProceduralAudio");
        audioObj.AddComponent<IronCircuit.Audio.ProceduralAudio>();

        GameObject hitStopObj = new GameObject("HitStop");
        hitStopObj.AddComponent<HitStop>();

        GameObject dmgObj = new GameObject("DamageNumberPopup");
        dmgObj.AddComponent<DamageNumberPopup>();

        GameObject hudObj = new GameObject("CombatHUD");
        var combatHud = hudObj.AddComponent<IronCircuit.UI.ArenaCombatHUD>();
        combatHud.playerHealth = player.GetComponent<HealthSystem>();
        combatHud.enemyHealth = enemy.GetComponent<HealthSystem>();
        combatHud.playerOverclock = player.GetComponent<OverclockMeter>();
        combatHud.playerCtrl = player.GetComponent<PlayerController>();
        combatHud.enemyCtrl = ai;

        // 6. Match Setup & Round Manager
        GameObject matchMgr = new GameObject("MatchManager");
        var roundMgr = matchMgr.AddComponent<RoundManager>();
        matchMgr.AddComponent<VersusModeSetup>();

        SerializedObject roundSo = new SerializedObject(roundMgr);
        var rPlayer = roundSo.FindProperty("_playerHealth") ?? roundSo.FindProperty("playerHealth");
        if (rPlayer != null) rPlayer.objectReferenceValue = player.GetComponent<HealthSystem>();
        var rEnemy = roundSo.FindProperty("_enemyHealth") ?? roundSo.FindProperty("enemyHealth");
        if (rEnemy != null) rEnemy.objectReferenceValue = enemy.GetComponent<HealthSystem>();
        roundSo.ApplyModifiedProperties();

        // 7. Camera Setup
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0, 0, -10);
            cam.orthographic = true;
            cam.orthographicSize = 4.8f;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);

            var camCtrl = cam.GetComponent<CameraController>() ?? cam.gameObject.AddComponent<CameraController>();
            SerializedObject camSo = new SerializedObject(camCtrl);
            var pProp = camSo.FindProperty("_playerTarget") ?? camSo.FindProperty("playerTarget");
            if (pProp != null) pProp.objectReferenceValue = player.transform;
            var eProp = camSo.FindProperty("_enemyTarget") ?? camSo.FindProperty("enemyTarget");
            if (eProp != null) eProp.objectReferenceValue = enemy.transform;
            camSo.ApplyModifiedProperties();

            if (cam.GetComponent<ScreenShake>() == null) cam.gameObject.AddComponent<ScreenShake>();
            if (cam.GetComponent<SpecialMoveCamera>() == null) cam.gameObject.AddComponent<SpecialMoveCamera>();
        }

        // 8. Save Scene
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string oppName = opponentData != null ? opponentData.opponentName : opponentId;
        EditorUtility.DisplayDialog("Iron Circuit Fight Ready!",
            $"Fight vs {oppName} in {arenaTitle} is 100% READY!\n\n" +
            $"- Arena: {arenaTitle}\n" +
            $"- Opponent: {oppName} ({opponentHp} HP)\n" +
            $"- Controls: WASD/Arrows to Move, W to Jump, Space to Dash\n" +
            $"- Attacks: J / Left Click (Light), K / Right Click (Heavy), L (Block)\n\n" +
            "Press the Play Button [▶] at top center to test right now!",
            "LET'S FIGHT!");
    }

    private static Sprite LoadSprite(string path, float pixelsPerUnit)
    {
        if (!File.Exists(path)) return null;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool modified = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                modified = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                modified = true;
            }
            if (importer.spritePixelsPerUnit != pixelsPerUnit)
            {
                importer.spritePixelsPerUnit = pixelsPerUnit;
                modified = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                modified = true;
            }
            if (modified)
            {
                importer.SaveAndReimport();
            }
        }

        // Try direct asset load
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;

        // Try sub-assets
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (var obj in subAssets)
        {
            if (obj is Sprite s) return s;
        }

        // Guaranteed runtime creation from file bytes
        byte[] bytes = File.ReadAllBytes(path);
        Texture2D tex = new Texture2D(2, 2);
        if (tex.LoadImage(bytes))
        {
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }

        return null;
    }

    private static void EnsureTag(string tag)
    {
        var tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagerAsset == null || tagManagerAsset.Length == 0) return;
        SerializedObject tagManager = new SerializedObject(tagManagerAsset[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    [MenuItem("Iron Circuit/7. Build Standalone Windows Game (.exe)", false, 7)]
    public static void BuildStandaloneWindowsGame()
    {
        string buildDir = "D:/Chain of 6th/Build_Windows";
        if (!Directory.Exists(buildDir))
        {
            Directory.CreateDirectory(buildDir);
        }

        string[] scenes = new string[]
        {
            "Assets/Scenes/Arena_ScrapRing.unity",
            "Assets/Scenes/Arena_Catwalks.unity",
            "Assets/Scenes/Arena_FurnaceDeck.unity",
            "Assets/Scenes/Arena_OverseersRing.unity"
        };

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = buildDir + "/IronCircuit.exe";
        buildPlayerOptions.target = BuildTarget.StandaloneWindows64;
        buildPlayerOptions.options = BuildOptions.None;

        var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        var summary = report.summary;

        if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Build Succeeded!", 
                $"Iron Circuit standalone game was successfully created at:\n\n{buildPlayerOptions.locationPathName}\n\nSize: {summary.totalSize / (1024 * 1024)} MB", 
                "LET'S PLAY!");
            EditorUtility.RevealInFinder(buildPlayerOptions.locationPathName);
        }
        else
        {
            EditorUtility.DisplayDialog("Build Failed", $"Build failed with {summary.totalErrors} errors. Check the Unity Console.", "OK");
        }
    }

    [MenuItem("Iron Circuit/8. Build WebGL Game (Browser Playable)", false, 8)]
    public static void BuildWebGLGame()
    {
        string buildDir = "D:/Chain of 6th/Build_WebGL";
        if (!Directory.Exists(buildDir))
        {
            Directory.CreateDirectory(buildDir);
        }

        string[] scenes = new string[]
        {
            "Assets/Scenes/Arena_ScrapRing.unity",
            "Assets/Scenes/Arena_Catwalks.unity",
            "Assets/Scenes/Arena_FurnaceDeck.unity",
            "Assets/Scenes/Arena_OverseersRing.unity"
        };

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = buildDir;
        buildPlayerOptions.target = BuildTarget.WebGL;
        buildPlayerOptions.options = BuildOptions.None;

        var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        var summary = report.summary;

        if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            string zipPath = "D:/Chain of 6th/IronCircuit_WebGL.zip";
            try
            {
                if (File.Exists(zipPath)) File.Delete(zipPath);
                System.IO.Compression.ZipFile.CreateFromDirectory(buildDir, zipPath);
            }
            catch { }

            EditorUtility.DisplayDialog("WebGL Build Complete!", 
                $"WebGL build was successfully created!\n\nFolder: {buildDir}\nZip: {zipPath}\n\nReady for itch.io:\n1. Change Kind of project to 'HTML'\n2. Upload IronCircuit_WebGL.zip\n3. Tick 'This file will be played in the browser'", 
                "AWESOME!");
            EditorUtility.RevealInFinder(File.Exists(zipPath) ? zipPath : buildDir);
        }
        else
        {
            EditorUtility.DisplayDialog("Build Failed", $"WebGL build failed with {summary.totalErrors} errors. Check Unity Console.", "OK");
        }
    }
}
#endif
