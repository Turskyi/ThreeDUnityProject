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
/// Builds Assets/Scenes/Level06.unity ("Trypillian Eclipse Citadel") for Dim Time.
/// Unique total-solar-eclipse obsidian & terracotta citadel architecture:
/// - Zone 1: Eclipse Gateway Terrace (stepped octagonal solar observatory + chevron diamond hops)
/// - Zone 2: Solar Corona Spire (vertical S-slalom weaving past towering corona-ringed obsidian spires)
/// - Zone 3: Twilight Altar & Checkpoint Shrine (descending courtyard + crossing granite slabs + "ECLIPSE CITADEL")
/// - Zone 4: Shadow Courtyard & Secret Branch (unified reflecting pool at Y=-1.8f + obsidian slabs + waving Eclipse Snail)
/// - Zone 5: Corona Summit & Finish Arch (stepped ziggurat ascent beneath total solar eclipse + open-sightline finish)
/// </summary>
public static class Level06EclipseCitadelBuilder
{
    private const string ScenePath = "Assets/Scenes/Level06.unity";
    private const string ModelsDir = "Assets/Models/Level06";
    private const string MaterialsDir = "Assets/Materials/Level06";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";

    // Unique music track unused by Levels 1-5 (explicitly requested by spec)
    private const string MusicTrackPath = "Assets/Music Tracks/StreetLove.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string ScreenshotDir = "/Users/dmytro/.gemini/antigravity-cli/brain/e84f1140-6bbc-4a3a-995e-8504d2c27bbf/scratch/level06_views";

    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;
    private const float MaxAllowedGap = 3.60f;
    private const float PoolPlaneY = -1.80f;
    private const float DeckOverlayOffsetY = 0.03f;

    private static readonly Vector3 CameraFollowOffset = new Vector3(0f, 4.8f, -10.2f);
    private const float CameraLookAtHeight = 2.0f;
    private static readonly Vector4 EclipseDirVec = new Vector4(0.0f, 0.19f, 0.982f, 0f);

    private static int collectibleCount;
    private static int enemyCount;
    private static int hazardCount;
    private static int movingPlatformCount;
    private static int validationErrors;
    private static readonly List<PlatformRecord> sightlinePlatforms = new List<PlatformRecord>();

    private struct EclipseMats
    {
        public Material skybox;
        public Material reflectingPool;

        public Material obsidianTop;
        public Material obsidianDark;
        public Material obsidianDeep;
        public Material terracotta;
        public Material terracottaWarm;
        public Material graniteSlab;
        public Material graniteTrim;
        public Material bronzeTrim;

        public Material sunGold;
        public Material coronaGlow;
        public Material coronaAmber;
        public Material violetGlow;
        public Material eclipseViolet;
        public Material checkpointDormant;
        public Material portalGold;

        public Material pysankaClay;
        public Material pysankaGold;
        public Material pysankaViolet;

        public Material hazardFlare;
        public Material hazardCore;
        public Material enemyObsidian;
        public Material enemySolar;
        public Material enemyHeadCap;
        public Material eyeDark;
        public Material eyeGold;

        public Material snailShellGold;
        public Material snailShellDark;
        public Material snailBody;
        public Material distantCitadel;
        public Material distantGoldRim;
        public Material dustGold;
        public Material starViolet;
    }

    private struct EclipseMeshes
    {
        public Mesh steppedOctagon;
        public Mesh obsidianPylon;
        public Mesh coronaRing;
        public Mesh sunDiscRelic;
        public Mesh terracottaUrn;
        public Mesh eclipseBlade;
        public Mesh pysankaSunEgg;
        public Mesh crescentPedestal;
        public Mesh diamondSlab;
        public Mesh twilightLotusPad;
        public Mesh eclipseSnailShell;
        public Mesh starDiamond;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }

    [MenuItem("Dim Time/Build Level 6 (Trypillian Eclipse Citadel)")]
    public static void BuildLevel06()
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
            sightlinePlatforms.Clear();

            EnsureDirectory(ModelsDir);
            EnsureDirectory(MaterialsDir);
            EnsureTagExists("Enemy Body");
            EnsureTagExists("Enemy Head");
            EnsureTagExists("Coin");
            EnsureTagExists("Traps");

            EclipseMeshes meshes = CreateOrLoadMeshes();
            EclipseMats mats = CreateOrLoadMaterials();
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupAtmosphereAndLighting(mats);

            Transform worldRoot = NewGroup("World");
            Transform z1Root = NewGroup("Zone1_EclipseGatewayTerrace", worldRoot);
            Transform z2Root = NewGroup("Zone2_SolarCoronaSpire", worldRoot);
            Transform z3Root = NewGroup("Zone3_TwilightAltarCheckpoint", worldRoot);
            Transform z4Root = NewGroup("Zone4_ShadowCourtyard", worldRoot);
            Transform secretRoot = NewGroup("Zone4_SecretEclipseSnailBranch", worldRoot);
            Transform z5Root = NewGroup("Zone5_CoronaSummit", worldRoot);
            Transform vistaRoot = NewGroup("Backdrop_EclipseCitadelVista", worldRoot);
            Transform sfxRoot = NewGroup("SFX_Sources");

            AudioSource checkpointAudio = CreateSfxSource(sfxRoot, "SFX_Checkpoint", CheckpointSfxPath, 0.76f);
            AudioSource secretAudio = CreateSfxSource(sfxRoot, "SFX_Secret", SecretSfxPath, 0.80f);
            AudioSource respawnAudio = CreateSfxSource(sfxRoot, "SFX_Respawn", RespawnSfxPath, 0.60f);

            // Unified single continuous twilight reflecting pool plane at Y = -1.80f
            CreateUnifiedReflectingPool(worldRoot, mats);

            var jumpLog = new List<string>();
            BuildZone1(z1Root, mats, meshes, jumpLog);
            BuildZone2(z2Root, mats, meshes, jumpLog);
            BuildZone3(z3Root, mats, meshes, checkpointAudio, jumpLog);
            BuildZone4(z4Root, secretRoot, mats, meshes, secretAudio, jumpLog);
            BuildZone5(z5Root, mats, meshes, jumpLog);
            BuildDistantCitadelVista(vistaRoot, mats, meshes);
            CreateTwilightStarParticles(vistaRoot, mats);
            CreateSolarDustParticles(vistaRoot, mats);

