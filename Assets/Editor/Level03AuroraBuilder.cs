using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level03AuroraBuilder
{
    private const string ScenePath = "Assets/Scenes/Level03.unity";
    private const string ModelsDir = "Assets/Models/Level03";
    private const string MaterialsDir = "Assets/Materials/Level03";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string SlipperyPhysMatPath = "Assets/Physics Material/Slippery.physicMaterial";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";
    private const string MusicTrackPath = "Assets/Music Tracks/InfiniteDoors.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string ScreenshotDir = "/Users/dmytro/.gemini/antigravity-cli/brain/0e6cf009-9455-4cd9-ab97-fb801dbce882/scratch/level03_views";

    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;

    private static int collectibleCount;
    private static int enemyCount;
    private static int hazardCount;
    private static int movingPlatformCount;
    private static int validationErrors;

    private struct AuroraMats
    {
        public Material skybox;
        public Material auroraEmerald;
        public Material auroraViolet;
        public Material auroraCyan;

        public Material graniteTop;
        public Material graniteRock;
        public Material meadowGrass;
        public Material snowCap;
        public Material beaverLog;
        public Material logEndGrain;
        public Material ropeBind;
        public Material trypillianClay;
        public Material trypillianIvory;
        public Material trypillianDark;
        public Material sunGold;
        public Material glacierIce;
        public Material glacierDeep;
        public Material inuksukSlate;

        public Material crystalEmerald;
        public Material crystalMagenta;
        public Material crystalCyan;
        public Material crystalGold;
        public Material checkpointDormant;

        public Material sunflowerPetal;
        public Material sunflowerCenter;
        public Material sunflowerStem;

        public Material hazardCrimson;
        public Material hazardCore;
        public Material enemySolar;
        public Material enemyFrost;
        public Material enemyHeadCap;
        public Material eyeDark;
        public Material eyeGlow;

        public Material ukraineAzure;
        public Material ukraineGold;
        public Material flagAzure;
        public Material flagGold;
        public Material shrineMarble;

        public Material snailShell;
        public Material snailBody;
        public Material pancakeGolden;
        public Material baconCrisp;
        public Material syrupAmber;
        public Material distantMountain;
        public Material distantMountainSnow;
    }

    private struct AuroraMeshes
    {
        public Mesh cragIsland;
        public Mesh pysankaEgg;
        public Mesh crystalOcta;
        public Mesh flutedPillar;
        public Mesh torusRing;
        public Mesh tryzub;
        public Mesh auroraRibbonArch;
        public Mesh icicleCluster;
        public Mesh flagWave;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }

    [MenuItem("Play Time 3D/Build Level 3 (Aurora Sun Peaks)")]
    public static void BuildLevel03()
    {
        BuildInternal(captureScreenshots: false);
    }

    public static void BuildAndVerify()
    {
        BuildInternal(captureScreenshots: true);
    }

    private static void BuildInternal(bool captureScreenshots)
    {
        try
        {
            collectibleCount = 0;
            enemyCount = 0;
            hazardCount = 0;
            movingPlatformCount = 0;
            validationErrors = 0;

            EnsureDirectory(ModelsDir);
            EnsureDirectory(MaterialsDir);
            EnsureTagExists("Enemy Body");
            EnsureTagExists("Enemy Head");
            EnsureTagExists("Coin");
            EnsureTagExists("Traps");

            AuroraMeshes meshes = CreateOrLoadMeshes();
            AuroraMats mats = CreateOrLoadMaterials();
            PhysicMaterial slippery = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(SlipperyPhysMatPath);
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupAtmosphereAndLighting(mats, meshes);

            Transform envRoot = NewGroup("Environment");
            Transform worldRoot = NewGroup("Level03_World");
            Transform z1Root = NewGroup("Zone1_CrystalFoothills", worldRoot);
            Transform z2Root = NewGroup("Zone2_TrypillianSolarSanctuary", worldRoot);
            Transform z3Root = NewGroup("Zone3_DniproGlacierCavern", worldRoot);
            Transform z3SecretRoot = NewGroup("Zone3_SecretBranch_SnailPeak", worldRoot);
            Transform z4Root = NewGroup("Zone4_InuksukSkyCrossing", worldRoot);
            Transform z5Root = NewGroup("Zone5_AuroraSummit_TryzubShrine", worldRoot);
            Transform fxRoot = NewGroup("AmbientAtmosphere", envRoot);

            BuildDistantVista(envRoot, mats, meshes);
            CreateAmbientSkyMotes(fxRoot);

            // HUD & Audio
            Level03HudController hud = BuildHud(pixelFont, out Text coinsText);
            AudioSource checkpointAudio = CreateSfxSource(worldRoot, "SFX_Checkpoint", CheckpointSfxPath, 0.72f);
            AudioSource secretAudio = CreateSfxSource(worldRoot, "SFX_SecretSnail", SecretSfxPath, 0.78f);
            AudioSource respawnAudio = CreateSfxSource(worldRoot, "SFX_Respawn", RespawnSfxPath, 0.60f);
            CreateBackgroundMusic();

            // Player spawn at Zone 1
            GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.62f, -1.2f), coinsText, respawnAudio);

            // Main Camera tracks Dim smoothly across all five zones
            BuildMainCamera(player);

            // Build all 5 zones & collect jump checkpoints
            var jumpLog = new List<string>();
            BuildZone1(z1Root, mats, meshes, jumpLog);
            BuildZone2(z2Root, mats, meshes, checkpointAudio, jumpLog);
            BuildZone3(z3Root, z3SecretRoot, mats, meshes, slippery, pixelFont, secretAudio, jumpLog);
            BuildZone4(z4Root, mats, meshes, jumpLog);
            BuildZone5(z5Root, mats, meshes, jumpLog);

            // Print complete jump reachability report
            foreach (string line in jumpLog)
            {
                Debug.Log("[Level03 JumpCheck] " + line);
            }

            if (validationErrors > 0)
            {
                Debug.LogError($"[Level03AuroraBuilder] Found {validationErrors} jump reachability error(s)!");
            }

            // Ensure player is at root level with clean identity rotation
            player.transform.SetParent(null);
            player.transform.rotation = Quaternion.identity;

            // Keep Dim active and HUD cleanly connected
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Level03AuroraBuilder] Built '{ScenePath}' successfully! " +
                $"Collectibles={collectibleCount}, Enemies={enemyCount}, RotatingHazards={hazardCount}, " +
                $"MovingPlatforms={movingPlatformCount}, JumpErrors={validationErrors}"
            );

            if (captureScreenshots)
            {
                CaptureVerificationScreenshots(player);
            }

            if (validationErrors > 0 && Application.isBatchMode)
            {
                EditorApplication.Exit(2);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[Level03AuroraBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }

    // -------------------------------------------------------------------------
    // ZONE 1: CRYSTAL FOOTHILLS
    // -------------------------------------------------------------------------
    private static void BuildZone1(Transform root, AuroraMats mats, AuroraMeshes meshes, List<string> log)
    {
        // Start Island
        PlatformRecord start = CreateGraniteIsland(root, "Z1_StartIsland", new Vector3(0f, 0f, 0f), 8.2f, 8.0f, 3.6f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(-2.85f, 0f, -2.0f), 1.0f, mats, 0.2f);
        PlaceSunflowerGlade(root, new Vector3(2.95f, 0f, 1.4f), 0.92f, mats, 1.1f);
        PlaceCrystalCluster(root, new Vector3(-3.3f, 0f, 2.7f), 1.15f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(3.2f, 0f, -2.6f), 0.95f, mats.crystalEmerald, meshes);
        PlaceTrailSignpost(root, new Vector3(-2.2f, 0f, 2.9f), mats);
        CreatePysankaCompass(root, new Vector3(0f, 1.02f, 2.7f), mats, meshes, 0.0f);

        // Beaver-dam horizontal sliding log A
        PlatformRecord logA = CreateMovingLogPlatform(
            root, "Z1_BeaverLog_Horizontal",
            new Vector3(-3.2f, 0.0f, 7.2f),
            new[] { new Vector3(-3.2f, 0.0f, 7.2f), new Vector3(3.2f, 0.0f, 7.2f) },
            3.8f, 2.8f, 0.22f, mats
        );
        CreatePysankaCompass(root, new Vector3(0.0f, 1.08f, 7.2f), mats, meshes, 0.9f);
        ValidateJump(log, "Start -> BeaverLog A (nearest x=0)", start, new PlatformRecord { name = logA.name, center = new Vector3(0f, 0f, 7.2f), halfW = logA.halfW, halfD = logA.halfD, topY = 0f });

        // Sunflower Step Isle
        PlatformRecord step1 = CreateGraniteIsland(root, "Z1_SunflowerStepIsle", new Vector3(-4.4f, 0.4f, 12.2f), 5.2f, 4.6f, 2.8f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(-5.9f, 0.4f, 13.4f), 0.88f, mats, 2.0f);
        PlaceCrystalCluster(root, new Vector3(-2.4f, 0.4f, 13.8f), 0.90f, mats.crystalCyan, meshes);
        CreatePysankaCompass(root, new Vector3(-4.4f, 1.45f, 12.2f), mats, meshes, 1.7f);
        ValidateJump(log, "BeaverLog A (left) -> Sunflower Step", logA, step1);

        // Optional Elevated Bonus Ledge (West Crystal Perch)
        PlatformRecord bonus = CreateGraniteIsland(root, "Z1_BonusCrystalPerch", new Vector3(-9.7f, 1.15f, 13.8f), 3.8f, 3.8f, 2.4f, mats, meshes, false);
        PlaceCrystalCluster(root, new Vector3(-10.8f, 1.15f, 14.9f), 1.35f, mats.crystalMagenta, meshes);
        CreateBonusCrystalGem(root, new Vector3(-9.1f, 2.15f, 13.1f), mats.crystalMagenta, meshes, 0.3f);
        CreateBonusCrystalGem(root, new Vector3(-10.2f, 2.15f, 14.2f), mats.crystalGold, meshes, 1.4f);
        ValidateJump(log, "Sunflower Step -> Bonus Crystal Perch", step1, bonus);

        // Center Rhythm Stepping Isle
        PlatformRecord step2 = CreateGraniteIsland(root, "Z1_RhythmLogIsle", new Vector3(0.8f, 0.95f, 16.6f), 4.8f, 4.2f, 2.6f, mats, meshes, true);
        PlaceCrystalCluster(root, new Vector3(2.5f, 0.95f, 15.3f), 0.85f, mats.crystalEmerald, meshes);
        CreatePysankaCompass(root, new Vector3(0.8f, 2.0f, 16.6f), mats, meshes, 2.4f);
        ValidateJump(log, "Sunflower Step -> Rhythm Isle", step1, step2);

        // Floating beaver log decorations beneath chasm
        CreateStaticBeaverBridgeDecor(root, new Vector3(0.0f, -1.35f, 12.0f), mats);

        // Beaver-dam vertical elevator log B
        PlatformRecord logB = CreateMovingLogPlatform(
            root, "Z1_BeaverLog_Elevator",
            new Vector3(2.4f, 1.15f, 22.0f),
            new[] { new Vector3(2.4f, 1.15f, 22.0f), new Vector3(2.4f, 2.55f, 22.0f) },
            3.8f, 3.0f, 0.16f, mats
        );
        ValidateJump(log, "Rhythm Isle -> BeaverLog B (low)", step2, logB);

        // Crystal Timber Gate Isle (Zone 1 Exit -> Zone 2 Arch)
        PlatformRecord gate = CreateGraniteIsland(root, "Z1_GateIsle", new Vector3(0.0f, 2.6f, 28.4f), 7.8f, 6.0f, 3.4f, mats, meshes, true);
        PlaceTrypillianGateArch(root, new Vector3(0f, 2.6f, 30.2f), 5.2f, 4.4f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(-3.0f, 2.6f, 26.8f), 0.88f, mats, 0.5f);
        PlaceSunflowerGlade(root, new Vector3(3.0f, 2.6f, 26.8f), 0.88f, mats, 1.8f);
        CreatePysankaCompass(root, new Vector3(0f, 3.65f, 27.6f), mats, meshes, 3.1f);
        ValidateJump(log, "BeaverLog B (top) -> Gate Isle",
            new PlatformRecord { name = logB.name, center = new Vector3(2.4f, 2.55f, 22.0f), halfW = logB.halfW, halfD = logB.halfD, topY = 2.55f },
            gate);

        // Decorative floating crystal rock below Zone 1
        PlaceCrystalCluster(root, new Vector3(-6.2f, -2.5f, 21.5f), 2.4f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(6.8f, -1.8f, 24.5f), 2.0f, mats.crystalEmerald, meshes);
    }

    // -------------------------------------------------------------------------
    // ZONE 2: TRYPILLIAN SOLAR SANCTUARY (Spiral Ascending Tower + Checkpoint)
    // -------------------------------------------------------------------------
    private static void BuildZone2(Transform root, AuroraMats mats, AuroraMeshes meshes, AudioSource checkpointAudio, List<string> log)
    {
        Vector3 towerCenter = new Vector3(0f, 0f, 44.5f);

        // Zone 2 entry announcement trigger
        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 3.9f, 34.4f), new Vector3(6.5f, 3.2f, 2.5f),
            "Zone 2 · Trypillian Sanctuary", "TRYPILLIAN SANCTUARY", new Color(1.0f, 0.78f, 0.28f, 1f));

        // Central slender Trypillian Solar Core Spire (keeps spiral camera sightlines open)
        BuildTrypillianSolarCore(root, towerCenter, mats, meshes);

        // Base Terrace (South entry)
        PlatformRecord z2Base = CreateTrypillianTerrace(root, "Z2_BaseTerrace", new Vector3(0f, 2.6f, 37.2f), 7.2f, 4.4f, mats, meshes);
        ValidateJump(log, "Z1 Gate -> Z2 Base",
            new PlatformRecord { name = "Z1_GateIsle", center = new Vector3(0f, 2.6f, 28.4f), halfW = 3.9f, halfD = 3.0f, topY = 2.6f },
            z2Base);

        CreatePatrollingEnemy(
            root, "Z2_SolarMask_Entry", true,
            new[] { new Vector3(-2.3f, 2.6f, 37.2f), new Vector3(2.3f, 2.6f, 37.2f) },
            0.16f, mats
        );
        CreatePysankaCompass(root, new Vector3(0f, 4.15f, 37.2f), mats, meshes, 0.6f);

        // Ascending Spiral Steps (counter-clockwise around (0, y, 44.5))
        PlatformRecord s1 = CreateTrypillianTerrace(root, "Z2_Spiral_1_SE", new Vector3(4.6f, 3.25f, 39.9f), 4.2f, 3.8f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(4.6f, 4.30f, 39.9f), mats, meshes, 1.3f);
        ValidateJump(log, "Z2 Base -> Spiral 1", z2Base, s1);

        PlatformRecord s2 = CreateTrypillianTerrace(root, "Z2_Spiral_2_E", new Vector3(6.5f, 3.90f, 44.5f), 5.0f, 4.8f, mats, meshes);
        CreateRotatingSpikeGantry(root, "Z2_SpikeGantry_1", new Vector3(6.5f, 3.90f, 44.5f), 2.15f, 0.22f, mats);
        ValidateJump(log, "Z2 Spiral 1 -> Spiral 2", s1, s2);

        PlatformRecord s3 = CreateTrypillianTerrace(root, "Z2_Spiral_3_NE", new Vector3(4.6f, 4.55f, 49.1f), 4.2f, 3.8f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(4.6f, 5.60f, 49.1f), mats, meshes, 2.0f);
        ValidateJump(log, "Z2 Spiral 2 -> Spiral 3", s2, s3);

        PlatformRecord s4 = CreateTrypillianTerrace(root, "Z2_Spiral_4_N", new Vector3(0.0f, 5.20f, 51.2f), 5.6f, 4.2f, mats, meshes);
        CreatePatrollingEnemy(
            root, "Z2_SolarMask_North", true,
            new[] { new Vector3(-2.0f, 5.20f, 51.2f), new Vector3(2.0f, 5.20f, 51.2f) },
            0.18f, mats
        );
        ValidateJump(log, "Z2 Spiral 3 -> Spiral 4", s3, s4);

        PlatformRecord s5 = CreateTrypillianTerrace(root, "Z2_Spiral_5_NW", new Vector3(-4.6f, 5.85f, 49.1f), 4.2f, 3.8f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-4.6f, 6.90f, 49.1f), mats, meshes, 2.7f);
        ValidateJump(log, "Z2 Spiral 4 -> Spiral 5", s4, s5);

        PlatformRecord s6 = CreateTrypillianTerrace(root, "Z2_Spiral_6_W", new Vector3(-6.5f, 6.50f, 44.5f), 5.0f, 4.8f, mats, meshes);
        CreateRotatingSpikeGantry(root, "Z2_SpikeGantry_2", new Vector3(-6.5f, 6.50f, 44.5f), 2.15f, -0.24f, mats);
        ValidateJump(log, "Z2 Spiral 5 -> Spiral 6", s5, s6);

        // Outer NW Sky-Arch Bridge sweeping cleanly up to North Checkpoint Terrace
        PlatformRecord s7 = CreateTrypillianTerrace(root, "Z2_Spiral_7_OuterNW", new Vector3(-8.0f, 7.15f, 49.4f), 4.2f, 4.0f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 6 -> Spiral 7", s6, s7);

        PlatformRecord s8 = CreateTrypillianTerrace(root, "Z2_Spiral_8_Bridge", new Vector3(-4.6f, 7.80f, 54.0f), 4.4f, 4.0f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-4.6f, 8.85f, 54.0f), mats, meshes, 3.4f);
        ValidateJump(log, "Z2 Spiral 7 -> Spiral 8", s7, s8);

        // Mid-Level Checkpoint Sanctuary Terrace ("РОМБІЧНО!")
        PlatformRecord cp = CreateTrypillianTerrace(root, "Z2_CheckpointSanctuary", new Vector3(0.0f, 8.45f, 59.0f), 8.0f, 6.2f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 8 -> Checkpoint Sanctuary", s8, cp);

        BuildCheckpointShrine(root, new Vector3(0.0f, 8.45f, 59.0f), mats, meshes, checkpointAudio);
        CreatePysankaCompass(root, new Vector3(2.8f, 9.50f, 59.8f), mats, meshes, 4.1f);
        PlaceSunflowerGlade(root, new Vector3(-3.0f, 8.45f, 60.6f), 0.90f, mats, 0.8f);
        PlaceSunflowerGlade(root, new Vector3(3.0f, 8.45f, 57.6f), 0.85f, mats, 1.9f);
    }

    // -------------------------------------------------------------------------
    // ZONE 3: DNIPRO GLACIER CAVERN + SECRET WAVING SNAIL BRANCH
    // -------------------------------------------------------------------------
    private static void BuildZone3(
        Transform root,
        Transform secretRoot,
        AuroraMats mats,
        AuroraMeshes meshes,
        PhysicMaterial slippery,
        Font pixelFont,
        AudioSource secretAudio,
        List<string> log
    )
    {
        PlatformRecord cpRef = new PlatformRecord { name = "Z2_CheckpointSanctuary", center = new Vector3(0f, 8.45f, 59.0f), halfW = 4.0f, halfD = 3.1f, topY = 8.45f };

        CreateZoneTrigger(root, "Z3_ZoneTrigger", new Vector3(0f, 9.8f, 64.2f), new Vector3(6.2f, 3.2f, 2.5f),
            "Zone 3 · Dnipro Glacier Cavern", "DNIPRO GLACIER CAVERN", new Color(0.42f, 0.92f, 1.0f, 1f));

        // Overhead soaring crystal cavern rib arches (high above camera sightline)
        BuildGlacierCavernArch(root, new Vector3(0f, 8.45f, 70.0f), 11.5f, 12.2f, mats, meshes);
        BuildGlacierCavernArch(root, new Vector3(1.2f, 8.85f, 82.0f), 12.2f, 12.8f, mats, meshes);
        BuildGlacierCavernArch(root, new Vector3(0f, 9.65f, 95.4f), 9.6f, 11.2f, mats, meshes);

        // Ice Entry Ledge
        PlatformRecord g1 = CreateGlacierLedge(root, "Z3_IceEntry", new Vector3(0f, 8.6f, 66.2f), 5.2f, 4.6f, mats, meshes, slippery);
        ValidateJump(log, "Checkpoint -> Z3 Ice Entry", cpRef, g1);

        // Frost Split Isle (Fork between Main Path and Secret Snail Branch!)
        PlatformRecord g2 = CreateGlacierLedge(root, "Z3_FrostSplitIsle", new Vector3(2.4f, 8.9f, 71.8f), 5.6f, 4.6f, mats, meshes, slippery);
        PlaceCrystalCluster(root, new Vector3(4.5f, 8.9f, 72.8f), 0.9f, mats.crystalMagenta, meshes); // visual breadcrumb toward Secret Branch
        ValidateJump(log, "Z3 Ice Entry -> Frost Split", g1, g2);

        // Main Path narrow slick jump bridges
        PlatformRecord g3 = CreateGlacierLedge(root, "Z3_NarrowIceBridge_1", new Vector3(0.4f, 9.05f, 77.6f), 2.4f, 5.2f, mats, meshes, slippery);
        CreatePysankaCompass(root, new Vector3(0.4f, 10.10f, 77.6f), mats, meshes, 0.5f);
        ValidateJump(log, "Z3 Frost Split -> Ice Bridge 1", g2, g3);

        PlatformRecord g4 = CreateGlacierLedge(root, "Z3_IceDiamondIsle", new Vector3(-1.6f, 9.30f, 83.6f), 5.0f, 4.6f, mats, meshes, slippery);
        CreatePatrollingEnemy(
            root, "Z3_FrostBeetle", false,
            new[] { new Vector3(-3.2f, 9.30f, 82.8f), new Vector3(0.2f, 9.30f, 84.4f) },
            0.19f, mats
        );
        ValidateJump(log, "Z3 Ice Bridge 1 -> Ice Diamond", g3, g4);

        PlatformRecord g5 = CreateGlacierLedge(root, "Z3_NarrowIceBridge_2", new Vector3(1.2f, 9.55f, 89.4f), 2.4f, 5.0f, mats, meshes, slippery);
        CreatePysankaCompass(root, new Vector3(1.2f, 10.60f, 89.4f), mats, meshes, 1.8f);
        ValidateJump(log, "Z3 Ice Diamond -> Ice Bridge 2", g4, g5);

        PlatformRecord g6 = CreateGlacierLedge(root, "Z3_CavernExitPlaza", new Vector3(0.0f, 9.80f, 95.4f), 7.0f, 5.2f, mats, meshes, slippery);
        PlaceCrystalCluster(root, new Vector3(-2.9f, 9.80f, 96.9f), 1.35f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(2.9f, 9.80f, 96.9f), 1.35f, mats.crystalCyan, meshes);
        ValidateJump(log, "Z3 Ice Bridge 2 -> Cavern Exit", g5, g6);

        // --- SECRET BRANCH: Optional Elevated Glacier Path -> Waving Snail Easter Egg ---
        PlatformRecord sec1 = CreateGlacierLedge(secretRoot, "Z3_Secret_Step1", new Vector3(7.4f, 9.60f, 73.6f), 3.4f, 3.2f, mats, meshes, slippery);
        CreateBonusCrystalGem(secretRoot, new Vector3(7.4f, 10.65f, 73.6f), mats.crystalCyan, meshes, 0.2f);
        ValidateJump(log, "Z3 Frost Split -> Secret Step 1", g2, sec1);

        PlatformRecord sec2 = CreateGlacierLedge(secretRoot, "Z3_Secret_Step2", new Vector3(11.6f, 10.30f, 76.4f), 3.4f, 3.2f, mats, meshes, slippery);
        CreateBonusCrystalGem(secretRoot, new Vector3(11.6f, 11.35f, 76.4f), mats.crystalMagenta, meshes, 1.1f);
        ValidateJump(log, "Z3 Secret Step 1 -> Step 2", sec1, sec2);

        PlatformRecord sec3 = CreateGlacierLedge(secretRoot, "Z3_Secret_Step3_Span", new Vector3(14.0f, 10.95f, 81.2f), 2.8f, 3.8f, mats, meshes, slippery);
        CreateBonusCrystalGem(secretRoot, new Vector3(14.0f, 12.0f, 81.2f), mats.crystalGold, meshes, 2.0f);
        ValidateJump(log, "Z3 Secret Step 2 -> Step 3", sec2, sec3);

        PlatformRecord snailPeak = CreateGraniteIsland(secretRoot, "Z3_Secret_SnailSanctuaryPeak", new Vector3(14.4f, 11.55f, 87.2f), 6.4f, 5.8f, 3.2f, mats, meshes, true);
        PlaceSunflowerGlade(secretRoot, new Vector3(12.2f, 11.55f, 88.8f), 0.78f, mats, 0.6f);
        PlaceCrystalCluster(secretRoot, new Vector3(16.6f, 11.55f, 88.6f), 1.45f, mats.crystalMagenta, meshes);
        BuildWavingSnailEasterEgg(secretRoot, new Vector3(14.6f, 11.55f, 87.4f), mats, meshes, pixelFont, secretAudio);
        CreateBonusCrystalGem(secretRoot, new Vector3(12.8f, 12.60f, 86.2f), mats.crystalEmerald, meshes, 0.4f);
        CreateBonusCrystalGem(secretRoot, new Vector3(14.4f, 12.65f, 89.2f), mats.crystalCyan, meshes, 1.5f);
        CreateBonusCrystalGem(secretRoot, new Vector3(16.1f, 12.60f, 86.0f), mats.crystalGold, meshes, 2.6f);
        ValidateJump(log, "Z3 Secret Step 3 -> Snail Peak", sec3, snailPeak);

        // Return Shortcut back to Cavern Exit Plaza
        PlatformRecord ret1 = CreateGlacierLedge(secretRoot, "Z3_Secret_Return1", new Vector3(9.8f, 10.95f, 91.0f), 3.4f, 3.0f, mats, meshes, slippery);
        PlatformRecord ret2 = CreateGlacierLedge(secretRoot, "Z3_Secret_Return2", new Vector3(5.6f, 10.30f, 93.8f), 3.4f, 3.0f, mats, meshes, slippery);
        ValidateJump(log, "Z3 Snail Peak -> Return 1", snailPeak, ret1);
        ValidateJump(log, "Z3 Return 1 -> Return 2", ret1, ret2);
        ValidateJump(log, "Z3 Return 2 -> Cavern Exit", ret2, g6);
    }

    // -------------------------------------------------------------------------
    // ZONE 4: INUKSUK SKY CROSSING (Dynamic Loops + Layered Hazards)
    // -------------------------------------------------------------------------
    private static void BuildZone4(Transform root, AuroraMats mats, AuroraMeshes meshes, List<string> log)
    {
        PlatformRecord prevExit = new PlatformRecord { name = "Z3_CavernExitPlaza", center = new Vector3(0f, 9.80f, 95.4f), halfW = 3.5f, halfD = 2.6f, topY = 9.80f };

        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 11.2f, 101.0f), new Vector3(6.4f, 3.2f, 2.5f),
            "Zone 4 · Inuksuk Sky Crossing", "INUKSUK SKY CROSSING", new Color(0.76f, 0.62f, 1.0f, 1f));

        // Spire Plaza 1 with twin monumental Inuksuk sentinels
        PlatformRecord sp1 = CreateGraniteIsland(root, "Z4_InuksukSpirePlaza_1", new Vector3(0.0f, 10.0f, 102.6f), 5.6f, 4.8f, 4.5f, mats, meshes, false);
        BuildInuksukSpire(root, new Vector3(-5.8f, 8.8f, 103.0f), 1.35f, mats);
        BuildInuksukSpire(root, new Vector3(5.8f, 8.8f, 103.0f), 1.35f, mats);
        ValidateJump(log, "Z3 Exit -> Z4 Spire Plaza 1", prevExit, sp1);

        // Moving Platform Loop A (3-waypoint triangle patrol)
        PlatformRecord loopA = CreateMovingStonePlatform(
            root, "Z4_MovingLoopA_Triangle",
            new Vector3(-4.2f, 10.25f, 107.8f),
            new[]
            {
                new Vector3(-4.2f, 10.25f, 107.8f),
                new Vector3(4.2f, 10.55f, 107.8f),
                new Vector3(0.0f, 10.25f, 112.2f)
            },
            3.8f, 3.2f, 0.25f, mats
        );
        CreatePysankaCompass(root, new Vector3(0.0f, 11.45f, 109.4f), mats, meshes, 0.8f);
        ValidateJump(log, "Z4 Spire 1 -> Loop A (apex)", sp1, new PlatformRecord { name = loopA.name, center = new Vector3(0f, 10.4f, 107.8f), halfW = loopA.halfW, halfD = loopA.halfD, topY = 10.4f });

        // Central Gauntlet Spire Island 2 (Layered rotating beams + patrolling enemy!)
        PlatformRecord sp2 = CreateGraniteIsland(root, "Z4_InuksukGauntletIsle_2", new Vector3(0.0f, 10.8f, 117.4f), 7.2f, 6.4f, 5.2f, mats, meshes, false);
        BuildInuksukSpire(root, new Vector3(-8.2f, 9.2f, 117.4f), 1.6f, mats);
        BuildInuksukSpire(root, new Vector3(8.2f, 9.2f, 117.4f), 1.6f, mats);
        CreateRotatingSpikeGantry(root, "Z4_CentralRotatingBeams", new Vector3(0.0f, 10.8f, 117.4f), 2.95f, 0.26f, mats);
        CreatePatrollingEnemy(
            root, "Z4_FrostBeetle_Gauntlet", false,
            new[]
            {
                new Vector3(-2.6f, 10.8f, 119.6f),
                new Vector3(2.6f, 10.8f, 119.6f)
            },
            0.22f, mats
        );
        CreatePysankaCompass(root, new Vector3(-2.6f, 11.85f, 115.6f), mats, meshes, 1.5f);
        CreatePysankaCompass(root, new Vector3(2.6f, 11.85f, 115.6f), mats, meshes, 2.3f);
        ValidateJump(log, "Z4 Loop A (north) -> Spire 2",
            new PlatformRecord { name = loopA.name, center = new Vector3(0.0f, 10.25f, 112.2f), halfW = loopA.halfW, halfD = loopA.halfD, topY = 10.25f },
            sp2);

        // Twin Parallel Moving Loops B & C (Cross-Weave Rectangular Patrols!)
        CreateMovingStonePlatform(
            root, "Z4_MovingLoopB_West",
            new Vector3(-4.4f, 11.0f, 123.2f),
            new[]
            {
                new Vector3(-4.4f, 11.0f, 123.2f),
                new Vector3(-4.4f, 11.4f, 128.0f),
                new Vector3(0.0f, 11.4f, 128.0f),
                new Vector3(0.0f, 11.0f, 123.2f)
            },
            3.6f, 3.0f, 0.26f, mats
        );
        CreateMovingStonePlatform(
            root, "Z4_MovingLoopC_East",
            new Vector3(4.4f, 11.4f, 128.0f),
            new[]
            {
                new Vector3(4.4f, 11.4f, 128.0f),
                new Vector3(4.4f, 11.0f, 123.2f),
                new Vector3(0.0f, 11.0f, 123.2f),
                new Vector3(0.0f, 11.4f, 128.0f)
            },
            3.6f, 3.0f, 0.26f, mats
        );

        // Central floating Sun-Blade sweeping between Loop B and C
        CreateRotatingSpikeGantry(root, "Z4_MidAirSunBeam", new Vector3(0.0f, 11.2f, 125.6f), 2.5f, -0.28f, mats);
        CreatePysankaCompass(root, new Vector3(0.0f, 12.65f, 125.6f), mats, meshes, 3.1f);

        // Inuksuk Gate Terrace (Zone 4 Exit)
        PlatformRecord gate4 = CreateGraniteIsland(root, "Z4_InuksukGateTerrace", new Vector3(0.0f, 11.6f, 133.4f), 6.8f, 5.4f, 4.6f, mats, meshes, true);
        BuildInuksukSpire(root, new Vector3(-4.8f, 11.6f, 134.8f), 1.05f, mats);
        BuildInuksukSpire(root, new Vector3(4.8f, 11.6f, 134.8f), 1.05f, mats);
        CreatePatrollingEnemy(
            root, "Z4_SolarMask_Gate", true,
            new[] { new Vector3(-2.3f, 11.6f, 133.4f), new Vector3(2.3f, 11.6f, 133.4f) },
            0.22f, mats
        );
        ValidateJump(log, "Z4 Loops B/C (north) -> Gate Terrace",
            new PlatformRecord { name = "LoopBC_North", center = new Vector3(0.0f, 11.4f, 128.0f), halfW = 1.8f, halfD = 1.5f, topY = 11.4f },
            gate4);
    }

    // -------------------------------------------------------------------------
    // ZONE 5: AURORA SUMMIT & TRYZUB SHRINE (The Finale Gauntlet)
    // -------------------------------------------------------------------------
    private static void BuildZone5(Transform root, AuroraMats mats, AuroraMeshes meshes, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z4_InuksukGateTerrace", center = new Vector3(0f, 11.6f, 133.4f), halfW = 3.4f, halfD = 2.7f, topY = 11.6f };

        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 13.0f, 138.8f), new Vector3(5.6f, 3.2f, 2.5f),
            "Zone 5 · Aurora Summit", "AURORA SUMMIT", new Color(0.24f, 1.0f, 0.72f, 1f));

        // Summit Approach Stone 1
        PlatformRecord f1 = CreateTrypillianTerrace(root, "Z5_SummitStone_1", new Vector3(0.0f, 12.2f, 139.6f), 3.8f, 3.4f, mats, meshes);
        ValidateJump(log, "Z4 Gate -> Z5 Stone 1", prev, f1);

        // Sky-Stone 2 (West high perch)
        PlatformRecord f2 = CreateTrypillianTerrace(root, "Z5_SummitStone_2_West", new Vector3(-3.6f, 12.8f, 144.0f), 3.6f, 3.2f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-3.6f, 13.85f, 144.0f), mats, meshes, 0.4f);
        ValidateJump(log, "Z5 Stone 1 -> Stone 2", f1, f2);

        // Sky-Stone 3 (Moving swaying platform)
        PlatformRecord f3 = CreateMovingStonePlatform(
            root, "Z5_SummitMovingStone_3",
            new Vector3(-0.6f, 13.15f, 148.6f),
            new[] { new Vector3(-1.4f, 13.1f, 148.6f), new Vector3(2.8f, 13.5f, 148.6f) },
            3.6f, 3.0f, 0.28f, mats
        );
        ValidateJump(log, "Z5 Stone 2 -> Moving Stone 3", f2, f3);

        // Twin-Blade Sun Altar
        PlatformRecord altar = CreateTrypillianTerrace(root, "Z5_SunAltar", new Vector3(0.0f, 13.6f, 154.0f), 5.6f, 4.8f, mats, meshes);
        CreateRotatingSpikeGantry(root, "Z5_FinaleSunBlades", new Vector3(0.0f, 13.6f, 154.0f), 2.35f, 0.34f, mats);
        CreatePysankaCompass(root, new Vector3(-2.1f, 14.65f, 154.0f), mats, meshes, 1.4f);
        CreatePysankaCompass(root, new Vector3(2.1f, 14.65f, 154.0f), mats, meshes, 2.2f);
        ValidateJump(log, "Z5 Moving Stone 3 -> Sun Altar",
            new PlatformRecord { name = f3.name, center = new Vector3(0.0f, 13.3f, 148.6f), halfW = f3.halfW, halfD = f3.halfD, topY = 13.3f },
            altar);

        // Heroic Leap Stone 4 with elite Solar Mask enemy stomp
        PlatformRecord f4 = CreateTrypillianTerrace(root, "Z5_HeroicLeapStone_4", new Vector3(0.0f, 14.0f, 159.4f), 4.6f, 3.6f, mats, meshes);
        CreatePatrollingEnemy(
            root, "Z5_SolarMask_Elite", true,
            new[] { new Vector3(-1.6f, 14.0f, 159.4f), new Vector3(1.6f, 14.0f, 159.4f) },
            0.25f, mats
        );
        ValidateJump(log, "Z5 Sun Altar -> Leap Stone 4", altar, f4);

        // Grand Finale Terrace: Tryzub Shrine Sanctuary!
        PlatformRecord shrine = CreateGraniteIsland(root, "Z5_TryzubShrineTerrace", new Vector3(0.0f, 14.2f, 167.2f), 11.2f, 9.8f, 6.0f, mats, meshes, true);
        ValidateJump(log, "Z5 Leap Stone 4 -> Tryzub Shrine", f4, shrine);

        BuildTryzubHeroShrine(root, new Vector3(0.0f, 14.2f, 168.8f), mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(-4.0f, 14.2f, 165.0f), 1.05f, mats, 0.3f);
        PlaceSunflowerGlade(root, new Vector3(4.0f, 14.2f, 165.0f), 1.05f, mats, 1.4f);
        PlaceCrystalCluster(root, new Vector3(-4.6f, 14.2f, 169.8f), 1.8f, mats.crystalEmerald, meshes);
        PlaceCrystalCluster(root, new Vector3(4.6f, 14.2f, 169.8f), 1.8f, mats.crystalCyan, meshes);
    }

    // -------------------------------------------------------------------------
    // ARCHITECTURE & PROPS BUILDERS
    // -------------------------------------------------------------------------
    private static PlatformRecord CreateGraniteIsland(Transform parent, string name, Vector3 center, float width, float depth, float cragHeight, AuroraMats mats, AuroraMeshes meshes, bool mossy)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.52f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        // Top deck cap (grassy meadow or crisp granite slab)
        CreateMeshChild(root.transform, "DeckTop", PrimitiveType.Cube,
            new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.28f, depth),
            mossy ? mats.meadowGrass : mats.graniteTop);

        // Beveled granite stone trim rim below deck
        CreateMeshChild(root.transform, "StoneRim", PrimitiveType.Cube,
            new Vector3(0f, -0.44f, 0f), new Vector3(width * 1.04f, 0.34f, depth * 1.04f),
            mats.graniteRock);

        // Tapered rocky underside crag mesh
        GameObject crag = CreateCustomMeshChild(root.transform, "RockyCrag", meshes.cragIsland,
            new Vector3(0f, -0.56f, 0f), new Vector3(width * 0.54f, cragHeight, depth * 0.54f),
            mats.graniteRock);
        crag.transform.localRotation = Quaternion.Euler(0f, (name.GetHashCode() & 7) * 45f, 0f);

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateTrypillianTerrace(Transform parent, string name, Vector3 center, float width, float depth, AuroraMats mats, AuroraMeshes meshes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.52f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        CreateMeshChild(root.transform, "IvoryDeck", PrimitiveType.Cube,
            new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.28f, depth), mats.trypillianIvory);

        CreateMeshChild(root.transform, "TerracottaBand", PrimitiveType.Cube,
            new Vector3(0f, -0.42f, 0f), new Vector3(width * 1.05f, 0.30f, depth * 1.05f), mats.trypillianClay);

        // Carved golden diamond inlays on deck edge
        GameObject diamond = CreateMeshChild(root.transform, "GoldRombInlay", PrimitiveType.Cube,
            new Vector3(0f, -0.02f, 0f), new Vector3(Mathf.Min(width, depth) * 0.42f, 0.06f, Mathf.Min(width, depth) * 0.42f), mats.sunGold);
        diamond.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Hanging carved stone underside
        CreateCustomMeshChild(root.transform, "StoneUnderCrag", meshes.cragIsland,
            new Vector3(0f, -0.55f, 0f), new Vector3(width * 0.48f, 1.85f, depth * 0.48f), mats.trypillianDark);

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateGlacierLedge(Transform parent, string name, Vector3 center, float width, float depth, AuroraMats mats, AuroraMeshes meshes, PhysicMaterial slippery)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.55f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);
        if (slippery != null) col.material = slippery;

        // Slick glacier ice glide trigger slightly above walkable deck
        GameObject glideObj = new GameObject("IceGlideZone");
        glideObj.transform.SetParent(root.transform, false);
        BoxCollider trig = glideObj.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.size = new Vector3(width * 0.96f, 0.9f, depth * 0.96f);
        trig.center = new Vector3(0f, 0.35f, 0f);
        glideObj.AddComponent<Level03IceGlide>();

        // Frosted white snow top crust
        CreateMeshChild(root.transform, "FrostTop", PrimitiveType.Cube,
            new Vector3(0f, -0.09f, 0f), new Vector3(width, 0.18f, depth), mats.snowCap);

        // Translucent-styled cyan ice body
        CreateMeshChild(root.transform, "IceCore", PrimitiveType.Cube,
            new Vector3(0f, -0.38f, 0f), new Vector3(width * 1.03f, 0.44f, depth * 1.03f), mats.glacierIce);

        // Deep sapphire underside facet + hanging icicles
        CreateCustomMeshChild(root.transform, "IceCrag", meshes.cragIsland,
            new Vector3(0f, -0.58f, 0f), new Vector3(width * 0.48f, 2.2f, depth * 0.48f), mats.glacierDeep);

        CreateCustomMeshChild(root.transform, "Icicles", meshes.icicleCluster,
            new Vector3(0f, -0.60f, 0f), new Vector3(width * 0.36f, 1.35f, depth * 0.36f), mats.glacierIce);

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateMovingLogPlatform(Transform parent, string name, Vector3 startPos, Vector3[] waypoints, float width, float depth, float speed, AuroraMats mats)
    {
        movingPlatformCount++;
        GameObject wrapper = new GameObject(name + "_Rig");
        wrapper.transform.SetParent(parent);

        GameObject[] wpObjs = CreateWaypoints(wrapper.transform, waypoints);

        // Moving root keeps scale (1,1,1) so StickyPlatform parenting NEVER skews Dim!
        GameObject mover = new GameObject(name);
        mover.transform.SetParent(wrapper.transform);
        mover.transform.position = startPos;
        mover.transform.localScale = Vector3.one;
        mover.layer = GroundLayer;

        BoxCollider col = mover.AddComponent<BoxCollider>();
        col.size = new Vector3(width, 0.56f, depth);
        col.center = new Vector3(0f, -0.28f, 0f);

        mover.AddComponent<StickyPlatform>();
        WaypointFollower wf = mover.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed);

        // Beaver-dam bundled rounded timber logs
        int logCount = 4;
        float logDia = depth / logCount;
        for (int i = 0; i < logCount; i++)
        {
            float zOff = -depth * 0.5f + logDia * (i + 0.5f);
            GameObject log = CreateMeshChild(mover.transform, $"TimberLog_{i}", PrimitiveType.Cylinder,
                new Vector3(0f, -0.28f, zOff), new Vector3(logDia * 0.96f, width * 0.5f, logDia * 0.96f), mats.beaverLog);
            log.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Cut end grains
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject cap = CreateMeshChild(mover.transform, $"LogEnd_{i}_{side}", PrimitiveType.Cylinder,
                    new Vector3(side * (width * 0.5f + 0.01f), -0.28f, zOff),
                    new Vector3(logDia * 0.78f, 0.03f, logDia * 0.78f), mats.logEndGrain);
                cap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        // Flax lashing cross-ropes
        for (int rx = -1; rx <= 1; rx += 2)
        {
            CreateMeshChild(mover.transform, $"Rope_{rx}", PrimitiveType.Cube,
                new Vector3(rx * width * 0.30f, -0.26f, 0f), new Vector3(0.22f, 0.62f, depth + 0.08f), mats.ropeBind);
        }

        return new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
    }

    private static PlatformRecord CreateMovingStonePlatform(Transform parent, string name, Vector3 startPos, Vector3[] waypoints, float width, float depth, float speed, AuroraMats mats)
    {
        movingPlatformCount++;
        GameObject wrapper = new GameObject(name + "_Rig");
        wrapper.transform.SetParent(parent);

        GameObject[] wpObjs = CreateWaypoints(wrapper.transform, waypoints);

        GameObject mover = new GameObject(name);
        mover.transform.SetParent(wrapper.transform);
        mover.transform.position = startPos;
        mover.transform.localScale = Vector3.one;
        mover.layer = GroundLayer;

        BoxCollider col = mover.AddComponent<BoxCollider>();
        col.size = new Vector3(width, 0.52f, depth);
        col.center = new Vector3(0f, -0.26f, 0f);

        mover.AddComponent<StickyPlatform>();
        WaypointFollower wf = mover.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed);

        CreateMeshChild(mover.transform, "SlabTop", PrimitiveType.Cube,
            new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.28f, depth), mats.trypillianIvory);
        CreateMeshChild(mover.transform, "SlabRim", PrimitiveType.Cube,
            new Vector3(0f, -0.40f, 0f), new Vector3(width * 1.05f, 0.28f, depth * 1.05f), mats.inuksukSlate);
        CreateMeshChild(mover.transform, "GlowTrim", PrimitiveType.Cube,
            new Vector3(0f, -0.56f, 0f), new Vector3(width * 0.72f, 0.14f, depth * 0.72f), mats.crystalCyan);

        return new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
    }

    private static void BuildTrypillianSolarCore(Transform parent, Vector3 towerCenter, AuroraMats mats, AuroraMeshes meshes)
    {
        GameObject core = new GameObject("Trypillian_SolarCoreSpire");
        core.transform.SetParent(parent);
        core.transform.position = towerCenter;

        // Slender fluted core rising cleanly from deep below up to an elevated sun orb
        CreateCustomMeshChild(core.transform, "CoreShaft", meshes.flutedPillar,
            new Vector3(0f, 4.0f, 0f), new Vector3(1.15f, 13.0f, 1.15f), mats.trypillianIvory);

        // Decorative terracotta & gold diamond bands along the column
        for (int i = 0; i < 6; i++)
        {
            float y = -0.5f + i * 1.95f;
            CreateMeshChild(core.transform, $"Band_{i}", PrimitiveType.Cylinder,
                new Vector3(0f, y, 0f), new Vector3(2.45f, 0.22f, 2.45f),
                i % 2 == 0 ? mats.trypillianClay : mats.trypillianDark);

            // Rotating halo rings around tower
            if (i == 2 || i == 4)
            {
                GameObject halo = CreateCustomMeshChild(core.transform, $"SolarHalo_{i}", meshes.torusRing,
                    new Vector3(0f, y + 0.6f, 0f), new Vector3(2.3f + i * 0.2f, 2.3f + i * 0.2f, 2.3f + i * 0.2f), mats.sunGold);
                halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                AddAmbientSpin(halo, new Vector3(0f, 0f, i == 2 ? 22f : -18f), 0f);
            }
        }

        // Radiant crowning Sun Crystal Orb
        GameObject sunOrb = CreateCustomMeshChild(core.transform, "ApexSunCrystal", meshes.crystalOcta,
            new Vector3(0f, 11.9f, 0f), new Vector3(1.7f, 2.3f, 1.7f), mats.crystalGold);
        AddAmbientSpin(sunOrb, new Vector3(0f, 36f, 0f), 0.35f);

        GameObject sunRing = CreateCustomMeshChild(core.transform, "ApexSunRing", meshes.torusRing,
            new Vector3(0f, 11.9f, 0f), new Vector3(2.8f, 2.8f, 2.8f), mats.sunGold);
        AddAmbientSpin(sunRing, new Vector3(18f, 30f, 0f), 0f);
    }

    private static void BuildCheckpointShrine(Transform parent, Vector3 baseCenter, AuroraMats mats, AuroraMeshes meshes, AudioSource sfx)
    {
        GameObject shrine = new GameObject("Checkpoint_Shrine_Rombichno");
        shrine.transform.SetParent(parent);
        shrine.transform.position = baseCenter;

        // Twin carved Trypillian pillars flanking the diamond checkpoint pad
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(shrine.transform, $"Pillar_{side}", meshes.flutedPillar,
                new Vector3(side * 2.85f, 1.95f, 0.2f), new Vector3(0.55f, 3.9f, 0.55f), mats.trypillianIvory);
            CreateMeshChild(shrine.transform, $"PillarCap_{side}", PrimitiveType.Cube,
                new Vector3(side * 2.85f, 3.95f, 0.2f), new Vector3(1.1f, 0.3f, 1.1f), mats.trypillianClay);
        }

        // Overhead lintel arch
        CreateMeshChild(shrine.transform, "Lintel", PrimitiveType.Cube,
            new Vector3(0f, 4.2f, 0.2f), new Vector3(6.8f, 0.45f, 0.9f), mats.trypillianClay);

        // Glowing beacon diamonds that ignite from cool slate-teal to radiant gold!
        GameObject leftFlame = CreateCustomMeshChild(shrine.transform, "BeaconFlame_L", meshes.crystalOcta,
            new Vector3(-2.85f, 4.65f, 0.2f), new Vector3(0.55f, 0.85f, 0.55f), mats.checkpointDormant);
        GameObject rightFlame = CreateCustomMeshChild(shrine.transform, "BeaconFlame_R", meshes.crystalOcta,
            new Vector3(2.85f, 4.65f, 0.2f), new Vector3(0.55f, 0.85f, 0.55f), mats.checkpointDormant);
        GameObject centerRomb = CreateCustomMeshChild(shrine.transform, "CenterRombBeacon", meshes.crystalOcta,
            new Vector3(0f, 5.2f, 0.2f), new Vector3(0.85f, 1.15f, 0.85f), mats.checkpointDormant);
        AddAmbientSpin(centerRomb, new Vector3(0f, 48f, 0f), 0.18f);

        // Golden ground rhombus pad
        GameObject pad = CreateMeshChild(shrine.transform, "RombPad", PrimitiveType.Cube,
            new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 2.4f), mats.sunGold);
        pad.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Spawn point slightly forward of center
        GameObject spawnPt = new GameObject("CheckpointSpawnPoint");
        spawnPt.transform.SetParent(shrine.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 0.85f, 0f);

        // World-space floating label (shown upon trigger!)
        GameObject worldLabel = CreateWorldPopupText(shrine.transform, "РОМБІЧНО!", new Vector3(0f, 3.3f, 0.2f), new Color(1.0f, 0.88f, 0.20f, 1f), 0.22f);
        worldLabel.SetActive(false);

        // Trigger volume activating checkpoint + "РОМБІЧНО!" floating text popup
        GameObject trigObj = new GameObject("CheckpointTrigger");
        trigObj.transform.SetParent(shrine.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.6f, 3.4f, 4.2f);
        col.center = new Vector3(0f, 1.7f, 0f);

        Level03TriggerEvent evt = trigObj.AddComponent<Level03TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "РОМБІЧНО!";
        so.FindProperty("popupColor").colorValue = new Color(1.0f, 0.86f, 0.20f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = spawnPt.transform;
        so.FindProperty("activatedColor").colorValue = new Color(1.0f, 0.88f, 0.20f, 1f);
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = worldLabel;
        SerializedProperty arr = so.FindProperty("activateGlowRenderers");
        arr.arraySize = 3;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = leftFlame.GetComponent<Renderer>();
        arr.GetArrayElementAtIndex(1).objectReferenceValue = rightFlame.GetComponent<Renderer>();
        arr.GetArrayElementAtIndex(2).objectReferenceValue = centerRomb.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildWavingSnailEasterEgg(Transform parent, Vector3 basePos, AuroraMats mats, AuroraMeshes meshes, Font pixelFont, AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("EasterEgg_WavingSnail");
        snailRoot.transform.SetParent(parent);
        snailRoot.transform.position = basePos;
        snailRoot.transform.localRotation = Quaternion.Euler(0f, -135f, 0f); // faces arriving player!

        // Cozy moss pedestal stone
        CreateMeshChild(snailRoot.transform, "SnailPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(1.65f, 0.14f, 1.65f), mats.graniteRock);

        // Snail body (soft sage-cream)
        GameObject bodyRig = new GameObject("SnailBodyRig");
        bodyRig.transform.SetParent(snailRoot.transform, false);
        bodyRig.transform.localPosition = new Vector3(0f, 0.30f, 0f);
        AddAmbientBobAndSway(bodyRig, 0.04f, 2.1f, new Vector3(0f, 4f, 0f), 1.4f, 0f);

        CreateMeshChild(bodyRig.transform, "BodyFoot", PrimitiveType.Capsule,
            new Vector3(0f, 0.08f, -0.05f), new Vector3(0.46f, 0.56f, 0.42f), mats.snailBody).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Cute upright neck/head
        CreateMeshChild(bodyRig.transform, "Head", PrimitiveType.Sphere,
            new Vector3(0f, 0.38f, 0.40f), new Vector3(0.46f, 0.44f, 0.44f), mats.snailBody);

        // Spiraled Trypillian terracotta-and-gold shell
        GameObject shell = CreateMeshChild(bodyRig.transform, "ShellOuter", PrimitiveType.Sphere,
            new Vector3(0f, 0.50f, -0.18f), new Vector3(0.78f, 0.78f, 0.52f), mats.snailShell);
        shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject spiralRing = CreateCustomMeshChild(bodyRig.transform, "ShellSpiralTrim", meshes.torusRing,
            new Vector3(0.24f, 0.50f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold);
        spiralRing.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        GameObject spiralRing2 = CreateCustomMeshChild(bodyRig.transform, "ShellSpiralTrimL", meshes.torusRing,
            new Vector3(-0.24f, 0.50f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold);
        spiralRing2.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        // Cute eyes on stalks + bright glint
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(bodyRig.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 0.14f, 0.65f, 0.46f), new Vector3(0.06f, 0.16f, 0.06f), mats.snailBody);
            CreateMeshChild(bodyRig.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f, 0.80f, 0.48f), new Vector3(0.14f, 0.14f, 0.14f), mats.eyeDark);
            CreateMeshChild(bodyRig.transform, $"EyeGlint_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f + 0.03f, 0.83f, 0.54f), new Vector3(0.045f, 0.045f, 0.045f), mats.eyeGlow);
        }

        // Animated WAVING hand / leaf-arm!
        GameObject waveArmPivot = new GameObject("WavingArmPivot");
        waveArmPivot.transform.SetParent(bodyRig.transform, false);
        waveArmPivot.transform.localPosition = new Vector3(0.24f, 0.38f, 0.36f);
        CreateMeshChild(waveArmPivot.transform, "Arm", PrimitiveType.Capsule,
            new Vector3(0.12f, 0.14f, 0.04f), new Vector3(0.10f, 0.22f, 0.10f), mats.snailBody).transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        CreateMeshChild(waveArmPivot.transform, "TinyHand", PrimitiveType.Sphere,
            new Vector3(0.24f, 0.29f, 0.06f), new Vector3(0.16f, 0.16f, 0.14f), mats.sunflowerPetal);
        AddAmbientBobAndSway(waveArmPivot, 0f, 1f, new Vector3(0f, 0f, 32f), 5.6f, 0.2f);

        // Mini stack of BACON PANCAKES beside the snail!
        GameObject plate = new GameObject("BaconPancakesStack");
        plate.transform.SetParent(snailRoot.transform, false);
        plate.transform.localPosition = new Vector3(-0.78f, 0.28f, 0.35f);
        CreateMeshChild(plate.transform, "Plate", PrimitiveType.Cylinder,
            new Vector3(0f, 0f, 0f), new Vector3(0.75f, 0.04f, 0.75f), mats.trypillianIvory);
        for (int p = 0; p < 3; p++)
        {
            CreateMeshChild(plate.transform, $"Pancake_{p}", PrimitiveType.Cylinder,
                new Vector3(0f, 0.08f + p * 0.085f, 0f), new Vector3(0.56f, 0.04f, 0.56f), mats.pancakeGolden);
        }
        CreateMeshChild(plate.transform, "MapleSyrup", PrimitiveType.Sphere,
            new Vector3(0f, 0.31f, 0f), new Vector3(0.38f, 0.08f, 0.38f), mats.syrupAmber);
        GameObject bacon1 = CreateMeshChild(plate.transform, "BaconStrip_1", PrimitiveType.Cube,
            new Vector3(-0.08f, 0.35f, 0.06f), new Vector3(0.42f, 0.04f, 0.14f), mats.baconCrisp);
        bacon1.transform.localRotation = Quaternion.Euler(8f, 22f, 0f);
        GameObject bacon2 = CreateMeshChild(plate.transform, "BaconStrip_2", PrimitiveType.Cube,
            new Vector3(0.08f, 0.36f, -0.06f), new Vector3(0.40f, 0.04f, 0.13f), mats.baconCrisp);
        bacon2.transform.localRotation = Quaternion.Euler(-5f, -34f, 0f);

        // World-space retro popup label
        GameObject worldLabel = CreateWorldPopupText(snailRoot.transform, "BACON PANCAKES!", new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.78f, 0.22f, 1f), 0.19f);
        worldLabel.SetActive(false);

        // Secret trigger volume
        GameObject trig = new GameObject("SecretSnailTrigger");
        trig.transform.SetParent(parent, false);
        trig.transform.position = basePos + new Vector3(0f, 1.5f, 0f);
        BoxCollider col = trig.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.6f, 3.0f, 5.2f);

        Level03TriggerEvent evt = trig.AddComponent<Level03TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "BACON PANCAKES!";
        so.FindProperty("popupColor").colorValue = new Color(1.0f, 0.78f, 0.24f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.4f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = worldLabel;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildTryzubHeroShrine(Transform parent, Vector3 baseCenter, AuroraMats mats, AuroraMeshes meshes)
    {
        GameObject shrine = new GameObject("Tryzub_HeroShrine");
        shrine.transform.SetParent(parent);
        shrine.transform.position = baseCenter;

        // Raised circular marble & gold dais (step height ~0.26m — easy walk up)
        GameObject dais = CreateMeshChild(shrine.transform, "ShrineDais", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0.3f), new Vector3(5.4f, 0.14f, 5.4f), mats.shrineMarble);
        dais.layer = GroundLayer;
        dais.AddComponent<BoxCollider>().size = new Vector3(1f, 2f, 1f); // flat step collider override
        CreateMeshChild(shrine.transform, "ShrineGoldRim", PrimitiveType.Cylinder,
            new Vector3(0f, 0.08f, 0.3f), new Vector3(5.8f, 0.08f, 5.8f), mats.sunGold);

        // 4 monumental Trypillian shrine pillars around back/sides (open front sightline!)
        Vector3[] pillarOffsets =
        {
            new Vector3(-3.8f, 0f, -1.2f),
            new Vector3(3.8f, 0f, -1.2f),
            new Vector3(-3.6f, 0f, 2.2f),
            new Vector3(3.6f, 0f, 2.2f)
        };
        for (int i = 0; i < pillarOffsets.Length; i++)
        {
            Vector3 p = pillarOffsets[i];
            CreateCustomMeshChild(shrine.transform, $"ShrinePillar_{i}", meshes.flutedPillar,
                p + Vector3.up * 2.5f, new Vector3(0.68f, 5.0f, 0.68f), mats.trypillianIvory);
            CreateMeshChild(shrine.transform, $"ShrineBase_{i}", PrimitiveType.Cube,
                p + Vector3.up * 0.3f, new Vector3(1.25f, 0.6f, 1.25f), mats.trypillianClay);
            GameObject brazier = CreateCustomMeshChild(shrine.transform, $"BrazierFlame_{i}", meshes.crystalOcta,
                p + Vector3.up * 5.65f, new Vector3(0.75f, 1.2f, 0.75f), mats.crystalGold);
            AddAmbientSpin(brazier, new Vector3(0f, 55f, 0f), 0.16f);
        }

        // Giant glowing golden Sun-Ring Halo behind the flag
        GameObject halo = CreateCustomMeshChild(shrine.transform, "ShrineSunHalo", meshes.torusRing,
            new Vector3(0f, 4.35f, 1.85f), new Vector3(4.2f, 4.2f, 4.2f), mats.sunGold);
        AddAmbientSpin(halo, new Vector3(0f, 0f, 14f), 0f);

        // Tall sculpted hero flagpole
        CreateMeshChild(shrine.transform, "FlagPole", PrimitiveType.Cylinder,
            new Vector3(0f, 3.65f, 0.9f), new Vector3(0.24f, 3.65f, 0.24f), mats.sunGold);

        // Sculpted 3D Tryzub (Ukrainian Trident) crowning the flagpole!
        GameObject tryzubTop = CreateCustomMeshChild(shrine.transform, "Tryzub_Crest_Finial", meshes.tryzub,
            new Vector3(0f, 7.65f, 0.9f), new Vector3(1.15f, 1.15f, 1.15f), mats.ukraineGold);
        AddAmbientBobAndSway(tryzubTop, 0.08f, 1.6f, new Vector3(0f, 14f, 0f), 1.1f, 0f);

        // Fluttering Ukrainian Azure & Gold Hero Flag!
        GameObject flagPivot = new GameObject("HeroFlagPivot");
        flagPivot.transform.SetParent(shrine.transform, false);
        flagPivot.transform.localPosition = new Vector3(0.12f, 5.55f, 0.9f);
        AddAmbientBobAndSway(flagPivot, 0f, 1f, new Vector3(0f, 10f, 0f), 2.4f, 0f);

        CreateCustomMeshChild(flagPivot.transform, "Flag_TopAzure", meshes.flagWave,
            new Vector3(1.75f, 0.56f, 0f), new Vector3(3.5f, 1.12f, 1f), mats.flagAzure);
        CreateCustomMeshChild(flagPivot.transform, "Flag_BottomGold", meshes.flagWave,
            new Vector3(1.75f, -0.56f, 0f), new Vector3(3.5f, 1.12f, 1f), mats.flagGold);

        // Finish Trigger using existing Finish.cs (loads buildIndex + 1 -> EndScreen!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(shrine.transform, false);
        finish.transform.localPosition = new Vector3(0f, 1.85f, 0.5f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(4.8f, 3.6f, 2.8f);
        finish.AddComponent<Finish>();

        // Glowing golden Finish portal threshold marker
        GameObject beam = CreateCustomMeshChild(finish.transform, "FinishPortalRing", meshes.torusRing,
            new Vector3(0f, -0.45f, 0f), new Vector3(1.85f, 1.85f, 1.85f), mats.crystalGold);
        beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddAmbientSpin(beam, new Vector3(0f, 0f, 40f), 0.12f);
    }

    private static void BuildInuksukSpire(Transform parent, Vector3 basePos, float scale, AuroraMats mats)
    {
        GameObject spire = new GameObject("Inuksuk_Spire");
        spire.transform.SetParent(parent);
        spire.transform.position = basePos;
        spire.transform.localScale = Vector3.one * scale;

        // Craggy rock base beneath legs
        CreateMeshChild(spire.transform, "BaseStone", PrimitiveType.Cube,
            new Vector3(0f, -0.8f, 0f), new Vector3(3.2f, 1.6f, 2.0f), mats.graniteRock);
        // Legs
        CreateMeshChild(spire.transform, "Leg_L", PrimitiveType.Cube,
            new Vector3(-0.62f, 0.9f, 0f), new Vector3(0.75f, 1.8f, 0.95f), mats.inuksukSlate);
        CreateMeshChild(spire.transform, "Leg_R", PrimitiveType.Cube,
            new Vector3(0.62f, 0.9f, 0f), new Vector3(0.75f, 1.8f, 0.95f), mats.inuksukSlate);
        // Wide cross-stone torso
        CreateMeshChild(spire.transform, "Torso", PrimitiveType.Cube,
            new Vector3(0f, 2.25f, 0f), new Vector3(2.45f, 0.85f, 1.05f), mats.graniteTop);
        // Outstretched arms stone
        CreateMeshChild(spire.transform, "Arms", PrimitiveType.Cube,
            new Vector3(0f, 3.05f, 0f), new Vector3(3.85f, 0.56f, 0.82f), mats.inuksukSlate);
        // Snow dusting on arms
        CreateMeshChild(spire.transform, "ArmsSnow", PrimitiveType.Cube,
            new Vector3(0f, 3.38f, 0f), new Vector3(3.75f, 0.14f, 0.78f), mats.snowCap);
        // Head cairn
        CreateMeshChild(spire.transform, "Head", PrimitiveType.Cube,
            new Vector3(0f, 3.85f, 0f), new Vector3(1.15f, 0.95f, 0.92f), mats.graniteTop);
        CreateMeshChild(spire.transform, "HeadSnow", PrimitiveType.Cube,
            new Vector3(0f, 4.38f, 0f), new Vector3(1.08f, 0.15f, 0.88f), mats.snowCap);
    }

    private static void BuildGlacierCavernArch(Transform parent, Vector3 baseCenter, float span, float height, AuroraMats mats, AuroraMeshes meshes)
    {
        GameObject arch = new GameObject("GlacierCavernArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        int segments = 9;
        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)(segments - 1);
            float angle = Mathf.Lerp(0f, Mathf.PI, t);
            Vector3 p = new Vector3(Mathf.Cos(angle) * span * 0.5f, Mathf.Sin(angle) * height - 1.5f, 0f);
            GameObject rib = CreateCustomMeshChild(arch.transform, $"Rib_{i}", meshes.crystalOcta,
                p, new Vector3(1.65f, 3.2f, 1.85f), i % 2 == 0 ? mats.glacierIce : mats.glacierDeep);
            float rotZ = Mathf.Rad2Deg * angle - 90f;
            rib.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        }
    }

    private static void PlaceTrypillianGateArch(Transform parent, Vector3 baseCenter, float width, float height, AuroraMats mats, AuroraMeshes meshes)
    {
        GameObject arch = new GameObject("Trypillian_GateArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(arch.transform, $"Pillar_{side}", meshes.flutedPillar,
                new Vector3(side * width * 0.5f, height * 0.5f, 0f), new Vector3(0.62f, height, 0.62f), mats.trypillianIvory);
            CreateMeshChild(arch.transform, $"Cap_{side}", PrimitiveType.Cube,
                new Vector3(side * width * 0.5f, height + 0.15f, 0f), new Vector3(1.2f, 0.3f, 1.2f), mats.trypillianClay);
        }
        CreateMeshChild(arch.transform, "ArchBeam", PrimitiveType.Cube,
            new Vector3(0f, height + 0.45f, 0f), new Vector3(width + 1.8f, 0.52f, 1.0f), mats.trypillianClay);
        CreateCustomMeshChild(arch.transform, "SunEmblem", meshes.torusRing,
            new Vector3(0f, height + 1.55f, 0f), new Vector3(1.25f, 1.25f, 1.25f), mats.sunGold);
    }

    private static void PlaceSunflowerGlade(Transform parent, Vector3 basePos, float scale, AuroraMats mats, float phase)
    {
        GameObject glade = new GameObject("SunflowerGlade");
        glade.transform.SetParent(parent);
        glade.transform.position = basePos;
        glade.transform.localScale = Vector3.one * scale;

        Vector3[] offsets = { Vector3.zero, new Vector3(0.55f, 0f, -0.35f), new Vector3(-0.48f, 0f, 0.42f) };
        float[] heights = { 1.35f, 1.02f, 0.88f };

        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject flower = new GameObject($"Sunflower_{i}");
            flower.transform.SetParent(glade.transform, false);
            flower.transform.localPosition = offsets[i];
            AddAmbientBobAndSway(flower, 0f, 1f, new Vector3(4.5f, 0f, 5.5f), 1.4f + i * 0.25f, phase + i * 0.9f);

            float h = heights[i];
            CreateMeshChild(flower.transform, "Stem", PrimitiveType.Cylinder,
                new Vector3(0f, h * 0.5f, 0f), new Vector3(0.11f, h * 0.5f, 0.11f), mats.sunflowerStem);

            // Broad leaves
            GameObject leaf = CreateMeshChild(flower.transform, "Leaf", PrimitiveType.Sphere,
                new Vector3(0.18f, h * 0.42f, 0f), new Vector3(0.32f, 0.08f, 0.18f), mats.sunflowerStem);
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);

            GameObject head = new GameObject("Head");
            head.transform.SetParent(flower.transform, false);
            head.transform.localPosition = new Vector3(0f, h, 0f);
            head.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);

            CreateMeshChild(head.transform, "SeedDisc", PrimitiveType.Cylinder,
                Vector3.zero, new Vector3(0.42f, 0.06f, 0.42f), mats.sunflowerCenter).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            int petals = 8;
            for (int p = 0; p < petals; p++)
            {
                float a = p * (Mathf.PI * 2f / petals);
                GameObject petal = CreateMeshChild(head.transform, $"Petal_{p}", PrimitiveType.Sphere,
                    new Vector3(Mathf.Cos(a) * 0.29f, Mathf.Sin(a) * 0.29f, -0.02f), new Vector3(0.24f, 0.14f, 0.06f), mats.sunflowerPetal);
                petal.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            }
        }
    }

    private static void PlaceCrystalCluster(Transform parent, Vector3 pos, float scale, Material mat, AuroraMeshes meshes)
    {
        GameObject cluster = new GameObject("CrystalCluster");
        cluster.transform.SetParent(parent);
        cluster.transform.position = pos;
        cluster.transform.localScale = Vector3.one * scale;

        GameObject main = CreateCustomMeshChild(cluster.transform, "ShardMain", meshes.crystalOcta,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.42f, 0.82f, 0.42f), mat);
        main.transform.localRotation = Quaternion.Euler(8f, 20f, -6f);

        GameObject s1 = CreateCustomMeshChild(cluster.transform, "ShardSide1", meshes.crystalOcta,
            new Vector3(0.28f, 0.34f, 0.12f), new Vector3(0.26f, 0.52f, 0.26f), mat);
        s1.transform.localRotation = Quaternion.Euler(-14f, 45f, 24f);

        GameObject s2 = CreateCustomMeshChild(cluster.transform, "ShardSide2", meshes.crystalOcta,
            new Vector3(-0.24f, 0.28f, -0.14f), new Vector3(0.22f, 0.44f, 0.22f), mat);
        s2.transform.localRotation = Quaternion.Euler(18f, -30f, -28f);
    }

    private static void PlaceTrailSignpost(Transform parent, Vector3 basePos, AuroraMats mats)
    {
        GameObject post = new GameObject("TrailSignpost");
        post.transform.SetParent(parent);
        post.transform.position = basePos;
        CreateMeshChild(post.transform, "Post", PrimitiveType.Cylinder,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.14f, 0.72f, 0.14f), mats.beaverLog);
        GameObject arrow = CreateMeshChild(post.transform, "Pointer", PrimitiveType.Cube,
            new Vector3(0f, 1.25f, 0.16f), new Vector3(0.22f, 0.34f, 0.92f), mats.sunGold);
        arrow.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
    }

    private static void CreateStaticBeaverBridgeDecor(Transform parent, Vector3 pos, AuroraMats mats)
    {
        GameObject decor = new GameObject("BeaverDam_UnderDecor");
        decor.transform.SetParent(parent);
        decor.transform.position = pos;
        for (int i = 0; i < 5; i++)
        {
            GameObject log = CreateMeshChild(decor.transform, $"DecorLog_{i}", PrimitiveType.Cylinder,
                new Vector3((i - 2) * 1.4f, Mathf.Sin(i) * 0.25f, 0f), new Vector3(0.58f, 3.2f, 0.58f), mats.beaverLog);
            log.transform.localRotation = Quaternion.Euler(90f, (i - 2) * 14f, 0f);
        }
    }

    // -------------------------------------------------------------------------
    // COLLECTIBLES, ENEMIES, HAZARDS
    // -------------------------------------------------------------------------
    private static void CreatePysankaCompass(Transform parent, Vector3 pos, AuroraMats mats, AuroraMeshes meshes, float phase)
    {
        collectibleCount++;
        GameObject obj = new GameObject($"PysankaCompass_{collectibleCount:00}");
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.tag = "Coin";

        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.62f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(obj.transform, false);
        AddAmbientBobAndSway(visual, 0.16f, 2.2f, Vector3.zero, 1f, phase);
        AddAmbientSpin(visual, new Vector3(0f, 72f, 0f), 0f);

        // Egg-shaped Pysanka core with golden Trypillian band
        CreateCustomMeshChild(visual.transform, "EggBody", meshes.pysankaEgg,
            Vector3.zero, new Vector3(0.46f, 0.56f, 0.46f), mats.trypillianClay);
        CreateCustomMeshChild(visual.transform, "EggBand", meshes.torusRing,
            Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Orbiting brass compass ring + 4 cardinal sun-points
        GameObject ring = CreateCustomMeshChild(visual.transform, "CompassRing", meshes.torusRing,
            Vector3.zero, new Vector3(0.68f, 0.68f, 0.68f), mats.crystalGold);
        ring.transform.localRotation = Quaternion.Euler(28f, 0f, 18f);

        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            GameObject pt = CreateCustomMeshChild(ring.transform, $"SunPoint_{i}", meshes.crystalOcta,
                new Vector3(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.52f, 0f),
                new Vector3(0.16f, 0.24f, 0.16f), mats.sunGold);
            pt.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
        }
    }

    private static void CreateBonusCrystalGem(Transform parent, Vector3 pos, Material gemMat, AuroraMeshes meshes, float phase)
    {
        collectibleCount++;
        GameObject obj = new GameObject($"BonusCrystalGem_{collectibleCount:00}");
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.tag = "Coin";

        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.65f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(obj.transform, false);
        AddAmbientBobAndSway(visual, 0.18f, 2.5f, Vector3.zero, 1f, phase);
        AddAmbientSpin(visual, new Vector3(0f, 88f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "GemBody", meshes.crystalOcta,
            Vector3.zero, new Vector3(0.46f, 0.72f, 0.46f), gemMat);
        GameObject halo = CreateCustomMeshChild(visual.transform, "GemHalo", meshes.torusRing,
            Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), matsOrWhite(gemMat));
        halo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }

    private static Material matsOrWhite(Material fallback) => fallback;

    private static void CreatePatrollingEnemy(Transform parent, string name, bool solarVariant, Vector3[] waypoints, float speed, AuroraMats mats)
    {
        enemyCount++;
        GameObject rig = new GameObject(name + "_Rig");
        rig.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(rig.transform, waypoints);

        GameObject enemy = new GameObject(name);
        enemy.transform.SetParent(rig.transform);
        enemy.transform.position = waypoints[0];
        enemy.transform.localScale = Vector3.one;
        enemy.tag = "Enemy Body";

        BoxCollider bodyCol = enemy.AddComponent<BoxCollider>();
        bodyCol.isTrigger = false;
        bodyCol.size = new Vector3(1.06f, 0.56f, 1.06f);
        bodyCol.center = new Vector3(0f, 0.30f, 0f);

        WaypointFollower wf = enemy.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed);

        // Visual body
        Material bodyMat = solarVariant ? mats.enemySolar : mats.enemyFrost;
        CreateMeshChild(enemy.transform, "BodyCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.36f, 0f), new Vector3(1.16f, 0.68f, 1.16f), bodyMat);

        // Cute-fierce eyes & side spikes/fins
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(enemy.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.46f), new Vector3(0.22f, 0.20f, 0.16f), mats.eyeGlow);
            CreateMeshChild(enemy.transform, $"Pupil_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.53f), new Vector3(0.10f, 0.12f, 0.08f), mats.eyeDark);
            CreateMeshChild(enemy.transform, $"Horn_{side}", PrimitiveType.Cube,
                new Vector3(side * 0.58f, 0.42f, 0f), new Vector3(0.24f, 0.26f, 0.24f), mats.hazardCrimson)
                .transform.localRotation = Quaternion.Euler(0f, 0f, side * 38f);
        }

        // Forgiving stompable "Enemy Head" cap above the body!
        GameObject head = new GameObject("Head");
        head.transform.SetParent(enemy.transform, false);
        head.tag = "Enemy Head";
        BoxCollider headCol = head.AddComponent<BoxCollider>();
        headCol.isTrigger = false;
        headCol.size = new Vector3(1.30f, 0.36f, 1.30f);
        headCol.center = new Vector3(0f, 0.80f, 0f);

        CreateMeshChild(head.transform, "StompCapVisual", PrimitiveType.Cylinder,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.96f, 0.11f, 0.96f), mats.enemyHeadCap);
        CreateMeshChild(head.transform, "StompButton", PrimitiveType.Sphere,
            new Vector3(0f, 0.82f, 0f), new Vector3(0.42f, 0.16f, 0.42f), mats.sunGold);
    }

    private static void CreateRotatingSpikeGantry(Transform parent, string name, Vector3 platformCenter, float radius, float speedY, AuroraMats mats)
    {
        hazardCount++;
        GameObject hub = new GameObject(name);
        hub.transform.SetParent(parent);
        hub.transform.position = platformCenter + Vector3.up * 0.42f;

        Rotate rot = hub.AddComponent<Rotate>();
        SerializedObject so = new SerializedObject(rot);
        so.FindProperty("speedX").floatValue = 0f;
        so.FindProperty("speedY").floatValue = speedY;
        so.FindProperty("speedZ").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Central golden-dark hub post
        CreateMeshChild(hub.transform, "HubPost", PrimitiveType.Cylinder,
            new Vector3(0f, 0.15f, 0f), new Vector3(0.56f, 0.52f, 0.56f), mats.trypillianDark);
        CreateMeshChild(hub.transform, "HubCap", PrimitiveType.Sphere,
            new Vector3(0f, 0.62f, 0f), new Vector3(0.52f, 0.30f, 0.52f), mats.sunGold);

        // Two opposing crimson-amber sweeping laser/spike arms (isTrigger = true so clean lethal hit!)
        GameObject beam = new GameObject("SpikeBeam");
        beam.transform.SetParent(hub.transform, false);
        beam.tag = "Traps";
        BoxCollider col = beam.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(radius * 2f, 0.28f, 0.34f);

        CreateMeshChild(beam.transform, "BeamBar", PrimitiveType.Cube,
            Vector3.zero, new Vector3(radius * 2f, 0.22f, 0.24f), mats.hazardCrimson);
        CreateMeshChild(beam.transform, "BeamCore", PrimitiveType.Cube,
            Vector3.zero, new Vector3(radius * 2f - 0.1f, 0.10f, 0.32f), mats.hazardCore);

        // Spikes at beam tips
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject spike = CreateMeshChild(beam.transform, $"EndSpike_{side}", PrimitiveType.Cube,
                new Vector3(side * radius, 0f, 0f), new Vector3(0.32f, 0.42f, 0.32f), mats.hazardCrimson);
            spike.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
        }
    }

    // -------------------------------------------------------------------------
    // ATMOSPHERE, LIGHTING, VISTA, HUD, PLAYER
    // -------------------------------------------------------------------------
    private static void SetupAtmosphereAndLighting(AuroraMats mats, AuroraMeshes meshes)
    {
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.28f, 0.48f, 0.64f);
        RenderSettings.ambientEquatorColor = new Color(0.26f, 0.35f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.12f, 0.26f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.08f, 0.20f, 0.32f);
        RenderSettings.fogDensity = 0.0040f;

        GameObject lightObj = new GameObject("Directional Light");
        Light sun = lightObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.91f, 0.72f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.68f;
        lightObj.transform.rotation = Quaternion.Euler(38f, -26f, 0f);
        RenderSettings.sun = sun;

        // Sweeping floating Aurora Borealis ribbon curtains across the sky realm!
        Transform ribbons = NewGroup("AuroraRibbons");
        CreateAuroraRibbon(ribbons, "Ribbon_Emerald_West", new Vector3(-34f, 46f, 92f), new Vector3(1.1f, 1.0f, 1.0f), new Vector3(0f, 18f, 0f), mats.auroraEmerald, meshes);
        CreateAuroraRibbon(ribbons, "Ribbon_Cyan_Center", new Vector3(8f, 52f, 152f), new Vector3(1.35f, 1.1f, 1.0f), new Vector3(0f, -12f, 0f), mats.auroraCyan, meshes);
        CreateAuroraRibbon(ribbons, "Ribbon_Violet_East", new Vector3(38f, 44f, 118f), new Vector3(1.05f, 0.95f, 1.0f), new Vector3(0f, -28f, 0f), mats.auroraViolet, meshes);
        CreateAuroraRibbon(ribbons, "Ribbon_Emerald_Summit", new Vector3(-10f, 58f, 198f), new Vector3(1.55f, 1.25f, 1.0f), new Vector3(0f, 8f, 0f), mats.auroraEmerald, meshes);
    }

    private static void CreateAuroraRibbon(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, AuroraMeshes meshes)
    {
        GameObject obj = CreateCustomMeshChild(parent, name, meshes.auroraRibbonArch, pos, scale, mat);
        obj.transform.localRotation = Quaternion.Euler(euler);
        MeshRenderer r = obj.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static void BuildDistantVista(Transform parent, AuroraMats mats, AuroraMeshes meshes)
    {
        Transform vista = NewGroup("DistantMountainPeaks", parent);

        Vector3[] peakPositions =
        {
            new Vector3(-52f, -12f, 48f),
            new Vector3(58f, -10f, 64f),
            new Vector3(-66f, -6f, 116f),
            new Vector3(68f, -4f, 134f),
            new Vector3(-48f, -2f, 188f),
            new Vector3(52f, -1f, 192f),
            new Vector3(0f, -8f, 224f)
        };
        float[] peakScales = { 24f, 28f, 34f, 32f, 36f, 38f, 46f };

        for (int i = 0; i < peakPositions.Length; i++)
        {
            float s = peakScales[i];
            GameObject peak = CreateCustomMeshChild(vista, $"Peak_{i}", meshes.crystalOcta,
                peakPositions[i], new Vector3(s * 0.72f, s * 1.15f, s * 0.68f), mats.distantMountain);
            peak.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);

            // Snow crown cap
            GameObject cap = CreateCustomMeshChild(vista, $"PeakSnow_{i}", meshes.crystalOcta,
                peakPositions[i] + Vector3.up * (s * 0.56f), new Vector3(s * 0.34f, s * 0.55f, s * 0.32f), mats.distantMountainSnow);
            cap.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
        }

        // Ambient floating distant crystal islands
        Vector3[] farIsles =
        {
            new Vector3(-24f, 4f, 26f),
            new Vector3(26f, 8f, 52f),
            new Vector3(-28f, 13f, 86f),
            new Vector3(32f, 15f, 114f),
            new Vector3(-26f, 18f, 154f),
            new Vector3(28f, 19f, 162f)
        };
        for (int i = 0; i < farIsles.Length; i++)
        {
            GameObject isle = new GameObject($"DistantFloatIsle_{i}");
            isle.transform.SetParent(vista, false);
            isle.transform.position = farIsles[i];
            CreateCustomMeshChild(isle.transform, "Rock", meshes.cragIsland,
                Vector3.zero, new Vector3(4.5f, 5.5f, 4.5f), mats.graniteRock);
            CreateMeshChild(isle.transform, "Cap", PrimitiveType.Cube,
                new Vector3(0f, 0.25f, 0f), new Vector3(7.2f, 0.55f, 7.2f), mats.meadowGrass);
            PlaceCrystalCluster(isle.transform, new Vector3(0f, 0.52f, 0f), 1.6f, i % 2 == 0 ? mats.crystalCyan : mats.crystalEmerald, meshes);
            AddAmbientBobAndSway(isle, 0.55f, 0.65f, Vector3.zero, 1f, i * 1.1f);
        }
    }

    private static void CreateAmbientSkyMotes(Transform parent)
    {
        GameObject psObj = new GameObject("AuroraSkyMotes");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 14f, 86f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
        main.maxParticles = 180;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.45f, 1.0f, 0.85f, 0.85f),
            new Color(1.0f, 0.90f, 0.45f, 0.85f)
        );
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 20f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(52f, 26f, 185f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"))
        {
            color = new Color(0.85f, 1f, 0.95f, 0.85f)
        };
    }

    private static Level03HudController BuildHud(Font pixelFont, out Text coinsText)
    {
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        // Coins HUD pill (top-left)
        GameObject coinsPill = CreateHudPill(canvasObj.transform, "CoinsPill",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -20f), new Vector2(260f, 48f));
        coinsText = CreateUiText(coinsPill.transform, "Coins Text", "Coins: 0", pixelFont, 20,
            new Color(1.0f, 0.88f, 0.30f, 1f), TextAnchor.MiddleLeft);
        RectTransform coinsRt = coinsText.rectTransform;
        coinsRt.anchorMin = Vector2.zero;
        coinsRt.anchorMax = Vector2.one;
        coinsRt.offsetMin = new Vector2(16f, 0f);
        coinsRt.offsetMax = new Vector2(-12f, 0f);

        // Zone Title HUD pill (top-right)
        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(460f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 · Crystal Foothills", pixelFont, 14,
            new Color(0.50f, 1.0f, 0.86f, 1f), TextAnchor.MiddleCenter);
        RectTransform zRt = zoneText.rectTransform;
        zRt.anchorMin = Vector2.zero;
        zRt.anchorMax = Vector2.one;
        zRt.offsetMin = new Vector2(12f, 0f);
        zRt.offsetMax = new Vector2(-12f, 0f);

        // Retro Floating Popup Container (upper-center)
        GameObject popupRoot = new GameObject("PopupRoot", typeof(RectTransform));
        popupRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform prt = popupRoot.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.72f);
        prt.anchorMax = new Vector2(0.5f, 0.72f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = new Vector2(920f, 96f);

        Text shadow = CreateUiText(popupRoot.transform, "PopupShadow", "", pixelFont, 34,
            new Color(0.05f, 0.04f, 0.14f, 0f), TextAnchor.MiddleCenter);
        RectTransform srt = shadow.rectTransform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.anchoredPosition = new Vector2(4f, -4f);

        Text main = CreateUiText(popupRoot.transform, "PopupText", "", pixelFont, 34,
            new Color(1f, 0.88f, 0.25f, 0f), TextAnchor.MiddleCenter);
        RectTransform mrt = main.rectTransform;
        mrt.anchorMin = Vector2.zero;
        mrt.anchorMax = Vector2.one;
        mrt.anchoredPosition = Vector2.zero;

        Level03HudController hud = canvasObj.AddComponent<Level03HudController>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("zoneTitleText").objectReferenceValue = zoneText;
        so.FindProperty("popupText").objectReferenceValue = main;
        so.FindProperty("popupShadowText").objectReferenceValue = shadow;
        so.FindProperty("popupRoot").objectReferenceValue = prt;
        so.ApplyModifiedPropertiesWithoutUndo();

        return hud;
    }

    private static GameObject CreateHudPill(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject pill = new GameObject(name, typeof(RectTransform), typeof(Image));
        pill.transform.SetParent(parent, false);
        RectTransform rt = pill.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = pill.GetComponent<Image>();
        img.color = new Color(0.06f, 0.08f, 0.20f, 0.68f);
        return pill;
    }

    private static Text CreateUiText(Transform parent, string name, string content, Font font, int size, Color color, TextAnchor alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text txt = obj.GetComponent<Text>();
        txt.text = content;
        txt.font = font;
        txt.fontSize = size;
        txt.color = color;
        txt.alignment = alignment;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }

    private static GameObject CreateWorldPopupText(Transform parent, string message, Vector3 localPos, Color color, float characterSize)
    {
        GameObject obj = new GameObject("WorldPopup_" + message);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.AddComponent<Level03Billboard>();
        AddAmbientBobAndSway(obj, 0.14f, 2.2f, Vector3.zero, 1f, 0f);

        TextMesh tm = obj.AddComponent<TextMesh>();
        tm.text = message;
        tm.fontSize = 48;
        tm.characterSize = characterSize;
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
        GameObject bgm = new GameObject("Background music");
        AudioSource src = bgm.AddComponent<AudioSource>();
        src.clip = music;
        src.playOnAwake = true;
        src.loop = true;
        src.volume = 0.28f;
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
        cam.backgroundColor = new Color(0.08f, 0.20f, 0.32f, 1f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 900f;
        cam.depth = 0f;

        camObj.AddComponent<AudioListener>();

        DimCameraFollow follow = camObj.AddComponent<DimCameraFollow>();
        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("followOffset").vector3Value = new Vector3(0f, 6.6f, -8.6f);
        so.FindProperty("lookAheadDistance").floatValue = 3.2f;
        so.FindProperty("lookAtHeight").floatValue = 1.2f;
        so.FindProperty("positionSmoothTime").floatValue = 0.16f;
        so.FindProperty("rotationSmoothSpeed").floatValue = 8f;
        so.FindProperty("maxLeadSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Frame Dim cleanly from the very first rendered frame.
        Vector3 startAnchor = player.transform.position;
        camObj.transform.position = startAnchor + new Vector3(0f, 6.6f, -8.6f);
        camObj.transform.rotation = Quaternion.LookRotation(
            (startAnchor + Vector3.up * 1.2f) - camObj.transform.position,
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
            so.FindProperty("fallDeathY").floatValue = -10f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Level03CheckpointRespawner respawner = player.AddComponent<Level03CheckpointRespawner>();
        SerializedObject rso = new SerializedObject(respawner);
        rso.FindProperty("fallCatchY").floatValue = -5.5f;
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

        Level03TriggerEvent evt = obj.AddComponent<Level03TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = zoneTitle;
        so.FindProperty("popupMessage").stringValue = popup;
        so.FindProperty("popupColor").colorValue = color;
        so.FindProperty("popupDuration").floatValue = 2.4f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // -------------------------------------------------------------------------
    // BUILD SETTINGS & VERIFICATION SCREENSHOTS
    // -------------------------------------------------------------------------
    private static void UpdateBuildSettings()
    {
        string[] expectedOrder =
        {
            "Assets/Scenes/StartScreen.unity",
            "Assets/Scenes/Level01.unity",
            "Assets/Scenes/Level02.unity",
            "Assets/Scenes/Level03.unity",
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
                Debug.LogWarning($"[Level03AuroraBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level03AuroraBuilder] Updated EditorBuildSettings with Level03 at index 3 (EndScreen at index 4).");
    }

    private static void CaptureVerificationScreenshots(GameObject player)
    {
        Directory.CreateDirectory(ScreenshotDir);

        // Temporarily disable player camera rendering target collision by using a dedicated offscreen camera
        GameObject camObj = new GameObject("_TempVerifyCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 600f;

        RenderShot(cam, "01_zone1_spawn_view.png",
            player.transform.position + new Vector3(-0.395f, 6.57f, -7.505f),
            new Vector3(0.0f, 1.2f, 12.0f));

        RenderShot(cam, "02_zone2_spiral_tower.png",
            new Vector3(16.5f, 12.8f, 32.0f),
            new Vector3(0.0f, 5.5f, 46.5f));

        RenderShot(cam, "03_zone3_glacier_and_snail.png",
            new Vector3(23.5f, 17.5f, 75.5f),
            new Vector3(9.0f, 10.5f, 86.5f));

        RenderShot(cam, "03b_secret_snail_closeup.png",
            new Vector3(11.4f, 13.6f, 84.0f),
            new Vector3(14.5f, 12.1f, 87.3f));

        RenderShot(cam, "04_zone4_inuksuk_crossing.png",
            new Vector3(16.5f, 18.8f, 101.0f),
            new Vector3(0.0f, 10.8f, 118.0f));

        RenderShot(cam, "05_zone5_aurora_summit.png",
            new Vector3(8.5f, 19.2f, 152.5f),
            new Vector3(0.0f, 16.5f, 168.8f));

        RenderShot(cam, "06_overview_panoramic.png",
            new Vector3(-68f, 58f, 62f),
            new Vector3(2.0f, 8.0f, 86.0f));

        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level03AuroraBuilder] Captured 7 verification screenshots to {ScreenshotDir}");
    }

    private static void RenderShot(Camera cam, string fileName, Vector3 camPos, Vector3 lookTarget)
    {
        int w = 1280;
        int h = 720;
        cam.transform.position = camPos;
        cam.transform.LookAt(lookTarget, Vector3.up);

        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

        RenderTexture prevActive = RenderTexture.active;
        RenderTexture prevTarget = cam.targetTexture;

        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;

        byte[] png = tex.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(ScreenshotDir, fileName), png);

        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // -------------------------------------------------------------------------
    // JUMP REACHABILITY VALIDATION
    // -------------------------------------------------------------------------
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

        float disc = Mathf.Max(0f, PlayerJumpForce * PlayerJumpForce - 2f * Gravity * dy);
        float airTime = (PlayerJumpForce + Mathf.Sqrt(disc)) / Gravity;
        float maxReach = PlayerMoveSpeed * airTime + 0.35f; // capsule edge grace

        string status = edgeGap <= maxReach * 0.88f ? "OK" : "FAIL";
        if (status == "FAIL") validationErrors++;
        log.Add($"{status} {label}: gap={edgeGap:F2}m, dy={dy:+0.00;-0.00;0.00}m, maxReach={maxReach:F2}m");
    }

    // -------------------------------------------------------------------------
    // HELPERS
    // -------------------------------------------------------------------------
    private static Transform NewGroup(string name, Transform parent = null)
    {
        GameObject g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static GameObject[] CreateWaypoints(Transform parent, Vector3[] points)
    {
        GameObject[] objs = new GameObject[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            GameObject wp = new GameObject($"Waypoint_{i + 1}");
            wp.transform.SetParent(parent, false);
            wp.transform.position = points[i];
            objs[i] = wp;
        }
        return objs;
    }

    private static void AssignWaypointsAndSpeed(WaypointFollower wf, GameObject[] wpObjs, float speed)
    {
        SerializedObject so = new SerializedObject(wf);
        SerializedProperty arr = so.FindProperty("waypoints");
        arr.arraySize = wpObjs.Length;
        for (int i = 0; i < wpObjs.Length; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = wpObjs[i];
        }
        so.FindProperty("speed").floatValue = speed;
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
        MeshRenderer r = obj.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        return obj;
    }

    private static GameObject CreateCustomMeshChild(Transform parent, string name, Mesh mesh, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = obj.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        return obj;
    }

    private static void AddAmbientSpin(GameObject obj, Vector3 spinDegPerSec, float bobAmp)
    {
        Level03AmbientMotion m = obj.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(m);
        so.FindProperty("spinDegreesPerSecond").vector3Value = spinDegPerSec;
        so.FindProperty("bobAmplitude").floatValue = bobAmp;
        so.FindProperty("bobFrequency").floatValue = 1.6f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddAmbientBobAndSway(GameObject obj, float bobAmp, float bobFreq, Vector3 swayAmp, float swayFreq, float phase)
    {
        Level03AmbientMotion m = obj.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(m);
        so.FindProperty("bobAmplitude").floatValue = bobAmp;
        so.FindProperty("bobFrequency").floatValue = bobFreq;
        so.FindProperty("swayEulerAmplitude").vector3Value = swayAmp;
        so.FindProperty("swayFrequency").floatValue = swayFreq;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureDirectory(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }

    private static void EnsureTagExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    // -------------------------------------------------------------------------
    // MATERIALS (DimToon, DimToonSoft, AuroraSky, AuroraRibbon)
    // -------------------------------------------------------------------------
    private static AuroraMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/AuroraSky");
        Shader ribbon = Shader.Find("PlayTime3D/AuroraRibbon");

        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/AuroraSky");
        if (ribbon == null) throw new InvalidOperationException("Missing shader PlayTime3D/AuroraRibbon");

        AuroraMats m = new AuroraMats();

        m.skybox = SaveMat("AuroraSky", sky, mat =>
        {
            mat.SetColor("_ZenithColor", new Color(0.08f, 0.04f, 0.24f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.04f, 0.21f, 0.32f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.11f, 0.38f, 0.46f, 1f));
            mat.SetColor("_NadirColor", new Color(0.05f, 0.09f, 0.19f, 1f));
            mat.SetColor("_AuroraColorA", new Color(0.14f, 0.98f, 0.70f, 1f));
            mat.SetColor("_AuroraColorB", new Color(0.66f, 0.30f, 1.00f, 1f));
            mat.SetColor("_AuroraColorC", new Color(0.18f, 0.82f, 1.00f, 1f));
            mat.SetColor("_SunColor", new Color(1.00f, 0.80f, 0.38f, 1f));
            mat.SetVector("_SunDirection", new Vector4(0.24f, 0.20f, 0.95f, 0f));
            mat.SetFloat("_AuroraIntensity", 1.15f);
        });

        m.auroraEmerald = MakeRibbonMat("AuroraRibbon_Emerald", ribbon, new Color(0.12f, 0.98f, 0.72f, 0.42f), new Color(0.22f, 0.72f, 1.00f, 0.0f));
        m.auroraViolet = MakeRibbonMat("AuroraRibbon_Violet", ribbon, new Color(0.72f, 0.32f, 1.00f, 0.38f), new Color(0.22f, 0.95f, 0.82f, 0.0f));
        m.auroraCyan = MakeRibbonMat("AuroraRibbon_Cyan", ribbon, new Color(0.16f, 0.86f, 1.00f, 0.42f), new Color(0.64f, 0.30f, 1.00f, 0.0f));

        m.graniteTop = MakeToonMat("GraniteTop", toon, new Color(0.42f, 0.48f, 0.54f), new Color(0.20f, 0.26f, 0.38f), 0.020f);
        m.graniteRock = MakeToonMat("GraniteRock", toon, new Color(0.28f, 0.34f, 0.44f), new Color(0.13f, 0.16f, 0.27f), 0.022f);
        m.meadowGrass = MakeToonMat("MeadowGrass", toon, new Color(0.20f, 0.70f, 0.44f), new Color(0.08f, 0.36f, 0.28f), 0.018f);
        m.snowCap = MakeToonMat("SnowCap", toon, new Color(0.92f, 0.97f, 1.00f), new Color(0.58f, 0.76f, 0.94f), 0.014f);
        m.beaverLog = MakeToonMat("BeaverLog", toon, new Color(0.54f, 0.31f, 0.16f), new Color(0.26f, 0.14f, 0.09f), 0.020f);
        m.logEndGrain = MakeToonMat("LogEndGrain", toon, new Color(0.88f, 0.72f, 0.48f), new Color(0.58f, 0.42f, 0.24f), 0.016f);
        m.ropeBind = MakeToonMat("RopeBind", toon, new Color(0.80f, 0.65f, 0.38f), new Color(0.48f, 0.36f, 0.18f), 0.016f);
        m.trypillianClay = MakeToonMat("TrypillianClay", toon, new Color(0.82f, 0.36f, 0.20f), new Color(0.42f, 0.16f, 0.14f), 0.020f);
        m.trypillianIvory = MakeToonMat("TrypillianIvory", toon, new Color(0.94f, 0.88f, 0.75f), new Color(0.60f, 0.52f, 0.46f), 0.018f);
        m.trypillianDark = MakeToonMat("TrypillianDark", toon, new Color(0.28f, 0.16f, 0.14f), new Color(0.14f, 0.07f, 0.08f), 0.022f);
        m.sunGold = MakeToonMat("SunGold", toon, new Color(1.00f, 0.80f, 0.18f), new Color(0.72f, 0.44f, 0.08f), 0.018f, 0.42f);
        m.glacierIce = MakeToonMat("GlacierIce", toon, new Color(0.42f, 0.88f, 1.00f), new Color(0.18f, 0.48f, 0.78f), 0.014f, 0.36f);
        m.glacierDeep = MakeToonMat("GlacierDeep", toon, new Color(0.16f, 0.52f, 0.76f), new Color(0.08f, 0.24f, 0.48f), 0.016f);
        m.inuksukSlate = MakeToonMat("InuksukSlate", toon, new Color(0.48f, 0.52f, 0.60f), new Color(0.24f, 0.28f, 0.38f), 0.022f);

        m.crystalEmerald = MakeSoftGlowMat("CrystalEmerald", toonSoft, new Color(0.18f, 0.96f, 0.66f), 0.42f);
        m.crystalMagenta = MakeSoftGlowMat("CrystalMagenta", toonSoft, new Color(0.96f, 0.34f, 0.88f), 0.42f);
        m.crystalCyan = MakeSoftGlowMat("CrystalCyan", toonSoft, new Color(0.26f, 0.90f, 1.00f), 0.42f);
        m.crystalGold = MakeSoftGlowMat("CrystalGold", toonSoft, new Color(1.00f, 0.84f, 0.24f), 0.50f);
        m.checkpointDormant = MakeSoftGlowMat("CheckpointDormant", toonSoft, new Color(0.32f, 0.72f, 0.82f), 0.25f);

        m.sunflowerPetal = MakeToonMat("SunflowerPetal", toon, new Color(1.00f, 0.84f, 0.10f), new Color(0.76f, 0.52f, 0.08f), 0.014f);
        m.sunflowerCenter = MakeToonMat("SunflowerCenter", toon, new Color(0.28f, 0.16f, 0.08f), new Color(0.14f, 0.08f, 0.04f), 0.014f);
        m.sunflowerStem = MakeToonMat("SunflowerStem", toon, new Color(0.22f, 0.62f, 0.28f), new Color(0.10f, 0.32f, 0.16f), 0.014f);

        m.hazardCrimson = MakeToonMat("HazardCrimson", toon, new Color(0.96f, 0.18f, 0.22f), new Color(0.52f, 0.06f, 0.14f), 0.022f, 0.32f);
        m.hazardCore = MakeSoftGlowMat("HazardCore", toonSoft, new Color(1.00f, 0.64f, 0.18f), 0.65f);
        m.enemySolar = MakeToonMat("EnemySolar", toon, new Color(0.78f, 0.18f, 0.38f), new Color(0.38f, 0.08f, 0.22f), 0.024f);
        m.enemyFrost = MakeToonMat("EnemyFrost", toon, new Color(0.30f, 0.20f, 0.68f), new Color(0.14f, 0.08f, 0.38f), 0.024f);
        m.enemyHeadCap = MakeToonMat("EnemyHeadCap", toon, new Color(0.28f, 0.94f, 0.66f), new Color(0.12f, 0.54f, 0.40f), 0.018f);
        m.eyeDark = MakeToonMat("EyeDark", toon, new Color(0.06f, 0.08f, 0.16f), new Color(0.03f, 0.04f, 0.10f), 0.0f);
        m.eyeGlow = MakeSoftGlowMat("EyeGlow", toonSoft, new Color(1.00f, 0.98f, 0.88f), 0.60f);

        m.ukraineAzure = MakeToonMat("UkraineAzure", toon, new Color(0.10f, 0.56f, 0.98f), new Color(0.52f, 0.74f, 0.98f), 0.016f);
        m.ukraineGold = MakeToonMat("UkraineGold", toon, new Color(1.00f, 0.84f, 0.08f), new Color(0.74f, 0.52f, 0.06f), 0.016f, 0.40f);
        // Hero flag cloth: no outline shell (a thin sheet's extruded outline would
        // swallow the face) and lifted shadow tints so both sides stay vivid.
        m.flagAzure = MakeToonMat("FlagAzure", toon, new Color(0.10f, 0.56f, 0.98f), new Color(0.62f, 0.80f, 1.00f), 0.0f);
        m.flagGold = MakeToonMat("FlagGold", toon, new Color(1.00f, 0.84f, 0.08f), new Color(0.86f, 0.66f, 0.14f), 0.0f, 0.40f);
        m.shrineMarble = MakeToonMat("ShrineMarble", toon, new Color(0.94f, 0.95f, 0.98f), new Color(0.68f, 0.72f, 0.84f), 0.016f);

        m.snailShell = MakeToonMat("SnailShell", toon, new Color(0.88f, 0.44f, 0.20f), new Color(0.48f, 0.18f, 0.12f), 0.020f);
        m.snailBody = MakeToonMat("SnailBody", toon, new Color(0.84f, 0.94f, 0.74f), new Color(0.52f, 0.66f, 0.48f), 0.018f);
        m.pancakeGolden = MakeToonMat("PancakeGolden", toon, new Color(0.90f, 0.62f, 0.24f), new Color(0.56f, 0.34f, 0.12f), 0.016f);
        m.baconCrisp = MakeToonMat("BaconCrisp", toon, new Color(0.78f, 0.24f, 0.22f), new Color(0.44f, 0.12f, 0.12f), 0.014f);
        m.syrupAmber = MakeToonMat("SyrupAmber", toon, new Color(0.58f, 0.28f, 0.08f), new Color(0.32f, 0.14f, 0.04f), 0.012f, 0.45f);

        m.distantMountain = MakeToonMat("DistantMountain", toon, new Color(0.18f, 0.28f, 0.42f), new Color(0.10f, 0.16f, 0.28f), 0.0f);
        m.distantMountainSnow = MakeToonMat("DistantMountainSnow", toon, new Color(0.66f, 0.82f, 0.94f), new Color(0.36f, 0.54f, 0.72f), 0.0f);

        return m;
    }

    private static Material MakeToonMat(string name, Shader shader, Color baseCol, Color shadowCol, float outlineWidth, float spec = 0.18f)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetColor("_RimColor", new Color(0.88f, 0.96f, 1.0f, 0.75f));
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimStrength", 0.38f);
            mat.SetFloat("_RampThreshold", 0.06f);
            mat.SetFloat("_RampSmoothness", 0.07f);
            mat.SetFloat("_SpecularStrength", spec);
            mat.SetFloat("_SpecularSize", 0.09f);
            mat.SetColor("_OutlineColor", new Color(0.08f, 0.10f, 0.22f, 1f));
            mat.SetFloat("_OutlineWidth", outlineWidth);
        });
    }

    private static Material MakeSoftGlowMat(string name, Shader shader, Color col, float emissiveBoost)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", col);
            mat.SetColor("_ShadowColor", col * 0.72f);
            mat.SetFloat("_EmissiveBoost", emissiveBoost);
        });
    }

    private static Material MakeRibbonMat(string name, Shader shader, Color bottom, Color top)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_ColorBottom", bottom);
            mat.SetColor("_ColorTop", top);
            mat.SetFloat("_Speed", 0.42f);
            mat.SetFloat("_Intensity", 1.25f);
        });
    }

    private static Material SaveMat(string name, Shader shader, Action<Material> configure)
    {
        string path = $"{MaterialsDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            configure(mat);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
            configure(mat);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    // -------------------------------------------------------------------------
    // PROCEDURAL MESHES (.asset)
    // -------------------------------------------------------------------------
    private static AuroraMeshes CreateOrLoadMeshes()
    {
        return new AuroraMeshes
        {
            cragIsland = SaveMesh("CragIsland", BuildCragIslandMesh()),
            pysankaEgg = SaveMesh("PysankaEgg", BuildEggMesh()),
            crystalOcta = SaveMesh("CrystalOcta", BuildCrystalOctaMesh()),
            flutedPillar = SaveMesh("FlutedPillar", BuildFlutedPillarMesh()),
            torusRing = SaveMesh("TorusRing", BuildTorusMesh(1.0f, 0.11f, 28, 12)),
            tryzub = SaveMesh("TryzubCrest", BuildTryzubMesh()),
            auroraRibbonArch = SaveMesh("AuroraRibbonArch", BuildAuroraRibbonMesh()),
            icicleCluster = SaveMesh("IcicleCluster", BuildIcicleClusterMesh()),
            flagWave = SaveMesh("FlagWave", BuildFlagWaveMesh())
        };
    }

    private static Mesh SaveMesh(string name, Mesh mesh)
    {
        string path = $"{ModelsDir}/{name}.asset";
        mesh.name = name;
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        existing.Clear();
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        return existing;
    }

    private static Mesh BuildCragIslandMesh()
    {
        // Faceted tapered rocky underside going from y=0 down to y=-1
        int sides = 10;
        int rings = 4;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int r = 0; r < rings; r++)
        {
            float t = r / (float)(rings - 1);
            float y = -t * 0.88f;
            float baseRad = Mathf.Lerp(1.0f, 0.24f, Mathf.Pow(t, 1.15f));
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f + (r % 2) * 0.18f;
                float jag = 0.82f + 0.26f * Mathf.Abs(Mathf.Sin(s * 2.7f + r * 1.9f));
                verts.Add(new Vector3(Mathf.Cos(a) * baseRad * jag, y, Mathf.Sin(a) * baseRad * jag));
            }
        }
        int bottomIdx = verts.Count;
        verts.Add(new Vector3(0f, -1.0f, 0f));

        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                int a = r * sides + s;
                int b = r * sides + next;
                int c = (r + 1) * sides + s;
                int d = (r + 1) * sides + next;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
        int lastRing = (rings - 1) * sides;
        for (int s = 0; s < sides; s++)
        {
            int next = (s + 1) % sides;
            tris.Add(lastRing + s); tris.Add(lastRing + next); tris.Add(bottomIdx);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildEggMesh()
    {
        int lat = 12, lon = 14;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int i = 0; i <= lat; i++)
        {
            float v = i / (float)lat;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi) * 0.5f;
            // Gently narrower near top for authentic Pysanka egg silhouette
            float eggTaper = Mathf.Lerp(0.76f, 1.08f, v);
            float rad = Mathf.Sin(phi) * 0.38f * eggTaper;
            for (int j = 0; j <= lon; j++)
            {
                float theta = (j / (float)lon) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(theta) * rad, y, Mathf.Sin(theta) * rad));
            }
        }
        int stride = lon + 1;
        for (int i = 0; i < lat; i++)
        {
            for (int j = 0; j < lon; j++)
            {
                int a = i * stride + j;
                int b = a + 1;
                int c = (i + 1) * stride + j;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildCrystalOctaMesh()
    {
        // Elongated 6-sided faceted crystal double pyramid
        int sides = 6;
        var verts = new List<Vector3> { new Vector3(0f, 0.72f, 0f), new Vector3(0f, -0.58f, 0f) };
        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            float r = i % 2 == 0 ? 0.42f : 0.36f;
            verts.Add(new Vector3(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r));
        }

        // Split vertices per triangle for crisp stylized crystal facets!
        var flatVerts = new List<Vector3>();
        var flatTris = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            int c1 = 2 + i;
            int c2 = 2 + ((i + 1) % sides);
            AddFlatTri(flatVerts, flatTris, verts[0], verts[c2], verts[c1]);
            AddFlatTri(flatVerts, flatTris, verts[1], verts[c1], verts[c2]);
        }

        Mesh m = new Mesh();
        m.SetVertices(flatVerts);
        m.SetTriangles(flatTris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildFlutedPillarMesh()
    {
        int segs = 24;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int yIdx = 0; yIdx <= 1; yIdx++)
        {
            float y = yIdx == 0 ? -0.5f : 0.5f;
            float taper = yIdx == 0 ? 1.0f : 0.88f;
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float flute = 0.88f + 0.12f * Mathf.Abs(Mathf.Cos(a * 6f));
                verts.Add(new Vector3(Mathf.Cos(a) * taper * flute, y, Mathf.Sin(a) * taper * flute));
            }
        }
        for (int i = 0; i < segs; i++)
        {
            int next = (i + 1) % segs;
            int b0 = i, b1 = next, t0 = segs + i, t1 = segs + next;
            tris.Add(b0); tris.Add(t0); tris.Add(b1);
            tris.Add(b1); tris.Add(t0); tris.Add(t1);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildTorusMesh(float majorR, float minorR, int majSegs, int minSegs)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= majSegs; i++)
        {
            float u = (i / (float)majSegs) * Mathf.PI * 2f;
            float cu = Mathf.Cos(u), su = Mathf.Sin(u);
            for (int j = 0; j <= minSegs; j++)
            {
                float v = (j / (float)minSegs) * Mathf.PI * 2f;
                float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                float r = majorR + minorR * cv;
                verts.Add(new Vector3(r * cu, r * su, minorR * sv));
            }
        }
        int stride = minSegs + 1;
        for (int i = 0; i < majSegs; i++)
        {
            for (int j = 0; j < minSegs; j++)
            {
                int a = i * stride + j;
                int b = a + 1;
                int c = (i + 1) * stride + j;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildTryzubMesh()
    {
        // Sculpted 3D extruded Ukrainian Trident emblem
        var verts = new List<Vector3>();
        var tris = new List<int>();
        Action<Vector3, Vector3> addBox = (center, size) =>
        {
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                center + new Vector3(-h.x, -h.y, -h.z), center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, h.y, -h.z), center + new Vector3(-h.x, h.y, -h.z),
                center + new Vector3(-h.x, -h.y, h.z), center + new Vector3(h.x, -h.y, h.z),
                center + new Vector3(h.x, h.y, h.z), center + new Vector3(-h.x, h.y, h.z)
            };
            int[,] faces = { { 0, 3, 2, 1 }, { 5, 6, 7, 4 }, { 4, 7, 3, 0 }, { 1, 2, 6, 5 }, { 3, 7, 6, 2 }, { 4, 0, 1, 5 } };
            for (int f = 0; f < 6; f++)
            {
                AddFlatTri(verts, tris, c[faces[f, 0]], c[faces[f, 1]], c[faces[f, 2]]);
                AddFlatTri(verts, tris, c[faces[f, 0]], c[faces[f, 2]], c[faces[f, 3]]);
            }
        };

        // Base stem, crossbar, outer curving prongs, central tall sword prong
        addBox(new Vector3(0f, -0.58f, 0f), new Vector3(0.28f, 0.36f, 0.16f));
        addBox(new Vector3(0f, -0.34f, 0f), new Vector3(1.18f, 0.20f, 0.18f));
        addBox(new Vector3(0f, 0.22f, 0f), new Vector3(0.22f, 1.32f, 0.18f));
        addBox(new Vector3(0f, 0.94f, 0f), new Vector3(0.14f, 0.22f, 0.16f));
        addBox(new Vector3(-0.52f, 0.18f, 0f), new Vector3(0.20f, 1.04f, 0.18f));
        addBox(new Vector3(0.52f, 0.18f, 0f), new Vector3(0.20f, 1.04f, 0.18f));
        addBox(new Vector3(-0.34f, 0.18f, 0f), new Vector3(0.22f, 0.16f, 0.15f));
        addBox(new Vector3(0.34f, 0.18f, 0f), new Vector3(0.22f, 0.16f, 0.15f));
        addBox(new Vector3(-0.52f, 0.74f, 0f), new Vector3(0.13f, 0.18f, 0.16f));
        addBox(new Vector3(0.52f, 0.74f, 0f), new Vector3(0.13f, 0.18f, 0.16f));

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildAuroraRibbonMesh()
    {
        int segX = 40;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        float spanX = 95f;
        float height = 18f;
        for (int i = 0; i <= segX; i++)
        {
            float u = i / (float)segX;
            float x = (u - 0.5f) * spanX;
            float curveZ = Mathf.Sin(u * Mathf.PI * 2f) * 9.5f - Mathf.Cos(u * Mathf.PI) * 5.0f;
            float curveY = Mathf.Sin(u * Mathf.PI) * 8.0f;
            verts.Add(new Vector3(x, curveY, curveZ));
            uvs.Add(new Vector2(u, 0f));
            verts.Add(new Vector3(x, curveY + height, curveZ + 1.5f));
            uvs.Add(new Vector2(u, 1f));
        }

        for (int i = 0; i < segX; i++)
        {
            int a = i * 2;
            int b = a + 1;
            int c = a + 2;
            int d = a + 3;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(b); tris.Add(d); tris.Add(c);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildIcicleClusterMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        Vector3[] offsets = { new Vector3(-0.6f, 0f, -0.4f), new Vector3(0.5f, 0f, 0.3f), new Vector3(0f, 0f, 0.1f), new Vector3(-0.2f, 0f, 0.6f), new Vector3(0.6f, 0f, -0.5f) };
        float[] lens = { 0.85f, 1.05f, 1.35f, 0.72f, 0.90f };

        for (int k = 0; k < offsets.Length; k++)
        {
            Vector3 o = offsets[k];
            float len = lens[k];
            float r = 0.22f;
            Vector3 tip = o + Vector3.down * len;
            int sides = 5;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = o + new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
                Vector3 p1 = o + new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
                AddFlatTri(verts, tris, p0, p1, tip);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildFlagWaveMesh()
    {
        int segX = 14;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        float zFront = 0.07f, zBack = -0.07f;
        for (int i = 0; i <= segX; i++)
        {
            float u = i / (float)segX;
            float x = u - 0.5f;
            float wave = Mathf.Sin(u * Mathf.PI * 2.2f) * 0.14f * u;
            verts.Add(new Vector3(x, -0.5f, wave + zFront));
            verts.Add(new Vector3(x, 0.5f, wave + zFront));
            verts.Add(new Vector3(x, -0.5f, wave + zBack));
            verts.Add(new Vector3(x, 0.5f, wave + zBack));
        }
        for (int i = 0; i < segX; i++)
        {
            int a = i * 4;
            int n = (i + 1) * 4;
            // Front cloth face (+Z): wind clockwise when viewed from +Z so its normal
            // points outward toward the approaching player.
            tris.Add(a + 0); tris.Add(n + 0); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(n + 0); tris.Add(n + 1);
            // Back cloth face (-Z): opposite winding so it faces -Z as well.
            tris.Add(a + 2); tris.Add(a + 3); tris.Add(n + 2);
            tris.Add(a + 3); tris.Add(n + 3); tris.Add(n + 2);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static void AddFlatTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
    {
        int start = verts.Count;
        verts.Add(a);
        verts.Add(b);
        verts.Add(c);
        tris.Add(start);
        tris.Add(start + 1);
        tris.Add(start + 2);
    }
}
