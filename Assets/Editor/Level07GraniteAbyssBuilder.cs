using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds Assets/Scenes/Level07.unity ("Great Shield Granite Abyss") for Dim Time.
/// Unique Canadian Shield deep-space granite &amp; Inuksuk architecture:
/// - Zone 1: Granite Spire Entrance (floating shield monolith + rhythmic stepping cadence + side bonus ledge)
/// - Zone 2: Inuksuk Megalith Ascent (zigzag ascent around 3 towering off-lane stacked-stone Inuksuk sentinels)
/// - Zone 3: Starlight Abyss Bridge &amp; Checkpoint Shrine (longitudinal/diagonal moving bridges + "GRANITE ABYSS")
/// - Zone 4: Nebula Chasm &amp; Secret Branch (unified cosmic nebula plane at Y=-1.8f + WEST upper waving Cosmic Snail)
/// - Zone 5: Great Shield Summit &amp; Finish Arch (climactic granite tower climb + open-sightline portal to Level08)
/// </summary>
public static class Level07GraniteAbyssBuilder
{
    private const string ScenePath = "Assets/Scenes/Level07.unity";
    private const string Level06ScenePath = "Assets/Scenes/Level06.unity";
    private const string ModelsDir = "Assets/Models/Level07";
    private const string MaterialsDir = "Assets/Materials/Level07";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";

    // Unique music track unused by Levels 1-6 (explicitly requested by spec)
    private const string MusicTrackPath = "Assets/Music Tracks/Stupid_Dancer.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string ScreenshotDir = "/Users/dmytro/.gemini/antigravity-cli/brain/fd67a632-50bb-4b36-9db1-f35141ea922b/scratch/level07_views";

    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;
    private const float MaxAllowedGap = 3.60f;
    private const float NebulaPlaneY = -1.80f;
    private const float DeckOverlayOffsetY = 0.03f;

    private static readonly Vector3 CameraFollowOffset = new Vector3(0f, 4.8f, -10.2f);
    private const float CameraLookAtHeight = 2.0f;

    private static int collectibleCount;
    private static int enemyCount;
    private static int hazardCount;
    private static int movingPlatformCount;
    private static int validationErrors;
    private static readonly List<PlatformRecord> sightlinePlatforms = new List<PlatformRecord>();

    private struct GraniteMats
    {
        public Material skybox;
        public Material nebulaPlane;

        public Material graniteTop;
        public Material graniteSlate;
        public Material graniteDark;
        public Material graniteLichen;
        public Material inuksukSlate;
        public Material inuksukDark;
        public Material inuksukAccent;

        public Material starGold;
        public Material starWhite;
        public Material roseGold;
        public Material amethystGlow;
        public Material indigoGlow;
        public Material checkpointDormant;
        public Material portalGold;

        public Material trimAmber;
        public Material trimAmethyst;
        public Material trimTeal;
        public Material trimRose;
        public Material trimSlate;

        public Material pysankaIndigo;
        public Material pysankaGold;
        public Material pysankaRose;

        public Material hazardCore;
        public Material hazardLance;
        public Material enemySlate;
        public Material enemyAmethyst;
        public Material enemyHeadCap;
        public Material eyeGold;
        public Material eyeDark;

        public Material snailShellAmethyst;
        public Material snailShellGold;
        public Material snailBody;
        public Material distantGranite;
        public Material distantStarRim;
        public Material starDustMote;
        public Material nebulaSpark;
    }

    private struct GraniteMeshes
    {
        public Mesh shieldSlabHex;
        public Mesh inuksukTorso;
        public Mesh inuksukArmStone;
        public Mesh inuksukHeadCairn;
        public Mesh graniteSpireChunk;
        public Mesh starlightCrystal;
        public Mesh bridgeTrussSlab;
        public Mesh compassRing;
        public Mesh starLanceBlade;
        public Mesh pysankaCompassEgg;
        public Mesh cosmicSnailShell;
        public Mesh starShardOcta;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }

    [MenuItem("Dim Time/Build Level 7 (Great Shield Granite Abyss)")]
    public static void BuildLevel07()
    {
        BuildInternal(captureScreenshots: false, updateLevel06Portal: true);
    }

    public static void BuildAndVerify()
    {
        BuildInternal(captureScreenshots: true, updateLevel06Portal: true);
    }