            // HUD, Music, Player & Camera
            BuildHud(pixelFont, out Text coinsText);
            CreateBackgroundMusic();
            GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.90f, -1.20f), coinsText, respawnAudio);
            BuildMainCamera(player);

            // Strict automated AGENTS.md compliance checks
            AuditSightlines(worldRoot, jumpLog);
            AuditUnifiedPool(worldRoot, jumpLog);
            AuditDeckOverlays(worldRoot, jumpLog);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                throw new IOException($"Failed to save scene to {ScenePath}");
            }

            AssetDatabase.Refresh();
            UpdateBuildSettings();
            VerifyBuildIndexChain(jumpLog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Level06EclipseCitadelBuilder] Built {ScenePath} successfully! " +
                      $"Collectibles={collectibleCount}, Enemies={enemyCount}, Hazards={hazardCount}, " +
                      $"MovingPlatforms={movingPlatformCount}, ValidationErrors={validationErrors}");

            foreach (string line in jumpLog)
            {
                if (line.StartsWith("FAIL"))
                {
                    Debug.LogError("[Level06 Verify] " + line);
                }
                else
                {
                    Debug.Log("[Level06 Verify] " + line);
                }
            }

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
            Debug.LogError("[Level06EclipseCitadelBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }

    // -------------------------------------------------------------------------
    // ZONE 1: ECLIPSE GATEWAY TERRACE (Z = 0 to 35, Y = 0.0 -> 1.60)
    // Stepped octagonal observatory dais + alternating diamond chevron jumps
    // -------------------------------------------------------------------------
    private static void BuildZone1(Transform root, EclipseMats mats, EclipseMeshes meshes, List<string> log)
    {
        // Grand octagonal golden eclipse entry terrace
        PlatformRecord start = CreateOctagonalTerrace(root, "Z1_SpawnTerrace", new Vector3(0f, 0.00f, 0.0f),
            10.0f, 8.8f, 3.2f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: true);
        PlaceTrypillianUrn(root, new Vector3(-4.1f, 0.00f, 2.8f), 1.0f, mats, meshes);
        PlaceTrypillianUrn(root, new Vector3(4.1f, 0.00f, 2.8f), 1.0f, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(-6.8f, PoolPlaneY, 4.0f), 9.6f, true, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(6.8f, PoolPlaneY, 4.0f), 9.6f, true, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(0f, 1.05f, 3.2f), mats, meshes, 0.0f);

        // Alternating chevron diamond steps (unique zig-zag rhythm!)
        PlatformRecord chevW = CreateDiamondTerrace(root, "Z1_ChevronStep_W", new Vector3(-2.8f, 0.35f, 7.6f),
            4.2f, 4.0f, 3.6f, mats.terracottaWarm, mats.obsidianDark, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-2.8f, 1.40f, 7.6f), mats, meshes, 0.7f);
        ValidateJump(log, "Z1 Spawn -> Chevron W", start, chevW);

        PlatformRecord chevE = CreateDiamondTerrace(root, "Z1_ChevronStep_E", new Vector3(2.8f, 0.70f, 13.0f),
            4.2f, 4.0f, 4.0f, mats.obsidianTop, mats.terracotta, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(2.8f, 1.75f, 13.0f), mats, meshes, 1.4f);
        ValidateJump(log, "Z1 Chevron W -> Chevron E", chevW, chevE);

        // Astrolabe Bridge with first patrolling Solar Sentinel Enemy
        PlatformRecord astro = CreateOctagonalTerrace(root, "Z1_AstrolabeBridge", new Vector3(0.0f, 1.05f, 19.0f),
            6.8f, 4.6f, 4.4f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: false);
        CreatePatrollingSolarEnemy(
            root, "Z1_SolarMask_Bridge", false,
            new[] { new Vector3(-2.3f, 1.05f, 19.0f), new Vector3(2.3f, 1.05f, 19.0f) },
            0.18f, mats, meshes
        );
        CreatePysankaSunCompass(root, new Vector3(-2.6f, 2.15f, 20.6f), mats, meshes, 2.0f);
        CreatePysankaSunCompass(root, new Vector3(2.6f, 2.15f, 20.6f), mats, meshes, 2.6f);
        PlaceSolarBrazier(root, new Vector3(-3.0f, 1.05f, 17.2f), mats, meshes);
        PlaceSolarBrazier(root, new Vector3(3.0f, 1.05f, 17.2f), mats, meshes);
        ValidateJump(log, "Z1 Chevron E -> Astrolabe Bridge", chevE, astro);

        // Twin optional diamond forks (left obsidian, right terracotta)
        PlatformRecord forkW = CreateDiamondTerrace(root, "Z1_SplitDiamond_W", new Vector3(-3.6f, 1.35f, 25.2f),
            4.2f, 4.0f, 4.6f, mats.obsidianTop, mats.terracotta, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-3.6f, 2.40f, 25.2f), mats, meshes, 3.1f);
        ValidateJump(log, "Z1 Astrolabe -> Split Diamond W", astro, forkW);

        PlatformRecord forkE = CreateDiamondTerrace(root, "Z1_SplitDiamond_E", new Vector3(3.6f, 1.35f, 25.2f),
            4.2f, 4.0f, 4.6f, mats.terracottaWarm, mats.obsidianDark, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(3.6f, 2.40f, 25.2f), mats, meshes, 3.7f);
        ValidateJump(log, "Z1 Astrolabe -> Split Diamond E", astro, forkE);

        // Ceremonial Gateway Landing overlooking the towering Solar Corona Spires
        PlatformRecord gate = CreateOctagonalTerrace(root, "Z1_GatewayLanding", new Vector3(0.0f, 1.60f, 31.4f),
            8.4f, 4.8f, 4.8f, mats.obsidianTop, mats.bronzeTrim, mats, meshes, isHeroDial: true);
        PlaceFlankingSunObelisk(root, new Vector3(-5.8f, PoolPlaneY, 32.8f), 12.2f, true, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(5.8f, PoolPlaneY, 32.8f), 12.2f, true, mats, meshes);
        PlaceFloatingSunRelic(root, new Vector3(-6.2f, 7.6f, 36.0f), 1.4f, 0.2f, mats, meshes);
        PlaceFloatingSunRelic(root, new Vector3(6.2f, 7.6f, 36.0f), 1.4f, 1.8f, mats, meshes);
        ValidateJump(log, "Z1 Split Diamond W -> Gateway Landing", forkW, gate);
        ValidateJump(log, "Z1 Split Diamond E -> Gateway Landing", forkE, gate);
    }

    // -------------------------------------------------------------------------
    // ZONE 2: SOLAR CORONA SPIRE (Z = 38 to 82, Y = 1.80 -> 8.20)
    // Vertical S-slalom climbing around corona-ringed obsidian Trypillian spires
    // (strictly off-lane so central 40% sightline corridor is 100% open!)
    // -------------------------------------------------------------------------
    private static void BuildZone2(Transform root, EclipseMats mats, EclipseMeshes meshes, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z1_GatewayLanding", center = new Vector3(0f, 1.60f, 31.4f), halfW = 4.2f, halfD = 2.4f, topY = 1.60f };

        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 3.3f, 36.8f), new Vector3(7.4f, 3.6f, 2.8f),
            "Zone 2 · Solar Corona Spire", "SOLAR CORONA SPIRE", new Color(1.00f, 0.78f, 0.30f, 1f));

        // Monumental off-lane obsidian Trypillian spires wrapped in spinning golden corona rings
        PlaceCoronaSpireHero(root, "CoronaSpire_East", new Vector3(6.4f, PoolPlaneY, 49.0f), 2.1f, 24.0f, 1.0f, mats, meshes);
        PlaceCoronaSpireHero(root, "CoronaSpire_West", new Vector3(-6.4f, PoolPlaneY, 63.0f), 2.2f, 28.0f, -1.0f, mats, meshes);
        PlaceCoronaSpireHero(root, "CoronaGateSpire_West", new Vector3(-9.2f, PoolPlaneY, 79.0f), 2.3f, 26.0f, 0.7f, mats, meshes);
        PlaceCoronaSpireHero(root, "CoronaGateSpire_East", new Vector3(9.2f, PoolPlaneY, 79.0f), 2.3f, 26.0f, -0.7f, mats, meshes);

        // Base landing
        PlatformRecord baseDeck = CreateOctagonalTerrace(root, "Z2_SpireBase", new Vector3(0.0f, 1.80f, 38.0f),
            7.4f, 4.6f, 5.2f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: false);
        PlaceSolarBrazier(root, new Vector3(-3.0f, 1.80f, 39.4f), mats, meshes);
        PlaceSolarBrazier(root, new Vector3(3.0f, 1.80f, 39.4f), mats, meshes);
        ValidateJump(log, "Z1 Gateway -> Z2 Spire Base", prev, baseDeck);

        // West Arc step passing front-west of CoronaSpire_East
        PlatformRecord westArc = CreateDiamondTerrace(root, "Z2_WestArc_1", new Vector3(-3.2f, 2.50f, 44.2f),
            4.8f, 4.2f, 5.8f, mats.terracottaWarm, mats.obsidianDark, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-3.2f, 3.55f, 44.2f), mats, meshes, 0.3f);
        ValidateJump(log, "Z2 Spire Base -> West Arc 1", baseDeck, westArc);

        // Vertical bronze-obsidian lift on West flank (generous dwell pause + nearly flush low stop!)
        PlatformRecord liftWLow = CreateMovingObsidianSlab(
            root, "Z2_CoronaLift_W",
            new Vector3(-3.6f, 2.55f, 49.9f),
            new[] { new Vector3(-3.6f, 2.55f, 49.9f), new Vector3(-3.6f, 4.95f, 49.9f) },
            4.8f, 4.2f, 0.11f, mats.terracotta, mats, meshes,
            waitSeconds: 1.35f
        );
        PlatformRecord liftWHigh = new PlatformRecord { name = liftWLow.name, center = new Vector3(-3.6f, 4.95f, 49.9f), halfW = liftWLow.halfW, halfD = liftWLow.halfD, topY = 4.95f };
        ValidateJump(log, "Z2 West Arc 1 -> Corona Lift W (low)", westArc, liftWLow);

        // West Spinner Perch with Rotating Eclipse Hazard Beam #1 (Rotate.cs)
        PlatformRecord perchW = CreateOctagonalTerrace(root, "Z2_SpinnerPerch_W", new Vector3(-2.0f, 5.10f, 56.4f),
            6.4f, 5.2f, 8.2f, mats.obsidianTop, mats.bronzeTrim, mats, meshes, isHeroDial: true);
        CreateRotatingEclipseBeam(root, "Z2_EclipseBeam_W", new Vector3(-2.0f, 5.10f, 56.4f), 2.25f, 0.24f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-4.2f, 6.15f, 56.4f), mats, meshes, 1.0f);
        CreatePysankaSunCompass(root, new Vector3(0.2f, 6.15f, 56.4f), mats, meshes, 1.6f);
        ValidateJump(log, "Z2 Corona Lift W (high) -> Spinner Perch W", liftWHigh, perchW);

        // Center-East Bridge passing east of CoronaSpire_West with patrolling Solar Enemy
        PlatformRecord midBridge = CreateOctagonalTerrace(root, "Z2_CenterBridge", new Vector3(1.8f, 5.80f, 62.6f),
            6.0f, 4.6f, 8.8f, mats.terracottaWarm, mats.obsidianDark, mats, meshes, isHeroDial: false);
        CreatePatrollingSolarEnemy(
            root, "Z2_SolarSentinel_Mid", true,
            new[] { new Vector3(-0.6f, 5.80f, 62.6f), new Vector3(4.2f, 5.80f, 62.6f) },
            0.21f, mats, meshes
        );
        ValidateJump(log, "Z2 Spinner Perch W -> Center Bridge", perchW, midBridge);

        // Vertical bronze-obsidian lift on East flank (generous dwell pause + nearly flush low stop!)
        PlatformRecord liftELow = CreateMovingObsidianSlab(
            root, "Z2_CoronaLift_E",
            new Vector3(3.6f, 5.85f, 68.4f),
            new[] { new Vector3(3.6f, 5.85f, 68.4f), new Vector3(3.6f, 7.95f, 68.4f) },
            4.8f, 4.2f, 0.11f, mats.sunGold, mats, meshes,
            waitSeconds: 1.35f
        );
        PlatformRecord liftEHigh = new PlatformRecord { name = liftELow.name, center = new Vector3(3.6f, 7.95f, 68.4f), halfW = liftELow.halfW, halfD = liftELow.halfD, topY = 7.95f };
        ValidateJump(log, "Z2 Center Bridge -> Corona Lift E (low)", midBridge, liftELow);

        // East Crown Terrace with counter-rotating Eclipse Hazard Beam #2
        PlatformRecord crownE = CreateOctagonalTerrace(root, "Z2_EastCrownTerrace", new Vector3(1.6f, 8.10f, 74.8f),
            6.4f, 5.2f, 11.2f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: true);
        CreateRotatingEclipseBeam(root, "Z2_EclipseBeam_E", new Vector3(1.6f, 8.10f, 74.8f), 2.25f, -0.28f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-0.6f, 9.15f, 74.8f), mats, meshes, 2.2f);
        CreatePysankaSunCompass(root, new Vector3(3.8f, 9.15f, 74.8f), mats, meshes, 2.8f);
        ValidateJump(log, "Z2 Corona Lift E (high) -> East Crown Terrace", liftEHigh, crownE);

        // Spire Threshold framing entry into Twilight Altar Courtyard
        PlatformRecord threshold = CreateOctagonalTerrace(root, "Z2_SpireThreshold", new Vector3(0.0f, 8.20f, 81.2f),
            8.4f, 5.0f, 11.2f, mats.obsidianTop, mats.bronzeTrim, mats, meshes, isHeroDial: false);
        PlaceTrypillianUrn(root, new Vector3(-3.4f, 8.20f, 82.6f), 1.15f, mats, meshes);
        PlaceTrypillianUrn(root, new Vector3(3.4f, 8.20f, 82.6f), 1.15f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(0f, 9.25f, 81.2f), mats, meshes, 3.3f);
        ValidateJump(log, "Z2 East Crown Terrace -> Spire Threshold", crownE, threshold);
    }

    // -------------------------------------------------------------------------
    // ZONE 3: TWILIGHT ALTAR & CHECKPOINT SHRINE (Z = 85 to 122, Y = 8.2 -> 3.0)
    // Open eclipse courtyard + moving Trypillian granite slabs + "ECLIPSE CITADEL"
    // -------------------------------------------------------------------------
    private static void BuildZone3(Transform root, EclipseMats mats, EclipseMeshes meshes, AudioSource checkpointAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z2_SpireThreshold", center = new Vector3(0f, 8.20f, 81.2f), halfW = 4.2f, halfD = 2.5f, topY = 8.20f };

        // Grand flanking courtyard colonnade obelisks standing far off-lane in the twilight pool
        for (int i = 0; i < 4; i++)
        {
            float z = 88.0f + i * 10.5f;
            float xSpread = 9.8f + (i % 2) * 1.6f;
            PlaceFlankingSunObelisk(root, new Vector3(-xSpread, PoolPlaneY, z), 15.5f + (i % 2) * 2.5f, i % 2 == 0, mats, meshes);
            PlaceFlankingSunObelisk(root, new Vector3(xSpread, PoolPlaneY, z + 0.8f), 16.0f + ((i + 1) % 2) * 2.2f, i % 2 == 1, mats, meshes);
        }

        // Open Checkpoint Shrine Courtyard ("ECLIPSE CITADEL")
        PlatformRecord cp = CreateOctagonalTerrace(root, "Z3_CheckpointCourtyard", new Vector3(0.0f, 8.20f, 89.0f),
            10.6f, 7.6f, 11.4f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: true);
        BuildEclipseCheckpointShrine(root, new Vector3(0.0f, 8.20f, 89.2f), mats, meshes, checkpointAudio);
        ValidateJump(log, "Z2 Threshold -> Z3 Checkpoint Courtyard", prev, cp);

        // Moving Trypillian Granite Slab 1 (lateral shuttle)
        PlatformRecord slab1 = CreateMovingGraniteSlab(
            root, "Z3_GraniteSlab_1",
            new Vector3(-3.0f, 7.20f, 96.4f),
            new[] { new Vector3(-3.0f, 7.20f, 96.4f), new Vector3(3.0f, 7.20f, 96.4f) },
            5.0f, 4.0f, 0.20f, mats, meshes
        );
        PlatformRecord slab1Mid = new PlatformRecord { name = slab1.name, center = new Vector3(0f, 7.20f, 96.4f), halfW = slab1.halfW, halfD = slab1.halfD, topY = 7.20f };
        ValidateJump(log, "Z3 Checkpoint -> Granite Slab 1 (mid)", cp, slab1Mid);

        // Altar Pillar A with patrolling Solar Sentinel
        PlatformRecord pillarA = CreateOctagonalTerrace(root, "Z3_AltarPillar_A", new Vector3(0.0f, 6.20f, 102.6f),
            6.8f, 4.8f, 9.4f, mats.graniteSlab, mats.terracotta, mats, meshes, isHeroDial: false);
        CreatePatrollingSolarEnemy(
            root, "Z3_SolarMask_A", false,
            new[] { new Vector3(-2.3f, 6.20f, 102.6f), new Vector3(2.3f, 6.20f, 102.6f) },
            0.20f, mats, meshes
        );
        CreatePysankaSunCompass(root, new Vector3(-2.4f, 7.25f, 104.2f), mats, meshes, 0.6f);
        CreatePysankaSunCompass(root, new Vector3(2.4f, 7.25f, 104.2f), mats, meshes, 1.3f);
        ValidateJump(log, "Z3 Granite Slab 1 (mid) -> Altar Pillar A", slab1Mid, pillarA);

        // Moving Trypillian Granite Slab 2 (counter-phase lateral shuttle)
        PlatformRecord slab2 = CreateMovingGraniteSlab(
            root, "Z3_GraniteSlab_2",
            new Vector3(2.8f, 5.10f, 108.8f),
            new[] { new Vector3(2.8f, 5.10f, 108.8f), new Vector3(-2.8f, 5.10f, 108.8f) },
            5.0f, 4.0f, 0.22f, mats, meshes
        );
        PlatformRecord slab2Mid = new PlatformRecord { name = slab2.name, center = new Vector3(0f, 5.10f, 108.8f), halfW = slab2.halfW, halfD = slab2.halfD, topY = 5.10f };
        ValidateJump(log, "Z3 Altar Pillar A -> Granite Slab 2 (mid)", pillarA, slab2Mid);

        // Altar Pillar B with Rotating Eclipse Hazard Beam #3
        PlatformRecord pillarB = CreateOctagonalTerrace(root, "Z3_AltarPillar_B", new Vector3(0.0f, 4.10f, 115.0f),
            7.2f, 4.8f, 7.2f, mats.obsidianTop, mats.bronzeTrim, mats, meshes, isHeroDial: true);
        CreateRotatingEclipseBeam(root, "Z3_EclipseBeam_Altar", new Vector3(0.0f, 4.10f, 115.0f), 2.35f, 0.26f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-2.6f, 5.15f, 115.0f), mats, meshes, 2.0f);
        CreatePysankaSunCompass(root, new Vector3(2.6f, 5.15f, 115.0f), mats, meshes, 2.7f);
        ValidateJump(log, "Z3 Granite Slab 2 (mid) -> Altar Pillar B", slab2Mid, pillarB);

        // Descending Courtyard Steps overlooking the reflecting pool
        PlatformRecord steps = CreateOctagonalTerrace(root, "Z3_CourtyardSteps", new Vector3(0.0f, 3.00f, 121.2f),
            7.8f, 4.6f, 6.2f, mats.terracottaWarm, mats.obsidianDark, mats, meshes, isHeroDial: false);
        PlaceSolarBrazier(root, new Vector3(-3.2f, 3.00f, 122.4f), mats, meshes);
        PlaceSolarBrazier(root, new Vector3(3.2f, 3.00f, 122.4f), mats, meshes);
        ValidateJump(log, "Z3 Altar Pillar B -> Courtyard Steps", pillarB, steps);
    }

    // -------------------------------------------------------------------------
    // ZONE 4: SHADOW COURTYARD & SECRET BRANCH (Unified Pool Plane Y = -1.80f)
    // Moving obsidian slabs + optional upper-right terrace to waving Eclipse Snail
    // -------------------------------------------------------------------------
    private static void BuildZone4(Transform root, Transform secretRoot, EclipseMats mats, EclipseMeshes meshes, AudioSource secretAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z3_CourtyardSteps", center = new Vector3(0f, 3.00f, 121.2f), halfW = 3.9f, halfD = 2.3f, topY = 3.00f };

        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 3.4f, 126.6f), new Vector3(8.2f, 3.8f, 2.8f),
            "Zone 4 · Shadow Courtyard", "SHADOW COURTYARD", new Color(0.86f, 0.62f, 1.00f, 1f));

        // Flanking distant courtyard obelisks rising directly out of the unified reflecting pool
        PlaceFlankingSunObelisk(root, new Vector3(-12.5f, PoolPlaneY, 138.0f), 14.0f, false, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(-13.8f, PoolPlaneY, 155.0f), 16.5f, true, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(21.5f, PoolPlaneY, 146.0f), 15.0f, true, mats, meshes);
        PlaceFloatingSunRelic(root, new Vector3(-9.5f, 4.8f, 146.5f), 1.6f, 0.9f, mats, meshes);

        // Pool Entry Dock (branch split right-forward is clearly visible!)
        PlatformRecord dock = CreateOctagonalTerrace(root, "Z4_PoolDock", new Vector3(0.0f, 1.90f, 128.0f),
            8.6f, 5.2f, 5.2f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: true);
        PlaceSolarBrazier(root, new Vector3(-3.6f, 1.90f, 129.6f), mats, meshes);
        // Subtle golden breadcrumb beacon on East edge hinting at the Secret Branch
        PlaceFloatingSunRelic(root, new Vector3(5.8f, 4.1f, 131.6f), 0.72f, 0.4f, mats, meshes);
        ValidateJump(log, "Z3 Courtyard Steps -> Z4 Pool Dock", prev, dock);

        // Moving Obsidian Slab 1
        PlatformRecord s1 = CreateMovingObsidianSlab(
            root, "Z4_ObsidianSlab_1",
            new Vector3(-3.2f, 1.00f, 134.8f),
            new[] { new Vector3(-3.2f, 1.00f, 134.8f), new Vector3(2.4f, 1.00f, 134.8f) },
            4.8f, 4.0f, 0.21f, mats.obsidianTop, mats, meshes
        );
        PlatformRecord s1Mid = new PlatformRecord { name = s1.name, center = new Vector3(-0.4f, 1.00f, 134.8f), halfW = s1.halfW, halfD = s1.halfD, topY = 1.00f };
        ValidateJump(log, "Z4 Pool Dock -> Obsidian Slab 1 (mid)", dock, s1Mid);

        // Obsidian Lotus Island just above the twilight reflecting pool
        PlatformRecord lotus = CreateLotusIsland(root, "Z4_LotusIsle", new Vector3(-2.0f, 0.30f, 141.2f),
            6.8f, 5.4f, mats, meshes);
        CreatePatrollingSolarEnemy(
            root, "Z4_SolarMask_Lotus", true,
            new[] { new Vector3(-4.2f, 0.30f, 141.2f), new Vector3(0.2f, 0.30f, 141.2f) },
            0.22f, mats, meshes
        );
        CreatePysankaSunCompass(root, new Vector3(-2.0f, 1.40f, 142.8f), mats, meshes, 0.8f);
        ValidateJump(log, "Z4 Obsidian Slab 1 (mid) -> Lotus Isle", s1Mid, lotus);

        // Moving Obsidian Slab 2
        PlatformRecord s2 = CreateMovingObsidianSlab(
            root, "Z4_ObsidianSlab_2",
            new Vector3(1.0f, 0.35f, 147.6f),
            new[] { new Vector3(1.0f, 0.35f, 147.6f), new Vector3(-2.8f, 0.35f, 147.6f) },
            4.8f, 4.0f, 0.23f, mats.obsidianDark, mats, meshes
        );
        PlatformRecord s2Mid = new PlatformRecord { name = s2.name, center = new Vector3(-0.9f, 0.35f, 147.6f), halfW = s2.halfW, halfD = s2.halfD, topY = 0.35f };
        ValidateJump(log, "Z4 Lotus Isle -> Obsidian Slab 2 (mid)", lotus, s2Mid);

        // Shadow Island with Rotating Eclipse Hazard Beam #4
        PlatformRecord shadowIsle = CreateLotusIsland(root, "Z4_ShadowIsland", new Vector3(0.0f, 0.55f, 154.0f),
            7.2f, 5.2f, mats, meshes);
        CreateRotatingEclipseBeam(root, "Z4_EclipseBeam_Pool", new Vector3(0.0f, 0.55f, 154.0f), 2.30f, -0.27f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-2.5f, 1.60f, 154.0f), mats, meshes, 1.5f);
        CreatePysankaSunCompass(root, new Vector3(2.5f, 1.60f, 154.0f), mats, meshes, 2.2f);
        ValidateJump(log, "Z4 Obsidian Slab 2 (mid) -> Shadow Island", s2Mid, shadowIsle);

        // Moving Obsidian Slab 3
        PlatformRecord s3 = CreateMovingObsidianSlab(
            root, "Z4_ObsidianSlab_3",
            new Vector3(2.8f, 0.90f, 160.4f),
            new[] { new Vector3(2.8f, 0.90f, 160.4f), new Vector3(-2.4f, 0.90f, 160.4f) },
            4.8f, 4.0f, 0.22f, mats.obsidianTop, mats, meshes
        );
        PlatformRecord s3Mid = new PlatformRecord { name = s3.name, center = new Vector3(0.2f, 0.90f, 160.4f), halfW = s3.halfW, halfD = s3.halfD, topY = 0.90f };
        ValidateJump(log, "Z4 Shadow Island -> Obsidian Slab 3 (mid)", shadowIsle, s3Mid);

        // Exit Merge Dock
        PlatformRecord exitDock = CreateOctagonalTerrace(root, "Z4_ExitDock", new Vector3(0.0f, 1.45f, 166.8f),
            9.0f, 5.6f, 4.8f, mats.obsidianTop, mats.bronzeTrim, mats, meshes, isHeroDial: true);
        PlaceTrypillianUrn(root, new Vector3(-3.8f, 1.45f, 168.4f), 1.0f, mats, meshes);
        PlaceTrypillianUrn(root, new Vector3(3.8f, 1.45f, 168.4f), 1.0f, mats, meshes);
        ValidateJump(log, "Z4 Obsidian Slab 3 (mid) -> Exit Dock", s3Mid, exitDock);

        // ---- OPTIONAL UPPER-RIGHT SECRET BRANCH: WAVING ECLIPSE SNAIL ----
        PlatformRecord sec1 = CreateDiamondTerrace(secretRoot, "Z4_SecretStep_1", new Vector3(8.0f, 2.75f, 133.4f),
            4.6f, 4.0f, 6.0f, mats.terracottaWarm, mats.sunGold, mats, meshes);
        CreatePysankaSunCompass(secretRoot, new Vector3(8.0f, 3.80f, 133.4f), mats, meshes, 0.2f);
        ValidateJump(log, "Z4 Pool Dock -> Secret Step 1", dock, sec1);

        PlatformRecord secLiftLow = CreateMovingObsidianSlab(
            secretRoot, "Z4_SecretLift",
            new Vector3(10.6f, 2.80f, 139.0f),
            new[] { new Vector3(10.6f, 2.80f, 139.0f), new Vector3(10.6f, 4.95f, 139.0f) },
            4.6f, 4.0f, 0.11f, mats.sunGold, mats, meshes,
            waitSeconds: 1.35f
        );
        PlatformRecord secLiftHigh = new PlatformRecord { name = secLiftLow.name, center = new Vector3(10.6f, 4.95f, 139.0f), halfW = secLiftLow.halfW, halfD = secLiftLow.halfD, topY = 4.95f };
        ValidateJump(log, "Z4 Secret Step 1 -> Secret Lift (low)", sec1, secLiftLow);

        PlatformRecord sec2 = CreateDiamondTerrace(secretRoot, "Z4_SecretTerrace_2", new Vector3(12.6f, 5.10f, 144.8f),
            4.8f, 4.2f, 8.2f, mats.terracottaWarm, mats.obsidianDark, mats, meshes);
        CreatePysankaSunCompass(secretRoot, new Vector3(12.6f, 6.15f, 144.8f), mats, meshes, 0.9f);
        ValidateJump(log, "Z4 Secret Lift (high) -> Secret Terrace 2", secLiftHigh, sec2);

        // Secret Sanctuary with Waving Eclipse Snail Easter Egg + 5 Bonus Pysanka Gems
        PlatformRecord snailTerrace = CreateOctagonalTerrace(secretRoot, "Z4_EclipseSnailSanctuary", new Vector3(13.8f, 5.50f, 151.8f),
            7.4f, 6.8f, 8.8f, mats.obsidianTop, mats.sunGold, mats, meshes, isHeroDial: true);
        BuildWavingEclipseSnail(secretRoot, new Vector3(14.0f, 5.50f, 152.2f), mats, meshes, secretAudio);

        // Crescent arc of 5 bonus Pysanka Sun Gems flanking left & right (leaving snail fully visible!)
        float[] gemAngles = { -1.95f, -1.25f, 0.0f, 1.25f, 1.95f };
        for (int i = 0; i < gemAngles.Length; i++)
        {
            float angle = gemAngles[i];
            float dist = (i == 2) ? 2.95f : 2.75f;
            float zOff = (i == 2) ? 2.25f : Mathf.Cos(angle) * dist * 0.65f;
            Vector3 gemPos = new Vector3(14.0f + Mathf.Sin(angle) * dist, 6.45f, 152.2f + zOff);
            CreateBonusEclipseGem(secretRoot, gemPos, i % 2 == 0 ? mats.sunGold : mats.violetGlow, mats, meshes, i * 0.6f);
        }
        ValidateJump(log, "Z4 Secret Terrace 2 -> Eclipse Snail Sanctuary", sec2, snailTerrace);

        // Smooth forward descending return path back onto Z4_ExitDock (no backtracking!)
        PlatformRecord ret1 = CreateDiamondTerrace(secretRoot, "Z4_SecretReturn_1", new Vector3(10.6f, 4.20f, 157.8f),
            4.4f, 3.8f, 7.4f, mats.terracottaWarm, mats.obsidianDark, mats, meshes);
        PlatformRecord ret2 = CreateDiamondTerrace(secretRoot, "Z4_SecretReturn_2", new Vector3(7.4f, 2.85f, 162.8f),
            4.4f, 3.8f, 6.0f, mats.obsidianTop, mats.terracotta, mats, meshes);
        CreatePysankaSunCompass(secretRoot, new Vector3(10.6f, 5.25f, 157.8f), mats, meshes, 1.7f);
        ValidateJump(log, "Z4 Eclipse Snail Sanctuary -> Return 1", snailTerrace, ret1);
        ValidateJump(log, "Z4 Return 1 -> Return 2", ret1, ret2);
        ValidateJump(log, "Z4 Return 2 -> Exit Dock", ret2, exitDock);
    }

    // -------------------------------------------------------------------------
    // ZONE 5: CORONA SUMMIT & FINISH ARCH (Z = 170 to 220, Y = 1.45 -> 8.20)
    // Stepped ziggurat ascent beneath the blazing total solar eclipse disc
    // -------------------------------------------------------------------------
    private static void BuildZone5(Transform root, EclipseMats mats, EclipseMeshes meshes, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z4_ExitDock", center = new Vector3(0f, 1.45f, 166.8f), halfW = 4.5f, halfD = 2.8f, topY = 1.45f };

        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 3.8f, 171.8f), new Vector3(7.4f, 3.8f, 2.8f),
            "Zone 5 · Corona Summit", "CORONA SUMMIT", new Color(1.00f, 0.85f, 0.36f, 1f));

        // Flanking monumental ascent obelisks far off-lane
        PlaceCoronaSpireHero(root, "SummitObelisk_West", new Vector3(-11.2f, PoolPlaneY, 192.0f), 2.4f, 29.0f, 0.9f, mats, meshes);
        PlaceCoronaSpireHero(root, "SummitObelisk_East", new Vector3(11.2f, PoolPlaneY, 192.0f), 2.4f, 29.0f, -0.9f, mats, meshes);

        // Approach Terrace
        PlatformRecord approach = CreateOctagonalTerrace(root, "Z5_SummitApproach", new Vector3(0.0f, 2.00f, 173.4f),
            7.4f, 4.8f, 5.2f, mats.terracottaWarm, mats.obsidianDark, mats, meshes, isHeroDial: false);
        CreatePysankaSunCompass(root, new Vector3(0f, 3.05f, 173.4f), mats, meshes, 0.4f);
        ValidateJump(log, "Z4 Exit Dock -> Z5 Summit Approach", prev, approach);

        // Vertical Golden-Obsidian Summit Lift (generous dwell pause + nearly flush low stop!)
        PlatformRecord sumLiftLow = CreateMovingObsidianSlab(
            root, "Z5_SummitLift",
            new Vector3(0.0f, 2.05f, 179.4f),
            new[] { new Vector3(0.0f, 2.05f, 179.4f), new Vector3(0.0f, 4.80f, 179.4f) },
            5.0f, 4.2f, 0.11f, mats.sunGold, mats, meshes,
            waitSeconds: 1.35f
        );
        PlatformRecord sumLiftHigh = new PlatformRecord { name = sumLiftLow.name, center = new Vector3(0.0f, 4.80f, 179.4f), halfW = sumLiftLow.halfW, halfD = sumLiftLow.halfD, topY = 4.80f };
        ValidateJump(log, "Z5 Summit Approach -> Summit Lift (low)", approach, sumLiftLow);

        // Gauntlet Spinner Terrace with fastest Rotating Eclipse Hazard Beam #5
        PlatformRecord gauntlet = CreateOctagonalTerrace(root, "Z5_EclipseGauntletDeck", new Vector3(0.0f, 5.00f, 185.8f),
            7.4f, 5.6f, 8.2f, mats.obsidianTop, mats.bronzeTrim, mats, meshes, isHeroDial: true);
        CreateRotatingEclipseBeam(root, "Z5_EclipseBeam_Summit", new Vector3(0.0f, 5.00f, 185.8f), 2.38f, 0.34f, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-2.6f, 6.05f, 185.8f), mats, meshes, 1.1f);
        CreatePysankaSunCompass(root, new Vector3(2.6f, 6.05f, 185.8f), mats, meshes, 1.9f);
        ValidateJump(log, "Z5 Summit Lift (high) -> Eclipse Gauntlet Deck", sumLiftHigh, gauntlet);

        // Alternating Ziggurat Diamond Steps
        PlatformRecord zigW = CreateDiamondTerrace(root, "Z5_ZigguratStep_W", new Vector3(-3.0f, 5.80f, 192.0f),
            4.6f, 4.0f, 8.8f, mats.terracottaWarm, mats.obsidianDark, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(-3.0f, 6.85f, 192.0f), mats, meshes, 2.5f);
        ValidateJump(log, "Z5 Gauntlet -> Ziggurat Step W", gauntlet, zigW);

        PlatformRecord zigE = CreateDiamondTerrace(root, "Z5_ZigguratStep_E", new Vector3(3.0f, 6.60f, 197.4f),
            4.6f, 4.0f, 9.6f, mats.obsidianTop, mats.terracotta, mats, meshes);
        CreatePysankaSunCompass(root, new Vector3(3.0f, 7.65f, 197.4f), mats, meshes, 3.1f);
        ValidateJump(log, "Z5 Ziggurat Step W -> Ziggurat Step E", zigW, zigE);

        // Twin Solar Sentinel Guard Terrace
        PlatformRecord guard = CreateOctagonalTerrace(root, "Z5_GuardTerrace", new Vector3(0.0f, 7.40f, 203.6f),
            8.4f, 5.4f, 10.6f, mats.obsidianTop, mats.terracotta, mats, meshes, isHeroDial: false);
        CreatePatrollingSolarEnemy(
            root, "Z5_SummitSentinel_L", true,
            new[] { new Vector3(-3.3f, 7.40f, 202.8f), new Vector3(-0.3f, 7.40f, 202.8f) },
            0.23f, mats, meshes
        );
        CreatePatrollingSolarEnemy(
            root, "Z5_SummitSentinel_R", false,
            new[] { new Vector3(3.3f, 7.40f, 204.4f), new Vector3(0.3f, 7.40f, 204.4f) },
            0.25f, mats, meshes
        );
        PlaceSolarBrazier(root, new Vector3(-3.6f, 7.40f, 205.4f), mats, meshes);
        PlaceSolarBrazier(root, new Vector3(3.6f, 7.40f, 205.4f), mats, meshes);
        ValidateJump(log, "Z5 Ziggurat Step E -> Guard Terrace", zigE, guard);

        // Grand Corona Summit Plaza & Open-Sightline Finish Arch framing the Total Solar Eclipse!
        PlatformRecord plaza = CreateOctagonalTerrace(root, "Z5_CoronaSummitPlaza", new Vector3(0.0f, 8.20f, 213.6f),
            13.4f, 11.2f, 11.6f, mats.obsidianTop, mats.sunGold, mats, meshes, isHeroDial: true);
        PlaceTrypillianUrn(root, new Vector3(-5.2f, 8.20f, 209.6f), 1.35f, mats, meshes);
        PlaceTrypillianUrn(root, new Vector3(5.2f, 8.20f, 209.6f), 1.35f, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(-5.8f, 8.20f, 216.2f), 7.8f, true, mats, meshes);
        PlaceFlankingSunObelisk(root, new Vector3(5.8f, 8.20f, 216.2f), 7.8f, true, mats, meshes);
        BuildCoronaFinishArch(root, new Vector3(0.0f, 8.20f, 215.2f), mats, meshes);
        ValidateJump(log, "Z5 Guard Terrace -> Corona Summit Plaza", guard, plaza);
    }

    // -------------------------------------------------------------------------
    // ARCHITECTURE, UNIFIED POOL & PROPS
    // -------------------------------------------------------------------------
    private static void CreateUnifiedReflectingPool(Transform parent, EclipseMats mats)
    {
        GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Plane);
        pool.name = "EclipseReflectingPool_Unified";
        pool.transform.SetParent(parent, false);
        pool.transform.position = new Vector3(0f, PoolPlaneY, 108f);
        pool.transform.localScale = new Vector3(120f, 1f, 120f); // 1200m x 1200m continuous single surface
        Collider c = pool.GetComponent<Collider>();
        if (c != null) UnityEngine.Object.DestroyImmediate(c);
        MeshRenderer mr = pool.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mats.reflectingPool;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private static PlatformRecord CreateOctagonalTerrace(
        Transform parent,
        string name,
        Vector3 center,
        float width,
        float depth,
        float supportHeight,
        Material topMat,
        Material rimMat,
        EclipseMats mats,
        EclipseMeshes meshes,
        bool isHeroDial)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.56f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        // Flat top deck slab strictly at local Y = 0
        CreateMeshChild(root.transform, "DeckTop", PrimitiveType.Cube,
            new Vector3(0f, -0.15f, 0f), new Vector3(width, 0.30f, depth), topMat);

        // Stepped Trypillian rim molding
        CreateMeshChild(root.transform, "DeckRim", PrimitiveType.Cube,
            new Vector3(0f, -0.44f, 0f), new Vector3(width * 1.05f, 0.28f, depth * 1.05f), rimMat);

        // Stepped octagonal ziggurat obsidian underside
        CreateCustomMeshChild(root.transform, "OctagonPlinth", meshes.steppedOctagon,
            new Vector3(0f, -0.56f, 0f), new Vector3(width * 0.56f, supportHeight, depth * 0.56f), mats.obsidianDeep);

        // Explicit +0.03f vertical deck overlays (ZERO Z-fighting!)
        if (isHeroDial)
        {
            float ringSize = Mathf.Min(width, depth) * 0.64f;
            PlaceDeckOverlay(root.transform, "TerracottaInlayOverlay", Vector3.zero,
                new Vector2(ringSize * 0.90f, ringSize * 0.90f), mats.terracotta)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            PlaceDeckOverlay(root.transform, "SolarDialOverlay", Vector3.zero,
                new Vector2(ringSize * 0.56f, ringSize * 0.56f), mats.bronzeTrim, 0.012f);
            PlaceDeckOverlay(root.transform, "ObsidianCoreOverlay", Vector3.zero,
                new Vector2(ringSize * 0.34f, ringSize * 0.34f), mats.obsidianTop, 0.024f)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }
        else
        {
            PlaceDeckOverlay(root.transform, "ObsidianTrimOverlay", Vector3.zero,
                new Vector2(width * 0.62f, depth * 0.52f), mats.graniteTrim);
        }

        var rec = new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
        sightlinePlatforms.Add(rec);
        return rec;
    }

    private static PlatformRecord CreateDiamondTerrace(
        Transform parent,
        string name,
        Vector3 center,
        float width,
        float depth,
        float supportHeight,
        Material topMat,
        Material rimMat,
        EclipseMats mats,
        EclipseMeshes meshes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.56f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        CreateCustomMeshChild(root.transform, "DiamondDeck", meshes.diamondSlab,
            new Vector3(0f, 0f, 0f), new Vector3(width * 0.56f, 0.56f, depth * 0.56f), topMat);

        CreateCustomMeshChild(root.transform, "DiamondRim", meshes.diamondSlab,
            new Vector3(0f, -0.26f, 0f), new Vector3(width * 0.60f, 0.34f, depth * 0.60f), rimMat);

        CreateCustomMeshChild(root.transform, "DiamondPlinth", meshes.steppedOctagon,
            new Vector3(0f, -0.58f, 0f), new Vector3(width * 0.44f, supportHeight, depth * 0.44f), mats.obsidianDeep);

        // Explicit +0.03f rotated diamond inlay
        PlaceDeckOverlay(root.transform, "DiamondGoldOverlay", Vector3.zero,
            new Vector2(width * 0.46f, depth * 0.46f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        var rec = new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
        sightlinePlatforms.Add(rec);
        return rec;
    }

    private static PlatformRecord CreateLotusIsland(
        Transform parent,
        string name,
        Vector3 center,
        float width,
        float depth,
        EclipseMats mats,
        EclipseMeshes meshes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.54f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        // Scalloped dark-obsidian stone lotus terrace resting directly into the unified reflecting pool
        CreateCustomMeshChild(root.transform, "LotusPadStone", meshes.twilightLotusPad,
            Vector3.zero, new Vector3(width * 0.52f, 0.56f, depth * 0.52f), mats.obsidianTop);
        CreateCustomMeshChild(root.transform, "LotusRootPlinth", meshes.steppedOctagon,
            new Vector3(0f, -0.45f, 0f), new Vector3(width * 0.42f, 2.2f, depth * 0.42f), mats.obsidianDeep);

        PlaceDeckOverlay(root.transform, "LotusGoldOverlay", Vector3.zero,
            new Vector2(width * 0.44f, depth * 0.44f), mats.eclipseViolet)
            .transform.localRotation = Quaternion.Euler(0f, 22.5f, 0f);
        PlaceDeckOverlay(root.transform, "LotusSunOverlay", Vector3.zero,
            new Vector2(width * 0.24f, depth * 0.24f), mats.sunGold, 0.012f);

        var rec = new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
        sightlinePlatforms.Add(rec);
        return rec;
    }

    private static PlatformRecord CreateMovingGraniteSlab(
        Transform parent,
        string name,
        Vector3 startPos,
        Vector3[] waypoints,
        float width,
        float depth,
        float speed,
        EclipseMats mats,
        EclipseMeshes meshes,
        float waitSeconds = 0.45f)
    {
        return CreateMovingPlatformCore(parent, name, startPos, waypoints, width, depth, speed,
            waitSeconds, mats.graniteSlab, mats.terracotta, mats.sunGold, mats, meshes);
    }

    private static PlatformRecord CreateMovingObsidianSlab(
        Transform parent,
        string name,
        Vector3 startPos,
        Vector3[] waypoints,
        float width,
        float depth,
        float speed,
        Material deckMat,
        EclipseMats mats,
        EclipseMeshes meshes,
        float waitSeconds = 0.45f)
    {
        return CreateMovingPlatformCore(parent, name, startPos, waypoints, width, depth, speed,
            waitSeconds, deckMat, mats.bronzeTrim, mats.coronaGlow, mats, meshes);
    }

    private static PlatformRecord CreateMovingPlatformCore(
        Transform parent,
        string name,
        Vector3 startPos,
        Vector3[] waypoints,
        float width,
        float depth,
        float speed,
        float waitSeconds,
        Material deckMat,
        Material trimMat,
        Material accentMat,
        EclipseMats mats,
        EclipseMeshes meshes)
    {
        movingPlatformCount++;
        GameObject rig = new GameObject(name + "_Rig");
        rig.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(rig.transform, waypoints);

        GameObject plat = new GameObject(name);
        plat.transform.SetParent(rig.transform);
        plat.transform.position = startPos;
        plat.layer = GroundLayer;

        BoxCollider col = plat.AddComponent<BoxCollider>();
        col.size = new Vector3(width, 0.52f, depth);
        col.center = new Vector3(0f, -0.26f, 0f);

        WaypointFollower wf = plat.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed, waitSeconds);
        plat.AddComponent<StickyPlatform>();

        // Slightly fuller octagonal slab visual (0.56 vs 0.53) so flat sides cleanly enclose the collider perimeter
        CreateCustomMeshChild(plat.transform, "AstrolabeSlabBody", meshes.diamondSlab,
            Vector3.zero, new Vector3(width * 0.56f, 0.54f, depth * 0.56f), deckMat);
        CreateCustomMeshChild(plat.transform, "SlabUnderTrim", meshes.diamondSlab,
            new Vector3(0f, -0.30f, 0f), new Vector3(width * 0.49f, 0.24f, depth * 0.49f), trimMat);

        // Explicit +0.03f vertical deck overlay
        PlaceDeckOverlay(plat.transform, "MovingSlabOverlay", Vector3.zero,
            new Vector2(width * 0.52f, depth * 0.46f), accentMat)
            .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Twin glowing corner beacons outside center walking lane
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(plat.transform, $"SlabCorner_{side}", PrimitiveType.Cube,
                new Vector3(side * (width * 0.43f), 0.14f, 0f), new Vector3(0.24f, 0.24f, 0.24f), mats.coronaGlow)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 45f);
        }

        return new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
    }

    private static GameObject PlaceDeckOverlay(Transform parent, string name, Vector3 xzOffset, Vector2 sizeXZ, Material mat, float extraY = 0f)
    {
        return CreateMeshChild(parent, name, PrimitiveType.Cube,
            new Vector3(xzOffset.x, DeckOverlayOffsetY + extraY, xzOffset.z),
            new Vector3(sizeXZ.x, 0.024f, sizeXZ.y),
            mat);
    }

    private static void BuildEclipseCheckpointShrine(Transform parent, Vector3 basePos, EclipseMats mats, EclipseMeshes meshes, AudioSource sfx)
    {
        GameObject shrine = new GameObject("EclipseCheckpointShrine");
        shrine.transform.SetParent(parent);
        shrine.transform.position = basePos;

        // Raised circular obsidian altar dais with +0.03f glowing rune sigil overlay (NO blocking arch above Dim!)
        CreateMeshChild(shrine.transform, "AltarDais", PrimitiveType.Cylinder,
            new Vector3(0f, 0.10f, 0f), new Vector3(5.6f, 0.10f, 5.6f), mats.obsidianDark);
        GameObject floorSigil = PlaceDeckOverlay(shrine.transform, "CheckpointSigilOverlay", Vector3.zero,
            new Vector2(3.1f, 3.1f), mats.checkpointDormant, 0.20f);
        floorSigil.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        var glowRenderers = new List<Renderer> { floorSigil.GetComponent<Renderer>() };

        // Twin flanking off-lane crescent altar pylons (X = ±3.8m, central corridor wide open!)
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.8f;
            CreateCustomMeshChild(shrine.transform, $"AltarPylon_{side}", meshes.obsidianPylon,
                new Vector3(x, 0.10f, 0.4f), new Vector3(0.68f, 4.4f, 0.68f), mats.obsidianDark);
            GameObject orb = CreateSunDiscMedallion(shrine.transform, $"AltarOrb_{side}",
                new Vector3(x, 5.20f, 0.4f), 0.72f, mats.checkpointDormant, mats.bronzeTrim, meshes);
            AddAmbientSpin(orb, new Vector3(0f, 54f * side, 0f), 0.14f);
            // Register inner glowing discs for activation swap
            foreach (Renderer r in orb.GetComponentsInChildren<Renderer>())
            {
                if (r.name == "DiscCore") glowRenderers.Add(r);
            }

            // Sculpted horizontal crescent cradle neatly directly beneath the orb (zero clipping!)
            GameObject cradle = CreateCustomMeshChild(shrine.transform, $"AltarCrescent_{side}", meshes.crescentPedestal,
                new Vector3(x, 4.92f, 0.4f), new Vector3(0.84f, 0.84f, 0.84f), mats.bronzeTrim);
            cradle.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        }

        GameObject spawnPt = new GameObject("CheckpointSpawnPoint");
        spawnPt.transform.SetParent(shrine.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 1.05f, 0f);

        GameObject label = CreateWorldPopupText(shrine.transform, "ECLIPSE CITADEL",
            new Vector3(0f, 3.6f, 1.2f), new Color(1.00f, 0.84f, 0.34f, 1f), 0.14f);
        label.SetActive(false);

        GameObject trigObj = new GameObject("CheckpointTrigger");
        trigObj.transform.SetParent(shrine.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(8.6f, 3.6f, 5.6f);
        col.center = new Vector3(0f, 1.6f, 0f);

        Level06TriggerEvent evt = trigObj.AddComponent<Level06TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Zone 3 · Twilight Altar & Checkpoint";
        so.FindProperty("popupMessage").stringValue = "ECLIPSE CITADEL";
        so.FindProperty("popupColor").colorValue = new Color(1.00f, 0.84f, 0.34f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.0f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = spawnPt.transform;
        so.FindProperty("activatedColor").colorValue = new Color(1.00f, 0.84f, 0.28f, 1f);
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

    private static void BuildWavingEclipseSnail(Transform parent, Vector3 basePos, EclipseMats mats, EclipseMeshes meshes, AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("Secret_WavingEclipseSnail");
        snailRoot.transform.SetParent(parent);
        snailRoot.transform.position = basePos;

        // Golden-obsidian sanctuary pedestal
        CreateMeshChild(snailRoot.transform, "SnailPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(3.4f, 0.14f, 3.4f), mats.obsidianDark);
        PlaceDeckOverlay(snailRoot.transform, "SnailSunOverlay", Vector3.zero,
            new Vector2(2.1f, 2.1f), mats.sunGold, 0.28f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Turn the friendly Eclipse Snail toward approaching players
        GameObject bodyRig = new GameObject("EclipseSnailBodyRig");
        bodyRig.transform.SetParent(snailRoot.transform, false);
        bodyRig.transform.localPosition = new Vector3(0f, 0.30f, 0f);
        bodyRig.transform.localRotation = Quaternion.Euler(0f, 198f, 0f);
        bodyRig.transform.localScale = Vector3.one * 1.48f;

        // Soft glowing violet-obsidian body cushion
        CreateMeshChild(bodyRig.transform, "SnailBody", PrimitiveType.Capsule,
            new Vector3(0f, 0.18f, 0.08f), new Vector3(0.46f, 0.44f, 0.62f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Head dome
        CreateMeshChild(bodyRig.transform, "SnailHead", PrimitiveType.Sphere,
            new Vector3(0f, 0.34f, 0.42f), new Vector3(0.44f, 0.38f, 0.44f), mats.snailBody);

        // Unique ribbed spiral Eclipse Nautilus Shell with golden eclipse band
        GameObject shell = CreateCustomMeshChild(bodyRig.transform, "EclipseShell", meshes.eclipseSnailShell,
            new Vector3(0f, 0.56f, -0.18f), new Vector3(0.68f, 0.68f, 0.68f), mats.snailShellDark);
        shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject shellBand = CreateCustomMeshChild(bodyRig.transform, "ShellCoronaBand", meshes.coronaRing,
            new Vector3(0f, 0.58f, -0.22f), new Vector3(0.46f, 0.46f, 0.46f), mats.snailShellGold);
        shellBand.transform.localRotation = Quaternion.Euler(0f, 90f, 20f);
        AddPulseGlow(shellBand, 2.2f, 0.05f, 0.4f);

        // Tiny glowing Trypillian sun-crown atop shell
        CreateSunDiscMedallion(bodyRig.transform, "SolarCrownRelic",
            new Vector3(0f, 1.12f, -0.18f), 0.24f, mats.sunGold, mats.obsidianDark, meshes);

        // Friendly golden eyes on stalks
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(bodyRig.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 0.14f, 0.66f, 0.46f), new Vector3(0.06f, 0.18f, 0.06f), mats.snailBody);
            CreateMeshChild(bodyRig.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f, 0.82f, 0.48f), new Vector3(0.14f, 0.14f, 0.14f), mats.eyeDark);
            CreateMeshChild(bodyRig.transform, $"EyeGlint_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f + 0.03f, 0.85f, 0.54f), new Vector3(0.05f, 0.05f, 0.05f), mats.eyeGold);
        }

        // Animated waving golden eclipse flipper!
        GameObject wavePivot = new GameObject("WavingEclipseFlipper");
        wavePivot.transform.SetParent(bodyRig.transform, false);
        wavePivot.transform.localPosition = new Vector3(0.25f, 0.36f, 0.34f);
        CreateMeshChild(wavePivot.transform, "Flipper", PrimitiveType.Capsule,
            new Vector3(0.11f, 0.14f, 0.03f), new Vector3(0.09f, 0.23f, 0.09f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        CreateMeshChild(wavePivot.transform, "EclipseMitten", PrimitiveType.Sphere,
            new Vector3(0.19f, 0.28f, 0.04f), new Vector3(0.14f, 0.14f, 0.14f), mats.sunGold);

        Level03AmbientMotion wave = wavePivot.AddComponent<Level03AmbientMotion>();
        SerializedObject wso = new SerializedObject(wave);
        wso.FindProperty("swayEulerAmplitude").vector3Value = new Vector3(0f, 0f, 38f);
        wso.FindProperty("swayFrequency").floatValue = 5.6f;
        wso.ApplyModifiedPropertiesWithoutUndo();

        // Floating discovery label + trigger
        GameObject label = CreateWorldPopupText(snailRoot.transform, "ECLIPSE SNAIL!",
            new Vector3(0f, 2.35f, 0f), new Color(1.00f, 0.84f, 0.34f, 1f), 0.14f);
        label.SetActive(false);

        GameObject trigObj = new GameObject("EclipseSnailSecretTrigger");
        trigObj.transform.SetParent(snailRoot.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(7.0f, 3.6f, 6.4f);
        col.center = new Vector3(0f, 1.5f, 0f);

        Level06TriggerEvent evt = trigObj.AddComponent<Level06TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "SECRET: WAVING ECLIPSE SNAIL!";
        so.FindProperty("popupColor").colorValue = new Color(1.00f, 0.84f, 0.36f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildCoronaFinishArch(Transform parent, Vector3 baseCenter, EclipseMats mats, EclipseMeshes meshes)
    {
        // OPEN-SIGHTLINE FINISH PORTAL: twin flanking obsidian obelisk pylons at X = ±4.1m, ZERO lintel beam or ring blocking Dim!
        GameObject arch = new GameObject("CoronaSummit_FinishArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        // Stepped golden obsidian summit dais (+0.03f trimmed overlay)
        CreateMeshChild(arch.transform, "SummitDais", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(6.8f, 0.12f, 6.8f), mats.obsidianDark);
        PlaceDeckOverlay(arch.transform, "SummitPortalOverlay", Vector3.zero,
            new Vector2(3.8f, 3.8f), mats.portalGold, 0.24f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 4.10f;
            CreateCustomMeshChild(arch.transform, $"FinishPylon_{side}", meshes.obsidianPylon,
                new Vector3(x, 0.12f, 0f), new Vector3(1.18f, 6.2f, 1.18f), mats.obsidianDark);
            GameObject sunBeacon = CreateSunDiscMedallion(arch.transform, $"FinishSunBeacon_{side}",
                new Vector3(x, 7.05f, 0f), 1.02f, mats.sunGold, mats.obsidianDark, meshes);
            AddAmbientSpin(sunBeacon, new Vector3(0f, 58f * side, 0f), 0.18f);
            AddPulseGlow(sunBeacon, 2.0f, 0.05f, side * 0.6f);

            // Narrow vertical golden light veil flanking inner edge (central 6.4m wide open!)
            GameObject veil = CreateMeshChild(arch.transform, $"CoronaVeil_{side}", PrimitiveType.Cube,
                new Vector3(side * 3.15f, 2.9f, 0f), new Vector3(0.20f, 5.2f, 0.20f), mats.portalGold);
            veil.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Finish trigger using existing Finish.cs targeting Level07 (also buildIndex 6 + 1 = index 7!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(arch.transform, false);
        finish.transform.localPosition = new Vector3(0f, 2.1f, 0.2f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6.2f, 4.2f, 3.0f);
        Finish finishComp = finish.AddComponent<Finish>();
        SerializedObject fso = new SerializedObject(finishComp);
        SerializedProperty targetProp = fso.FindProperty("targetSceneName");
        if (targetProp != null)
        {
            targetProp.stringValue = "Level07";
        }
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Sleek floating golden astrolabe diamond positioned cleanly beneath the eclipse disc (leaving the pitch-black eclipse orb pristine!)
        GameObject crown = CreateCustomMeshChild(finish.transform, "FinishSolarBeacon", meshes.starDiamond,
            new Vector3(0f, 1.35f, 0f), new Vector3(0.95f, 1.35f, 0.95f), mats.sunGold);
        AddAmbientSpin(crown, new Vector3(0f, 82f, 0f), 0.20f);
        GameObject crownRing = CreateCustomMeshChild(crown.transform, "FinishBeaconRing", meshes.coronaRing,
            Vector3.zero, new Vector3(0.88f, 0.88f, 0.88f), mats.coronaGlow);
        crownRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // -------------------------------------------------------------------------
    // COLLECTIBLES, ENEMIES & HAZARDS
    // -------------------------------------------------------------------------
    private static void CreatePysankaSunCompass(Transform parent, Vector3 pos, EclipseMats mats, EclipseMeshes meshes, float phase)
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
        AddAmbientSpin(visual, new Vector3(0f, 72f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "EggBody", meshes.pysankaSunEgg,
            Vector3.zero, new Vector3(0.46f, 0.56f, 0.46f), mats.pysankaClay);

        GameObject outerRing = CreateCustomMeshChild(visual.transform, "SunCompassRingA", meshes.coronaRing,
            Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), mats.pysankaGold);
        outerRing.transform.localRotation = Quaternion.Euler(28f, 0f, 18f);

        GameObject innerRing = CreateCustomMeshChild(visual.transform, "SunCompassRingB", meshes.coronaRing,
            Vector3.zero, new Vector3(0.42f, 0.42f, 0.42f), mats.violetGlow);
        innerRing.transform.localRotation = Quaternion.Euler(-34f, 65f, 0f);
    }

    private static void CreateBonusEclipseGem(Transform parent, Vector3 pos, Material gemMat, EclipseMats mats, EclipseMeshes meshes, float phase)
    {
        collectibleCount++;
        GameObject obj = new GameObject($"EclipseGemBonus_{collectibleCount:00}");
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.tag = "Coin";

        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.66f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(obj.transform, false);
        AddAmbientBobAndSway(visual, 0.18f, 2.5f, Vector3.zero, 1f, phase);
        AddAmbientSpin(visual, new Vector3(0f, 92f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "GemEgg", meshes.pysankaSunEgg,
            Vector3.zero, new Vector3(0.38f, 0.48f, 0.38f), gemMat);
        GameObject halo = CreateCustomMeshChild(visual.transform, "GemCoronaHalo", meshes.coronaRing,
            Vector3.zero, new Vector3(0.46f, 0.46f, 0.46f), mats.sunGold);
        halo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }

    private static void CreatePatrollingSolarEnemy(Transform parent, string name, bool obsidianVariant, Vector3[] waypoints, float speed, EclipseMats mats, EclipseMeshes meshes)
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

        Material bodyMat = obsidianVariant ? mats.enemyObsidian : mats.enemySolar;
        CreateMeshChild(enemy.transform, "BodyCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.36f, 0f), new Vector3(1.16f, 0.68f, 1.16f), bodyMat);

        // Ornamental solar crest ring tilted around the waist
        GameObject collar = CreateCustomMeshChild(enemy.transform, "SolarMaskCollar", meshes.coronaRing,
            new Vector3(0f, 0.34f, 0f), new Vector3(0.58f, 0.58f, 0.58f), mats.sunGold);
        collar.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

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
        headCol.size = new Vector3(1.34f, 0.36f, 1.34f);
        headCol.center = new Vector3(0f, 0.80f, 0f);

        CreateMeshChild(head.transform, "StompCapVisual", PrimitiveType.Cylinder,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.98f, 0.11f, 0.98f), mats.enemyHeadCap);
    }

    private static void CreateRotatingEclipseBeam(Transform parent, string name, Vector3 basePos, float armLength, float speedY, EclipseMats mats, EclipseMeshes meshes)
    {
        hazardCount++;
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = basePos;

        CreateMeshChild(root.transform, "HubPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.36f, 0f), new Vector3(0.72f, 0.36f, 0.72f), mats.obsidianDark);
        GameObject hubSun = CreateCustomMeshChild(root.transform, "HubSunRelic", meshes.sunDiscRelic,
            new Vector3(0f, 1.05f, 0f), new Vector3(0.46f, 0.46f, 0.46f), mats.hazardCore);
        AddPulseGlow(hubSun, 3.0f, 0.08f, 0.0f);

        GameObject spinner = new GameObject("SpinnerArms");
        spinner.transform.SetParent(root.transform, false);
        spinner.transform.localPosition = new Vector3(0f, 0.48f, 0f);

        Rotate rot = spinner.AddComponent<Rotate>();
        SerializedObject so = new SerializedObject(rot);
        so.FindProperty("speedX").floatValue = 0f;
        so.FindProperty("speedY").floatValue = speedY;
        so.FindProperty("speedZ").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject arm = new GameObject($"EclipseBladeArm_{side}");
            arm.transform.SetParent(spinner.transform, false);
            arm.transform.localPosition = new Vector3(side * (armLength * 0.5f), 0f, 0f);
            arm.tag = "Traps";

            BoxCollider col = arm.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(armLength, 0.36f, 0.36f);

            CreateMeshChild(arm.transform, "FlareBeam", PrimitiveType.Cube,
                Vector3.zero, new Vector3(armLength, 0.22f, 0.22f), mats.hazardFlare);

            GameObject blade = CreateCustomMeshChild(arm.transform, "CrescentBladeTip", meshes.eclipseBlade,
                new Vector3(side * (armLength * 0.46f), 0f, 0f), new Vector3(0.42f, 0.42f, 0.42f), mats.hazardCore);
            blade.transform.localRotation = Quaternion.Euler(90f, 0f, side > 0 ? 0f : 180f);
        }
    }

    // -------------------------------------------------------------------------
    // OFF-LANE HERO SPIRES & DECORATIVE PROPS
    // -------------------------------------------------------------------------
    private static void PlaceCoronaSpireHero(Transform parent, string name, Vector3 basePos, float radius, float height, float spinSign, EclipseMats mats, EclipseMeshes meshes)
    {
        GameObject spire = new GameObject(name + "_OffLane");
        spire.transform.SetParent(parent, false);
        spire.transform.position = basePos;

        CreateCustomMeshChild(spire.transform, "ObsidianShaft", meshes.obsidianPylon,
            Vector3.zero, new Vector3(radius, height, radius), mats.obsidianDark);

        // Glowing Trypillian terracotta band collars
        for (int b = 0; b < 3; b++)
        {
            float y = height * (0.28f + b * 0.26f);
            CreateMeshChild(spire.transform, $"TerracottaBand_{b}", PrimitiveType.Cylinder,
                new Vector3(0f, y, 0f), new Vector3(radius * 1.18f, 0.32f, radius * 1.18f), mats.terracotta);
        }

        // Three tilted horizontal golden corona rings orbiting cleanly OUTSIDE the off-lane spire!
        // BuildCoronaRingMesh lives in XY, so adding +90 on X turns each ring into a glorious horizontal Saturn halo!
        float[] ringHeights = { height * 0.46f, height * 0.68f, height * 0.88f };
        float[] ringRadii = { radius * 1.56f, radius * 1.38f, radius * 1.24f };
        float[] tiltsX = { 12f, -15f, 10f };
        for (int i = 0; i < 3; i++)
        {
            GameObject ring = CreateCustomMeshChild(spire.transform, $"SpireCoronaRing_{i}", meshes.coronaRing,
                new Vector3(0f, ringHeights[i], 0f), Vector3.one * ringRadii[i], i == 1 ? mats.coronaAmber : mats.coronaGlow);
            ring.transform.localRotation = Quaternion.Euler(90f + tiltsX[i], i * 38f, 10f * (i % 2 == 0 ? 1 : -1));
            AddAmbientSpin(ring, new Vector3(0f, 0f, (28f + i * 10f) * spinSign), 0f);
            AddPulseGlow(ring, 1.5f + i * 0.35f, 0.03f, i * 1.2f);
        }

        // Ornate medallion sun-disc floating above the spire peak
        GameObject crown = CreateSunDiscMedallion(spire.transform, "SpireCrownSunDisc",
            new Vector3(0f, height + 1.8f, 0f), radius * 0.68f, mats.sunGold, mats.obsidianDark, meshes);
        AddAmbientSpin(crown, new Vector3(0f, 38f * spinSign, 0f), 0.28f);
    }

    private static void PlaceFlankingSunObelisk(Transform parent, Vector3 basePos, float height, bool withSunTop, EclipseMats mats, EclipseMeshes meshes)
    {
        GameObject ob = new GameObject("SunObelisk_OffLane");
        ob.transform.SetParent(parent, false);
        ob.transform.position = basePos;

        CreateCustomMeshChild(ob.transform, "Shaft", meshes.obsidianPylon,
            Vector3.zero, new Vector3(0.95f, height, 0.95f), mats.obsidianDark);
        CreateMeshChild(ob.transform, "BronzeCollar", PrimitiveType.Cylinder,
            new Vector3(0f, height * 0.72f, 0f), new Vector3(1.18f, 0.24f, 1.18f), mats.terracotta);

        if (withSunTop)
        {
            GameObject top = CreateSunDiscMedallion(ob.transform, "SunTop",
                new Vector3(0f, height + 1.05f, 0f), 0.86f, mats.sunGold, mats.obsidianDark, meshes);
            AddAmbientSpin(top, new Vector3(0f, 44f, 0f), 0.16f);
        }
        else
        {
            CreateMeshChild(ob.transform, "VioletCrown", PrimitiveType.Sphere,
                new Vector3(0f, height + 0.65f, 0f), Vector3.one * 0.64f, mats.violetGlow);
        }
    }

    private static void PlaceFloatingSunRelic(Transform parent, Vector3 pos, float scale, float phase, EclipseMats mats, EclipseMeshes meshes)
    {
        GameObject relic = CreateSunDiscMedallion(parent, "FloatingSunDiscRelic", pos, scale, mats.sunGold, mats.obsidianDark, meshes);
        AddAmbientBobAndSway(relic, 0.22f, 1.6f, Vector3.zero, 1f, phase);
        AddAmbientSpin(relic, new Vector3(0f, 36f, 0f), 0f);
        AddPulseGlow(relic, 1.9f, 0.045f, phase);
    }

    private static GameObject CreateSunDiscMedallion(Transform parent, string name, Vector3 localPos, float scale, Material coreMat, Material rimMat, EclipseMeshes meshes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        root.transform.localScale = Vector3.one * scale;

        CreateCustomMeshChild(root.transform, "DiscCore", meshes.sunDiscRelic,
            Vector3.zero, Vector3.one, coreMat);
        // Inner dark obsidian eclipse center boss + thin outer ring give true Trypillian astrolabe depth!
        CreateMeshChild(root.transform, "EclipseCenterBoss", PrimitiveType.Cylinder,
            Vector3.zero, new Vector3(0.56f, 0.16f, 0.56f), rimMat)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreateCustomMeshChild(root.transform, "OuterAstrolabeRing", meshes.coronaRing,
            Vector3.zero, new Vector3(1.12f, 1.12f, 1.12f), coreMat);
        return root;
    }

    private static void PlaceTrypillianUrn(Transform parent, Vector3 basePos, float scale, EclipseMats mats, EclipseMeshes meshes)
    {
        GameObject urn = new GameObject("TrypillianUrn");
        urn.transform.SetParent(parent, false);
        urn.transform.position = basePos;
        urn.transform.localScale = Vector3.one * scale;

        CreateMeshChild(urn.transform, "Plinth", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(0.76f, 0.12f, 0.76f), mats.obsidianDark);
        CreateCustomMeshChild(urn.transform, "Vessel", meshes.terracottaUrn,
            new Vector3(0f, 0.24f, 0f), new Vector3(0.68f, 0.92f, 0.68f), mats.terracottaWarm);
        CreateCustomMeshChild(urn.transform, "VesselBand", meshes.coronaRing,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private static void PlaceSolarBrazier(Transform parent, Vector3 basePos, EclipseMats mats, EclipseMeshes meshes)
    {
        GameObject br = new GameObject("SolarBrazier");
        br.transform.SetParent(parent, false);
        br.transform.position = basePos;

        CreateCustomMeshChild(br.transform, "Pedestal", meshes.obsidianPylon,
            Vector3.zero, new Vector3(0.28f, 1.15f, 0.28f), mats.obsidianDark);
        CreateMeshChild(br.transform, "Bowl", PrimitiveType.Cylinder,
            new Vector3(0f, 1.18f, 0f), new Vector3(0.56f, 0.12f, 0.56f), mats.bronzeTrim);
        GameObject flame = CreateMeshChild(br.transform, "SolarFlame", PrimitiveType.Sphere,
            new Vector3(0f, 1.50f, 0f), new Vector3(0.34f, 0.44f, 0.34f), mats.coronaGlow);
        AddAmbientBobAndSway(flame, 0.08f, 3.0f, Vector3.zero, 1f, basePos.x + basePos.z);
        AddPulseGlow(flame, 3.4f, 0.08f, basePos.x * 0.5f);
    }

    // -------------------------------------------------------------------------
    // DISTANT CITADEL VISTA & PARTICLES
    // -------------------------------------------------------------------------
    private static void BuildDistantCitadelVista(Transform parent, EclipseMats mats, EclipseMeshes meshes)
    {
        // Wide ring of monumental obsidian Trypillian citadel silhouettes framing the horizon (strictly far away!)
        int count = 28;
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f;
            float zDist = 122f + (i % 3) * 32f;
            float x = Mathf.Sin(angle) * (76f + (i % 4) * 20f);
            float z = 112f + Mathf.Cos(angle) * zDist;

            // Keep the direct far vista corridor behind the Finish Arch open so the Total Solar Eclipse shines unobstructed!
            if (z > 195f && Mathf.Abs(x) < 32f) continue;

            float h = 24f + (i % 5) * 12f;
            float r = 4.6f + (i % 3) * 2.2f;
            GameObject tower = CreateCustomMeshChild(parent, $"DistantCitadelMonolith_{i:00}", meshes.obsidianPylon,
                new Vector3(x, PoolPlaneY - 0.5f, z), new Vector3(r, h, r), mats.distantCitadel);
            tower.transform.localRotation = Quaternion.Euler(0f, i * 27f, 0f);

            if (i % 3 == 0)
            {
                // Horizontal tilted corona halo orbiting cleanly around distant citadel tower
                CreateCustomMeshChild(parent, $"DistantCrownRing_{i:00}", meshes.coronaRing,
                    new Vector3(x, PoolPlaneY + h * 0.78f, z), Vector3.one * (r * 1.55f), mats.distantGoldRim)
                    .transform.localRotation = Quaternion.Euler(90f + 12f, i * 33f, 8f);
            }
        }
    }

    private static void CreateTwilightStarParticles(Transform parent, EclipseMats mats)
    {
        GameObject psObj = new GameObject("TwilightStarDust");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 34f, 110f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.maxParticles = 140;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
        main.startSpeed = 0.25f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
        main.startColor = new Color(1.00f, 0.86f, 0.52f, 0.85f);

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(110f, 28f, 250f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mats.starViolet;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void CreateSolarDustParticles(Transform parent, EclipseMats mats)
    {
        GameObject psObj = new GameObject("SolarEmberMotes");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 7f, 108f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.maxParticles = 180;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
        main.startSpeed = 0.35f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
        main.startColor = new Color(1.00f, 0.78f, 0.34f, 0.78f);

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, 18f, 240f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        vel.y = new ParticleSystem.MinMaxCurve(0.18f, 0.55f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mats.dustGold;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // -------------------------------------------------------------------------
    // ATMOSPHERE, LIGHTING, HUD, AUDIO, CAMERA & PLAYER
    // -------------------------------------------------------------------------
    private static void SetupAtmosphereAndLighting(EclipseMats mats)
    {
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.26f, 0.58f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.68f, 0.40f, 0.32f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.10f, 0.24f, 1f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.24f, 0.13f, 0.28f, 1f);
        RenderSettings.fogDensity = 0.0056f;

        // Primary dramatic warm golden rim-sun directional light from ahead (+Z, slightly angled)
        GameObject sunObj = new GameObject("EclipseCoronaLight");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.00f, 0.80f, 0.48f, 1f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.55f;
        sunObj.transform.rotation = Quaternion.Euler(34f, -24f, 0f);

        // Cool violet twilight fill light from behind/above so obsidian facades stay richly legible
        GameObject fillObj = new GameObject("TwilightVioletFill");
        Light fill = fillObj.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.64f, 0.44f, 0.92f, 1f);
        fill.intensity = 0.52f;
        fill.shadows = LightShadows.None;
        fillObj.transform.rotation = Quaternion.Euler(46f, 158f, 0f);
    }

    private static Level06HudController BuildHud(Font pixelFont, out Text coinsText)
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
            new Color(1.00f, 0.86f, 0.36f, 1f), TextAnchor.MiddleLeft);
        RectTransform cRt = coinsText.rectTransform;
        cRt.anchorMin = Vector2.zero;
        cRt.anchorMax = Vector2.one;
        cRt.offsetMin = new Vector2(16f, 0f);
        cRt.offsetMax = new Vector2(-12f, 0f);

        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(540f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 · Eclipse Gateway Terrace", pixelFont, 13,
            new Color(1.00f, 0.84f, 0.42f, 1f), TextAnchor.MiddleCenter);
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
        prt.sizeDelta = new Vector2(1020f, 96f);

        Text shadow = CreateUiText(popupRoot.transform, "PopupShadow", "", pixelFont, 32,
            new Color(0.08f, 0.03f, 0.14f, 0f), TextAnchor.MiddleCenter);
        shadow.rectTransform.anchorMin = Vector2.zero;
        shadow.rectTransform.anchorMax = Vector2.one;
        shadow.rectTransform.anchoredPosition = new Vector2(4f, -4f);

        Text main = CreateUiText(popupRoot.transform, "PopupText", "", pixelFont, 32,
            new Color(1.00f, 0.84f, 0.36f, 0f), TextAnchor.MiddleCenter);
        main.rectTransform.anchorMin = Vector2.zero;
        main.rectTransform.anchorMax = Vector2.one;
        main.rectTransform.anchoredPosition = Vector2.zero;

        Level06HudController hud = canvasObj.AddComponent<Level06HudController>();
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
        pill.GetComponent<Image>().color = new Color(0.10f, 0.04f, 0.18f, 0.78f);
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
        if (music == null)
        {
            Debug.LogWarning($"[Level06EclipseCitadelBuilder] Missing music track at {MusicTrackPath}");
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
        cam.backgroundColor = new Color(0.14f, 0.06f, 0.22f, 1f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 950f;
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

        Level06CheckpointRespawner respawner = player.AddComponent<Level06CheckpointRespawner>();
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

        Level06TriggerEvent evt = obj.AddComponent<Level06TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = zoneTitle;
        so.FindProperty("popupMessage").stringValue = popup;
        so.FindProperty("popupColor").colorValue = color;
        so.FindProperty("popupDuration").floatValue = 2.6f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // -------------------------------------------------------------------------
    // BUILD SETTINGS & VERIFICATION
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
                Debug.LogWarning($"[Level06EclipseCitadelBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level06EclipseCitadelBuilder] Updated EditorBuildSettings: Level06 at index 6, Level07 at index 7, EndScreen at index 8.");
    }

    private static void VerifyBuildIndexChain(List<string> log)
    {
        var scenes = EditorBuildSettings.scenes;
        bool ok = scenes.Length == 9
                  && scenes[5].path == "Assets/Scenes/Level05.unity" && scenes[5].enabled
                  && scenes[6].path == "Assets/Scenes/Level06.unity" && scenes[6].enabled
                  && scenes[7].path == "Assets/Scenes/Level07.unity" && scenes[7].enabled
                  && scenes[8].path == "Assets/Scenes/EndScreen.unity" && scenes[8].enabled;
        if (ok)
        {
            log.Add("OK BuildSettings Chain: Level05 (5) -> Level06 (6) -> Level07 (7) -> EndScreen (8).");
        }
        else
        {
            validationErrors++;
            log.Add($"FAIL BuildSettings Chain unexpected count={scenes.Length}");
        }
    }

    private static void CaptureVerificationScreenshots(GameObject player)
    {
        Directory.CreateDirectory(ScreenshotDir);

        GameObject camObj = new GameObject("_TempVerifyCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 850f;

        RenderShot(cam, "01_zone1_spawn_sightline.png",
            player.transform.position + CameraFollowOffset,
            new Vector3(0f, 2.2f, 12.0f));

        RenderShot(cam, "01b_zone1_chevron_and_eclipse.png",
            new Vector3(0f, 6.2f, 4.0f),
            new Vector3(0f, 2.4f, 28.0f));

        RenderShot(cam, "02_zone2_solar_corona_spires.png",
            new Vector3(14.0f, 12.8f, 36.0f),
            new Vector3(0.0f, 5.2f, 58.0f));

        RenderShot(cam, "02b_zone2_player_pov_climb.png",
            new Vector3(-3.2f, 7.6f, 39.8f),
            new Vector3(0.0f, 5.4f, 59.0f));

        RenderShot(cam, "03_zone3_twilight_altar_checkpoint.png",
            new Vector3(0.0f, 13.0f, 79.0f),
            new Vector3(0.0f, 7.6f, 94.0f));

        RenderShot(cam, "04_zone4_shadow_courtyard_pool.png",
            new Vector3(-4.0f, 12.6f, 118.0f),
            new Vector3(5.0f, 1.4f, 146.0f));

        RenderShot(cam, "04b_secret_eclipse_snail_closeup.png",
            new Vector3(9.6f, 7.2f, 146.8f),
            new Vector3(14.0f, 6.1f, 152.2f));

        RenderShot(cam, "05_zone5_corona_summit_eclipse.png",
            new Vector3(0.0f, 12.8f, 198.5f),
            new Vector3(0.0f, 10.6f, 216.0f));

        RenderShot(cam, "06_overview_panoramic.png",
            new Vector3(-92f, 58f, 84f),
            new Vector3(2.0f, 5.0f, 108.0f));

        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level06EclipseCitadelBuilder] Captured 9 verification screenshots to {ScreenshotDir}");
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

        File.WriteAllBytes(Path.Combine(ScreenshotDir, fileName), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // -------------------------------------------------------------------------
    // AUTOMATED COMPLIANCE AUDITS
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

        // Geometric sightline check: ensure no off-lane spire shaft lies within 2.2m of camera-to-player line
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
                float minClearance = prop.name.StartsWith("CoronaSpire") ? 3.2f : 2.2f;
                if (dist < minClearance)
                {
                    blockers++;
                    validationErrors++;
                    log.Add($"FAIL Sightline corridor blocked at {plat.name} by {prop.name} (dist={dist:F2}m < {minClearance:F2}m)");
                }
            }
        }

        log.Add(blockers == 0
            ? $"OK Sightline Audit: 0 obstructions across {sightlinePlatforms.Count} platforms & {offLaneRoots.Count} off-lane spires."
            : $"FAIL Sightline Audit: {blockers} issues.");
    }

    private static void AuditUnifiedPool(Transform worldRoot, List<string> log)
    {
        int poolCount = 0;
        bool yOk = true;
        foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("EclipseReflectingPool"))
            {
                poolCount++;
                if (Mathf.Abs(t.position.y - PoolPlaneY) > 0.001f)
                {
                    yOk = false;
                }
            }
        }

        if (poolCount == 1 && yOk)
        {
            log.Add($"OK Unified Reflecting Pool Audit: 1 continuous plane at Y={PoolPlaneY:F2}m.");
        }
        else
        {
            validationErrors++;
            log.Add($"FAIL Unified Reflecting Pool Audit: count={poolCount}, yOk={yOk}");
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
    // MATERIALS (DimToon, DimToonSoft, EclipseCitadelSky, EclipseReflectingPool)
    // -------------------------------------------------------------------------
    private static EclipseMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/EclipseCitadelSky");
        Shader pool = Shader.Find("PlayTime3D/EclipseReflectingPool");

        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/EclipseCitadelSky");
        if (pool == null) throw new InvalidOperationException("Missing shader PlayTime3D/EclipseReflectingPool");

        EclipseMats m = new EclipseMats();

        m.skybox = SaveMat("EclipseCitadelSky", sky, mat =>
        {
            mat.SetColor("_ZenithColor", new Color(0.05f, 0.02f, 0.14f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.20f, 0.08f, 0.30f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.46f, 0.19f, 0.30f, 1f));
            mat.SetColor("_HorizonGlowColor", new Color(0.94f, 0.56f, 0.20f, 1f));
            mat.SetColor("_NadirColor", new Color(0.03f, 0.01f, 0.08f, 1f));
            mat.SetColor("_EclipseUmbraColor", new Color(0.04f, 0.01f, 0.07f, 1f));
            mat.SetColor("_CoronaCoreColor", new Color(1.00f, 0.90f, 0.58f, 1f));
            mat.SetColor("_CoronaOuterColor", new Color(0.95f, 0.44f, 0.18f, 1f));
            mat.SetVector("_EclipseDirection", EclipseDirVec);
            mat.SetFloat("_EclipseCosRadius", 0.9935f);
            mat.SetFloat("_StarDensity", 0.954f);
        });

        m.reflectingPool = SaveMat("EclipseReflectingPool", pool, mat =>
        {
            mat.SetColor("_DeepPoolColor", new Color(0.04f, 0.02f, 0.11f, 1f));
            mat.SetColor("_MidPoolColor", new Color(0.14f, 0.07f, 0.25f, 1f));
            mat.SetColor("_RippleGoldColor", new Color(0.98f, 0.68f, 0.24f, 1f));
            mat.SetColor("_ReflectionColor", new Color(1.00f, 0.78f, 0.34f, 1f));
            mat.SetVector("_EclipseDirection", EclipseDirVec);
            mat.SetFloat("_RippleScale", 0.20f);
            mat.SetFloat("_RippleSpeed", 0.34f);
            mat.SetColor("_FogColor", new Color(0.24f, 0.13f, 0.28f, 1f));
            mat.SetFloat("_FogDensity", 0.0056f);
        });

        Color warmRim = new Color(1.00f, 0.78f, 0.36f, 0.85f);
        Color plumShadow = new Color(0.32f, 0.18f, 0.44f, 1f);
        Color obsidianOutline = new Color(0.06f, 0.02f, 0.10f, 1f);

        m.obsidianTop = MakeToon("ObsidianTop", toon, new Color(0.22f, 0.17f, 0.32f, 1f), plumShadow, warmRim, obsidianOutline, 0.020f, 0.65f, 0.30f);
        m.obsidianDark = MakeToon("ObsidianDark", toon, new Color(0.13f, 0.09f, 0.20f, 1f), new Color(0.07f, 0.03f, 0.12f, 1f), warmRim, obsidianOutline, 0.022f, 0.60f, 0.25f);
        m.obsidianDeep = MakeToon("ObsidianDeep", toon, new Color(0.09f, 0.05f, 0.15f, 1f), new Color(0.04f, 0.02f, 0.09f, 1f), new Color(0.68f, 0.42f, 0.88f, 0.6f), obsidianOutline, 0.020f, 0.40f, 0.16f);

        m.terracotta = MakeToon("TrypillianTerracotta", toon, new Color(0.76f, 0.36f, 0.22f, 1f), new Color(0.42f, 0.16f, 0.22f, 1f), warmRim, obsidianOutline, 0.022f, 0.55f, 0.18f);
        m.terracottaWarm = MakeToon("TrypillianTerracottaWarm", toon, new Color(0.86f, 0.46f, 0.26f, 1f), new Color(0.48f, 0.20f, 0.26f, 1f), warmRim, obsidianOutline, 0.020f, 0.58f, 0.22f);

        m.graniteSlab = MakeToon("TrypillianGraniteSlab", toon, new Color(0.46f, 0.38f, 0.52f, 1f), new Color(0.24f, 0.16f, 0.34f, 1f), warmRim, obsidianOutline, 0.022f, 0.50f, 0.18f);
        m.graniteTrim = MakeToon("GraniteTrim", toon, new Color(0.62f, 0.44f, 0.36f, 1f), plumShadow, warmRim, obsidianOutline, 0.016f, 0.46f, 0.14f);
        m.bronzeTrim = MakeToon("EclipseBronze", toon, new Color(0.78f, 0.54f, 0.22f, 1f), new Color(0.38f, 0.22f, 0.16f, 1f), warmRim, obsidianOutline, 0.020f, 0.68f, 0.34f);

        m.sunGold = MakeToonSoft("SolarGoldGlow", toonSoft, new Color(1.00f, 0.80f, 0.28f, 1f), new Color(0.78f, 0.48f, 0.18f, 1f), 0.58f);
        m.coronaGlow = MakeToonSoft("CoronaRingGlow", toonSoft, new Color(1.00f, 0.86f, 0.42f, 1f), new Color(0.86f, 0.48f, 0.18f, 1f), 0.64f);
        m.coronaAmber = MakeToonSoft("CoronaRingAmber", toonSoft, new Color(1.00f, 0.56f, 0.22f, 1f), new Color(0.68f, 0.24f, 0.20f, 1f), 0.52f);
        m.violetGlow = MakeToonSoft("EclipseVioletGlow", toonSoft, new Color(0.78f, 0.42f, 1.00f, 1f), new Color(0.42f, 0.18f, 0.66f, 1f), 0.56f);
        m.eclipseViolet = MakeToon("EclipseLotusViolet", toon, new Color(0.48f, 0.26f, 0.64f, 1f), plumShadow, warmRim, obsidianOutline, 0.018f, 0.54f, 0.20f);
        m.checkpointDormant = MakeToonSoft("CheckpointDormant", toonSoft, new Color(0.56f, 0.36f, 0.68f, 1f), new Color(0.30f, 0.16f, 0.42f, 1f), 0.32f);
        m.portalGold = MakeToonSoft("PortalCoronaGold", toonSoft, new Color(1.00f, 0.84f, 0.36f, 1f), new Color(0.88f, 0.52f, 0.20f, 1f), 0.72f);

        m.pysankaClay = MakeToon("PysankaClay", toon, new Color(0.92f, 0.42f, 0.22f, 1f), new Color(0.52f, 0.18f, 0.28f, 1f), warmRim, obsidianOutline, 0.018f, 0.62f, 0.24f);
        m.pysankaGold = MakeToonSoft("PysankaGold", toonSoft, new Color(1.00f, 0.86f, 0.32f, 1f), new Color(0.82f, 0.50f, 0.18f, 1f), 0.60f);
        m.pysankaViolet = MakeToonSoft("PysankaViolet", toonSoft, new Color(0.84f, 0.46f, 1.00f, 1f), new Color(0.46f, 0.20f, 0.68f, 1f), 0.58f);

        m.hazardFlare = MakeToon("HazardSolarFlare", toon, new Color(0.96f, 0.22f, 0.28f, 1f), new Color(0.52f, 0.08f, 0.20f, 1f), new Color(1.0f, 0.68f, 0.26f, 0.9f), obsidianOutline, 0.022f, 0.74f, 0.36f);
        m.hazardCore = MakeToonSoft("HazardCoreGlow", toonSoft, new Color(1.00f, 0.62f, 0.20f, 1f), new Color(0.86f, 0.24f, 0.18f, 1f), 0.76f);

        m.enemyObsidian = MakeToon("EnemyObsidian", toon, new Color(0.24f, 0.14f, 0.38f, 1f), new Color(0.10f, 0.04f, 0.20f, 1f), warmRim, obsidianOutline, 0.024f, 0.65f, 0.28f);
        m.enemySolar = MakeToon("EnemySolarMask", toon, new Color(0.84f, 0.30f, 0.22f, 1f), new Color(0.42f, 0.12f, 0.22f, 1f), warmRim, obsidianOutline, 0.024f, 0.65f, 0.26f);
        m.enemyHeadCap = MakeToonSoft("EnemyHeadStompCap", toonSoft, new Color(1.00f, 0.86f, 0.36f, 1f), new Color(0.82f, 0.56f, 0.20f, 1f), 0.45f);
        m.eyeDark = MakeToon("EyeDark", toon, new Color(0.05f, 0.02f, 0.09f, 1f), Color.black, new Color(0.5f, 0.3f, 0.7f, 0.3f), obsidianOutline, 0.01f, 0.2f, 0.1f);
        m.eyeGold = MakeToonSoft("EyeGold", toonSoft, new Color(1.00f, 0.92f, 0.46f, 1f), new Color(0.88f, 0.62f, 0.20f, 1f), 0.72f);

        m.snailShellGold = MakeToonSoft("SnailShellGold", toonSoft, new Color(1.00f, 0.82f, 0.30f, 1f), new Color(0.82f, 0.48f, 0.18f, 1f), 0.56f);
        m.snailShellDark = MakeToon("SnailShellObsidian", toon, new Color(0.32f, 0.18f, 0.48f, 1f), plumShadow, warmRim, obsidianOutline, 0.020f, 0.68f, 0.34f);
        m.snailBody = MakeToon("SnailBodyLavender", toon, new Color(0.86f, 0.70f, 0.96f, 1f), new Color(0.52f, 0.36f, 0.68f, 1f), warmRim, obsidianOutline, 0.018f, 0.52f, 0.16f);

        m.distantCitadel = MakeToonSoft("DistantCitadel", toonSoft, new Color(0.16f, 0.08f, 0.26f, 1f), new Color(0.10f, 0.05f, 0.18f, 1f), 0.08f);
        m.distantGoldRim = MakeToonSoft("DistantGoldRim", toonSoft, new Color(0.94f, 0.64f, 0.26f, 1f), new Color(0.62f, 0.34f, 0.18f, 1f), 0.38f);
        m.dustGold = MakeToonSoft("DustGold", toonSoft, new Color(1.00f, 0.82f, 0.38f, 1f), new Color(0.90f, 0.56f, 0.22f, 1f), 0.82f);
        m.starViolet = MakeToonSoft("StarViolet", toonSoft, new Color(0.96f, 0.86f, 1.00f, 1f), new Color(0.76f, 0.58f, 0.94f, 1f), 0.88f);

        return m;
    }

    private static Material MakeToon(string name, Shader shader, Color baseCol, Color shadowCol, Color rimCol, Color outlineCol, float outlineW, float rimStr, float specStr)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetColor("_RimColor", rimCol);
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimStrength", rimStr);
            mat.SetFloat("_RampThreshold", 0.06f);
            mat.SetFloat("_RampSmoothness", 0.07f);
            mat.SetFloat("_SpecularStrength", specStr);
            mat.SetFloat("_SpecularSize", 0.10f);
            mat.SetColor("_OutlineColor", outlineCol);
            mat.SetFloat("_OutlineWidth", outlineW);
        });
    }

    private static Material MakeToonSoft(string name, Shader shader, Color baseCol, Color shadowCol, float emissive)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetFloat("_EmissiveBoost", emissive);
        });
    }

    private static Material SaveMat(string name, Shader shader, Action<Material> configure)
    {
        string path = $"{MaterialsDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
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
    // PROCEDURAL BESPOKE LEVEL 6 MESHES
    // -------------------------------------------------------------------------
    private static EclipseMeshes CreateOrLoadMeshes()
    {
        return new EclipseMeshes
        {
            steppedOctagon = SaveOrLoadMesh("SteppedOctagonPlinth", BuildSteppedOctagonMesh),
            obsidianPylon = SaveOrLoadMesh("ObsidianPylon", BuildObsidianPylonMesh),
            coronaRing = SaveOrLoadMesh("EclipseCoronaRing", () => BuildCoronaRingMesh(1.0f, 0.11f, 36, 12)),
            sunDiscRelic = SaveOrLoadMesh("SunDiscRelic", BuildSunDiscRelicMesh),
            terracottaUrn = SaveOrLoadMesh("TerracottaUrn", BuildTerracottaUrnMesh),
            eclipseBlade = SaveOrLoadMesh("EclipseBlade", BuildEclipseBladeMesh),
            pysankaSunEgg = SaveOrLoadMesh("PysankaSunEgg", BuildPysankaEggMesh),
            crescentPedestal = SaveOrLoadMesh("CrescentPedestal", BuildCrescentMesh),
            diamondSlab = SaveOrLoadMesh("DiamondAstrolabeSlab", BuildDiamondSlabMesh),
            twilightLotusPad = SaveOrLoadMesh("TwilightLotusPad", BuildLotusPadMesh),
            eclipseSnailShell = SaveOrLoadMesh("EclipseSnailShell", BuildSnailShellMesh),
            starDiamond = SaveOrLoadMesh("StarDiamond", BuildStarDiamondMesh)
        };
    }

    private static Mesh SaveOrLoadMesh(string name, Func<Mesh> generator)
    {
        string path = $"{ModelsDir}/{name}.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            return existing;
        }
        Mesh m = generator();
        m.name = name;
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static Mesh BuildSteppedOctagonMesh()
    {
        return BuildFlatLatheMesh(8, new[]
        {
            new Vector2(1.04f, 0.00f),
            new Vector2(0.96f, -0.18f),
            new Vector2(0.84f, -0.34f),
            new Vector2(0.76f, -0.62f),
            new Vector2(0.60f, -0.82f),
            new Vector2(0.46f, -1.00f)
        }, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildObsidianPylonMesh()
    {
        // Sharp flat-shaded monumental 8-sided Trypillian stepped obsidian obelisk
        return BuildFlatLatheMesh(8, new[]
        {
            new Vector2(1.28f, 0.00f),
            new Vector2(1.12f, 0.10f),
            new Vector2(0.90f, 0.14f),
            new Vector2(0.78f, 0.58f),
            new Vector2(0.66f, 0.84f),
            new Vector2(0.92f, 0.89f),
            new Vector2(0.66f, 0.94f),
            new Vector2(0.06f, 1.00f)
        }, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildTerracottaUrnMesh()
    {
        return BuildLatheMesh(12, new[]
        {
            new Vector2(0.38f, 0.00f),
            new Vector2(0.56f, 0.22f),
            new Vector2(0.86f, 0.48f),
            new Vector2(0.78f, 0.68f),
            new Vector2(0.42f, 0.84f),
            new Vector2(0.54f, 0.96f),
            new Vector2(0.46f, 1.00f)
        }, closeTop: true, closeBottom: true);
    }

    private static Mesh BuildDiamondSlabMesh()
    {
        // Crisp faceted octagonal chamfered slab top strictly at local Y = 0
        return BuildFlatLatheMesh(8, new[]
        {
            new Vector2(1.00f, 0.00f),
            new Vector2(1.06f, -0.22f),
            new Vector2(0.96f, -0.68f),
            new Vector2(0.74f, -1.00f)
        }, closeTop: true, closeBottom: true);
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
                int sN = (s + 1) % sides;
                float a0 = (s / (float)sides) * Mathf.PI * 2f;
                float a1 = (sN / (float)sides) * Mathf.PI * 2f;

                Vector3 vA = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                Vector3 vB = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                Vector3 vC = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                Vector3 vD = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);

                if (topToBottom)
                {
                    AddFlatTri(verts, tris, vA, vB, vC);
                    AddFlatTri(verts, tris, vA, vC, vD);
                }
                else
                {
                    AddFlatTri(verts, tris, vA, vC, vB);
                    AddFlatTri(verts, tris, vA, vD, vC);
                }
            }
        }

        if (closeTop)
        {
            int ringIdx = topToBottom ? 0 : rings - 1;
            float rt = profile[ringIdx].x, yt = profile[ringIdx].y;
            Vector3 c = new Vector3(0f, yt, 0f);
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                float a0 = (s / (float)sides) * Mathf.PI * 2f;
                float a1 = (sN / (float)sides) * Mathf.PI * 2f;
                AddFlatTri(verts, tris, c,
                    new Vector3(Mathf.Cos(a1) * rt, yt, Mathf.Sin(a1) * rt),
                    new Vector3(Mathf.Cos(a0) * rt, yt, Mathf.Sin(a0) * rt));
            }
        }

        if (closeBottom)
        {
            int ringIdx = topToBottom ? rings - 1 : 0;
            float rb = profile[ringIdx].x, yb = profile[ringIdx].y;
            Vector3 c = new Vector3(0f, yb, 0f);
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                float a0 = (s / (float)sides) * Mathf.PI * 2f;
                float a1 = (sN / (float)sides) * Mathf.PI * 2f;
                AddFlatTri(verts, tris, c,
                    new Vector3(Mathf.Cos(a0) * rb, yb, Mathf.Sin(a0) * rb),
                    new Vector3(Mathf.Cos(a1) * rb, yb, Mathf.Sin(a1) * rb));
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildLotusPadMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int segs = 24;

        verts.Add(new Vector3(0f, 0f, 0f));
        verts.Add(new Vector3(0f, -1.0f, 0f));

        for (int i = 0; i < segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float petal = 0.88f + 0.14f * Mathf.Abs(Mathf.Cos(a * 4f));
            verts.Add(new Vector3(Mathf.Cos(a) * petal, 0f, Mathf.Sin(a) * petal));
            verts.Add(new Vector3(Mathf.Cos(a) * petal * 0.86f, -1.0f, Mathf.Sin(a) * petal * 0.86f));
        }

        for (int i = 0; i < segs; i++)
        {
            int n = (i + 1) % segs;
            int t0 = 2 + i * 2;
            int b0 = t0 + 1;
            int t1 = 2 + n * 2;
            int b1 = t1 + 1;

            tris.Add(0); tris.Add(t1); tris.Add(t0);
            tris.Add(1); tris.Add(b0); tris.Add(b1);
            tris.Add(t0); tris.Add(t1); tris.Add(b0);
            tris.Add(t1); tris.Add(b1); tris.Add(b0);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildCoronaRingMesh(float majorR, float minorR, int majorSegs, int minorSegs)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int i = 0; i < majorSegs; i++)
        {
            float u = (i / (float)majorSegs) * Mathf.PI * 2f;
            // Subtle solar-flare undulation around the ring thickness
            float flare = 1f + 0.22f * Mathf.Sin(u * 8f);
            float cu = Mathf.Cos(u);
            float su = Mathf.Sin(u);
            for (int j = 0; j < minorSegs; j++)
            {
                float v = (j / (float)minorSegs) * Mathf.PI * 2f;
                float r = majorR + minorR * flare * Mathf.Cos(v);
                verts.Add(new Vector3(r * cu, r * su, minorR * flare * Mathf.Sin(v)));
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

    private static Mesh BuildSunDiscRelicMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rays = 12;
        float halfThick = 0.14f;

        Vector3 cFront = new Vector3(0f, 0f, halfThick);
        Vector3 cBack = new Vector3(0f, 0f, -halfThick);

        int count = rays * 2;
        for (int i = 0; i < count; i++)
        {
            float a0 = (i / (float)count) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)count) * Mathf.PI * 2f;
            float r0 = (i % 2 == 0) ? 1.00f : 0.62f;
            float r1 = ((i + 1) % 2 == 0) ? 1.00f : 0.62f;

            Vector3 p0f = new Vector3(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0, halfThick * 0.4f);
            Vector3 p1f = new Vector3(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1, halfThick * 0.4f);
            Vector3 p0b = new Vector3(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0, -halfThick * 0.4f);
            Vector3 p1b = new Vector3(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1, -halfThick * 0.4f);

            AddFlatTri(verts, tris, cFront, p0f, p1f);
            AddFlatTri(verts, tris, cBack, p1b, p0b);
            AddFlatTri(verts, tris, p0f, p0b, p1b);
            AddFlatTri(verts, tris, p0f, p1b, p1f);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildEclipseBladeMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int segs = 12;
        float thick = 0.22f;

        for (int i = 0; i < segs; i++)
        {
            float t0 = i / (float)segs;
            float t1 = (i + 1) / (float)segs;
            float a0 = Mathf.Lerp(-1.15f, 1.15f, t0);
            float a1 = Mathf.Lerp(-1.15f, 1.15f, t1);
            float w0 = Mathf.Sin(t0 * Mathf.PI) * 0.42f;
            float w1 = Mathf.Sin(t1 * Mathf.PI) * 0.42f;

            Vector3 o0 = new Vector3(Mathf.Cos(a0) * 1.0f, Mathf.Sin(a0) * 1.0f, 0f);
            Vector3 i0 = new Vector3(Mathf.Cos(a0) * (1.0f - w0), Mathf.Sin(a0) * (1.0f - w0), 0f);
            Vector3 o1 = new Vector3(Mathf.Cos(a1) * 1.0f, Mathf.Sin(a1) * 1.0f, 0f);
            Vector3 i1 = new Vector3(Mathf.Cos(a1) * (1.0f - w1), Mathf.Sin(a1) * (1.0f - w1), 0f);

            Vector3 zF = new Vector3(0f, 0f, thick * 0.5f);
            Vector3 zB = new Vector3(0f, 0f, -thick * 0.5f);

            AddFlatTri(verts, tris, o0 + zF, o1 + zF, i1 + zF);
            AddFlatTri(verts, tris, o0 + zF, i1 + zF, i0 + zF);
            AddFlatTri(verts, tris, o0 + zB, i1 + zB, o1 + zB);
            AddFlatTri(verts, tris, o0 + zB, i0 + zB, i1 + zB);
            AddFlatTri(verts, tris, o0 + zF, o0 + zB, o1 + zB);
            AddFlatTri(verts, tris, o0 + zF, o1 + zB, o1 + zF);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildCrescentMesh()
    {
        return BuildEclipseBladeMesh();
    }

    private static Mesh BuildPysankaEggMesh()
    {
        var profile = new Vector2[9];
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f;
            float y = Mathf.Lerp(-0.95f, 0.95f, t);
            float baseR = Mathf.Sin(t * Mathf.PI);
            float eggTaper = Mathf.Lerp(1.12f, 0.78f, t);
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
            float tubeR = Mathf.Lerp(0.06f, 0.34f, t) * (1f + 0.08f * Mathf.Sin(theta * 4f));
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

    private static Mesh BuildStarDiamondMesh()
    {
        return BuildLatheMesh(4, new[]
        {
            new Vector2(0.01f, 0.5f),
            new Vector2(0.5f, 0.0f),
            new Vector2(0.01f, -0.5f)
        }, closeTop: false, closeBottom: false);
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
            int ringIdx = topToBottom ? 0 : rings - 1;
            int ringStart = ringIdx * sides;
            int topIdx = verts.Count;
            verts.Add(new Vector3(0f, profile[ringIdx].y, 0f));
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                tris.Add(topIdx); tris.Add(ringStart + sN); tris.Add(ringStart + s);
            }
        }

        if (closeBottom)
        {
            int ringIdx = topToBottom ? rings - 1 : 0;
            int ringStart = ringIdx * sides;
            int botIdx = verts.Count;
            verts.Add(new Vector3(0f, profile[ringIdx].y, 0f));
            for (int s = 0; s < sides; s++)
            {
                int sN = (s + 1) % sides;
                tris.Add(botIdx); tris.Add(ringStart + s); tris.Add(ringStart + sN);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    // -------------------------------------------------------------------------
    // HELPERS
    // -------------------------------------------------------------------------
    private static GameObject[] CreateWaypoints(Transform parent, Vector3[] points)
    {
        var objs = new GameObject[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            GameObject wp = new GameObject($"Waypoint_{i}");
            wp.transform.SetParent(parent);
            wp.transform.position = points[i];
            objs[i] = wp;
        }
        return objs;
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
        Level06EclipsePulseGlow pg = obj.AddComponent<Level06EclipsePulseGlow>();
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