    private static void BuildInternal(bool captureScreenshots, bool updateLevel06Portal)
    {
        collectibleCount = 0;
        enemyCount = 0;
        hazardCount = 0;
        movingPlatformCount = 0;
        validationErrors = 0;
        sightlinePlatforms.Clear();

        EnsureDirectory(ModelsDir);
        EnsureDirectory(MaterialsDir);
        EnsureTagExists("Coin");
        EnsureTagExists("Enemy Body");
        EnsureTagExists("Enemy Head");
        EnsureTagExists("Traps");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Level07";

        GraniteMats mats = CreateOrLoadMaterials();
        GraniteMeshes meshes = CreateOrLoadMeshes();

        SetupAtmosphereAndLighting(mats);

        Transform worldRoot = NewGroup("GreatShieldGraniteAbyss_World");
        Transform vistaRoot = NewGroup("CosmicVista", worldRoot);
        Transform z1Root = NewGroup("Zone1_GraniteSpireEntrance", worldRoot);
        Transform z2Root = NewGroup("Zone2_InuksukMegalithAscent", worldRoot);
        Transform z3Root = NewGroup("Zone3_StarlightAbyssBridge", worldRoot);
        Transform z4Root = NewGroup("Zone4_NebulaChasm", worldRoot);
        Transform secretRoot = NewGroup("Zone4_SecretCosmicSnailBranch", worldRoot);
        Transform z5Root = NewGroup("Zone5_GreatShieldSummit", worldRoot);
        Transform sfxRoot = NewGroup("Level07_SFX");

        AudioSource checkpointAudio = CreateSfxSource(sfxRoot, "CheckpointAudio", CheckpointSfxPath, 0.85f);
        AudioSource secretAudio = CreateSfxSource(sfxRoot, "SecretSnailAudio", SecretSfxPath, 0.90f);
        AudioSource respawnAudio = CreateSfxSource(sfxRoot, "RespawnAudio", RespawnSfxPath, 0.72f);

        CreateUnifiedNebulaPlane(worldRoot, mats);
        BuildDistantShieldVista(vistaRoot, mats, meshes);
        CreateCosmicStarParticles(vistaRoot, mats, meshes);
        CreateNebulaDustParticles(vistaRoot, mats);

        var jumpLog = new List<string>();

        BuildZone1(z1Root, mats, meshes, jumpLog);
        BuildZone2(z2Root, mats, meshes, jumpLog);
        BuildZone3(z3Root, mats, meshes, checkpointAudio, jumpLog);
        BuildZone4(z4Root, secretRoot, mats, meshes, secretAudio, jumpLog);
        BuildZone5(z5Root, mats, meshes, jumpLog);

        Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        Level07HudController hud = BuildHud(pixelFont, out Text coinsText);
        if (hud == null)
        {
            Debug.LogWarning("[Level07GraniteAbyssBuilder] HUD controller missing.");
        }

        CreateBackgroundMusic();
        GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.92f, 0f), coinsText, respawnAudio);
        BuildMainCamera(player);

        AuditSightlines(worldRoot, jumpLog);
        AuditUnifiedNebulaPlane(worldRoot, jumpLog);
        AuditDeckOverlays(worldRoot, jumpLog);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UpdateBuildSettings();
        VerifyBuildIndexChain(jumpLog);

        if (captureScreenshots)
        {
            CaptureVerificationScreenshots(player);
        }

        if (updateLevel06Portal)
        {
            UpdateLevel06FinishPortal(jumpLog);
            // Re-open Level07 so it stays the last active scene cleanly
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        Debug.Log($"[Level07GraniteAbyssBuilder] BUILT Level07 | Collectibles={collectibleCount} | Enemies={enemyCount} | Hazards={hazardCount} | Movers={movingPlatformCount} | ValidationErrors={validationErrors}");
        foreach (string line in jumpLog)
        {
            if (line.StartsWith("FAIL"))
            {
                Debug.LogError("[Level07 Audit] " + line);
            }
            else
            {
                Debug.Log("[Level07 Audit] " + line);
            }
        }
    }

    // -------------------------------------------------------------------------
    // ZONE 1: GRANITE SPIRE ENTRANCE (Z = 0 to 34, Y = 0.0 -> 2.4)
    // Rhythmic floating granite steps + optional side bonus ledge + twin off-lane Inuksuk
    // -------------------------------------------------------------------------
    private static void BuildZone1(Transform root, GraniteMats mats, GraniteMeshes meshes, List<string> log)
    {
        // Wide shield-shaped granite spawn monolith
        PlatformRecord spawn = CreateShieldMonolith(root, "Z1_SpawnMonolith", new Vector3(0f, 0.0f, 0f),
            10.0f, 8.0f, 10.0f, mats.graniteTop, mats.inuksukSlate, mats, meshes, isHeroCompass: true);

        // Twin sentinel Inuksuk flanking far off-lane (central 40% sightline 100% open!)
        PlaceInuksukSentinel(root, "Z1_InuksukTwin_West", new Vector3(-10.4f, NebulaPlaneY, 6.2f), 11.8f, true, mats, meshes);
        PlaceInuksukSentinel(root, "Z1_InuksukTwin_East", new Vector3(10.4f, NebulaPlaneY, 6.2f), 11.8f, true, mats, meshes);
        PlaceStarlightCrystalCluster(root, new Vector3(-4.2f, 0.0f, 3.0f), 0.95f, mats.starGold, mats, meshes);
        PlaceStarlightCrystalCluster(root, new Vector3(4.2f, 0.0f, 3.0f), 0.95f, mats.amethystGlow, mats, meshes);

        // Rhythmic 3-beat jump sequence across floating granite slabs over the stellar abyss
        PlatformRecord step1 = CreateShieldMonolith(root, "Z1_RhythmStep_1", new Vector3(-2.2f, 0.50f, 6.8f),
            4.8f, 4.0f, 5.4f, mats.graniteSlate, mats.trimTeal, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(-2.2f, 1.55f, 6.8f), mats, meshes, 0.2f);
        ValidateJump(log, "Z1 Spawn -> Rhythm Step 1", spawn, step1);

        PlatformRecord step2 = CreateShieldMonolith(root, "Z1_RhythmStep_2", new Vector3(2.2f, 1.00f, 12.6f),
            4.6f, 3.8f, 5.8f, mats.graniteTop, mats.trimSlate, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(2.2f, 2.05f, 12.6f), mats, meshes, 0.9f);
        PlaceFloatingGraniteCrag(root, new Vector3(9.2f, -0.6f, 14.5f), 2.5f, 6.4f, mats, meshes);
        ValidateJump(log, "Z1 Rhythm Step 1 -> Rhythm Step 2", step1, step2);

        PlatformRecord step3 = CreateShieldMonolith(root, "Z1_RhythmStep_3", new Vector3(-0.8f, 1.50f, 18.2f),
            5.2f, 3.8f, 6.2f, mats.graniteSlate, mats.trimAmber, mats, meshes, isHeroCompass: true);
        CreatePysankaSunCompass(root, new Vector3(-0.8f, 2.55f, 18.2f), mats, meshes, 1.6f);
        PlaceFloatingGraniteCrag(root, new Vector3(-9.6f, -0.2f, 19.0f), 2.6f, 7.6f, mats, meshes);
        ValidateJump(log, "Z1 Rhythm Step 2 -> Rhythm Step 3", step2, step3);

        // Optional elevated west side bonus ledge (forward-left sightline!)
        PlatformRecord bonusW = CreateShieldMonolith(root, "Z1_SideBonusLedge_W", new Vector3(-6.0f, 2.00f, 24.4f),
            4.0f, 4.0f, 6.2f, mats.inuksukSlate, mats.trimRose, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(-6.6f, 3.05f, 23.6f), mats, meshes, 2.1f);
        CreateBonusPysankaGem(root, new Vector3(-5.4f, 3.10f, 25.2f), mats.pysankaRose, mats, meshes, 2.7f);
        PlaceStarlightCrystalCluster(root, new Vector3(-7.3f, 2.00f, 25.5f), 0.85f, mats.roseGold, mats, meshes);
        ValidateJump(log, "Z1 Rhythm Step 3 -> Side Bonus Ledge W", step3, bonusW);

        // Main forward Shield Bastion
        PlatformRecord bastion = CreateShieldMonolith(root, "Z1_ShieldBastion", new Vector3(1.6f, 2.00f, 24.4f),
            6.0f, 4.6f, 6.4f, mats.graniteTop, mats.trimTeal, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(1.6f, 3.05f, 24.4f), mats, meshes, 3.0f);
        PlaceStarlightBeacon(root, new Vector3(3.8f, 2.00f, 25.8f), 1.0f, mats, meshes);
        ValidateJump(log, "Z1 Rhythm Step 3 -> Shield Bastion", step3, bastion);

        // Entrance Overlook facing the soaring Zone 2 Inuksuk Megaliths
        PlatformRecord overlook = CreateShieldMonolith(root, "Z1_EntranceOverlook", new Vector3(0.0f, 2.40f, 31.8f),
            8.8f, 5.4f, 7.0f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: true);
        PlaceInuksukCairnMarker(root, new Vector3(-3.6f, 2.40f, 33.4f), 1.15f, mats, meshes);
        PlaceInuksukCairnMarker(root, new Vector3(3.6f, 2.40f, 33.4f), 1.15f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(0.0f, 3.45f, 31.8f), mats, meshes, 3.8f);
        ValidateJump(log, "Z1 Side Bonus Ledge W -> Entrance Overlook", bonusW, overlook);
        ValidateJump(log, "Z1 Shield Bastion -> Entrance Overlook", bastion, overlook);
    }

    // -------------------------------------------------------------------------
    // ZONE 2: INUKSUK MEGALITH ASCENT (Z = 38 to 89, Y = 2.6 -> 9.6)
    // Vertical zigzag climbing around 3 monumental off-lane Inuksuk sentinels
    // -------------------------------------------------------------------------
    private static void BuildZone2(Transform root, GraniteMats mats, GraniteMeshes meshes, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z1_EntranceOverlook", center = new Vector3(0f, 2.40f, 31.8f), halfW = 4.4f, halfD = 2.7f, topY = 2.40f };

        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 4.2f, 37.6f), new Vector3(7.6f, 3.8f, 2.8f),
            "Zone 2 · Inuksuk Megalith Ascent", "INUKSUK MEGALITH ASCENT", new Color(0.92f, 0.72f, 1.00f, 1f));

        // Three colossal off-lane stacked-stone Inuksuk Granite Sentinels
        PlaceInuksukSentinel(root, "Z2_InuksukSentinel_East", new Vector3(10.6f, NebulaPlaneY, 49.0f), 23.0f, true, mats, meshes);
        PlaceInuksukSentinel(root, "Z2_InuksukSentinel_West", new Vector3(-11.0f, NebulaPlaneY, 63.0f), 27.0f, true, mats, meshes);
        PlaceInuksukSentinel(root, "Z2_InuksukSentinel_NorthE", new Vector3(11.0f, NebulaPlaneY, 76.5f), 24.0f, true, mats, meshes);
        PlaceFloatingGraniteCrag(root, new Vector3(-10.8f, 0.5f, 46.5f), 3.0f, 10.5f, mats, meshes);
        PlaceFloatingGraniteCrag(root, new Vector3(11.6f, 1.0f, 64.5f), 3.2f, 11.8f, mats, meshes);

        // Ascent Base Landing
        PlatformRecord baseDeck = CreateShieldMonolith(root, "Z2_AscentBase", new Vector3(0.0f, 2.60f, 38.8f),
            7.6f, 4.8f, 6.2f, mats.graniteSlate, mats.trimSlate, mats, meshes, isHeroCompass: false);
        PlaceStarlightCrystalCluster(root, new Vector3(-3.0f, 2.60f, 40.2f), 0.95f, mats.amethystGlow, mats, meshes);
        PlaceStarlightCrystalCluster(root, new Vector3(3.0f, 2.60f, 40.2f), 0.95f, mats.starGold, mats, meshes);
        ValidateJump(log, "Z1 Entrance Overlook -> Z2 Ascent Base", prev, baseDeck);

        // Diagonal ascending step toward East sentinel
        PlatformRecord eastStep = CreateShieldMonolith(root, "Z2_EastStep_1", new Vector3(2.8f, 3.40f, 44.8f),
            5.0f, 4.0f, 6.6f, mats.graniteTop, mats.trimTeal, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(2.8f, 4.45f, 44.8f), mats, meshes, 0.4f);
        ValidateJump(log, "Z2 Ascent Base -> East Step 1", baseDeck, eastStep);

        // East Sentinel Terrace with Rotating Stardust Hazard Beam #1
        PlatformRecord eastTerrace = CreateShieldMonolith(root, "Z2_EastSentinelTerrace", new Vector3(3.0f, 4.20f, 51.6f),
            6.4f, 5.2f, 7.6f, mats.inuksukSlate, mats.trimAmber, mats, meshes, isHeroCompass: true);
        CreateRotatingStardustBeam(root, "Z2_StardustBeam_East", new Vector3(3.0f, 4.20f, 51.6f), 2.28f, 0.24f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(0.7f, 5.25f, 51.6f), mats, meshes, 1.1f);
        CreatePysankaSunCompass(root, new Vector3(5.2f, 5.25f, 51.6f), mats, meshes, 1.8f);
        ValidateJump(log, "Z2 East Step 1 -> East Sentinel Terrace", eastStep, eastTerrace);

        // Counterweight Granite Vertical Lift on West flank
        PlatformRecord liftWLow = CreateMovingGraniteBridge(
            root, "Z2_CounterweightLift_W",
            new Vector3(-2.6f, 4.30f, 57.6f),
            new[] { new Vector3(-2.6f, 4.30f, 57.6f), new Vector3(-2.6f, 6.10f, 57.6f) },
            5.0f, 4.2f, 0.11f, mats.trimAmber, mats, meshes,
            waitSeconds: 1.40f
        );
        PlatformRecord liftWHigh = WithCenter(liftWLow, new Vector3(-2.6f, 6.10f, 57.6f));
        ValidateJump(log, "Z2 East Sentinel Terrace -> Counterweight Lift W (low)", eastTerrace, liftWLow);

        // West Megalith Bridge with patrolling Cosmic Granite Warden #1
        PlatformRecord westBridge = CreateShieldMonolith(root, "Z2_WestMegalithBridge", new Vector3(-2.0f, 6.30f, 64.2f),
            6.6f, 4.8f, 9.0f, mats.graniteTop, mats.trimSlate, mats, meshes, isHeroCompass: false);
        CreateCosmicWardenEnemy(
            root, "Z2_CosmicWarden_1", true,
            new[] { new Vector3(-4.4f, 6.30f, 64.2f), new Vector3(0.4f, 6.30f, 64.2f) },
            0.20f, mats, meshes
        );
        CreatePysankaSunCompass(root, new Vector3(-2.0f, 7.35f, 65.8f), mats, meshes, 2.3f);
        ValidateJump(log, "Z2 Counterweight Lift W (high) -> West Megalith Bridge", liftWHigh, westBridge);

        // Ascending Step-Back Mid Ledge
        PlatformRecord stepBack = CreateShieldMonolith(root, "Z2_StepBack_Mid", new Vector3(1.2f, 7.10f, 70.0f),
            5.0f, 4.0f, 9.6f, mats.graniteSlate, mats.trimAmethyst, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(1.2f, 8.15f, 70.0f), mats, meshes, 2.9f);
        ValidateJump(log, "Z2 West Megalith Bridge -> Step Back Mid", westBridge, stepBack);

        // Upper Inuksuk Watch with counter-rotating Stardust Hazard Beam #2
        PlatformRecord upperWatch = CreateShieldMonolith(root, "Z2_UpperInuksukWatch", new Vector3(2.2f, 7.90f, 76.2f),
            6.4f, 5.2f, 10.6f, mats.inuksukSlate, mats.trimRose, mats, meshes, isHeroCompass: true);
        CreateRotatingStardustBeam(root, "Z2_StardustBeam_Upper", new Vector3(2.2f, 7.90f, 76.2f), 2.28f, -0.27f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-0.1f, 8.95f, 76.2f), mats, meshes, 3.4f);
        CreatePysankaSunCompass(root, new Vector3(4.5f, 8.95f, 76.2f), mats, meshes, 4.0f);
        ValidateJump(log, "Z2 Step Back Mid -> Upper Inuksuk Watch", stepBack, upperWatch);

        // High Sentinel Lift up to Ridge Deck
        PlatformRecord highLiftLow = CreateMovingGraniteBridge(
            root, "Z2_HighSentinelLift",
            new Vector3(0.0f, 8.00f, 82.6f),
            new[] { new Vector3(0.0f, 8.00f, 82.6f), new Vector3(0.0f, 9.40f, 82.6f) },
            5.2f, 4.2f, 0.11f, mats.trimRose, mats, meshes,
            waitSeconds: 1.35f
        );
        PlatformRecord highLiftHigh = WithCenter(highLiftLow, new Vector3(0.0f, 9.40f, 82.6f));
        ValidateJump(log, "Z2 Upper Inuksuk Watch -> High Sentinel Lift (low)", upperWatch, highLiftLow);

        // Megalith Ridge Deck overlooking the Starlight Abyss Bridge
        PlatformRecord ridge = CreateShieldMonolith(root, "Z2_MegalithRidgeDeck", new Vector3(0.0f, 9.60f, 88.8f),
            8.2f, 4.8f, 12.2f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: false);
        PlaceStarlightBeacon(root, new Vector3(-3.3f, 9.60f, 90.2f), 1.15f, mats, meshes);
        PlaceStarlightBeacon(root, new Vector3(3.3f, 9.60f, 90.2f), 1.15f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(0.0f, 10.65f, 88.8f), mats, meshes, 4.6f);
        ValidateJump(log, "Z2 High Sentinel Lift (high) -> Megalith Ridge Deck", highLiftHigh, ridge);
    }

    // -------------------------------------------------------------------------
    // ZONE 3: STARLIGHT ABYSS BRIDGE & CHECKPOINT SHRINE (Z = 95 to 136, Y = 9.6 -> 2.4)
    // Open shrine monolith ("GRANITE ABYSS") + longitudinal/diagonal moving bridges
    // -------------------------------------------------------------------------
    private static void BuildZone3(Transform root, GraniteMats mats, GraniteMeshes meshes, AudioSource checkpointAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z2_MegalithRidgeDeck", center = new Vector3(0f, 9.60f, 88.8f), halfW = 4.1f, halfD = 2.4f, topY = 9.60f };

        // Grand flanking canyon monoliths deep off-lane
        for (int i = 0; i < 4; i++)
        {
            float z = 96.0f + i * 10.5f;
            float xSpread = 10.4f + (i % 2) * 1.8f;
            PlaceFloatingGraniteCrag(root, new Vector3(-xSpread, 1.8f, z), 3.1f, 16.5f + (i % 2) * 2.5f, mats, meshes);
            PlaceFloatingGraniteCrag(root, new Vector3(xSpread, 1.8f, z + 1.2f), 3.1f, 17.0f + ((i + 1) % 2) * 2.0f, mats, meshes);
        }

        // Mid-level Checkpoint Shrine Monolith ("GRANITE ABYSS")
        PlatformRecord cp = CreateShieldMonolith(root, "Z3_CheckpointMonolith", new Vector3(0.0f, 9.60f, 96.4f),
            10.8f, 7.4f, 12.2f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: false);
        BuildGraniteCheckpointShrine(root, new Vector3(0.0f, 9.60f, 96.6f), mats, meshes, checkpointAudio);
        ValidateJump(log, "Z2 Megalith Ridge Deck -> Z3 Checkpoint Monolith", prev, cp);

        // Bridge 1: Longitudinal forward-back Z-shuttle over cosmic void
        Vector3 b1Near = new Vector3(0.0f, 8.50f, 102.8f);
        Vector3 b1Far = new Vector3(0.0f, 8.50f, 105.0f);
        PlatformRecord b1 = CreateMovingGraniteBridge(
            root, "Z3_AbyssBridge_1", b1Near, new[] { b1Near, b1Far },
            5.2f, 4.2f, 0.14f, mats.trimTeal, mats, meshes, waitSeconds: 1.10f
        );
        ValidateJump(log, "Z3 Checkpoint -> Abyss Bridge 1 (mid)", cp, WithCenter(b1, (b1Near + b1Far) * 0.5f));
        ValidateJump(log, "Z3 Checkpoint -> Abyss Bridge 1 (far)", cp, WithCenter(b1, b1Far));

        // Mid-Bridge Bastion with patrolling Cosmic Warden #2
        PlatformRecord midBastion = CreateShieldMonolith(root, "Z3_MidBridgeBastion", new Vector3(0.0f, 7.40f, 110.4f),
            7.2f, 4.8f, 10.0f, mats.inuksukSlate, mats.trimAmethyst, mats, meshes, isHeroCompass: false);
        CreateCosmicWardenEnemy(
            root, "Z3_CosmicWarden_2", false,
            new[] { new Vector3(-2.4f, 7.40f, 110.4f), new Vector3(2.4f, 7.40f, 110.4f) },
            0.21f, mats, meshes
        );
        CreatePysankaSunCompass(root, new Vector3(-2.5f, 8.45f, 111.8f), mats, meshes, 0.7f);
        CreatePysankaSunCompass(root, new Vector3(2.5f, 8.45f, 111.8f), mats, meshes, 1.4f);
        ValidateJump(log, "Z3 Abyss Bridge 1 (mid) -> Mid Bridge Bastion", WithCenter(b1, (b1Near + b1Far) * 0.5f), midBastion);
        ValidateJump(log, "Z3 Abyss Bridge 1 (near) -> Mid Bridge Bastion", WithCenter(b1, b1Near), midBastion);

        // Bridge 2: Diagonal forward shuttle
        Vector3 b2A = new Vector3(-1.6f, 6.20f, 116.4f);
        Vector3 b2B = new Vector3(1.6f, 6.20f, 117.6f);
        PlatformRecord b2 = CreateMovingGraniteBridge(
            root, "Z3_AbyssBridge_2", b2A, new[] { b2A, b2B },
            5.2f, 4.0f, 0.17f, mats.trimAmber, mats, meshes, waitSeconds: 0.95f
        );
        ValidateJump(log, "Z3 Mid Bridge Bastion -> Abyss Bridge 2 (mid)", midBastion, WithCenter(b2, (b2A + b2B) * 0.5f));
        ValidateJump(log, "Z3 Mid Bridge Bastion -> Abyss Bridge 2 (far)", midBastion, WithCenter(b2, b2B));

        // Keyway Deck with Rotating Stardust Hazard Beam #3
        PlatformRecord keyway = CreateShieldMonolith(root, "Z3_KeywayDeck", new Vector3(0.0f, 4.90f, 123.6f),
            7.2f, 5.2f, 7.6f, mats.graniteTop, mats.trimRose, mats, meshes, isHeroCompass: true);
        CreateRotatingStardustBeam(root, "Z3_StardustBeam_Bridge", new Vector3(0.0f, 4.90f, 123.6f), 2.32f, 0.25f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-2.6f, 5.95f, 123.6f), mats, meshes, 2.1f);
        CreatePysankaSunCompass(root, new Vector3(2.6f, 5.95f, 123.6f), mats, meshes, 2.8f);
        ValidateJump(log, "Z3 Abyss Bridge 2 (mid) -> Keyway Deck", WithCenter(b2, (b2A + b2B) * 0.5f), keyway);
        ValidateJump(log, "Z3 Abyss Bridge 2 (near) -> Keyway Deck", WithCenter(b2, b2A), keyway);

        // Bridge 3: Descending longitudinal void shuttle into the Nebula Chasm
        Vector3 b3Near = new Vector3(0.0f, 3.60f, 129.6f);
        Vector3 b3Far = new Vector3(0.0f, 3.60f, 131.6f);
        PlatformRecord b3 = CreateMovingGraniteBridge(
            root, "Z3_AbyssBridge_3", b3Near, new[] { b3Near, b3Far },
            5.2f, 4.0f, 0.15f, mats.trimAmethyst, mats, meshes, waitSeconds: 1.05f
        );
        ValidateJump(log, "Z3 Keyway Deck -> Abyss Bridge 3 (mid)", keyway, WithCenter(b3, (b3Near + b3Far) * 0.5f));
        ValidateJump(log, "Z3 Keyway Deck -> Abyss Bridge 3 (far)", keyway, WithCenter(b3, b3Far));

        // Zone transition check validated in Zone 4
    }

    // -------------------------------------------------------------------------
    // ZONE 4: NEBULA CHASM & SECRET BRANCH (Unified Nebula Plane Y = -1.80f)
    // Moving granite ferries + optional WEST upper ledge to waving Cosmic Snail
    // -------------------------------------------------------------------------
    private static void BuildZone4(Transform root, Transform secretRoot, GraniteMats mats, GraniteMeshes meshes, AudioSource secretAudio, List<string> log)
    {
        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 4.2f, 136.0f), new Vector3(8.6f, 3.8f, 2.8f),
            "Zone 4 · Nebula Chasm", "NEBULA CHASM", new Color(0.84f, 0.56f, 1.00f, 1f));

        // Far off-lane monoliths & crystal spires rising from the unified cosmic dust plane
        PlaceInuksukSentinel(root, "Z4_ChasmSentinel_East", new Vector3(12.2f, NebulaPlaneY, 152.0f), 19.0f, false, mats, meshes);
        PlaceFloatingGraniteCrag(root, new Vector3(13.6f, NebulaPlaneY + 0.5f, 166.0f), 3.4f, 13.0f, mats, meshes);
        PlaceInuksukSentinel(secretRoot, "Z4_SecretGuardian_FarW", new Vector3(-23.2f, NebulaPlaneY, 160.2f), 22.0f, true, mats, meshes);

        // Chasm Pier (both main path ahead and WEST secret ledge clearly visible in camera FOV!)
        PlatformRecord pier = CreateShieldMonolith(root, "Z4_ChasmPier", new Vector3(0.0f, 2.40f, 136.4f),
            8.8f, 5.2f, 5.6f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: true);
        PlaceStarlightBeacon(root, new Vector3(-3.6f, 2.40f, 137.8f), 1.0f, mats, meshes);
        PlaceStarlightBeacon(root, new Vector3(3.6f, 2.40f, 137.8f), 1.0f, mats, meshes);

        PlatformRecord b3Mid = new PlatformRecord { name = "Z3_AbyssBridge_3", center = new Vector3(0.0f, 3.60f, 130.6f), halfW = 2.6f, halfD = 2.0f, topY = 3.60f };
        PlatformRecord b3Near = new PlatformRecord { name = "Z3_AbyssBridge_3", center = new Vector3(0.0f, 3.60f, 129.6f), halfW = 2.6f, halfD = 2.0f, topY = 3.60f };
        ValidateJump(log, "Z3 Abyss Bridge 3 (mid) -> Z4 Chasm Pier", b3Mid, pier);
        ValidateJump(log, "Z3 Abyss Bridge 3 (near) -> Z4 Chasm Pier", b3Near, pier);

        // Moving Granite Ferry 1 (lateral)
        Vector3 f1A = new Vector3(-3.0f, 1.60f, 143.2f);
        Vector3 f1B = new Vector3(2.4f, 1.60f, 143.2f);
        PlatformRecord f1 = CreateMovingGraniteBridge(root, "Z4_GraniteFerry_1", f1A, new[] { f1A, f1B },
            5.2f, 4.2f, 0.17f, mats.trimTeal, mats, meshes, waitSeconds: 0.50f);
        ValidateJump(log, "Z4 Chasm Pier -> Granite Ferry 1 (mid)", pier, WithCenter(f1, (f1A + f1B) * 0.5f));

        // Nebula Crag Island with patrolling Cosmic Warden #3
        PlatformRecord cragIsle = CreateShieldMonolith(root, "Z4_NebulaCragIsle", new Vector3(1.2f, 1.80f, 150.2f),
            6.8f, 5.0f, 4.8f, mats.inuksukSlate, mats.trimAmethyst, mats, meshes, isHeroCompass: false);
        CreateCosmicWardenEnemy(
            root, "Z4_CosmicWarden_3", true,
            new[] { new Vector3(-1.3f, 1.80f, 150.2f), new Vector3(3.7f, 1.80f, 150.2f) },
            0.22f, mats, meshes
        );
        CreatePysankaSunCompass(root, new Vector3(1.2f, 2.85f, 151.9f), mats, meshes, 0.8f);
        ValidateJump(log, "Z4 Granite Ferry 1 (mid) -> Nebula Crag Isle", WithCenter(f1, (f1A + f1B) * 0.5f), cragIsle);

        // Moving Granite Ferry 2 (counter-phase lateral)
        Vector3 f2A = new Vector3(2.8f, 1.60f, 157.0f);
        Vector3 f2B = new Vector3(-2.4f, 1.60f, 157.0f);
        PlatformRecord f2 = CreateMovingGraniteBridge(root, "Z4_GraniteFerry_2", f2A, new[] { f2A, f2B },
            5.2f, 4.2f, 0.19f, mats.trimRose, mats, meshes, waitSeconds: 0.50f);
        ValidateJump(log, "Z4 Nebula Crag Isle -> Granite Ferry 2 (mid)", cragIsle, WithCenter(f2, (f2A + f2B) * 0.5f));

        // Starlight Reef Isle
        PlatformRecord reef = CreateShieldMonolith(root, "Z4_StarlightReefIsle", new Vector3(-1.2f, 2.00f, 163.8f),
            6.8f, 5.0f, 5.0f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: true);
        PlaceStarlightCrystalCluster(root, new Vector3(-3.6f, 2.00f, 164.8f), 1.0f, mats.amethystGlow, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-1.2f, 3.05f, 163.8f), mats, meshes, 1.9f);
        ValidateJump(log, "Z4 Granite Ferry 2 (mid) -> Starlight Reef Isle", WithCenter(f2, (f2A + f2B) * 0.5f), reef);

        // Moving Granite Ferry 3
        Vector3 f3A = new Vector3(-2.4f, 2.00f, 170.6f);
        Vector3 f3B = new Vector3(2.4f, 2.00f, 170.6f);
        PlatformRecord f3 = CreateMovingGraniteBridge(root, "Z4_GraniteFerry_3", f3A, new[] { f3A, f3B },
            5.2f, 4.2f, 0.20f, mats.trimAmethyst, mats, meshes, waitSeconds: 0.50f);
        ValidateJump(log, "Z4 Starlight Reef Isle -> Granite Ferry 3 (mid)", reef, WithCenter(f3, (f3A + f3B) * 0.5f));

        // Chasm Exit Bastion (convergence of main path + secret branch)
        PlatformRecord exitBastion = CreateShieldMonolith(root, "Z4_ChasmExitBastion", new Vector3(0.0f, 2.20f, 177.4f),
            8.8f, 5.0f, 5.4f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: true);
        PlaceInuksukCairnMarker(root, new Vector3(-3.6f, 2.20f, 178.8f), 1.15f, mats, meshes);
        PlaceInuksukCairnMarker(root, new Vector3(3.6f, 2.20f, 178.8f), 1.15f, mats, meshes);
        ValidateJump(log, "Z4 Granite Ferry 3 (mid) -> Chasm Exit Bastion", WithCenter(f3, (f3A + f3B) * 0.5f), exitBastion);

        // ---------------- SECRET BRANCH (WEST / LEFT UPPER STARLIGHT LEDGE) ----------------
        PlatformRecord sec1 = CreateShieldMonolith(secretRoot, "Z4_SecretLedge_1", new Vector3(-6.2f, 3.10f, 141.6f),
            4.8f, 4.0f, 6.2f, mats.inuksukSlate, mats.trimAmethyst, mats, meshes, isHeroCompass: false);
        CreateBonusPysankaGem(secretRoot, new Vector3(-6.2f, 4.20f, 141.6f), mats.pysankaGold, mats, meshes, 0.4f);
        PlaceStarlightCrystalCluster(secretRoot, new Vector3(-7.9f, 3.10f, 142.8f), 0.90f, mats.amethystGlow, mats, meshes);
        ValidateJump(log, "Z4 Chasm Pier -> Secret Ledge 1", pier, sec1);

        PlatformRecord secLiftLow = CreateMovingGraniteBridge(
            secretRoot, "Z4_SecretLift",
            new Vector3(-10.4f, 3.20f, 147.2f),
            new[] { new Vector3(-10.4f, 3.20f, 147.2f), new Vector3(-10.4f, 5.60f, 147.2f) },
            4.8f, 4.2f, 0.11f, mats.trimAmethyst, mats, meshes, waitSeconds: 1.35f
        );
        PlatformRecord secLiftHigh = WithCenter(secLiftLow, new Vector3(-10.4f, 5.60f, 147.2f));
        ValidateJump(log, "Z4 Secret Ledge 1 -> Secret Lift (low)", sec1, secLiftLow);

        PlatformRecord secDeck = CreateShieldMonolith(secretRoot, "Z4_SecretStarlightDeck", new Vector3(-13.4f, 5.90f, 153.0f),
            5.0f, 4.2f, 8.8f, mats.graniteSlate, mats.trimRose, mats, meshes, isHeroCompass: false);
        CreateBonusPysankaGem(secretRoot, new Vector3(-13.4f, 7.00f, 153.0f), mats.pysankaRose, mats, meshes, 1.3f);
        PlaceStarlightBeacon(secretRoot, new Vector3(-15.2f, 5.90f, 154.4f), 0.95f, mats, meshes);
        ValidateJump(log, "Z4 Secret Lift (high) -> Secret Starlight Deck", secLiftHigh, secDeck);

        // Cosmic Snail Sanctuary (Easter Egg + 3 bonus Pysanka gems + custom popup!)
        PlatformRecord snailTerrace = CreateShieldMonolith(secretRoot, "Z4_CosmicSnailSanctuary", new Vector3(-14.2f, 6.20f, 160.2f),
            7.8f, 6.6f, 9.2f, mats.graniteTop, mats.trimAmethyst, mats, meshes, isHeroCompass: false);
        PlaceStarlightCrystalCluster(secretRoot, new Vector3(-17.4f, 6.20f, 161.6f), 1.25f, mats.amethystGlow, mats, meshes);
        PlaceStarlightCrystalCluster(secretRoot, new Vector3(-11.0f, 6.20f, 162.4f), 1.10f, mats.roseGold, mats, meshes);
        CreateBonusPysankaGem(secretRoot, new Vector3(-16.2f, 7.30f, 158.8f), mats.pysankaGold, mats, meshes, 2.0f);
        CreateBonusPysankaGem(secretRoot, new Vector3(-14.2f, 7.30f, 162.6f), mats.pysankaIndigo, mats, meshes, 2.6f);
        CreateBonusPysankaGem(secretRoot, new Vector3(-11.8f, 7.30f, 159.2f), mats.pysankaRose, mats, meshes, 3.2f);
        BuildWavingCosmicSnail(secretRoot, new Vector3(-14.2f, 6.28f, 160.6f), mats, meshes, secretAudio);
        ValidateJump(log, "Z4 Secret Starlight Deck -> Cosmic Snail Sanctuary", secDeck, snailTerrace);

        // Clear forward-right descending return cascade back to Chasm Exit Bastion
        PlatformRecord ret1 = CreateShieldMonolith(secretRoot, "Z4_SecretReturn_1", new Vector3(-10.2f, 4.80f, 166.8f),
            4.8f, 4.0f, 7.8f, mats.graniteSlate, mats.trimAmber, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(secretRoot, new Vector3(-10.2f, 5.85f, 166.8f), mats, meshes, 3.8f);
        PlatformRecord ret2 = CreateShieldMonolith(secretRoot, "Z4_SecretReturn_2", new Vector3(-5.6f, 3.40f, 172.6f),
            4.8f, 4.0f, 6.4f, mats.graniteTop, mats.trimRose, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(secretRoot, new Vector3(-5.6f, 4.45f, 172.6f), mats, meshes, 4.3f);
        ValidateJump(log, "Z4 Cosmic Snail Sanctuary -> Return 1", snailTerrace, ret1);
        ValidateJump(log, "Z4 Return 1 -> Return 2", ret1, ret2);
        ValidateJump(log, "Z4 Return 2 -> Chasm Exit Bastion", ret2, exitBastion);
    }

    // -------------------------------------------------------------------------
    // ZONE 5: GREAT SHIELD SUMMIT & FINISH ARCH (Z = 184 to 232, Y = 2.6 -> 10.0)
    // Climactic ascent to the apex of the Great Shield granite tower -> Level08!
    // -------------------------------------------------------------------------
    private static void BuildZone5(Transform root, GraniteMats mats, GraniteMeshes meshes, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z4_ChasmExitBastion", center = new Vector3(0f, 2.20f, 177.4f), halfW = 4.4f, halfD = 2.5f, topY = 2.20f };

        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 4.2f, 182.8f), new Vector3(7.6f, 3.8f, 2.8f),
            "Zone 5 · Great Shield Summit", "GREAT SHIELD SUMMIT", new Color(1.00f, 0.88f, 0.44f, 1f));

        // Colossal guardian Inuksuk sentinels flanking the summit tower far off-lane
        PlaceInuksukSentinel(root, "Z5_SummitInuksuk_West", new Vector3(-11.4f, NebulaPlaneY, 206.0f), 30.0f, true, mats, meshes);
        PlaceInuksukSentinel(root, "Z5_SummitInuksuk_East", new Vector3(11.4f, NebulaPlaneY, 206.0f), 30.0f, true, mats, meshes);
        PlaceFloatingGraniteCrag(root, new Vector3(-12.2f, 1.4f, 224.0f), 3.6f, 18.0f, mats, meshes);
        PlaceFloatingGraniteCrag(root, new Vector3(12.2f, 1.4f, 224.0f), 3.6f, 18.0f, mats, meshes);

        // Shield Approach
        PlatformRecord approach = CreateShieldMonolith(root, "Z5_ShieldApproach", new Vector3(0.0f, 2.60f, 184.2f),
            7.6f, 4.8f, 6.0f, mats.graniteSlate, mats.trimAmber, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(0.0f, 3.65f, 184.2f), mats, meshes, 0.5f);
        ValidateJump(log, "Z4 Chasm Exit Bastion -> Z5 Shield Approach", prev, approach);

        // Grand Summit Granite Lift
        PlatformRecord liftLow = CreateMovingGraniteBridge(
            root, "Z5_ShieldLift",
            new Vector3(0.0f, 2.70f, 190.4f),
            new[] { new Vector3(0.0f, 2.70f, 190.4f), new Vector3(0.0f, 5.40f, 190.4f) },
            5.2f, 4.2f, 0.11f, mats.trimAmber, mats, meshes, waitSeconds: 1.35f
        );
        PlatformRecord liftHigh = WithCenter(liftLow, new Vector3(0.0f, 5.40f, 190.4f));
        ValidateJump(log, "Z5 Shield Approach -> Shield Lift (low)", approach, liftLow);

        // Stardust Bastion with fastest Rotating Stardust Hazard Beam #4
        PlatformRecord bastion = CreateShieldMonolith(root, "Z5_StardustBastion", new Vector3(0.0f, 5.60f, 196.8f),
            7.6f, 5.4f, 8.8f, mats.inuksukSlate, mats.trimRose, mats, meshes, isHeroCompass: true);
        CreateRotatingStardustBeam(root, "Z5_StardustBeam_Summit", new Vector3(0.0f, 5.60f, 196.8f), 2.38f, 0.33f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-2.7f, 6.65f, 196.8f), mats, meshes, 1.2f);
        CreatePysankaSunCompass(root, new Vector3(2.7f, 6.65f, 196.8f), mats, meshes, 2.0f);
        ValidateJump(log, "Z5 Shield Lift (high) -> Stardust Bastion", liftHigh, bastion);

        // Twin flanking Great Shield ascent steps
        PlatformRecord ascE = CreateShieldMonolith(root, "Z5_ShieldAscent_E", new Vector3(2.8f, 6.50f, 202.8f),
            4.8f, 4.0f, 9.6f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(2.8f, 7.55f, 202.8f), mats, meshes, 2.6f);
        ValidateJump(log, "Z5 Stardust Bastion -> Shield Ascent E", bastion, ascE);

        PlatformRecord ascW = CreateShieldMonolith(root, "Z5_ShieldAscent_W", new Vector3(-2.8f, 7.40f, 208.4f),
            4.8f, 4.0f, 10.6f, mats.graniteSlate, mats.trimAmethyst, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(-2.8f, 8.45f, 208.4f), mats, meshes, 3.2f);
        ValidateJump(log, "Z5 Shield Ascent E -> Shield Ascent W", ascE, ascW);

        // Twin Cosmic Granite Warden Guard Deck
        PlatformRecord guard = CreateShieldMonolith(root, "Z5_WardenGuardDeck", new Vector3(0.0f, 8.30f, 214.6f),
            9.2f, 5.6f, 11.4f, mats.graniteTop, mats.trimRose, mats, meshes, isHeroCompass: false);
        CreateCosmicWardenEnemy(
            root, "Z5_SummitWarden_L", true,
            new[] { new Vector3(-3.6f, 8.30f, 213.8f), new Vector3(-0.4f, 8.30f, 213.8f) },
            0.23f, mats, meshes
        );
        CreateCosmicWardenEnemy(
            root, "Z5_SummitWarden_R", false,
            new[] { new Vector3(3.6f, 8.30f, 215.4f), new Vector3(0.4f, 8.30f, 215.4f) },
            0.25f, mats, meshes
        );
        PlaceStarlightBeacon(root, new Vector3(-3.9f, 8.30f, 216.6f), 1.15f, mats, meshes);
        PlaceStarlightBeacon(root, new Vector3(3.9f, 8.30f, 216.6f), 1.15f, mats, meshes);
        ValidateJump(log, "Z5 Shield Ascent W -> Warden Guard Deck", ascW, guard);

        // Final Summit Threshold Step
        PlatformRecord stepTop = CreateShieldMonolith(root, "Z5_SummitStep", new Vector3(0.0f, 9.20f, 220.6f),
            6.0f, 3.8f, 12.2f, mats.inuksukSlate, mats.trimAmber, mats, meshes, isHeroCompass: false);
        CreatePysankaSunCompass(root, new Vector3(0.0f, 10.25f, 220.6f), mats, meshes, 3.9f);
        ValidateJump(log, "Z5 Warden Guard Deck -> Summit Step", guard, stepTop);

        // Grand Great Shield Summit & Open-Sightline Finish Arch -> Level08!
        PlatformRecord summit = CreateShieldMonolith(root, "Z5_GreatShieldSummit", new Vector3(0.0f, 10.00f, 229.6f),
            14.0f, 11.2f, 13.8f, mats.graniteTop, mats.trimAmber, mats, meshes, isHeroCompass: false);
        PlaceStarlightCrystalCluster(root, new Vector3(-5.8f, 10.00f, 226.4f), 1.45f, mats.starGold, mats, meshes);
        PlaceStarlightCrystalCluster(root, new Vector3(5.8f, 10.00f, 226.4f), 1.45f, mats.amethystGlow, mats, meshes);
        PlaceInuksukCairnMarker(root, new Vector3(-5.6f, 10.00f, 232.6f), 1.40f, mats, meshes);
        PlaceInuksukCairnMarker(root, new Vector3(5.6f, 10.00f, 232.6f), 1.40f, mats, meshes);
        BuildGreatShieldFinishArch(root, new Vector3(0.0f, 10.00f, 231.0f), mats, meshes);
        ValidateJump(log, "Z5 Summit Step -> Great Shield Summit", stepTop, summit);
    }

    // -------------------------------------------------------------------------
    // ARCHITECTURE, UNIFIED NEBULA PLANE & PROPS
    // -------------------------------------------------------------------------
    private static void CreateUnifiedNebulaPlane(Transform parent, GraniteMats mats)
    {
        GameObject nebula = GameObject.CreatePrimitive(PrimitiveType.Plane);
        nebula.name = "NebulaAbyssPlane_Unified";
        nebula.transform.SetParent(parent, false);
        nebula.transform.position = new Vector3(0f, NebulaPlaneY, 116f);
        nebula.transform.localScale = new Vector3(180f, 1f, 180f); // 1800m x 1800m infinite cosmic nebula floor
        Collider col = nebula.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        Renderer r = nebula.GetComponent<Renderer>();
        r.sharedMaterial = mats.nebulaPlane;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static PlatformRecord CreateShieldMonolith(Transform parent, string name, Vector3 topCenter,
        float width, float depth, float thickness, Material topMat, Material accentMat,
        GraniteMats mats, GraniteMeshes meshes, bool isHeroCompass)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = topCenter;
        root.layer = GroundLayer;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, thickness, depth);
        col.center = new Vector3(0f, -thickness * 0.5f, 0f);

        // Thick sculpted granite monolith cap matching the BoxCollider footprint exactly (zero paper overhangs!)
        CreateMeshChild(root.transform, "ShieldCapBlock", PrimitiveType.Cube,
            new Vector3(0f, -0.45f, 0f), new Vector3(width, 0.90f, depth), mats.graniteDark);

        // Lower chamfered granite underbelly tapering into a floating crag root
        CreateCustomMeshChild(root.transform, "ShieldLowerBevel", meshes.shieldSlabHex,
            new Vector3(0f, -1.28f, 0f), new Vector3(width * 0.48f, 0.46f, depth * 0.48f), mats.inuksukSlate);

        CreateCustomMeshChild(root.transform, "FloatingRootCrag", meshes.graniteSpireChunk,
            new Vector3(0f, -thickness * 0.56f - 0.65f, 0f), new Vector3(width * 0.40f, thickness * 0.48f, depth * 0.40f), mats.inuksukDark)
            .transform.localRotation = Quaternion.Euler(180f, 15f, 0f);

        // Walkable surface overlay inset cleanly inside the dark granite stone rim (+0.03f, Zero Z-Fighting!)
        GameObject surface = PlaceDeckOverlay(root.transform, "WalkOverlay", Vector3.zero,
            new Vector2(width - 0.34f, depth - 0.34f), topMat, DeckOverlayOffsetY);
        surface.transform.localScale = new Vector3(width - 0.34f, 0.04f, depth - 0.34f);

        // Recessed inner shield trim inlay separated cleanly at +0.06f
        GameObject trimOverlay = PlaceDeckOverlay(root.transform, "ShieldTrimOverlay", Vector3.zero,
            new Vector2(width * 0.64f, depth * 0.64f), accentMat, 0.060f);
        trimOverlay.transform.localScale = new Vector3(width * 0.64f, 0.02f, depth * 0.64f);

        // Clean circular recessed compass disc + golden star ring on landmark monoliths (zero corner clipping!)
        if (isHeroCompass)
        {
            float compassRadius = Mathf.Min(width, depth) * 0.23f;
            GameObject centerDisc = CreateMeshChild(root.transform, "CompassInlayOverlay", PrimitiveType.Cylinder,
                new Vector3(0f, 0.078f, 0f), new Vector3(compassRadius * 2.0f, 0.012f, compassRadius * 2.0f), mats.inuksukDark);
            centerDisc.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject starRing = CreateCustomMeshChild(root.transform, "CompassStarOverlay", meshes.compassRing,
                new Vector3(0f, 0.095f, 0f), Vector3.one * compassRadius, mats.starGold);
            starRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Crisp subtle corner granite stud markers along front-left/right edges for instant depth reading
        for (int sx = -1; sx <= 1; sx += 2)
        {
            CreateCustomMeshChild(root.transform, $"EdgeCrystal_{sx}", meshes.starShardOcta,
                new Vector3(sx * (width * 0.44f), 0.16f, depth * 0.42f),
                new Vector3(0.22f, 0.34f, 0.22f), mats.starGold);
        }

        PlatformRecord rec = new PlatformRecord
        {
            name = name,
            center = topCenter,
            halfW = width * 0.5f,
            halfD = depth * 0.5f,
            topY = topCenter.y
        };
        sightlinePlatforms.Add(rec);
        return rec;
    }

    private static PlatformRecord CreateMovingGraniteBridge(Transform parent, string name, Vector3 startTopCenter,
        Vector3[] waypoints, float width, float depth, float speed, Material accentMat,
        GraniteMats mats, GraniteMeshes meshes, float waitSeconds = 0f)
    {
        movingPlatformCount++;
        GameObject rig = new GameObject(name + "_Rig");
        rig.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(rig.transform, waypoints);

        GameObject plat = new GameObject(name);
        plat.transform.SetParent(rig.transform);
        plat.transform.position = startTopCenter;
        plat.layer = GroundLayer;

        float thickness = 0.72f;
        BoxCollider col = plat.AddComponent<BoxCollider>();
        col.size = new Vector3(width, thickness, depth);
        col.center = new Vector3(0f, -thickness * 0.5f, 0f);

        // Solid cantilevered carved granite bridge body matching collider footprint cleanly
        CreateMeshChild(plat.transform, "BridgeDeckBody", PrimitiveType.Cube,
            new Vector3(0f, -thickness * 0.5f, 0f), new Vector3(width, thickness, depth), mats.graniteDark);
        CreateCustomMeshChild(plat.transform, "BridgeKeelTruss", meshes.bridgeTrussSlab,
            new Vector3(0f, -thickness - 0.16f, 0f), new Vector3(width * 0.44f, 0.22f, depth * 0.44f), mats.inuksukDark);

        // Deck overlay strictly >= +0.03f above top plane
        PlaceDeckOverlay(plat.transform, "BridgeDeckOverlay", Vector3.zero,
            new Vector2(width - 0.30f, depth - 0.30f), mats.graniteTop, DeckOverlayOffsetY);

        // Glowing runner strips on outer X flanks so player clearly sees it is a dynamic bridge
        for (int s = -1; s <= 1; s += 2)
        {
            GameObject rail = PlaceDeckOverlay(plat.transform, $"BridgeRailOverlay_{s}", new Vector3(s * (width * 0.40f), 0f, 0f),
                new Vector2(0.24f, depth - 0.34f), accentMat, 0.060f);
            rail.transform.localScale = new Vector3(0.24f, 0.02f, depth - 0.34f);
        }

        // Under-keel starlight thruster gem
        GameObject core = CreateCustomMeshChild(plat.transform, "BridgeThrusterStar", meshes.starShardOcta,
            new Vector3(0f, -thickness - 0.44f, 0f), new Vector3(0.55f, 0.68f, 0.55f), mats.starGold);
        AddPulseGlow(core, 2.5f, 0.08f, movingPlatformCount * 0.7f);

        WaypointFollower wf = plat.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed, waitSeconds);
        plat.AddComponent<StickyPlatform>();

        PlatformRecord rec = new PlatformRecord
        {
            name = name,
            center = startTopCenter,
            halfW = width * 0.5f,
            halfD = depth * 0.5f,
            topY = startTopCenter.y
        };
        sightlinePlatforms.Add(rec);
        return rec;
    }

    private static GameObject PlaceDeckOverlay(Transform parent, string name, Vector3 localOffset,
        Vector2 sizeXZ, Material mat, float localY)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(localOffset.x, localY, localOffset.z);
        obj.transform.localScale = new Vector3(sizeXZ.x, 0.04f, sizeXZ.y);
        Collider c = obj.GetComponent<Collider>();
        if (c != null) UnityEngine.Object.DestroyImmediate(c);
        Renderer r = obj.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        return obj;
    }

    /// <summary>
    /// Builds a monumental stacked-stone Canadian Shield Inuksuk sentinel off-lane.
    /// Zero overhead lintels cross the gameplay corridor!
    /// </summary>
    private static void PlaceInuksukSentinel(Transform parent, string name, Vector3 basePos,
        float height, bool withStarBeacon, GraniteMats mats, GraniteMeshes meshes)
    {
        GameObject sentinel = new GameObject(name + "_OffLane");
        sentinel.transform.SetParent(parent);
        sentinel.transform.position = basePos;

        float s = height / 14.0f;

        // Broad stepped granite base slab anchoring into the nebula abyss
        CreateCustomMeshChild(sentinel.transform, "BasePlinth", meshes.inuksukArmStone,
            new Vector3(0f, 0.70f * s, 0f), new Vector3(2.8f * s, 0.9f * s, 2.0f * s), mats.inuksukDark);

        // Two tall sturdy rectangular stacked-stone legs
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(sentinel.transform, $"Leg_{side}", PrimitiveType.Cube,
                new Vector3(side * 1.10f * s, 3.3f * s, 0f), new Vector3(1.15f * s, 4.2f * s, 1.45f * s), mats.inuksukSlate);
        }

        // Flat carved granite hip slab
        CreateCustomMeshChild(sentinel.transform, "HipSlab", meshes.inuksukArmStone,
            new Vector3(0f, 5.75f * s, 0f), new Vector3(2.65f * s, 0.62f * s, 1.35f * s), mats.graniteSlate);

        // Sculpted flat-faced monolith torso
        CreateCustomMeshChild(sentinel.transform, "TorsoBoulder", meshes.inuksukTorso,
            new Vector3(0f, 7.85f * s, 0f), new Vector3(1.95f * s, 1.80f * s, 1.25f * s), mats.inuksukSlate);

        // Recessed golden starlight heart crystal rune facing forward/back
        GameObject heart = CreateCustomMeshChild(sentinel.transform, "StarlightHeart", meshes.starShardOcta,
            new Vector3(0f, 7.90f * s, -0.96f * s), new Vector3(0.50f * s, 0.88f * s, 0.30f * s), mats.starGold);
        AddPulseGlow(heart, 1.9f, 0.08f, basePos.z * 0.1f);

        // Wide outstretched carved stone arms (strictly on the off-lane sentinel itself!)
        CreateCustomMeshChild(sentinel.transform, "ArmSlab", meshes.inuksukArmStone,
            new Vector3(0f, 9.95f * s, 0f), new Vector3(3.75f * s, 0.56f * s, 1.12f * s), mats.graniteTop);

        // Flat shoulder stone
        CreateCustomMeshChild(sentinel.transform, "ShoulderCap", meshes.inuksukArmStone,
            new Vector3(0f, 10.85f * s, 0f), new Vector3(1.70f * s, 0.42f * s, 1.10f * s), mats.inuksukDark);

        // Iconic flattened granite head cairn
        CreateCustomMeshChild(sentinel.transform, "HeadCairn", meshes.inuksukHeadCairn,
            new Vector3(0f, 12.15f * s, 0f), new Vector3(1.22f * s, 1.02f * s, 0.96f * s), mats.graniteSlate);

        if (withStarBeacon)
        {
            GameObject star = CreateCustomMeshChild(sentinel.transform, "CrownStarlight", meshes.starShardOcta,
                new Vector3(0f, 14.0f * s, 0f), new Vector3(0.75f * s, 1.05f * s, 0.75f * s), mats.starGold);
            AddAmbientSpin(star, new Vector3(0f, 52f, 0f), 0.25f * s);
            AddPulseGlow(star, 2.2f, 0.07f, basePos.x * 0.2f);
        }
    }

    private static void PlaceInuksukCairnMarker(Transform parent, Vector3 basePos, float scale, GraniteMats mats, GraniteMeshes meshes)
    {
        GameObject cairn = new GameObject("InuksukCairnMarker");
        cairn.transform.SetParent(parent);
        cairn.transform.position = basePos;

        CreateCustomMeshChild(cairn.transform, "StoneBase", meshes.inuksukArmStone,
            new Vector3(0f, 0.24f * scale, 0f), new Vector3(0.85f * scale, 0.28f * scale, 0.72f * scale), mats.inuksukDark);
        CreateCustomMeshChild(cairn.transform, "StoneMid", meshes.inuksukTorso,
            new Vector3(0f, 0.68f * scale, 0f), new Vector3(0.56f * scale, 0.34f * scale, 0.52f * scale), mats.graniteSlate);
        CreateCustomMeshChild(cairn.transform, "StoneTop", meshes.inuksukHeadCairn,
            new Vector3(0f, 1.12f * scale, 0f), new Vector3(0.38f * scale, 0.28f * scale, 0.36f * scale), mats.graniteTop);
        GameObject gem = CreateCustomMeshChild(cairn.transform, "MarkerStar", meshes.starShardOcta,
            new Vector3(0f, 1.56f * scale, 0f), new Vector3(0.24f * scale, 0.34f * scale, 0.24f * scale), mats.starGold);
        AddPulseGlow(gem, 2.4f, 0.08f, basePos.z * 0.3f);
    }

    private static void PlaceFloatingGraniteCrag(Transform parent, Vector3 centerPos, float radius, float height, GraniteMats mats, GraniteMeshes meshes)
    {
        GameObject crag = new GameObject("FloatingGraniteCrag_OffLane");
        crag.transform.SetParent(parent, false);
        crag.transform.localPosition = centerPos;

        // Flat-topped rugged floating Canadian Shield granite pillar / plateau (NO pointy traffic cones!)
        CreateCustomMeshChild(crag.transform, "PlateauCap", meshes.shieldSlabHex,
            new Vector3(0f, height * 0.38f, 0f), new Vector3(radius * 0.96f, 0.72f, radius * 0.96f), mats.graniteSlate);
        CreateCustomMeshChild(crag.transform, "UpperShaft", meshes.inuksukTorso,
            new Vector3(0f, height * 0.14f, 0f), new Vector3(radius * 0.80f, height * 0.26f, radius * 0.78f), mats.inuksukSlate);
        CreateCustomMeshChild(crag.transform, "LowerRoot", meshes.graniteSpireChunk,
            new Vector3(0f, -height * 0.22f, 0f), new Vector3(radius * 0.74f, height * 0.28f, radius * 0.74f), mats.inuksukDark)
            .transform.localRotation = Quaternion.Euler(180f, 32f, 0f);

        // Properly parented in LOCAL coordinates directly atop the crag plateau!
        PlaceStarlightCrystalCluster(crag.transform, new Vector3(0f, height * 0.38f + 0.68f, 0f),
            Mathf.Clamp(radius * 0.42f, 0.85f, 1.55f), mats.amethystGlow, mats, meshes);
    }

    private static void PlaceStarlightCrystalCluster(Transform parent, Vector3 localPos, float scale, Material crystalMat, GraniteMats mats, GraniteMeshes meshes)
    {
        GameObject cluster = new GameObject("StarlightCrystalCluster");
        cluster.transform.SetParent(parent, false); // CRITICAL: false so localPos stays attached to parent crag!
        cluster.transform.localPosition = localPos;

        GameObject main = CreateCustomMeshChild(cluster.transform, "CrystalMain", meshes.starlightCrystal,
            new Vector3(0f, 0.85f * scale, 0f), new Vector3(0.38f * scale, 0.92f * scale, 0.38f * scale), crystalMat);
        main.transform.localRotation = Quaternion.Euler(6f, 18f, -5f);
        AddPulseGlow(main, 2.0f, 0.04f, localPos.x + localPos.z);

        GameObject sideA = CreateCustomMeshChild(cluster.transform, "CrystalSideA", meshes.starlightCrystal,
            new Vector3(-0.34f * scale, 0.48f * scale, 0.14f * scale), new Vector3(0.24f * scale, 0.56f * scale, 0.24f * scale), mats.starWhite);
        sideA.transform.localRotation = Quaternion.Euler(16f, -32f, 24f);

        GameObject sideB = CreateCustomMeshChild(cluster.transform, "CrystalSideB", meshes.starlightCrystal,
            new Vector3(0.32f * scale, 0.52f * scale, -0.10f * scale), new Vector3(0.26f * scale, 0.60f * scale, 0.26f * scale), mats.roseGold);
        sideB.transform.localRotation = Quaternion.Euler(-12f, 44f, -22f);
    }

    private static void PlaceStarlightBeacon(Transform parent, Vector3 basePos, float scale, GraniteMats mats, GraniteMeshes meshes)
    {
        GameObject b = new GameObject("StarlightBeacon");
        b.transform.SetParent(parent);
        b.transform.position = basePos;

        CreateCustomMeshChild(b.transform, "Pedestal", meshes.inuksukTorso,
            new Vector3(0f, 0.45f * scale, 0f), new Vector3(0.45f * scale, 0.46f * scale, 0.45f * scale), mats.inuksukDark);
        GameObject orb = CreateCustomMeshChild(b.transform, "BeaconCrystal", meshes.starShardOcta,
            new Vector3(0f, 1.32f * scale, 0f), new Vector3(0.34f * scale, 0.48f * scale, 0.34f * scale), mats.starGold);
        AddAmbientSpin(orb, new Vector3(0f, 70f, 0f), 0.12f * scale);
        AddPulseGlow(orb, 2.5f, 0.06f, basePos.z * 0.2f);
    }

    private static void BuildGraniteCheckpointShrine(Transform parent, Vector3 basePos, GraniteMats mats, GraniteMeshes meshes, AudioSource sfx)
    {
        GameObject shrine = new GameObject("GraniteAbyss_CheckpointShrine");
        shrine.transform.SetParent(parent);
        shrine.transform.position = basePos;

        // Open-sightline twin carved rune cairns flanking X = ±3.8m (ZERO overhead beam!)
        var glowRenderers = new List<Renderer>();
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.85f;
            CreateCustomMeshChild(shrine.transform, $"ShrinePillar_{side}", meshes.inuksukTorso,
                new Vector3(x, 1.15f, 0f), new Vector3(0.75f, 1.25f, 0.75f), mats.inuksukSlate);
            CreateCustomMeshChild(shrine.transform, $"ShrineCap_{side}", meshes.inuksukHeadCairn,
                new Vector3(x, 2.65f, 0f), new Vector3(0.62f, 0.48f, 0.62f), mats.graniteTop);
            GameObject gem = CreateCustomMeshChild(shrine.transform, $"ShrineCrystal_{side}", meshes.starShardOcta,
                new Vector3(x, 3.55f, 0f), new Vector3(0.46f, 0.68f, 0.46f), mats.checkpointDormant);
            glowRenderers.Add(gem.GetComponent<Renderer>());
            AddAmbientSpin(gem, new Vector3(0f, 62f * side, 0f), 0.14f);
        }

        // Low recessed ground sigil strictly separated above compass inlay
        GameObject sigil = PlaceDeckOverlay(shrine.transform, "CheckpointSigilOverlay", Vector3.zero,
            new Vector2(2.8f, 2.8f), mats.checkpointDormant, 0.115f);
        sigil.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        sigil.transform.localScale = new Vector3(2.8f, 0.025f, 2.8f);

        GameObject spawnPt = new GameObject("CheckpointSpawnPoint");
        spawnPt.transform.SetParent(shrine.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 1.10f, 0f);

        GameObject label = CreateWorldPopupText(shrine.transform, "GRANITE ABYSS",
            new Vector3(0f, 3.65f, 0f), new Color(1.00f, 0.86f, 0.42f, 1f), 0.16f);
        label.SetActive(false);

        GameObject trig = new GameObject("CheckpointTrigger");
        trig.transform.SetParent(shrine.transform, false);
        BoxCollider col = trig.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(9.0f, 4.2f, 5.2f);
        col.center = new Vector3(0f, 1.8f, 0f);

        Level07TriggerEvent evt = trig.AddComponent<Level07TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Zone 3 · Starlight Abyss Bridge";
        so.FindProperty("popupMessage").stringValue = "GRANITE ABYSS";
        so.FindProperty("popupColor").colorValue = new Color(1.00f, 0.86f, 0.42f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.0f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = spawnPt.transform;
        so.FindProperty("activatedColor").colorValue = new Color(1.00f, 0.88f, 0.36f, 1f);
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = label;

        SerializedProperty arr = so.FindProperty("activateGlowRenderers");
        arr.arraySize = glowRenderers.Count;
        for (int i = 0; i < glowRenderers.Count; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = glowRenderers[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildWavingCosmicSnail(Transform parent, Vector3 basePos, GraniteMats mats, GraniteMeshes meshes, AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("Secret_WavingCosmicSnail");
        snailRoot.transform.SetParent(parent);
        snailRoot.transform.position = basePos;
        snailRoot.transform.rotation = Quaternion.Euler(0f, 130f, 0f); // Lovely 3/4 view showcasing spiral shell!

        // Soft circular star-stone sanctuary cushion under the snail (zero clipping rings!)
        CreateMeshChild(snailRoot.transform, "SanctuaryPad", PrimitiveType.Cylinder,
            new Vector3(0f, 0.04f, -0.05f), new Vector3(2.9f, 0.04f, 2.9f), mats.inuksukDark);

        // Soft lavender-indigo cosmic snail cushion body
        CreateMeshChild(snailRoot.transform, "SnailBody", PrimitiveType.Capsule,
            new Vector3(0f, 0.42f, 0.05f), new Vector3(0.95f, 0.78f, 1.05f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Spiral ribbed amethyst-and-gold shell
        GameObject shell = CreateCustomMeshChild(snailRoot.transform, "CosmicShell", meshes.cosmicSnailShell,
            new Vector3(0f, 1.15f, -0.34f), new Vector3(1.28f, 1.28f, 1.38f), mats.snailShellAmethyst);
        shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject shellHalo = CreateCustomMeshChild(shell.transform, "ShellStarHalo", meshes.compassRing,
            new Vector3(0f, 0f, 0f), new Vector3(0.68f, 0.68f, 0.68f), mats.snailShellGold);
        AddPulseGlow(shellHalo, 2.2f, 0.06f, 0.3f);

        // Cute head & smiling glowing eyes
        CreateMeshChild(snailRoot.transform, "SnailHead", PrimitiveType.Sphere,
            new Vector3(0f, 0.68f, 0.82f), new Vector3(0.68f, 0.62f, 0.68f), mats.snailBody);

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject stalkPivot = new GameObject($"EyestalkPivot_{side}");
            stalkPivot.transform.SetParent(snailRoot.transform, false);
            stalkPivot.transform.localPosition = new Vector3(side * 0.20f, 0.90f, 0.96f);
            stalkPivot.transform.localRotation = Quaternion.Euler(-16f, 0f, side * -12f);

            CreateMeshChild(stalkPivot.transform, "Stalk", PrimitiveType.Cylinder,
                new Vector3(0f, 0.28f, 0f), new Vector3(0.08f, 0.28f, 0.08f), mats.snailBody);
            CreateMeshChild(stalkPivot.transform, "EyeOrb", PrimitiveType.Sphere,
                new Vector3(0f, 0.56f, 0f), new Vector3(0.20f, 0.20f, 0.20f), mats.eyeGold);
            CreateMeshChild(stalkPivot.transform, "Pupil", PrimitiveType.Sphere,
                new Vector3(0f, 0.56f, 0.08f), new Vector3(0.09f, 0.09f, 0.06f), mats.eyeDark);

            AddAmbientBobAndSway(stalkPivot, 0f, 1f, new Vector3(8f, 0f, side * 14f), 3.4f, side * 0.7f);
        }

        // Enthusiastically waving little cosmic hand/tentacle!
        GameObject wavePivot = new GameObject("WavingHandPivot");
        wavePivot.transform.SetParent(snailRoot.transform, false);
        wavePivot.transform.localPosition = new Vector3(0.46f, 0.72f, 0.72f);
        CreateMeshChild(wavePivot.transform, "WaveArm", PrimitiveType.Cylinder,
            new Vector3(0.18f, 0.26f, 0f), new Vector3(0.12f, 0.28f, 0.12f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
        CreateMeshChild(wavePivot.transform, "WavePalm", PrimitiveType.Sphere,
            new Vector3(0.32f, 0.54f, 0f), new Vector3(0.26f, 0.26f, 0.16f), mats.snailShellGold);
        AddAmbientBobAndSway(wavePivot, 0f, 1f, new Vector3(0f, 0f, 34f), 5.6f, 0f);

        // Floating discovery label + trigger
        GameObject label = CreateWorldPopupText(snailRoot.transform, "COSMIC SNAIL!",
            new Vector3(0f, 2.45f, 0f), new Color(0.92f, 0.68f, 1.00f, 1f), 0.14f);
        label.SetActive(false);

        GameObject trigObj = new GameObject("CosmicSnailSecretTrigger");
        trigObj.transform.SetParent(snailRoot.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(7.2f, 3.8f, 6.4f);
        col.center = new Vector3(0f, 1.6f, 0f);

        Level07TriggerEvent evt = trigObj.AddComponent<Level07TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "SECRET: WAVING COSMIC SNAIL!";
        so.FindProperty("popupColor").colorValue = new Color(0.94f, 0.72f, 1.00f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildGreatShieldFinishArch(Transform parent, Vector3 baseCenter, GraniteMats mats, GraniteMeshes meshes)
    {
        // OPEN-SIGHTLINE FINISH PORTAL: twin flanking carved Inuksuk pylons at X = ±4.4m, ZERO lintel beam or ring!
        GameObject arch = new GameObject("GreatShield_FinishArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        // Stepped golden-slate summit dais (clean circular portal disc, ZERO clipping!)
        CreateCustomMeshChild(arch.transform, "SummitDais", meshes.shieldSlabHex,
            new Vector3(0f, 0.12f, 0f), new Vector3(3.6f, 0.14f, 3.6f), mats.inuksukDark);
        CreateMeshChild(arch.transform, "SummitPortalOverlay", PrimitiveType.Cylinder,
            new Vector3(0f, 0.285f, 0f), new Vector3(4.2f, 0.025f, 4.2f), mats.portalGold)
            .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        CreateMeshChild(arch.transform, "SummitPortalCore", PrimitiveType.Cylinder,
            new Vector3(0f, 0.315f, 0f), new Vector3(2.8f, 0.015f, 2.8f), mats.indigoGlow)
            .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 4.40f;
            CreateCustomMeshChild(arch.transform, $"FinishPylonBase_{side}", meshes.inuksukTorso,
                new Vector3(x, 1.4f, 0f), new Vector3(1.15f, 1.4f, 1.15f), mats.inuksukSlate);
            CreateCustomMeshChild(arch.transform, $"FinishPylonUpper_{side}", meshes.inuksukTorso,
                new Vector3(x, 4.1f, 0f), new Vector3(0.88f, 1.55f, 0.88f), mats.graniteSlate);
            CreateCustomMeshChild(arch.transform, $"FinishPylonCap_{side}", meshes.inuksukHeadCairn,
                new Vector3(x, 5.95f, 0f), new Vector3(0.76f, 0.58f, 0.76f), mats.graniteTop);

            GameObject starBeacon = CreateCustomMeshChild(arch.transform, $"FinishStarBeacon_{side}", meshes.starShardOcta,
                new Vector3(x, 7.25f, 0f), new Vector3(0.85f, 1.25f, 0.85f), mats.starGold);
            AddAmbientSpin(starBeacon, new Vector3(0f, 56f * side, 0f), 0.20f);
            AddPulseGlow(starBeacon, 2.1f, 0.06f, side * 0.6f);

            // Narrow vertical golden light veil flanking outer edge (central 6.7m wide open!)
            GameObject veil = CreateMeshChild(arch.transform, $"StarlightVeil_{side}", PrimitiveType.Cube,
                new Vector3(side * 3.35f, 2.95f, 0f), new Vector3(0.20f, 5.4f, 0.20f), mats.portalGold);
            veil.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Finish trigger with Finish.cs configured to load Level08 (falls back to buildIndex + 1 until Level08 exists!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(arch.transform, false);
        finish.transform.localPosition = new Vector3(0f, 2.1f, 0.2f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6.4f, 4.2f, 3.0f);
        Finish finishComp = finish.AddComponent<Finish>();
        SerializedObject fso = new SerializedObject(finishComp);
        SerializedProperty targetProp = fso.FindProperty("targetSceneName");
        if (targetProp != null)
        {
            targetProp.stringValue = "Level08";
        }
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Sleek floating golden cosmic star hovering in portal center
        GameObject crown = CreateCustomMeshChild(finish.transform, "FinishCosmicStar", meshes.starShardOcta,
            new Vector3(0f, 1.25f, 0f), new Vector3(0.95f, 1.40f, 0.95f), mats.starGold);
        AddAmbientSpin(crown, new Vector3(0f, 84f, 0f), 0.22f);
        GameObject crownRing = CreateCustomMeshChild(crown.transform, "FinishStarRing", meshes.compassRing,
            Vector3.zero, new Vector3(0.86f, 0.86f, 0.86f), mats.amethystGlow);
        crownRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // -------------------------------------------------------------------------
    // COLLECTIBLES, ENEMIES & HAZARDS
    // -------------------------------------------------------------------------
    private static void CreatePysankaSunCompass(Transform parent, Vector3 pos, GraniteMats mats, GraniteMeshes meshes, float phase)
    {
        collectibleCount++;
        GameObject obj = new GameObject($"PysankaSunCompass_{collectibleCount:00}");
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.tag = "Coin";

        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.64f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(obj.transform, false);
        AddAmbientBobAndSway(visual, 0.16f, 2.1f, Vector3.zero, 1f, phase);
        AddAmbientSpin(visual, new Vector3(0f, 74f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "PysankaEgg", meshes.pysankaCompassEgg,
            Vector3.zero, new Vector3(0.46f, 0.56f, 0.46f), mats.pysankaIndigo);

        GameObject outerRing = CreateCustomMeshChild(visual.transform, "CompassRingOuter", meshes.compassRing,
            Vector3.zero, new Vector3(0.58f, 0.58f, 0.58f), mats.pysankaGold);
        outerRing.transform.localRotation = Quaternion.Euler(26f, 0f, 18f);

        GameObject innerRing = CreateCustomMeshChild(visual.transform, "CompassRingInner", meshes.compassRing,
            Vector3.zero, new Vector3(0.42f, 0.42f, 0.42f), mats.pysankaRose);
        innerRing.transform.localRotation = Quaternion.Euler(-34f, 68f, 0f);
    }

    private static void CreateBonusPysankaGem(Transform parent, Vector3 pos, Material gemMat, GraniteMats mats, GraniteMeshes meshes, float phase)
    {
        collectibleCount++;
        GameObject obj = new GameObject($"PysankaGemBonus_{collectibleCount:00}");
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.tag = "Coin";

        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.66f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(obj.transform, false);
        AddAmbientBobAndSway(visual, 0.18f, 2.5f, Vector3.zero, 1f, phase);
        AddAmbientSpin(visual, new Vector3(0f, 94f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "GemBody", meshes.starShardOcta,
            Vector3.zero, new Vector3(0.52f, 0.72f, 0.52f), gemMat);
        GameObject halo = CreateCustomMeshChild(visual.transform, "GemCompassHalo", meshes.compassRing,
            Vector3.zero, new Vector3(0.48f, 0.48f, 0.48f), mats.starGold);
        halo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }

    private static void CreateCosmicWardenEnemy(Transform parent, string name, bool slateVariant, Vector3[] waypoints, float speed, GraniteMats mats, GraniteMeshes meshes)
    {
        enemyCount++;
        GameObject rig = new GameObject(name + "_Rig");
        rig.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(rig.transform, waypoints);

        GameObject enemy = new GameObject(name);
        enemy.transform.SetParent(rig.transform);
        enemy.transform.position = waypoints[0];
        enemy.tag = "Enemy Body";

        BoxCollider bodyCol = enemy.AddComponent<BoxCollider>();
        bodyCol.isTrigger = false;
        bodyCol.size = new Vector3(1.06f, 0.56f, 1.06f);
        bodyCol.center = new Vector3(0f, 0.30f, 0f);

        WaypointFollower wf = enemy.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed);

        Material bodyMat = slateVariant ? mats.enemySlate : mats.enemyAmethyst;
        CreateCustomMeshChild(enemy.transform, "BodyPrism", meshes.inuksukTorso,
            new Vector3(0f, 0.36f, 0f), new Vector3(0.58f, 0.36f, 0.58f), bodyMat);

        // Orbiting amethyst-gold cosmic collar ring
        GameObject collar = CreateCustomMeshChild(enemy.transform, "CosmicCollar", meshes.compassRing,
            new Vector3(0f, 0.36f, 0f), new Vector3(0.60f, 0.60f, 0.60f), mats.starGold);
        collar.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddAmbientSpin(collar, new Vector3(0f, 0f, 65f), 0f);

        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(enemy.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.46f), new Vector3(0.22f, 0.20f, 0.16f), mats.eyeGold);
            CreateMeshChild(enemy.transform, $"Pupil_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.53f), new Vector3(0.10f, 0.12f, 0.08f), mats.eyeDark);
        }

        // Forgiving stompable "Enemy Head" cap
        GameObject head = new GameObject("Head");
        head.transform.SetParent(enemy.transform, false);
        head.tag = "Enemy Head";
        BoxCollider headCol = head.AddComponent<BoxCollider>();
        headCol.isTrigger = false;
        headCol.size = new Vector3(1.36f, 0.36f, 1.36f);
        headCol.center = new Vector3(0f, 0.80f, 0f);

        CreateMeshChild(head.transform, "StompCapVisual", PrimitiveType.Cylinder,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.98f, 0.11f, 0.98f), mats.enemyHeadCap);
    }

    private static void CreateRotatingStardustBeam(Transform parent, string name, Vector3 basePos, float armLength, float speedY, GraniteMats mats, GraniteMeshes meshes)
    {
        hazardCount++;
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = basePos;

        // Low granite star-turret hub
        CreateCustomMeshChild(root.transform, "TurretBase", meshes.inuksukHeadCairn,
            new Vector3(0f, 0.22f, 0f), new Vector3(0.62f, 0.28f, 0.62f), mats.inuksukDark);

        GameObject spinner = new GameObject("SpinnerArm");
        spinner.transform.SetParent(root.transform, false);
        spinner.transform.localPosition = new Vector3(0f, 0.48f, 0f);

        Rotate rot = spinner.AddComponent<Rotate>();
        SerializedObject rso = new SerializedObject(rot);
        rso.FindProperty("speedY").floatValue = speedY;
        rso.ApplyModifiedPropertiesWithoutUndo();

        CreateCustomMeshChild(spinner.transform, "HubCore", meshes.starShardOcta,
            Vector3.zero, new Vector3(0.50f, 0.56f, 0.50f), mats.hazardCore);

        // Twin sweeping stardust lance arms tagged "Traps"
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject beam = new GameObject($"HazardLance_{side}");
            beam.transform.SetParent(spinner.transform, false);
            beam.transform.localPosition = new Vector3(side * (armLength * 0.5f), 0f, 0f);
            beam.tag = "Traps";

            BoxCollider col = beam.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(armLength * 0.92f, 0.34f, 0.34f);

            CreateMeshChild(beam.transform, "BeamRod", PrimitiveType.Cylinder,
                Vector3.zero, new Vector3(0.24f, armLength * 0.48f, 0.24f), mats.hazardLance)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            GameObject tip = CreateCustomMeshChild(beam.transform, "LanceTip", meshes.starLanceBlade,
                new Vector3(side * (armLength * 0.48f), 0f, 0f), new Vector3(0.46f, 0.46f, 0.46f), mats.hazardCore);
            tip.transform.localRotation = Quaternion.Euler(90f, side > 0 ? 0f : 180f, 0f);
        }
    }

    // -------------------------------------------------------------------------
    // DISTANT COSMIC VISTA & PARTICLES
    // -------------------------------------------------------------------------
    private static void BuildDistantShieldVista(Transform parent, GraniteMats mats, GraniteMeshes meshes)
    {
        float[] radii = { 180f, 235f, 290f };
        int count = 18;
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f;
            float dist = radii[i % radii.Length];
            float x = Mathf.Sin(angle) * dist;
            float z = 116f + Mathf.Cos(angle) * dist;

            // Keep central horizon behind Great Shield Summit clear of towering spire clutter
            if (z > 240f && Mathf.Abs(x) < 34f)
            {
                x += (x >= 0f ? 38f : -38f);
            }

            float h = 22f + (i % 4) * 10f;
            float r = 16f + (i % 3) * 8f;

            // Layered flat-topped Canadian Shield granite mesas instead of sharp pyramids!
            GameObject baseMesa = CreateCustomMeshChild(parent, $"DistantShieldMesa_{i:00}", meshes.shieldSlabHex,
                new Vector3(x, NebulaPlaneY + h * 0.36f, z), new Vector3(r, h * 0.42f, r * 0.86f), mats.distantGranite);
            baseMesa.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject upperMesa = CreateCustomMeshChild(parent, $"DistantShieldTier_{i:00}", meshes.inuksukTorso,
                new Vector3(x + (i % 2 == 0 ? 1.8f : -1.8f), NebulaPlaneY + h * 0.72f, z),
                new Vector3(r * 0.62f, h * 0.24f, r * 0.58f), mats.distantGranite);
            upperMesa.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject cap = CreateCustomMeshChild(parent, $"DistantStarCrown_{i:00}", meshes.starShardOcta,
                new Vector3(x, NebulaPlaneY + h * 1.12f, z), Vector3.one * (r * 0.16f), mats.distantStarRim);
            cap.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static void CreateCosmicStarParticles(Transform parent, GraniteMats mats, GraniteMeshes meshes)
    {
        // Soft floating star-diamond constellations shimmering off-lane along the abyss
        var rng = new System.Random(707);
        for (int i = 0; i < 42; i++)
        {
            float side = (i % 2 == 0) ? -1f : 1f;
            float x = side * Mathf.Lerp(14f, 44f, (float)rng.NextDouble());
            float y = Mathf.Lerp(3f, 28f, (float)rng.NextDouble());
            float z = Mathf.Lerp(12f, 232f, (float)rng.NextDouble());
            float s = Mathf.Lerp(0.32f, 0.85f, (float)rng.NextDouble());

            GameObject mote = CreateCustomMeshChild(parent, $"FloatingStar_{i:00}", meshes.starShardOcta,
                new Vector3(x, y, z), new Vector3(s, s * 1.4f, s), (i % 3 == 0) ? mats.starGold : mats.nebulaSpark);
            mote.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            AddAmbientBobAndSway(mote, 0.45f, 1.2f + (i % 4) * 0.25f, Vector3.zero, 1f, i * 0.6f);
        }
    }

    private static void CreateNebulaDustParticles(Transform parent, GraniteMats mats)
    {
        GameObject psObj = new GameObject("CosmicNebulaDust");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 10f, 116f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 8.0f;
        main.startSpeed = 0.35f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.maxParticles = 140;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.00f, 0.84f, 0.46f, 0.72f),
            new Color(0.82f, 0.56f, 1.00f, 0.68f)
        );
        var emission = ps.emission;
        emission.rateOverTime = 16f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, 18f, 220f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mats.starDustMote;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // -------------------------------------------------------------------------
    // ATMOSPHERE, LIGHTING, HUD, AUDIO, CAMERA & PLAYER
    // -------------------------------------------------------------------------
    private static void SetupAtmosphereAndLighting(GraniteMats mats)
    {
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.32f, 0.28f, 0.62f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.32f, 0.56f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.10f, 0.26f, 1f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.19f, 0.10f, 0.32f, 1f);
        RenderSettings.fogDensity = 0.0046f;

        // Primary warm golden stellar key directional light
        GameObject sunObj = new GameObject("StellarGoldKeyLight");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.00f, 0.85f, 0.54f, 1f);
        sun.intensity = 1.28f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.52f;
        sunObj.transform.rotation = Quaternion.Euler(36f, -28f, 0f);

        // Cool indigo-lavender rim fill directional light so slate Inuksuk silhouettes pop
        GameObject fillObj = new GameObject("NebulaIndigoRimLight");
        Light fill = fillObj.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.56f, 0.48f, 1.00f, 1f);
        fill.intensity = 0.56f;
        fill.shadows = LightShadows.None;
        fillObj.transform.rotation = Quaternion.Euler(42f, 152f, 0f);
    }

    private static Level07HudController BuildHud(Font pixelFont, out Text coinsText)
    {
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject coinsPill = CreateHudPill(canvasObj.transform, "CoinsPill",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -20f), new Vector2(224f, 48f));
        coinsText = CreateUiText(coinsPill.transform, "Coins Text", "Coins: 0", pixelFont, 18,
            new Color(1.00f, 0.86f, 0.40f, 1f), TextAnchor.MiddleLeft);
        RectTransform cRt = coinsText.rectTransform;
        cRt.anchorMin = Vector2.zero;
        cRt.anchorMax = Vector2.one;
        cRt.offsetMin = new Vector2(16f, 0f);
        cRt.offsetMax = new Vector2(-12f, 0f);

        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(540f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 · Granite Spire Entrance", pixelFont, 13,
            new Color(0.92f, 0.78f, 1.00f, 1f), TextAnchor.MiddleCenter);
        RectTransform zRt = zoneText.rectTransform;
        zRt.anchorMin = Vector2.zero;
        zRt.anchorMax = Vector2.one;
        zRt.offsetMin = new Vector2(12f, 0f);
        zRt.offsetMax = new Vector2(-12f, 0f);

        GameObject popupRoot = new GameObject("PopupRoot", typeof(RectTransform));
        popupRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform prt = popupRoot.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.72f);
        prt.anchorMax = new Vector2(0.5f, 0.72f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = new Vector2(1060f, 96f);

        Text shadow = CreateUiText(popupRoot.transform, "PopupShadow", "", pixelFont, 32,
            new Color(0.05f, 0.04f, 0.14f, 0f), TextAnchor.MiddleCenter);
        shadow.rectTransform.anchorMin = Vector2.zero;
        shadow.rectTransform.anchorMax = Vector2.one;
        shadow.rectTransform.anchoredPosition = new Vector2(4f, -4f);

        Text main = CreateUiText(popupRoot.transform, "PopupText", "", pixelFont, 32,
            new Color(1.00f, 0.84f, 0.40f, 0f), TextAnchor.MiddleCenter);
        main.rectTransform.anchorMin = Vector2.zero;
        main.rectTransform.anchorMax = Vector2.one;
        main.rectTransform.anchoredPosition = Vector2.zero;

        Level07HudController hud = canvasObj.AddComponent<Level07HudController>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("zoneTitleText").objectReferenceValue = zoneText;
        so.FindProperty("popupText").objectReferenceValue = main;
        so.FindProperty("popupShadowText").objectReferenceValue = shadow;
        so.FindProperty("popupRoot").objectReferenceValue = prt;
        so.FindProperty("initialZoneTitle").stringValue = "Zone 1 · Granite Spire Entrance";
        so.FindProperty("openingPopup").stringValue = "GREAT SHIELD GRANITE ABYSS";
        so.FindProperty("openingPopupColor").colorValue = new Color(1.00f, 0.84f, 0.40f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
        return hud;
    }

    private static GameObject CreateHudPill(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = obj.GetComponent<Image>();
        img.color = new Color(0.08f, 0.06f, 0.22f, 0.82f);
        return obj;
    }

    private static Text CreateUiText(Transform parent, string name, string text, Font font, int fontSize,
        Color color, TextAnchor alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text t = obj.GetComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = alignment;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private static GameObject CreateWorldPopupText(Transform parent, string text, Vector3 localPos, Color color, float charSize)
    {
        GameObject obj = new GameObject("WorldPopup_" + text.Replace(" ", "_"));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.AddComponent<Level03Billboard>();

        TextMesh tm = obj.AddComponent<TextMesh>();
        tm.text = text;
        tm.characterSize = charSize;
        tm.fontSize = 48;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;

        Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (pixelFont != null)
        {
            tm.font = pixelFont;
            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            if (mr != null && pixelFont.material != null)
            {
                mr.sharedMaterial = pixelFont.material;
            }
        }
        return obj;
    }

    private static void CreateBackgroundMusic()
    {
        AudioClip music = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicTrackPath);
        if (music == null)
        {
            Debug.LogWarning($"[Level07GraniteAbyssBuilder] Missing music track at {MusicTrackPath}");
        }
        GameObject bgm = new GameObject("Background music");
        AudioSource src = bgm.AddComponent<AudioSource>();
        src.clip = music;
        src.loop = true;
        src.playOnAwake = true;
        src.volume = 0.36f;
    }

    private static AudioSource CreateSfxSource(Transform parent, string name, string clipPath, float volume)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        AudioSource src = obj.AddComponent<AudioSource>();
        src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        src.playOnAwake = false;
        src.loop = false;
        src.volume = volume;
        return src;
    }

    private static void BuildMainCamera(GameObject player)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";

        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.05f, 0.04f, 0.16f, 1f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 980f;
        cam.depth = 0f;

        camObj.AddComponent<AudioListener>();

        DimCameraFollow follow = camObj.AddComponent<DimCameraFollow>();
        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("followOffset").vector3Value = CameraFollowOffset;
        so.FindProperty("lookAheadDistance").floatValue = 3.2f;
        so.FindProperty("lookAtHeight").floatValue = CameraLookAtHeight;
        so.FindProperty("positionSmoothTime").floatValue = 0.16f;
        so.FindProperty("rotationSmoothSpeed").floatValue = 8f;
        so.FindProperty("maxLeadSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();

        Vector3 startAnchor = player.transform.position;
        camObj.transform.position = startAnchor + CameraFollowOffset;
        camObj.transform.rotation = Quaternion.LookRotation(
            (startAnchor + Vector3.up * CameraLookAtHeight) - camObj.transform.position,
            Vector3.up
        );
    }

    private static GameObject InstantiateDimPlayer(Vector3 spawnPos, Text coinsText, AudioSource respawnAudio)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DimPrefabPath);
        if (prefab == null)
        {
            throw new FileNotFoundException($"Missing DimPlayer prefab at {DimPrefabPath}");
        }

        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.name = "DimPlayer";
        player.transform.position = spawnPos;

        Camera[] childCams = player.GetComponentsInChildren<Camera>(true);
        foreach (Camera c in childCams)
        {
            c.gameObject.SetActive(false);
        }
        AudioListener[] childListeners = player.GetComponentsInChildren<AudioListener>(true);
        foreach (AudioListener l in childListeners)
        {
            l.enabled = false;
        }

        ItemCollector collector = player.GetComponent<ItemCollector>();
        if (collector != null)
        {
            SerializedObject so = new SerializedObject(collector);
            so.FindProperty("coinsText").objectReferenceValue = coinsText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        PlayerLife life = player.GetComponent<PlayerLife>();
        if (life != null)
        {
            SerializedObject so = new SerializedObject(life);
            so.FindProperty("fallDeathY").floatValue = -6.0f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Level07CheckpointRespawner respawner = player.AddComponent<Level07CheckpointRespawner>();
        SerializedObject rso = new SerializedObject(respawner);
        rso.FindProperty("fallCatchY").floatValue = -3.2f;
        rso.FindProperty("respawnSound").objectReferenceValue = respawnAudio;
        rso.ApplyModifiedPropertiesWithoutUndo();

        return player;
    }

    private static void CreateZoneTrigger(Transform parent, string name, Vector3 pos, Vector3 size, string zoneTitle, string popup, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        BoxCollider col = obj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = size;

        Level07TriggerEvent evt = obj.AddComponent<Level07TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = zoneTitle;
        so.FindProperty("popupMessage").stringValue = popup;
        so.FindProperty("popupColor").colorValue = color;
        so.FindProperty("popupDuration").floatValue = 2.6f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // -------------------------------------------------------------------------
    // BUILD SETTINGS, LEVEL06 PORTAL & VERIFICATION
    // -------------------------------------------------------------------------
    private static void UpdateBuildSettings()
    {
        string[] expectedOrder =
        {
            "Assets/Scenes/StartScreen.unity",
            "Assets/Scenes/Level01.unity",
            "Assets/Scenes/Level02.unity",
            "Assets/Scenes/Level03.unity",
            "Assets/Scenes/Level04.unity",
            "Assets/Scenes/Level05.unity",
            "Assets/Scenes/Level06.unity",
            "Assets/Scenes/Level07.unity",
            "Assets/Scenes/EndScreen.unity"
        };

        var scenes = new List<EditorBuildSettingsScene>();
        foreach (string path in expectedOrder)
        {
            if (File.Exists(path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            else
            {
                Debug.LogWarning($"[Level07GraniteAbyssBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level07GraniteAbyssBuilder] Updated EditorBuildSettings: Level07 at index 7, EndScreen at index 8.");
    }

    private static void VerifyBuildIndexChain(List<string> log)
    {
        var scenes = EditorBuildSettings.scenes;
        bool ok = scenes.Length == 9
                  && scenes[6].path == "Assets/Scenes/Level06.unity" && scenes[6].enabled
                  && scenes[7].path == "Assets/Scenes/Level07.unity" && scenes[7].enabled
                  && scenes[8].path == "Assets/Scenes/EndScreen.unity" && scenes[8].enabled;
        if (ok)
        {
            log.Add("OK BuildSettings Chain: Level06 (6) -> Level07 (7) -> EndScreen (8).");
        }
        else
        {
            validationErrors++;
            log.Add($"FAIL BuildSettings Chain unexpected count={scenes.Length}");
        }
    }

    private static void UpdateLevel06FinishPortal(List<string> log)
    {
        if (!File.Exists(Level06ScenePath))
        {
            validationErrors++;
            log.Add("FAIL Level06 scene missing at " + Level06ScenePath);
            return;
        }

        Scene l6 = EditorSceneManager.OpenScene(Level06ScenePath, OpenSceneMode.Single);
        Finish finish = UnityEngine.Object.FindObjectOfType<Finish>(true);
        if (finish == null)
        {
            validationErrors++;
            log.Add("FAIL Level06 Finish component not found!");
            return;
        }

        SerializedObject so = new SerializedObject(finish);
        SerializedProperty prop = so.FindProperty("targetSceneName");
        if (prop != null)
        {
            prop.stringValue = "Level07";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(finish);
        EditorSceneManager.MarkSceneDirty(l6);
        EditorSceneManager.SaveScene(l6, Level06ScenePath);
        log.Add("OK Updated Level06 Finish portal targetSceneName -> 'Level07' (and buildIndex 6+1 = 7).");
    }

    private static void CaptureVerificationScreenshots(GameObject player)
    {
        Directory.CreateDirectory(ScreenshotDir);

        GameObject camObj = new GameObject("_TempVerifyCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 980f;

        RenderShot(cam, "01_zone1_spawn_sightline.png",
            player.transform.position + CameraFollowOffset,
            new Vector3(0f, 2.2f, 14.0f));

        RenderShot(cam, "01b_zone1_rhythm_steps_nebula.png",
            new Vector3(2.8f, 6.4f, 4.0f),
            new Vector3(-1.0f, 2.4f, 28.0f));

        RenderShot(cam, "02_zone2_inuksuk_megaliths.png",
            new Vector3(0.0f, 11.4f, 34.5f),
            new Vector3(0.0f, 6.2f, 62.0f));

        RenderShot(cam, "02b_zone2_player_pov_climb.png",
            new Vector3(2.8f, 8.2f, 42.2f),
            new Vector3(0.0f, 6.4f, 62.0f));

        RenderShot(cam, "03_zone3_checkpoint_abyss_bridge.png",
            new Vector3(0.0f, 14.4f, 86.0f),
            new Vector3(0.0f, 8.6f, 102.0f));

        RenderShot(cam, "04_zone4_nebula_chasm_view.png",
            new Vector3(3.5f, 12.6f, 126.0f),
            new Vector3(-5.0f, 2.4f, 154.0f));

        RenderShot(cam, "04b_secret_cosmic_snail_closeup.png",
            new Vector3(-10.2f, 8.4f, 155.2f),
            new Vector3(-14.2f, 7.1f, 160.5f));

        RenderShot(cam, "05_zone5_great_shield_summit.png",
            new Vector3(0.0f, 14.8f, 214.0f),
            new Vector3(0.0f, 12.4f, 231.0f));

        RenderShot(cam, "06_overview_panoramic.png",
            new Vector3(-96f, 62f, 92f),
            new Vector3(0.0f, 5.5f, 118.0f));

        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level07GraniteAbyssBuilder] Captured 9 verification screenshots to {ScreenshotDir}");
    }

    private static void RenderShot(Camera cam, string fileName, Vector3 camPos, Vector3 lookTarget)
    {
        int w = 1280;
        int h = 720;
        cam.transform.position = camPos;
        cam.transform.LookAt(lookTarget, Vector3.up);

        RenderTexture rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();

        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(rt);

        File.WriteAllBytes(Path.Combine(ScreenshotDir, fileName), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // -------------------------------------------------------------------------
    // AUTOMATED COMPLIANCE AUDITS
    // -------------------------------------------------------------------------
    private static PlatformRecord WithCenter(PlatformRecord p, Vector3 newCenter)
    {
        p.center = newCenter;
        p.topY = newCenter.y;
        return p;
    }

    private static void ValidateJump(List<string> log, string label, PlatformRecord a, PlatformRecord b)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(a.center.x - b.center.x) - (a.halfW + b.halfW));
        float dz = Mathf.Max(0f, Mathf.Abs(a.center.z - b.center.z) - (a.halfD + b.halfD));
        float edgeGap = Mathf.Sqrt(dx * dx + dz * dz);
        float dy = b.topY - a.topY;

        float maxH = (PlayerJumpForce * PlayerJumpForce) / (2f * Gravity);
        if (dy > maxH - 0.15f)
        {
            validationErrors++;
            log.Add($"FAIL {label}: dy={dy:F2}m exceeds safe height ({maxH - 0.15f:F2}m)");
            return;
        }

        if (edgeGap > MaxAllowedGap)
        {
            validationErrors++;
            log.Add($"FAIL {label}: edgeGap={edgeGap:F2}m exceeds max allowed {MaxAllowedGap:F2}m");
            return;
        }

        float disc = Mathf.Max(0f, PlayerJumpForce * PlayerJumpForce - 2f * Gravity * dy);
        float airTime = (PlayerJumpForce + Mathf.Sqrt(disc)) / Gravity;
        float maxReach = PlayerMoveSpeed * airTime + 0.35f;

        string status = edgeGap <= maxReach * 0.88f ? "OK" : "FAIL";
        if (status == "FAIL") validationErrors++;
        log.Add($"{status} {label}: gap={edgeGap:F2}m (<=3.60m), dy={dy:+0.00;-0.00;0.00}m, maxReach={maxReach:F2}m");
    }

    private static void AuditSightlines(Transform worldRoot, List<string> log)
    {
        int blockers = 0;
        string[] forbiddenNames = { "ArchLintel", "ArchRib", "FinishHalo", "GateBeam", "OverheadRing" };
        var offLaneRoots = new List<Transform>();

        foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
        {
            foreach (string fn in forbiddenNames)
            {
                if (t.name.IndexOf(fn, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    blockers++;
                    validationErrors++;
                    log.Add($"FAIL Sightline forbidden structure: {t.name}");
                }
            }

            if (t.name.Contains("_OffLane"))
            {
                offLaneRoots.Add(t);
            }
        }

        foreach (PlatformRecord plat in sightlinePlatforms)
        {
            Vector3 playerEye = new Vector3(plat.center.x, plat.topY + 1.0f, plat.center.z);
            Vector3 camPos = playerEye + CameraFollowOffset;

            foreach (Transform prop in offLaneRoots)
            {
                Vector2 p = new Vector2(prop.position.x, prop.position.z);
                Vector2 a = new Vector2(camPos.x, camPos.z);
                Vector2 b = new Vector2(playerEye.x, playerEye.z);
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                if (lenSq < 0.001f) continue;

                float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                if (u <= 0.02f || u >= 0.98f) continue;

                Vector2 closest = a + ab * u;
                float dist = Vector2.Distance(p, closest);
                float minClearance = prop.name.Contains("InuksukSentinel") ? 3.5f : 2.2f;
                if (dist < minClearance)
                {
                    blockers++;
                    validationErrors++;
                    log.Add($"FAIL Sightline corridor blocked at {plat.name} by {prop.name} (dist={dist:F2}m < {minClearance:F2}m)");
                }
            }
        }

        log.Add(blockers == 0
            ? $"OK Sightline Audit: 0 obstructions across {sightlinePlatforms.Count} platforms & {offLaneRoots.Count} off-lane monuments."
            : $"FAIL Sightline Audit: {blockers} issues.");
    }

    private static void AuditUnifiedNebulaPlane(Transform worldRoot, List<string> log)
    {
        int count = 0;
        bool yOk = true;
        foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("NebulaAbyssPlane"))
            {
                count++;
                if (Mathf.Abs(t.position.y - NebulaPlaneY) > 0.001f)
                {
                    yOk = false;
                }
            }
        }

        if (count == 1 && yOk)
        {
            log.Add($"OK Unified Nebula Plane Audit: 1 continuous plane at Y={NebulaPlaneY:F2}m.");
        }
        else
        {
            validationErrors++;
            log.Add($"FAIL Unified Nebula Plane Audit: count={count}, yOk={yOk}");
        }
    }

    private static void AuditDeckOverlays(Transform worldRoot, List<string> log)
    {
        int checkedCount = 0;
        int badCount = 0;
        foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("Overlay"))
            {
                checkedCount++;
                if (t.localPosition.y < 0.029f)
                {
                    badCount++;
                    validationErrors++;
                    log.Add($"FAIL Z-Fighting Overlay offset < +0.03f: {t.name} localY={t.localPosition.y:F3}");
                }
            }
        }

        if (badCount == 0)
        {
            log.Add($"OK Deck Overlay Audit: {checkedCount} overlays verified >= +0.03f offset.");
        }
    }

    // -------------------------------------------------------------------------
    // MATERIALS (DimToon, DimToonSoft, GraniteAbyssSky, NebulaAbyssPlane)
    // -------------------------------------------------------------------------
    private static GraniteMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/GraniteAbyssSky");
        Shader nebula = Shader.Find("PlayTime3D/NebulaAbyssPlane");

        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/GraniteAbyssSky");
        if (nebula == null) throw new InvalidOperationException("Missing shader PlayTime3D/NebulaAbyssPlane");

        GraniteMats m = new GraniteMats();

        m.skybox = CreateOrUpdateMat("GraniteAbyssSky.mat", sky);

        m.nebulaPlane = CreateOrUpdateMat("NebulaAbyssPlane.mat", nebula);

        m.graniteTop = CreateToonMat("GraniteTop.mat", toon,
            new Color(0.56f, 0.60f, 0.70f), new Color(0.28f, 0.30f, 0.44f),
            new Color(1.00f, 0.86f, 0.56f, 0.62f), 0.22f, 0.020f);
        m.graniteSlate = CreateToonMat("GraniteSlate.mat", toon,
            new Color(0.36f, 0.40f, 0.52f), new Color(0.16f, 0.18f, 0.30f),
            new Color(0.84f, 0.74f, 1.00f, 0.55f), 0.18f, 0.022f);
        m.graniteDark = CreateToonMat("GraniteDark.mat", toon,
            new Color(0.20f, 0.22f, 0.34f), new Color(0.08f, 0.09f, 0.18f),
            new Color(0.68f, 0.58f, 0.96f, 0.45f), 0.14f, 0.024f);
        m.graniteLichen = CreateToonMat("GraniteLichen.mat", toon,
            new Color(0.30f, 0.44f, 0.50f), new Color(0.14f, 0.22f, 0.30f),
            new Color(0.64f, 0.92f, 0.86f, 0.48f), 0.16f, 0.020f);
        m.inuksukSlate = CreateToonMat("InuksukSlate.mat", toon,
            new Color(0.28f, 0.31f, 0.44f), new Color(0.12f, 0.13f, 0.24f),
            new Color(0.96f, 0.80f, 0.52f, 0.52f), 0.18f, 0.026f);
        m.inuksukDark = CreateToonMat("InuksukDark.mat", toon,
            new Color(0.15f, 0.17f, 0.28f), new Color(0.06f, 0.07f, 0.14f),
            new Color(0.76f, 0.60f, 1.00f, 0.42f), 0.14f, 0.026f);
        m.inuksukAccent = CreateToonMat("InuksukAccent.mat", toon,
            new Color(0.46f, 0.50f, 0.62f), new Color(0.22f, 0.24f, 0.38f),
            new Color(1.00f, 0.86f, 0.50f, 0.50f), 0.20f, 0.022f);

        m.starGold = CreateSoftMat("StarlightGold.mat", toonSoft, new Color(1.00f, 0.80f, 0.34f));
        m.starWhite = CreateSoftMat("StarlightWhite.mat", toonSoft, new Color(0.98f, 0.95f, 0.86f));
        m.roseGold = CreateSoftMat("RoseGoldGlow.mat", toonSoft, new Color(1.00f, 0.62f, 0.44f));
        m.amethystGlow = CreateSoftMat("AmethystGlow.mat", toonSoft, new Color(0.74f, 0.42f, 1.00f));
        m.indigoGlow = CreateSoftMat("IndigoGlow.mat", toonSoft, new Color(0.40f, 0.52f, 1.00f));
        m.checkpointDormant = CreateSoftMat("CheckpointDormant.mat", toonSoft, new Color(0.48f, 0.58f, 0.92f));
        m.portalGold = CreateSoftMat("PortalStarlightGold.mat", toonSoft, new Color(1.00f, 0.88f, 0.46f));

        // Cohesive weathered inlaid stone trims (zero loud neon yellow/pink!)
        m.trimAmber = CreateToonMat("TrimAmber.mat", toon,
            new Color(0.76f, 0.56f, 0.24f), new Color(0.38f, 0.24f, 0.10f),
            new Color(1.00f, 0.86f, 0.52f, 0.48f), 0.24f, 0.008f);
        m.trimAmethyst = CreateToonMat("TrimAmethyst.mat", toon,
            new Color(0.44f, 0.27f, 0.66f), new Color(0.20f, 0.11f, 0.34f),
            new Color(0.86f, 0.66f, 1.00f, 0.50f), 0.22f, 0.008f);
        m.trimTeal = CreateToonMat("TrimTeal.mat", toon,
            new Color(0.25f, 0.48f, 0.54f), new Color(0.11f, 0.24f, 0.30f),
            new Color(0.68f, 0.94f, 0.92f, 0.46f), 0.20f, 0.008f);
        m.trimRose = CreateToonMat("TrimRose.mat", toon,
            new Color(0.66f, 0.36f, 0.48f), new Color(0.32f, 0.15f, 0.24f),
            new Color(1.00f, 0.72f, 0.78f, 0.46f), 0.20f, 0.008f);
        m.trimSlate = CreateToonMat("TrimSlate.mat", toon,
            new Color(0.24f, 0.29f, 0.42f), new Color(0.11f, 0.13f, 0.22f),
            new Color(0.78f, 0.82f, 1.00f, 0.42f), 0.18f, 0.008f);

        m.pysankaIndigo = CreateToonMat("PysankaIndigo.mat", toon,
            new Color(0.24f, 0.22f, 0.68f), new Color(0.10f, 0.08f, 0.34f),
            new Color(1.00f, 0.84f, 0.44f, 0.65f), 0.32f, 0.020f);
        m.pysankaGold = CreateSoftMat("PysankaGold.mat", toonSoft, new Color(1.00f, 0.82f, 0.30f));
        m.pysankaRose = CreateSoftMat("PysankaRose.mat", toonSoft, new Color(0.98f, 0.46f, 0.72f));

        m.hazardCore = CreateSoftMat("HazardCore.mat", toonSoft, new Color(1.00f, 0.38f, 0.64f));
        m.hazardLance = CreateToonMat("HazardLance.mat", toon,
            new Color(0.98f, 0.58f, 0.24f), new Color(0.54f, 0.14f, 0.30f),
            new Color(1.00f, 0.86f, 0.44f, 0.75f), 0.36f, 0.022f);

        m.enemySlate = CreateToonMat("EnemySlate.mat", toon,
            new Color(0.22f, 0.20f, 0.38f), new Color(0.08f, 0.07f, 0.18f),
            new Color(1.00f, 0.62f, 0.36f, 0.65f), 0.28f, 0.024f);
        m.enemyAmethyst = CreateToonMat("EnemyAmethyst.mat", toon,
            new Color(0.46f, 0.22f, 0.66f), new Color(0.18f, 0.08f, 0.32f),
            new Color(1.00f, 0.82f, 0.44f, 0.65f), 0.28f, 0.024f);
        m.enemyHeadCap = CreateSoftMat("EnemyHeadCap.mat", toonSoft, new Color(1.00f, 0.68f, 0.48f));
        m.eyeGold = CreateSoftMat("EyeGold.mat", toonSoft, new Color(1.00f, 0.90f, 0.40f));
        m.eyeDark = CreateToonMat("EyeDark.mat", toon,
            new Color(0.06f, 0.05f, 0.12f), new Color(0.02f, 0.02f, 0.05f),
            new Color(0.60f, 0.60f, 0.80f, 0.2f), 0.10f, 0.008f);

        m.snailShellAmethyst = CreateToonMat("SnailShellAmethyst.mat", toon,
            new Color(0.62f, 0.34f, 0.92f), new Color(0.28f, 0.12f, 0.48f),
            new Color(1.00f, 0.86f, 0.48f, 0.72f), 0.35f, 0.022f);
        m.snailShellGold = CreateSoftMat("SnailShellGold.mat", toonSoft, new Color(1.00f, 0.84f, 0.36f));
        m.snailBody = CreateToonMat("SnailBody.mat", toon,
            new Color(0.76f, 0.68f, 0.98f), new Color(0.42f, 0.34f, 0.66f),
            new Color(1.00f, 0.92f, 0.74f, 0.55f), 0.18f, 0.020f);

        m.distantGranite = CreateSoftMat("DistantGranite.mat", toonSoft, new Color(0.16f, 0.13f, 0.30f));
        m.distantStarRim = CreateSoftMat("DistantStarRim.mat", toonSoft, new Color(0.82f, 0.66f, 1.00f));
        m.nebulaSpark = CreateSoftMat("NebulaSpark.mat", toonSoft, new Color(0.76f, 0.62f, 1.00f));

        Shader particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null) particleShader = toonSoft;
        m.starDustMote = CreateOrUpdateMat("StarDustMote.mat", particleShader);
        if (m.starDustMote.HasProperty("_Color"))
        {
            m.starDustMote.SetColor("_Color", new Color(1.00f, 0.88f, 0.62f, 0.85f));
        }

        return m;
    }

    private static Material CreateOrUpdateMat(string fileName, Shader shader)
    {
        string path = $"{MaterialsDir}/{fileName}";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateToonMat(string fileName, Shader shader, Color baseCol, Color shadowCol,
        Color rimCol, float specStrength, float outlineWidth)
    {
        Material m = CreateOrUpdateMat(fileName, shader);
        m.SetColor("_Color", baseCol);
        m.SetColor("_ShadowColor", shadowCol);
        m.SetColor("_RimColor", rimCol);
        m.SetFloat("_RimPower", 2.8f);
        m.SetFloat("_RimStrength", rimCol.a);
        m.SetFloat("_RampThreshold", 0.08f);
        m.SetFloat("_RampSmoothness", 0.07f);
        m.SetFloat("_SpecularStrength", specStrength);
        m.SetFloat("_SpecularSize", 0.10f);
        m.SetColor("_OutlineColor", new Color(0.05f, 0.05f, 0.15f, 1f));
        m.SetFloat("_OutlineWidth", outlineWidth);
        return m;
    }

    private static Material CreateSoftMat(string fileName, Shader shader, Color baseCol)
    {
        Material m = CreateOrUpdateMat(fileName, shader);
        m.SetColor("_Color", baseCol);
        return m;
    }

    // -------------------------------------------------------------------------
    // PROCEDURAL 3D MESHES (Saved under Assets/Models/Level07/)
    // -------------------------------------------------------------------------
    private static GraniteMeshes CreateOrLoadMeshes()
    {
        GraniteMeshes ms = new GraniteMeshes();
        ms.shieldSlabHex = SaveMesh("ShieldSlabHex.asset", BuildShieldSlabHexMesh());
        ms.inuksukTorso = SaveMesh("InuksukTorso.asset", BuildInuksukTorsoMesh());
        ms.inuksukArmStone = SaveMesh("InuksukArmStone.asset", BuildInuksukArmStoneMesh());
        ms.inuksukHeadCairn = SaveMesh("InuksukHeadCairn.asset", BuildInuksukHeadCairnMesh());
        ms.graniteSpireChunk = SaveMesh("GraniteSpireChunk.asset", BuildGraniteSpireChunkMesh());
        ms.starlightCrystal = SaveMesh("StarlightCrystal.asset", BuildStarlightCrystalMesh());
        ms.bridgeTrussSlab = SaveMesh("BridgeTrussSlab.asset", BuildBridgeTrussSlabMesh());
        ms.compassRing = SaveMesh("CompassRing.asset", BuildCompassRingMesh(1.0f, 0.12f, 8, 6));
        ms.starLanceBlade = SaveMesh("StarLanceBlade.asset", BuildStarLanceBladeMesh());
        ms.pysankaCompassEgg = SaveMesh("PysankaCompassEgg.asset", BuildPysankaEggMesh());
        ms.cosmicSnailShell = SaveMesh("CosmicSnailShell.asset", BuildSnailShellMesh());
        ms.starShardOcta = SaveMesh("StarShardOcta.asset", BuildStarShardOctaMesh());
        return ms;
    }

    private static Mesh SaveMesh(string fileName, Mesh mesh)
    {
        string path = $"{ModelsDir}/{fileName}";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            existing.Clear();
            existing.SetVertices(mesh.vertices);
            existing.SetTriangles(mesh.triangles, 0);
            existing.RecalculateNormals();
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Mesh BuildShieldSlabHexMesh()
    {
        // Chamfered 6-sided heraldic granite shield plateau
        var profile = new[]
        {
            new Vector2(0.92f, 1.00f),
            new Vector2(1.04f, 0.65f),
            new Vector2(1.00f, -0.55f),
            new Vector2(0.76f, -1.00f)
        };
        return BuildFlatLatheMesh(6, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildInuksukTorsoMesh()
    {
        // Rough-hewn chunky 7-sided stacked boulder block
        var profile = new[]
        {
            new Vector2(0.78f, 1.00f),
            new Vector2(1.02f, 0.45f),
            new Vector2(1.08f, -0.35f),
            new Vector2(0.84f, -1.00f)
        };
        return BuildFlatLatheMesh(7, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildInuksukArmStoneMesh()
    {
        // Wide flattened horizontal lintel-stone boulder
        var profile = new[]
        {
            new Vector2(0.82f, 1.00f),
            new Vector2(1.04f, 0.25f),
            new Vector2(1.00f, -0.35f),
            new Vector2(0.80f, -1.00f)
        };
        return BuildFlatLatheMesh(8, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildInuksukHeadCairnMesh()
    {
        // Smooth flat-topped rounded granite cairn stone
        var profile = new[]
        {
            new Vector2(0.46f, 1.00f),
            new Vector2(0.88f, 0.56f),
            new Vector2(1.02f, 0.00f),
            new Vector2(0.84f, -0.56f),
            new Vector2(0.56f, -1.00f)
        };
        return BuildLatheMesh(10, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildGraniteSpireChunkMesh()
    {
        // Tapered fractured Canadian Shield granite spire / floating island root
        var profile = new[]
        {
            new Vector2(0.14f, 1.00f),
            new Vector2(0.42f, 0.42f),
            new Vector2(0.78f, -0.18f),
            new Vector2(1.04f, -0.68f),
            new Vector2(0.88f, -1.00f)
        };
        return BuildFlatLatheMesh(7, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildStarlightCrystalMesh()
    {
        // Elongated hexagonal quartz-starlight crystal spike
        var profile = new[]
        {
            new Vector2(0.02f, 1.00f),
            new Vector2(0.48f, 0.44f),
            new Vector2(0.62f, -0.25f),
            new Vector2(0.46f, -1.00f)
        };
        return BuildFlatLatheMesh(6, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildBridgeTrussSlabMesh()
    {
        // Sleek chamfered granite bridge truss slab
        var profile = new[]
        {
            new Vector2(0.96f, 1.00f),
            new Vector2(1.04f, 0.35f),
            new Vector2(0.88f, -0.55f),
            new Vector2(0.72f, -1.00f)
        };
        return BuildFlatLatheMesh(4, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildCompassRingMesh(float majorR, float minorR, int majorSegs, int minorSegs)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < majorSegs; i++)
        {
            float a = (i / (float)majorSegs) * Mathf.PI * 2f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            for (int j = 0; j < minorSegs; j++)
            {
                float b = (j / (float)minorSegs) * Mathf.PI * 2f;
                float r = majorR + Mathf.Cos(b) * minorR;
                verts.Add(new Vector3(ca * r, sa * r, Mathf.Sin(b) * minorR));
            }
        }
        for (int i = 0; i < majorSegs; i++)
        {
            int iN = (i + 1) % majorSegs;
            for (int j = 0; j < minorSegs; j++)
            {
                int jN = (j + 1) % minorSegs;
                int a = i * minorSegs + j;
                int b = iN * minorSegs + j;
                int c = iN * minorSegs + jN;
                int d = i * minorSegs + jN;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildStarLanceBladeMesh()
    {
        var profile = new[]
        {
            new Vector2(0.01f, 1.00f),
            new Vector2(0.45f, 0.25f),
            new Vector2(0.32f, -0.50f),
            new Vector2(0.02f, -1.00f)
        };
        return BuildFlatLatheMesh(4, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildPysankaEggMesh()
    {
        var profile = new Vector2[9];
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f;
            float y = Mathf.Lerp(-0.95f, 0.95f, t);
            float baseR = Mathf.Sin(t * Mathf.PI);
            float eggTaper = Mathf.Lerp(1.14f, 0.76f, t);
            profile[i] = new Vector2(Mathf.Max(0.02f, baseR * eggTaper * 0.62f), y);
        }
        return BuildLatheMesh(14, profile, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildSnailShellMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int steps = 32;
        int tubeSegs = 10;

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float theta = t * Mathf.PI * 3.8f;
            float spiralR = Mathf.Lerp(0.08f, 0.56f, t);
            float tubeR = Mathf.Lerp(0.06f, 0.34f, t) * (1f + 0.10f * Mathf.Sin(theta * 5f));
            Vector3 center = new Vector3(Mathf.Cos(theta) * spiralR, Mathf.Sin(theta) * spiralR, 0f);
            Vector3 radial = center.sqrMagnitude > 0.0001f ? center.normalized : Vector3.right;
            Vector3 side = Vector3.forward;

            for (int j = 0; j < tubeSegs; j++)
            {
                float phi = (j / (float)tubeSegs) * Mathf.PI * 2f;
                verts.Add(center + radial * (Mathf.Cos(phi) * tubeR) + side * (Mathf.Sin(phi) * tubeR));
            }
        }

        for (int i = 0; i < steps; i++)
        {
            for (int j = 0; j < tubeSegs; j++)
            {
                int jN = (j + 1) % tubeSegs;
                int a = i * tubeSegs + j;
                int b = (i + 1) * tubeSegs + j;
                int c = (i + 1) * tubeSegs + jN;
                int d = i * tubeSegs + jN;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildStarShardOctaMesh()
    {
        return BuildFlatLatheMesh(4, new[]
        {
            new Vector2(0.01f, 0.55f),
            new Vector2(0.50f, 0.00f),
            new Vector2(0.01f, -0.55f)
        }, closeTop: false, closeBottom: false);
    }

    private static Mesh BuildFlatLatheMesh(int sides, Vector2[] profile, bool closeTop, bool closeBottom)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rings = profile.Length;
        bool topToBottom = profile[0].y >= profile[rings - 1].y;

        for (int r = 0; r < rings - 1; r++)
        {
            float r0 = profile[r].x, y0 = profile[r].y;
            float r1 = profile[r + 1].x, y1 = profile[r + 1].y;
            for (int s = 0; s < sides; s++)
            {
                float a0 = (s / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                Vector3 v0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                Vector3 v1 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                Vector3 v2 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                Vector3 v3 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                if (topToBottom)
                {
                    AddFlatTri(verts, tris, v0, v1, v2);
                    AddFlatTri(verts, tris, v0, v2, v3);
                }
                else
                {
                    AddFlatTri(verts, tris, v0, v2, v1);
                    AddFlatTri(verts, tris, v0, v3, v2);
                }
            }
        }

        if (closeTop)
        {
            int idx = topToBottom ? 0 : rings - 1;
            Vector3 c = new Vector3(0f, profile[idx].y, 0f);
            float rad = profile[idx].x;
            for (int s = 0; s < sides; s++)
            {
                float a0 = (s / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                AddFlatTri(verts, tris, c,
                    new Vector3(Mathf.Cos(a1) * rad, c.y, Mathf.Sin(a1) * rad),
                    new Vector3(Mathf.Cos(a0) * rad, c.y, Mathf.Sin(a0) * rad));
            }
        }

        if (closeBottom)
        {
            int idx = topToBottom ? rings - 1 : 0;
            Vector3 c = new Vector3(0f, profile[idx].y, 0f);
            float rad = profile[idx].x;
            for (int s = 0; s < sides; s++)
            {
                float a0 = (s / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                AddFlatTri(verts, tris, c,
                    new Vector3(Mathf.Cos(a0) * rad, c.y, Mathf.Sin(a0) * rad),
                    new Vector3(Mathf.Cos(a1) * rad, c.y, Mathf.Sin(a1) * rad));
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildLatheMesh(int sides, Vector2[] profile, bool closeTop, bool closeBottom)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rings = profile.Length;
        bool topToBottom = profile[0].y >= profile[rings - 1].y;

        for (int r = 0; r < rings; r++)
        {
            float rad = profile[r].x;
            float y = profile[r].y;
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
            }
        }

        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                int a = r * sides + s;
                int b = r * sides + sN;
                int c = (r + 1) * sides + sN;
                int d = (r + 1) * sides + s;
                if (topToBottom)
                {
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
                else
                {
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }
        }

        if (closeTop)
        {
            int idx = topToBottom ? 0 : rings - 1;
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, profile[idx].y, 0f));
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                tris.Add(centerIdx);
                tris.Add(idx * sides + sN);
                tris.Add(idx * sides + s);
            }
        }

        if (closeBottom)
        {
            int idx = topToBottom ? rings - 1 : 0;
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, profile[idx].y, 0f));
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                tris.Add(centerIdx);
                tris.Add(idx * sides + s);
                tris.Add(idx * sides + sN);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    // -------------------------------------------------------------------------
    // UTILITIES
    // -------------------------------------------------------------------------
    private static GameObject[] CreateWaypoints(Transform parent, Vector3[] positions)
    {
        var arr = new GameObject[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject wp = new GameObject($"WP_{i}");
            wp.transform.SetParent(parent);
            wp.transform.position = positions[i];
            arr[i] = wp;
        }
        return arr;
    }

    private static void AssignWaypointsAndSpeed(WaypointFollower wf, GameObject[] wpObjs, float speed, float waitSeconds = 0f)
    {
        SerializedObject so = new SerializedObject(wf);
        SerializedProperty arr = so.FindProperty("waypoints");
        arr.arraySize = wpObjs.Length;
        for (int i = 0; i < wpObjs.Length; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = wpObjs[i];
        }
        so.FindProperty("speed").floatValue = speed;
        SerializedProperty waitProp = so.FindProperty("waitAtWaypointSeconds");
        if (waitProp != null)
        {
            waitProp.floatValue = waitSeconds;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddAmbientSpin(GameObject obj, Vector3 degPerSec, float bobAmp)
    {
        Level03AmbientMotion am = obj.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(am);
        so.FindProperty("spinDegreesPerSecond").vector3Value = degPerSec;
        so.FindProperty("bobAmplitude").floatValue = bobAmp;
        so.FindProperty("bobFrequency").floatValue = 2.0f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddAmbientBobAndSway(GameObject obj, float bobAmp, float bobFreq, Vector3 swayEuler, float swayFreq, float phase)
    {
        Level03AmbientMotion am = obj.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(am);
        so.FindProperty("bobAmplitude").floatValue = bobAmp;
        so.FindProperty("bobFrequency").floatValue = bobFreq;
        so.FindProperty("swayEulerAmplitude").vector3Value = swayEuler;
        so.FindProperty("swayFrequency").floatValue = swayFreq;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddPulseGlow(GameObject obj, float freq, float scaleAmp, float phase)
    {
        Level07StarlightPulse pg = obj.AddComponent<Level07StarlightPulse>();
        SerializedObject so = new SerializedObject(pg);
        so.FindProperty("pulseFrequency").floatValue = freq;
        so.FindProperty("scaleAmplitude").floatValue = scaleAmp;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateMeshChild(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        Collider c = obj.GetComponent<Collider>();
        if (c != null) UnityEngine.Object.DestroyImmediate(c);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj;
    }

    private static GameObject CreateCustomMeshChild(Transform parent, string name, Mesh mesh, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        MeshFilter mf = obj.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return obj;
    }

    private static Transform NewGroup(string name, Transform parent = null)
    {
        GameObject g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static void EnsureDirectory(string assetPath)
    {
        if (!AssetDatabase.IsValidFolder(assetPath))
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            Directory.CreateDirectory(full);
            AssetDatabase.Refresh();
        }
    }

    private static void EnsureTagExists(string tag)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
            {
                return;
            }
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddFlatTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
    {
        int i = verts.Count;
        verts.Add(a);
        verts.Add(b);
        verts.Add(c);
        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);
    }
}
