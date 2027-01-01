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
/// Restyles Level 1 into "Sunlit Meadow Glade": a warm Ukrainian sunflower-field
/// and Canadian Rocky foothill adventure built to the same production bar as
/// Level 3 (Aurora Sun Peaks) — stylized toon shading, 3D procedural meshes,
/// beaver-dam log movers, Trypillian rendered props and a bright noon day sky.
///
/// Tutorial structure preserved (intro jump -> moving log platform cross ->
/// enemy stomp -> collectable path -> finish portal to Level 2), but every
/// primitive box is replaced with sculpted terrain, props and toon materials.
/// </summary>
public static class Level01SunlitMeadowBuilder
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";
    private const string ModelsDir = "Assets/Models/Level01";
    private const string MaterialsDir = "Assets/Materials/Level01";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string GripMaterialPath = "Assets/Physics Material/MeadowGrip.physicMaterial";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";
    private const string MusicTrackPath = "Assets/Music Tracks/SunnyDay.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string ScreenshotDir = "/Users/dmytro/development/unity/ThreeDGameProject/Logs/level01_views";

    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;

    // Third-person framing: cleanly elevated above and behind Dim with a ~20 deg
    // downward tilt so the player always sees the jump ahead. Kept in one place so
    // the camera setup and verification shots stay in lockstep.
    private static readonly Vector3 CameraFollowOffset = new Vector3(0f, 2.5f, -4.5f);
    private const float CameraLookAtHeight = 0.85f;
    private const float CameraLookAheadDistance = 3.2f;
    private const float CameraFieldOfView = 60f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;

    private static int collectibleCount;
    private static int enemyCount;
    private static int movingPlatformCount;
    private static int validationErrors;
    private static int sightlineErrors;
    private static Mesh beveledCubeMesh;

    private struct MeadowMats
    {
        public Material skybox;
        public Material sunGlow;

        public Material meadowGrass;
        public Material meadowGrassLight;
        public Material graniteTop;
        public Material graniteRock;
        public Material rockCrag;
        public Material rockSunlit;

        public Material beaverLog;
        public Material logEndGrain;
        public Material ropeBind;

        public Material trypillianClay;
        public Material trypillianIvory;
        public Material trypillianDark;
        public Material trypillianPainted;
        public Material sunGold;

        public Material sunflowerPetal;
        public Material sunflowerCenter;
        public Material sunflowerStem;

        public Material crystalGold;
        public Material crystalCyan;
        public Material crystalMagenta;
        public Material crystalEmerald;

        public Material enemyHorn;
        public Material enemySolar;
        public Material enemyMeadow;
        public Material enemyHeadCap;
        public Material eyeDark;
        public Material eyeGlow;

        public Material ukraineAzure;
        public Material ukraineGold;
        public Material flagAzure;
        public Material flagGold;
        public Material shrineSandstone;

        public Material distantMountain;
        public Material distantMountainSnow;
        public Material pineGreen;
        public Material pineTrunk;
    }

    private struct MeadowMeshes
    {
        public Mesh cragIsland;
        public Mesh meadowIsland;
        public Mesh pysankaEgg;
        public Mesh crystalOcta;
        public Mesh flutedPillar;
        public Mesh torusRing;
        public Mesh tryzub;
        public Mesh flagWave;
        public Mesh logBark;
        public Mesh hillDome;
        public Mesh sunflowerHead;
        public Mesh grassTuft;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }

    // Walking samples the follow camera takes along the full route; used to audit
    // the forward sightline corridor for large decorative rings/arches.
    private static readonly Vector3[] SightlineSamples =
    {
        new Vector3(0f, 0.62f, -1.2f),
        new Vector3(0f, 0.15f, 7.4f),
        new Vector3(-0.4f, 0.45f, 13.4f),
        new Vector3(0.6f, 0.9f, 19.6f),
        new Vector3(0.2f, 1.0f, 25.0f),
        new Vector3(0f, 1.6f, 31.4f),
        new Vector3(0f, 2.2f, 38.2f),
        new Vector3(0f, 2.35f, 43.6f),
        new Vector3(0f, 2.5f, 50.6f),
        new Vector3(0f, 2.6f, 56.4f),
        new Vector3(0f, 4.1f, 62.6f),
        new Vector3(0f, 4.3f, 68.8f),
        new Vector3(-3.4f, 4.7f, 76.6f),
        new Vector3(0.8f, 5.1f, 81.4f),
        new Vector3(-1.6f, 5.5f, 86.2f),
        new Vector3(0f, 5.7f, 92.6f),
        new Vector3(-2.2f, 5.9f, 99.6f),
        new Vector3(0f, 6.15f, 105.2f),
        new Vector3(0f, 6.6f, 110.4f),
        new Vector3(2.4f, 7.0f, 114.8f),
        new Vector3(-1.2f, 7.25f, 119.8f),
        new Vector3(0f, 7.7f, 126.2f)
    };

    // =========================================================================
    // ENTRY POINTS
    // =========================================================================
    [MenuItem("Dim Time/Build Level 1 (Sunlit Meadow Glade)")]
    public static void BuildLevel01()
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
            movingPlatformCount = 0;
            validationErrors = 0;
            sightlineErrors = 0;

            EnsureDirectory(ModelsDir);
            EnsureDirectory(MaterialsDir);
            EnsureTagExists("Enemy Body");
            EnsureTagExists("Enemy Head");
            EnsureTagExists("Coin");
            EnsureTagExists("Traps");
            EnsureTagExists("Player");
            EnsureTagExists("MainCamera");

            MeadowMeshes meshes = CreateOrLoadMeshes();
            MeadowMats mats = CreateOrLoadMaterials();
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupAtmosphereAndLighting(mats, meshes);

            Transform envRoot = NewGroup("Environment");
            Transform worldRoot = NewGroup("Level01_World");
            Transform z1Root = NewGroup("Zone1_MeadowEntrance", worldRoot);
            Transform z2Root = NewGroup("Zone2_LogCrossing", worldRoot);
            Transform z3Root = NewGroup("Zone3_StompMeadow", worldRoot);
            Transform z4Root = NewGroup("Zone4_SunflowerPath", worldRoot);
            Transform z5Root = NewGroup("Zone5_RockyArchFinish", worldRoot);

            BuildDistantVista(envRoot, mats, meshes);
            CreateAmbientPollenMotes(envRoot);

            // HUD, audio & level title banner
            Level03HudController hud = BuildHud(pixelFont, out Text coinsText);
            AudioSource checkpointAudio = CreateSfxSource(worldRoot, "SFX_Checkpoint", CheckpointSfxPath, 0.72f);
            AudioSource secretAudio = CreateSfxSource(worldRoot, "SFX_Secret", SecretSfxPath, 0.78f);
            AudioSource respawnAudio = CreateSfxSource(worldRoot, "SFX_Respawn", RespawnSfxPath, 0.60f);
            CreateBackgroundMusic();

            // The spawn volume owns the opening announcement so it fires with Dim's first step.
            CreateZoneTrigger(worldRoot, "Z1_LevelTitleTrigger", new Vector3(0f, 1.2f, -1.2f), new Vector3(8f, 4f, 5f),
                "Level 1 · Sunlit Meadow Glade", "Level 1 · Sunlit Meadow Glade", new Color(1.0f, 0.86f, 0.30f, 1f));

            // Player spawn at Zone 1 (grounded, facing the meadow route)
            GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.62f, -1.2f), coinsText, respawnAudio);

            // Main Camera smoothly tracks Dim across all five zones
            BuildMainCamera(player);

            // Build all zones & collect jump checkpoints
            var jumpLog = new List<string>();
            BuildZone1(z1Root, mats, meshes, jumpLog);
            BuildZone2(z2Root, mats, meshes, jumpLog);
            BuildZone3(z3Root, mats, meshes, checkpointAudio, jumpLog);
            BuildZone4(z4Root, mats, meshes, secretAudio, pixelFont, jumpLog);
            BuildZone5(z5Root, mats, meshes, jumpLog);

            foreach (string line in jumpLog)
            {
                Debug.Log("[Level01 JumpCheck] " + line);
            }

            // Sightline audit: no big ring/arch/lintel may cut the centre 40% of the
            // follow-cam frame from any walking sample. Counted with jump errors so a
            // broken corridor fails the build.
            sightlineErrors = AuditCameraSightlineCorridor(worldRoot);
            validationErrors += sightlineErrors;

            if (validationErrors > 0)
            {
                Debug.LogError($"[Level01SunlitMeadowBuilder] Found {validationErrors} validation error(s) " +
                    $"(jump/sightline).");
            }

            player.transform.SetParent(null);
            player.transform.rotation = Quaternion.identity;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Level01SunlitMeadowBuilder] Built '{ScenePath}' successfully! " +
                $"Collectibles={collectibleCount}, Enemies={enemyCount}, " +
                $"MovingPlatforms={movingPlatformCount}, SightlineErrors={sightlineErrors}, " +
                $"JumpErrors={validationErrors - sightlineErrors}"
            );

            // captureScreenshots is only wired to BuildAndVerify so normal menu
            // rebuilds stay fast; the sightline audit above runs on every build.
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
            Debug.LogError("[Level01SunlitMeadowBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }

    // =========================================================================
    // ZONE 1: MEADOW ENTRANCE (intro jump, sunflowers, Trypillian boundary)
    // =========================================================================
    private static void BuildZone1(Transform root, MeadowMats mats, MeadowMeshes meshes, List<string> log)
    {
        // Start meadow island — spawn point
        PlatformRecord start = CreateMeadowIsland(root, "Z1_MeadowStartIsland", new Vector3(0f, 0f, 0f), 9.0f, 8.6f, 3.6f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(-3.1f, 0f, -2.2f), 1.05f, mats, 0.2f);
        PlaceSunflowerGlade(root, new Vector3(3.2f, 0f, 1.6f), 0.95f, mats, 1.1f);
        PlaceSunflowerGlade(root, new Vector3(2.4f, 0f, -3.0f), 0.80f, mats, 2.2f);
        PlaceCrystalCluster(root, new Vector3(-3.6f, 0f, 1.4f), 1.15f, mats.crystalGold, meshes);
        PlaceCrystalCluster(root, new Vector3(3.4f, 0f, -2.7f), 0.92f, mats.crystalEmerald, meshes);
        PlaceRockOutcrop(root, new Vector3(-1.6f, 0f, 3.2f), 0.85f, mats, meshes, 14f);
        PlaceRockOutcrop(root, new Vector3(4.05f, 0f, 3.1f), 0.65f, mats, meshes, -35f);
        PlaceTrailSignpost(root, new Vector3(-2.3f, 0f, 3.0f), mats);
        // Spawn-flank pillars stay on the outer corners, never in the lens.
        PlaceTrypillianPillar(root, new Vector3(-4.15f, 0f, 3.8f), 0.85f, mats, meshes, 0f);
        PlaceTrypillianPillar(root, new Vector3(4.15f, 0f, 3.8f), 0.85f, mats, meshes, 180f);

        // Opening Pysanka Sun Compass: keeps the route centre lane clear of rings
        // and avoids overlapping the rock outcrop and trail signpost on the left.
        CreatePysankaCompass(root, new Vector3(2.1f, 1.08f, 2.0f), mats, meshes, 0.0f);

        // First beaver-dam log stepping island (teaches the hop across the gap)
        PlatformRecord log1 = CreateMovingLogPlatform(
            root, "Z1_BeaverLog_Swaying",
            new Vector3(0f, 0.15f, 7.4f),
            new[] { new Vector3(-2.4f, 0.15f, 7.4f), new Vector3(2.4f, 0.15f, 7.4f) },
            4.0f, 3.0f, 0.20f, mats, meshes
        );
        // Optional pick-up: score it at the log's side, never in the jump sightline.
        CreatePysankaCompass(root, new Vector3(-2.35f, 1.25f, 8.9f), mats, meshes, 0.9f);
        ValidateJump(log, "Start Meadow -> BeaverLog 1 (nearest)", start,
            new PlatformRecord { name = log1.name, center = new Vector3(0f, 0.15f, 7.4f), halfW = log1.halfW, halfD = log1.halfD, topY = 0.15f });

        // Sunflower Step Isle — first landing after the intro jump
        PlatformRecord step1 = CreateMeadowIsland(root, "Z1_SunflowerStepIsle", new Vector3(-0.4f, 0.45f, 13.4f), 5.4f, 4.8f, 2.7f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(-2.2f, 0.45f, 14.6f), 0.92f, mats, 2.0f);
        PlaceCrystalCluster(root, new Vector3(1.6f, 0.45f, 14.9f), 0.85f, mats.crystalCyan, meshes);
        PlaceRockOutcrop(root, new Vector3(2.1f, 0.45f, 12.0f), 0.55f, mats, meshes, 40f);
        CreatePysankaCompass(root, new Vector3(-0.4f, 1.55f, 15.4f), mats, meshes, 1.7f);
        ValidateJump(log, "BeaverLog 1 (nearest) -> Sunflower Step", log1, step1);

        // Optional west bonus perch with extra crystal gems
        PlatformRecord bonus = CreateRockyShelf(root, "Z1_BonusSunflowerPerch", new Vector3(-6.4f, 1.25f, 14.6f), 3.8f, 3.6f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(-7.6f, 1.25f, 15.6f), 0.80f, mats, 0.6f);
        PlaceCrystalCluster(root, new Vector3(-6.2f, 1.25f, 16.2f), 1.2f, mats.crystalMagenta, meshes);
        CreateBonusCrystalGem(root, new Vector3(-5.6f, 2.25f, 13.6f), mats.crystalMagenta, meshes, 0.3f);
        CreateBonusCrystalGem(root, new Vector3(-7.0f, 2.25f, 14.8f), mats.crystalGold, meshes, 1.4f);
        ValidateJump(log, "Sunflower Step -> Bonus Perch", step1, bonus);

        // Central rhythm log terrace
        PlatformRecord step2 = CreateMeadowIsland(root, "Z1_RhythmLogIsle", new Vector3(0.6f, 0.9f, 19.6f), 5.0f, 4.4f, 2.6f, mats, meshes, true);
        PlaceCrystalCluster(root, new Vector3(2.4f, 0.9f, 18.2f), 0.85f, mats.crystalEmerald, meshes);
        PlaceRockOutcrop(root, new Vector3(-1.6f, 0.9f, 20.6f), 0.6f, mats, meshes, 20f);
        CreatePysankaCompass(root, new Vector3(0.6f, 2.0f, 21.4f), mats, meshes, 2.4f);
        ValidateJump(log, "Sunflower Step -> Rhythm Log Isle", step1, step2);

        // Second swaying beaver-dam log crossing toward the first enemy meadow
        PlatformRecord log2 = CreateMovingLogPlatform(
            root, "Z1_BeaverLog_Swaying2",
            new Vector3(0.2f, 1.0f, 25.0f),
            new[] { new Vector3(-2.0f, 1.0f, 25.0f), new Vector3(2.4f, 1.0f, 25.0f) },
            3.8f, 3.0f, 0.22f, mats, meshes
        );
        ValidateJump(log, "Rhythm Log Isle -> BeaverLog 2 (nearest)", step2, log2);

        // Zone 1 exit gate: Trypillian boundary terrace.
        // Widened so the flanking gate pillars sit fully grounded on the outer
        // north corners, framing the approach without blocking the sightline.
        PlatformRecord gate = CreateTrypillianTerrace(root, "Z1_BoundaryGateIsle", new Vector3(0.0f, 1.6f, 31.4f), 8.4f, 6.0f, mats, meshes);
        PlaceTrypillianGateArch(root, new Vector3(0f, 1.6f, 33.7f), 7.2f, 4.2f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(-3.3f, 1.6f, 29.8f), 0.86f, mats, 0.5f);
        PlaceSunflowerGlade(root, new Vector3(3.3f, 1.6f, 29.8f), 0.86f, mats, 1.8f);
        CreatePysankaCompass(root, new Vector3(2.35f, 2.65f, 32.4f), mats, meshes, 3.1f);
        ValidateJump(log, "BeaverLog 2 (nearest) -> Boundary Gate Isle", log2, gate);

        // Decorative floating rock islets below Zone 1
        PlaceCrystalCluster(root, new Vector3(-6.8f, -2.6f, 22.5f), 2.3f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(7.0f, -1.9f, 24.5f), 1.9f, mats.crystalEmerald, meshes);
    }

    // =========================================================================
    // ZONE 2: LOG CROSSING (moving log platforms + level title announcement)
    // =========================================================================
    private static void BuildZone2(Transform root, MeadowMats mats, MeadowMeshes meshes, List<string> log)
    {
        PlatformRecord prevGate = new PlatformRecord { name = "Z1_BoundaryGateIsle", center = new Vector3(0f, 1.6f, 31.4f), halfW = 4.2f, halfD = 3.0f, topY = 1.6f };

        // Log Crossing entry dock (widened so flanking pillars stay firmly grounded)
        PlatformRecord dock = CreateMeadowIsland(root, "Z2_LogCrossingDock", new Vector3(0f, 2.2f, 38.2f), 8.8f, 4.4f, 2.8f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(-3.2f, 2.2f, 38.6f), 0.84f, mats, 0.3f);
        // Gateway pillars flank the dock edges, well outside the ferry sightline:
        // 7.6 m apart keeps them grounded on the outer corners and clear of the lens.
        PlaceSymmetricalTrypillianPillars(root, new Vector3(0f, 2.2f, 39.8f), 7.6f, 1.1f, mats, meshes);
        ValidateJump(log, "Boundary Gate -> Log Crossing Dock", prevGate, dock);

        // A three-beaver-log ferry that glides in a gentle triangle
        PlatformRecord ferryA = CreateMovingLogPlatform(
            root, "Z2_BeaverLog_FerryA",
            new Vector3(-3.4f, 2.35f, 43.6f),
            new[]
            {
                new Vector3(-3.4f, 2.35f, 43.6f),
                new Vector3(3.4f, 2.35f, 43.6f),
                new Vector3(0f, 2.35f, 46.2f)
            },
            3.8f, 3.0f, 0.26f, mats, meshes
        );
        CreatePysankaCompass(root, new Vector3(2.3f, 3.45f, 45.6f), mats, meshes, 0.8f);
        ValidateJump(log, "Log Crossing Dock -> Ferry A (near)", dock,
            new PlatformRecord { name = ferryA.name, center = new Vector3(-1.4f, 2.35f, 43.6f), halfW = ferryA.halfW, halfD = ferryA.halfD, topY = 2.35f });

        // Mid bridge terrace where the two log ferries meet (widened to ground flanking pillars)
        PlatformRecord mid = CreateMeadowIsland(root, "Z2_MidBridgeTerrace", new Vector3(0f, 2.5f, 50.6f), 9.6f, 5.0f, 2.9f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(3.1f, 2.5f, 50.2f), 0.86f, mats, 1.2f);
        PlaceRockOutcrop(root, new Vector3(-3.3f, 2.5f, 52.0f), 0.78f, mats, meshes, 28f);
        // Entry pillars sit grounded on the terrace's outer south corners, framing
        // the arriving ferry without floating or entering the centre sightline.
        PlaceTrypillianPillar(root, new Vector3(-4.1f, 2.5f, 48.8f), 1.25f, mats, meshes, 15f);
        PlaceTrypillianPillar(root, new Vector3(4.1f, 2.5f, 48.8f), 1.25f, mats, meshes, -15f);
        CreatePysankaCompass(root, new Vector3(2.0f, 3.6f, 51.8f), mats, meshes, 1.5f);
        ValidateJump(log, "Ferry A (apex) -> Mid Bridge Terrace",
            new PlatformRecord { name = ferryA.name, center = new Vector3(0f, 2.35f, 46.2f), halfW = ferryA.halfW, halfD = ferryA.halfD, topY = 2.35f }, mid);

        // Vertical beaver-dam log elevator
        PlatformRecord logLift = CreateMovingLogPlatform(
            root, "Z2_BeaverLog_Elevator",
            new Vector3(0f, 2.6f, 56.4f),
            new[] { new Vector3(0f, 2.6f, 56.4f), new Vector3(0f, 4.0f, 56.4f) },
            3.6f, 3.0f, 0.16f, mats, meshes
        );
        ValidateJump(log, "Mid Bridge Terrace -> Log Elevator (low)", mid, logLift);

        // Log Crossing exit rock ledge, leads to the stomp meadow
        PlatformRecord exitLedge = CreateRockyShelf(root, "Z2_LogCrossingExit", new Vector3(0.0f, 4.1f, 62.6f), 6.0f, 4.8f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(-2.4f, 4.1f, 63.8f), 0.82f, mats, 0.9f);
        CreatePysankaCompass(root, new Vector3(2.15f, 5.15f, 63.9f), mats, meshes, 2.7f);
        ValidateJump(log, "Log Elevator (top) -> Log Crossing Exit",
            new PlatformRecord { name = logLift.name, center = new Vector3(0f, 4.0f, 56.4f), halfW = logLift.halfW, halfD = logLift.halfD, topY = 4.0f }, exitLedge);

        // Static beaver-dam decor under the crossing (depth cue, non-colliding)
        CreateStaticBeaverBridgeDecor(root, new Vector3(0f, 0.1f, 46.2f), mats);
        CreateStaticBeaverBridgeDecor(root, new Vector3(0f, 1.2f, 54.0f), mats);
    }

    // =========================================================================
    // ZONE 3: STOMP MEADOW (low-poly patrolling enemies + Trypillian pillars)
    // =========================================================================
    private static void BuildZone3(Transform root, MeadowMats mats, MeadowMeshes meshes, AudioSource checkpointAudio, List<string> log)
    {
        PlatformRecord prevExit = new PlatformRecord { name = "Z2_LogCrossingExit", center = new Vector3(0f, 4.1f, 62.6f), halfW = 3.0f, halfD = 2.4f, topY = 4.1f };

        // Stomp Meadow arena (widened so the checkpoint shrine pillars sit cleanly inside the edges)
        PlatformRecord arena = CreateMeadowIsland(root, "Z3_StompMeadowArena", new Vector3(0.0f, 4.3f, 68.8f), 9.6f, 7.2f, 3.4f, mats, meshes, true);
        ValidateJump(log, "Log Crossing Exit -> Stomp Meadow Arena", prevExit, arena);

        // Patrolling Sun-Mask enemy with stompable head
        CreatePatrollingEnemy(
            root, "Z3_SunMask_Sentry", true,
            new[] { new Vector3(-2.6f, 4.3f, 68.8f), new Vector3(2.6f, 4.3f, 68.8f) },
            0.17f, mats
        );
        PlaceSunflowerGlade(root, new Vector3(-3.9f, 4.3f, 67.0f), 0.88f, mats, 0.4f);
        PlaceSunflowerGlade(root, new Vector3(3.9f, 4.3f, 67.0f), 0.88f, mats, 1.6f);
        PlaceRockOutcrop(root, new Vector3(3.9f, 4.3f, 70.2f), 0.70f, mats, meshes, -20f);
        CreatePysankaCompass(root, new Vector3(2.2f, 5.35f, 67.0f), mats, meshes, 0.6f);

        // Checkpoint shrine (Rombichno!) set inside the meadow's north edge so its
        // flanking pillars stay firmly grounded without overlapping extra pillars.
        BuildCheckpointShrine(root, new Vector3(0f, 4.3f, 71.5f), mats, meshes, checkpointAudio);
        CreatePysankaCompass(root, new Vector3(2.6f, 5.35f, 71.6f), mats, meshes, 1.9f);

        // Boulder-step path onward: rocky granite ledges
        PlatformRecord rock1 = CreateRockyShelf(root, "Z3_BoulderStep_1", new Vector3(-3.4f, 4.7f, 76.6f), 3.6f, 3.4f, mats, meshes);
        PlaceRockOutcrop(root, new Vector3(-4.4f, 4.7f, 77.2f), 0.65f, mats, meshes, 55f);
        ValidateJump(log, "Stomp Meadow -> Boulder Step 1", arena, rock1);

        PlatformRecord rock2 = CreateRockyShelf(root, "Z3_BoulderStep_2", new Vector3(0.8f, 5.1f, 81.4f), 3.6f, 3.4f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(1.8f, 5.1f, 82.4f), 0.78f, mats, 0.8f);
        CreatePysankaCompass(root, new Vector3(-0.2f, 6.15f, 82.4f), mats, meshes, 2.3f);
        ValidateJump(log, "Boulder Step 1 -> Boulder Step 2", rock1, rock2);

        PlatformRecord rock3 = CreateRockyShelf(root, "Z3_BoulderStep_3", new Vector3(-1.6f, 5.5f, 86.2f), 3.8f, 3.6f, mats, meshes);
        PlaceRockOutcrop(root, new Vector3(-2.8f, 5.5f, 86.9f), 0.7f, mats, meshes, -40f);
        ValidateJump(log, "Boulder Step 2 -> Boulder Step 3", rock2, rock3);
    }

    // =========================================================================
    // ZONE 4: SUNFLOWER PATH (sunflower glades, swaying log bridges, secret)
    // =========================================================================
    private static void BuildZone4(Transform root, MeadowMats mats, MeadowMeshes meshes, AudioSource secretAudio, Font pixelFont, List<string> log)
    {
        PlatformRecord prevRock = new PlatformRecord { name = "Z3_BoulderStep_3", center = new Vector3(-1.6f, 5.5f, 86.2f), halfW = 1.9f, halfD = 1.8f, topY = 5.5f };

        // Sunflower Glade Terrace — the grandest sunflower field in the level.
        // Every sunflower (including the Queen) hugs the left/right borders so the
        // centre lane over the glade and its swaying log bridge stays unobstructed.
        PlatformRecord glade = CreateMeadowIsland(root, "Z4_SunflowerGladeTerrace", new Vector3(0.0f, 5.7f, 92.6f), 9.2f, 7.6f, 3.6f, mats, meshes, true);
        ValidateJump(log, "Boulder Step 3 -> Sunflower Glade Terrace", prevRock, glade);

        PlaceSunflowerGlade(root, new Vector3(-3.9f, 5.7f, 90.6f), 1.08f, mats, 0.1f);
        PlaceSunflowerGlade(root, new Vector3(3.9f, 5.7f, 90.6f), 1.08f, mats, 1.3f);
        PlaceSunflowerGlade(root, new Vector3(-4.0f, 5.7f, 94.2f), 0.98f, mats, 2.5f);
        PlaceSunflowerGlade(root, new Vector3(4.0f, 5.7f, 94.2f), 0.98f, mats, 3.1f);
        PlaceSunflowerGlade(root, new Vector3(-4.0f, 5.7f, 95.6f), 1.10f, mats, 0.7f);
        PlaceSunflowerGlade(root, new Vector3(4.0f, 5.7f, 95.6f), 1.10f, mats, 1.9f);

        // The Sunflower Queen — a hero-scale sunflower standing guard on the glade's west border
        PlaceSunflowerQueen(root, new Vector3(-4.1f, 5.7f, 92.6f), mats, meshes);

        CreatePysankaCompass(root, new Vector3(-2.9f, 6.8f, 91.2f), mats, meshes, 0.5f);
        CreatePysankaCompass(root, new Vector3(2.9f, 6.8f, 91.2f), mats, meshes, 1.7f);
        PlaceCrystalCluster(root, new Vector3(-3.9f, 5.7f, 92.2f), 1.05f, mats.crystalGold, meshes);
        PlaceCrystalCluster(root, new Vector3(3.9f, 5.7f, 92.2f), 1.05f, mats.crystalCyan, meshes);

        // Second patrolling enemy on the glade's far edge
        CreatePatrollingEnemy(
            root, "Z4_MeadowBeetle_Patrol", false,
            new[] { new Vector3(-2.2f, 5.7f, 95.6f), new Vector3(2.2f, 5.7f, 95.6f) },
            0.19f, mats
        );

        // Sunlit ridge crossing: a long swaying beaver-dam log bridge
        PlatformRecord logBridge = CreateMovingLogPlatform(
            root, "Z4_BeaverLog_LongBridge",
            new Vector3(-2.2f, 5.9f, 99.6f),
            new[] { new Vector3(-2.2f, 5.9f, 99.6f), new Vector3(2.2f, 5.65f, 99.6f) },
            4.2f, 3.0f, 0.26f, mats, meshes
        );
        // Pick-up for the moving bridge itself, scored on its side swing lane.
        CreatePysankaCompass(root, new Vector3(2.9f, 7.0f, 99.6f), mats, meshes, 2.8f);
        ValidateJump(log, "Sunflower Glade -> Long Log Bridge", glade,
            new PlatformRecord { name = logBridge.name, center = new Vector3(-0.3f, 5.9f, 99.6f), halfW = logBridge.halfW, halfD = logBridge.halfD, topY = 5.9f });

        // Upper ridge rock terrace (widened for grounded flanking pillars)
        PlatformRecord ridge = CreateRockyShelf(root, "Z4_SunlitRidgeTerrace", new Vector3(0f, 6.15f, 105.2f), 8.2f, 5.6f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(-3.1f, 6.15f, 106.4f), 0.88f, mats, 1.1f);
        PlaceRockOutcrop(root, new Vector3(3.2f, 6.15f, 106.2f), 0.85f, mats, meshes, 35f);
        // Boundary pillars sit grounded on the terrace's left/right edges.
        PlaceSymmetricalTrypillianPillars(root, new Vector3(0f, 6.15f, 107.2f), 6.8f, 1.0f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(2.2f, 7.2f, 106.2f), mats, meshes, 0.4f);
        ValidateJump(log, "Long Log Bridge -> Sunlit Ridge Terrace", logBridge, ridge);

        // Optional secret side path: a high rock shelf with a waving meadow snail
        PlatformRecord sec1 = CreateRockyShelf(root, "Z4_Secret_Step1", new Vector3(-5.6f, 6.5f, 98.2f), 3.0f, 2.8f, mats, meshes);
        CreateBonusCrystalGem(root, new Vector3(-5.6f, 7.5f, 98.2f), mats.crystalCyan, meshes, 0.2f);
        ValidateJump(log, "Sunflower Glade -> Secret Step 1", glade, sec1);

        PlatformRecord secPerch = CreateMeadowIsland(root, "Z4_Secret_SnailPerch", new Vector3(-9.0f, 6.9f, 102.2f), 5.0f, 4.6f, 2.6f, mats, meshes, true);
        PlaceSunflowerGlade(root, new Vector3(-10.6f, 6.9f, 103.6f), 0.74f, mats, 0.4f);
        ValidateJump(log, "Secret Step 1 -> Snail Perch", sec1, secPerch);

        BuildWavingMeadowSnail(new Vector3(-9.2f, 6.9f, 102.6f), root, mats, meshes, pixelFont, secretAudio);
        CreateBonusCrystalGem(root, new Vector3(-8.2f, 8.0f, 101.6f), mats.crystalMagenta, meshes, 1.2f);
        CreateBonusCrystalGem(root, new Vector3(-10.0f, 8.0f, 103.2f), mats.crystalGold, meshes, 2.3f);
    }

    // =========================================================================
    // ZONE 5: ROCKY ARCH FINISH (finish portal loading Level02)
    // =========================================================================
    private static void BuildZone5(Transform root, MeadowMats mats, MeadowMeshes meshes, List<string> log)
    {
        PlatformRecord prevRidge = new PlatformRecord { name = "Z4_SunlitRidgeTerrace", center = new Vector3(0f, 6.15f, 105.2f), halfW = 4.1f, halfD = 2.8f, topY = 6.15f };

        // Summit approach rock steps
        PlatformRecord s1 = CreateRockyShelf(root, "Z5_SummitStone_1", new Vector3(0.0f, 6.6f, 110.4f), 3.8f, 3.4f, mats, meshes);
        ValidateJump(log, "Sunlit Ridge -> Summit Stone 1", prevRidge, s1);

        PlatformRecord s2 = CreateRockyShelf(root, "Z5_SummitStone_2", new Vector3(2.4f, 7.0f, 114.8f), 3.6f, 3.2f, mats, meshes);
        PlaceSunflowerGlade(root, new Vector3(3.4f, 7.0f, 115.6f), 0.76f, mats, 0.5f);
        CreatePysankaCompass(root, new Vector3(2.4f, 8.05f, 115.9f), mats, meshes, 1.4f);
        ValidateJump(log, "Summit Stone 1 -> Summit Stone 2", s1, s2);

        // Swaying summit log step
        PlatformRecord logTop = CreateMovingLogPlatform(
            root, "Z5_BeaverLog_Summit",
            new Vector3(-1.2f, 7.25f, 119.8f),
            new[] { new Vector3(-1.2f, 7.25f, 119.8f), new Vector3(1.6f, 7.55f, 119.8f) },
            3.6f, 3.0f, 0.24f, mats, meshes
        );
        ValidateJump(log, "Summit Stone 2 -> Summit Log", s2,
            new PlatformRecord { name = logTop.name, center = new Vector3(0.2f, 7.4f, 119.8f), halfW = logTop.halfW, halfD = logTop.halfD, topY = 7.4f });

        // Final Rocky Arch terrace: the Finish portal
        PlatformRecord archTerrace = CreateMeadowIsland(root, "Z5_RockyArchTerrace", new Vector3(0.0f, 7.7f, 126.2f), 10.4f, 9.0f, 5.2f, mats, meshes, true);
        ValidateJump(log, "Summit Log -> Rocky Arch Terrace", logTop, archTerrace);

        BuildFinishArch(root, new Vector3(0f, 7.7f, 128.0f), mats, meshes);

        PlaceSunflowerGlade(root, new Vector3(-3.8f, 7.7f, 124.6f), 0.96f, mats, 0.2f);
        PlaceSunflowerGlade(root, new Vector3(3.8f, 7.7f, 124.6f), 0.96f, mats, 1.5f);
        PlaceRockOutcrop(root, new Vector3(-4.3f, 7.7f, 128.6f), 1.05f, mats, meshes, 22f);
        PlaceRockOutcrop(root, new Vector3(4.3f, 7.7f, 128.6f), 1.05f, mats, meshes, -18f);
        PlaceTrypillianPillar(root, new Vector3(-3.9f, 7.7f, 130.2f), 1.3f, mats, meshes, 10f);
        PlaceTrypillianPillar(root, new Vector3(3.9f, 7.7f, 130.2f), 1.3f, mats, meshes, -10f);
        PlaceCrystalCluster(root, new Vector3(-4.6f, 7.7f, 126.4f), 1.4f, mats.crystalGold, meshes);
        PlaceCrystalCluster(root, new Vector3(4.6f, 7.7f, 126.4f), 1.4f, mats.crystalEmerald, meshes);
        CreatePysankaCompass(root, new Vector3(-3.2f, 8.8f, 124.4f), mats, meshes, 0.8f);
        CreatePysankaCompass(root, new Vector3(3.2f, 8.8f, 124.4f), mats, meshes, 2.0f);
    }

    // =========================================================================
    // ARCHITECTURE & PLATFORM BUILDERS
    // =========================================================================
    private static PlatformRecord CreateMeadowIsland(Transform parent, string name, Vector3 center, float width, float depth, float cragHeight, MeadowMats mats, MeadowMeshes meshes, bool grassy)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.52f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        // Sculpted grass-meadow top (custom jittered mesh, no flat primitive look)
        CreateCustomMeshChild(root.transform, "MeadowCap", meshes.meadowIsland,
            new Vector3(0f, -0.02f, 0f), new Vector3(width * 0.50f, 0.42f, depth * 0.50f),
            grassy ? mats.meadowGrass : mats.graniteTop);

        // Beveled warm granite stone rim beneath the meadow
        CreateMeshChild(root.transform, "StoneRim", PrimitiveType.Cube,
            new Vector3(0f, -0.46f, 0f), new Vector3(width, 0.30f, depth),
            mats.graniteRock);

        // Tapered rocky underside crag with sunlit granite shoulder
        GameObject crag = CreateCustomMeshChild(root.transform, "RockyCrag", meshes.cragIsland,
            new Vector3(0f, -0.60f, 0f), new Vector3(width * 0.54f, cragHeight, depth * 0.54f),
            mats.rockCrag);
        int seed = Mathf.Abs(name.GetHashCode());
        crag.transform.localRotation = Quaternion.Euler(0f, (seed & 7) * 45f, 0f);

        // Sunlit shoulder boulders hugging the rim
        GameObject shoulder = CreateCustomMeshChild(root.transform, "SunlitShoulder", meshes.cragIsland,
            new Vector3(width * 0.10f, -0.30f, -depth * 0.06f), new Vector3(width * 0.40f, cragHeight * 0.52f, depth * 0.40f),
            mats.rockSunlit);
        shoulder.transform.localRotation = Quaternion.Euler(0f, ((seed >> 3) & 3) * 60f, 0f);

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateRockyShelf(Transform parent, string name, Vector3 center, float width, float depth, MeadowMats mats, MeadowMeshes meshes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.56f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        // Warm granite slab top with sunlit chamfer
        CreateMeshChild(root.transform, "GraniteTopSlab", PrimitiveType.Cube,
            new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.28f, depth), mats.graniteTop);
        CreateMeshChild(root.transform, "ChamferRim", PrimitiveType.Cube,
            new Vector3(0f, -0.40f, 0f), new Vector3(width, 0.24f, depth), mats.rockSunlit);

        // Craggy rock underside
        GameObject crag = CreateCustomMeshChild(root.transform, "ShelfCrag", meshes.cragIsland,
            new Vector3(0f, -0.52f, 0f), new Vector3(width * 0.52f, 2.2f, depth * 0.52f), mats.rockCrag);
        crag.transform.localRotation = Quaternion.Euler(0f, (Mathf.Abs(name.GetHashCode()) & 7) * 45f, 0f);

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateTrypillianTerrace(Transform parent, string name, Vector3 center, float width, float depth, MeadowMats mats, MeadowMeshes meshes)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.52f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        CreateMeshChild(root.transform, "PaintedDeck", PrimitiveType.Cube,
            new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.28f, depth), mats.trypillianIvory);
        CreateMeshChild(root.transform, "TerracottaBand", PrimitiveType.Cube,
            new Vector3(0f, -0.42f, 0f), new Vector3(width, 0.30f, depth), mats.trypillianClay);

        // Painted Trypillian spiral strip down the middle of the deck
        CreateMeshChild(root.transform, "PaintedInlay", PrimitiveType.Cube,
            new Vector3(0f, -0.02f, 0f), new Vector3(Mathf.Min(width, depth) * 0.46f, 0.05f, Mathf.Min(width, depth) * 0.46f), mats.trypillianPainted)
            .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        CreateMeshChild(root.transform, "GoldRombInlay", PrimitiveType.Cube,
            new Vector3(0f, -0.005f, 0f), new Vector3(Mathf.Min(width, depth) * 0.28f, 0.05f, Mathf.Min(width, depth) * 0.28f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Hanging carved stone underside
        CreateCustomMeshChild(root.transform, "StoneUnderCrag", meshes.cragIsland,
            new Vector3(0f, -0.55f, 0f), new Vector3(width * 0.48f, 1.85f, depth * 0.48f), mats.trypillianDark);

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateMovingLogPlatform(Transform parent, string name, Vector3 startPos, Vector3[] waypoints, float width, float depth, float speed, MeadowMats mats, MeadowMeshes meshes)
    {
        movingPlatformCount++;
        GameObject wrapper = new GameObject(name + "_Rig");
        wrapper.transform.SetParent(parent);

        GameObject[] wpObjs = CreateWaypoints(wrapper.transform, waypoints);

        // Moving root keeps scale (1,1,1) so StickyPlatform parenting never skews Dim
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

        // Beaver-dam bundled gnarled timber logs (sculpted custom mesh, not plain cylinders)
        int logCount = 4;
        float logDia = depth / logCount;
        for (int i = 0; i < logCount; i++)
        {
            float zOff = -depth * 0.5f + logDia * (i + 0.5f);
            GameObject log = CreateCustomMeshChild(mover.transform, $"TimberLog_{i}", meshes.logBark,
                new Vector3(0f, -0.28f, zOff), new Vector3(width, logDia * 0.94f, logDia * 0.94f), mats.beaverLog);
            log.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0) ? 0f : 180f);

            // Cut end grains (ringed log cross-sections)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject cap = CreateMeshChild(mover.transform, $"LogEnd_{i}_{side}", PrimitiveType.Cylinder,
                    new Vector3(side * (width * 0.5f + 0.01f), -0.28f, zOff),
                    new Vector3(logDia * 0.76f, 0.03f, logDia * 0.76f), mats.logEndGrain);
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

    // =========================================================================
    // ARCHITECTURAL PROPS
    // =========================================================================
    private static void PlaceTrypillianPillar(Transform parent, Vector3 basePos, float scale, MeadowMats mats, MeadowMeshes meshes, float yaw)
    {
        GameObject pillar = new GameObject("Trypillian_PaintedPillar");
        pillar.transform.SetParent(parent);
        pillar.transform.position = basePos;
        pillar.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        pillar.transform.localScale = Vector3.one * scale;

        // Stepped terracotta plinth
        CreateMeshChild(pillar.transform, "Plinth", PrimitiveType.Cube,
            new Vector3(0f, 0.12f, 0f), new Vector3(1.05f, 0.24f, 1.05f), mats.trypillianClay);
        // Fluted earthen body
        CreateCustomMeshChild(pillar.transform, "FlutedBody", meshes.flutedPillar,
            new Vector3(0f, 1.25f, 0f), new Vector3(0.62f, 2.25f, 0.62f), mats.trypillianIvory);
        // Painted spiral bands (terracotta & gold)
        for (int i = 0; i < 3; i++)
        {
            CreateMeshChild(pillar.transform, $"PaintedBand_{i}", PrimitiveType.Cylinder,
                new Vector3(0f, 0.45f + i * 0.72f, 0f), new Vector3(0.78f, 0.10f, 0.78f),
                i % 2 == 0 ? mats.trypillianPainted : mats.trypillianClay);
        }
        // Crown cap + sun-gold finial orb
        CreateMeshChild(pillar.transform, "CrownCap", PrimitiveType.Cube,
            new Vector3(0f, 2.42f, 0f), new Vector3(1.0f, 0.22f, 1.0f), mats.trypillianClay);
        CreateMeshChild(pillar.transform, "SunOrb", PrimitiveType.Sphere,
            new Vector3(0f, 2.72f, 0f), new Vector3(0.42f, 0.42f, 0.42f), mats.sunGold);
        // Finial halo: a jewel-scale ring hugging the orb. Kept small (0.34 -> ~0.68 m)
        // so pillars read as ornamented posts and never as giant rings hovering over
        // the platforming lane when the follow camera passes above them.
        CreateCustomMeshChild(pillar.transform, "SunRing", meshes.torusRing,
            new Vector3(0f, 2.72f, 0f), new Vector3(0.34f, 0.34f, 0.34f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private static void PlaceSymmetricalTrypillianPillars(Transform parent, Vector3 center, float spacing, float scale, MeadowMats mats, MeadowMeshes meshes)
    {
        PlaceTrypillianPillar(parent, center + new Vector3(-spacing * 0.5f, 0f, 0f), scale, mats, meshes, 0f);
        PlaceTrypillianPillar(parent, center + new Vector3(spacing * 0.5f, 0f, 0f), scale, mats, meshes, 180f);

        // The two pillars stay separate (no lintel or ring strung between them): a
        // spanning beam or floating sun-ring would cut across the centre sightline
        // to the platforms ahead. The sun-orb + sun-ring finials on each pillar
        // (added by PlaceTrypillianPillar) keep the Trypillian henge read.
    }

    private static void PlaceTrypillianGateArch(Transform parent, Vector3 baseCenter, float width, float height, MeadowMats mats, MeadowMeshes meshes)
    {
        // Zone 1 boundary marker: two Trypillian gate pillars flanked wide to the
        // left/right edges of the terrace. The old spanning ArchBeam and floating
        // SunEmblem ring were removed because they sat directly over the centre
        // lane the follow camera looks along, cutting the sightline to Zone 2.
        GameObject arch = new GameObject("Trypillian_GateArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(arch.transform, $"Pillar_{side}", meshes.flutedPillar,
                new Vector3(side * width * 0.5f, height * 0.5f, 0f), new Vector3(0.62f, height, 0.62f), mats.trypillianIvory);
            CreateMeshChild(arch.transform, $"Cap_{side}", PrimitiveType.Cube,
                new Vector3(side * width * 0.5f, height + 0.15f, 0f), new Vector3(1.2f, 0.3f, 1.2f), mats.trypillianClay);
            CreateMeshChild(arch.transform, $"PaintedCollar_{side}", PrimitiveType.Cylinder,
                new Vector3(side * width * 0.5f, height * 0.55f, 0f), new Vector3(0.86f, 0.09f, 0.86f), mats.trypillianPainted);
            // Small sun-gold finial orb on each pillar cap (no ring, no beam).
            CreateMeshChild(arch.transform, $"CapOrb_{side}", PrimitiveType.Sphere,
                new Vector3(side * width * 0.5f, height + 0.52f, 0f), new Vector3(0.36f, 0.36f, 0.36f), mats.sunGold);
        }
    }

    private static void PlaceSunflowerGlade(Transform parent, Vector3 basePos, float scale, MeadowMats mats, float phase)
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
            AddSunflowerHeadSway(head, phase + i * 0.9f);

            CreateMeshChild(head.transform, "SeedDisc", PrimitiveType.Cylinder,
                Vector3.zero, new Vector3(0.42f, 0.06f, 0.42f), mats.sunflowerCenter)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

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

    private static void PlaceSunflowerQueen(Transform parent, Vector3 basePos, MeadowMats mats, MeadowMeshes meshes)
    {
        // Hero-scale sunflower: swaying stem, grand petal crown and golden halo
        GameObject queen = new GameObject("SunflowerQueen");
        queen.transform.SetParent(parent);
        queen.transform.position = basePos;

        float h = 2.3f;
        GameObject stem = CreateMeshChild(queen.transform, "Stem", PrimitiveType.Cylinder,
            new Vector3(0f, h * 0.5f, 0f), new Vector3(0.22f, h * 0.5f, 0.22f), mats.sunflowerStem);
        stem.transform.localRotation = Quaternion.Euler(0f, 0f, 4f);

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject leaf = CreateMeshChild(queen.transform, $"BigLeaf_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.42f, h * 0.58f, 0f), new Vector3(0.72f, 0.14f, 0.36f), mats.sunflowerStem);
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, side * 32f);
        }

        GameObject head = new GameObject("Head");
        head.transform.SetParent(queen.transform, false);
        head.transform.localPosition = new Vector3(0f, h, 0f);
        head.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
        AddSunflowerHeadSway(head, 0.35f);

        CreateCustomMeshChild(head.transform, "QueenDisc", meshes.sunflowerHead, Vector3.zero, new Vector3(1.0f, 1.0f, 1.0f), mats.sunflowerCenter);
        int petals = 12;
        for (int p = 0; p < petals; p++)
        {
            float a = p * (Mathf.PI * 2f / petals);
            GameObject petal = CreateMeshChild(head.transform, $"QueenPetal_{p}", PrimitiveType.Sphere,
                new Vector3(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.52f, -0.04f), new Vector3(0.42f, 0.26f, 0.09f), mats.sunflowerPetal);
            petal.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
        }

        // Golden halo ring behind the head
        // The Queen's former halo ring is replaced by a small golden sun-tip orb
        // on the petal crown: no large hoop floats over the glade lane any more.
        GameObject crownTip = CreateCustomMeshChild(queen.transform, "QueenCrownOrb", meshes.crystalOcta,
            new Vector3(0f, h + 0.78f, 0.04f), new Vector3(0.20f, 0.28f, 0.20f), mats.sunGold);
        AddAmbientSpin(crownTip, new Vector3(0f, 24f, 0f), 0.04f);
    }

    private static void PlaceCrystalCluster(Transform parent, Vector3 pos, float scale, Material mat, MeadowMeshes meshes)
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

    private static void PlaceRockOutcrop(Transform parent, Vector3 basePos, float scale, MeadowMats mats, MeadowMeshes meshes, float yaw)
    {
        GameObject outcrop = new GameObject("GraniteOutcrop");
        outcrop.transform.SetParent(parent);
        outcrop.transform.position = basePos;
        outcrop.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        outcrop.transform.localScale = Vector3.one * scale;

        // Faceted granite boulder pair (custom island mesh reads as sculpted rock)
        GameObject boulder = CreateCustomMeshChild(outcrop.transform, "BoulderMain", meshes.cragIsland,
            new Vector3(0f, 0.25f, 0f), new Vector3(0.95f, 1.05f, 0.85f), mats.graniteRock);
        boulder.transform.localRotation = Quaternion.Euler(180f, 30f, 0f);
        GameObject boulder2 = CreateCustomMeshChild(outcrop.transform, "BoulderSunlit", meshes.cragIsland,
            new Vector3(0.42f, 0.14f, 0.22f), new Vector3(0.55f, 0.62f, 0.52f), mats.rockSunlit);
        boulder2.transform.localRotation = Quaternion.Euler(180f, 110f, 0f);

        // Grass tufts at the rock foot
        for (int g = 0; g < 3; g++)
        {
            float ga = g * 2.1f + yaw * 0.05f;
            CreateCustomMeshChild(outcrop.transform, $"GrassTuft_{g}", meshes.grassTuft,
                new Vector3(Mathf.Cos(ga) * 0.72f, 0.05f, Mathf.Sin(ga) * 0.72f), Vector3.one * 0.85f, mats.meadowGrassLight);
        }
    }

    private static void PlaceTrailSignpost(Transform parent, Vector3 basePos, MeadowMats mats)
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

    private static void CreateStaticBeaverBridgeDecor(Transform parent, Vector3 pos, MeadowMats mats)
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

    private static void BuildCheckpointShrine(Transform parent, Vector3 baseCenter, MeadowMats mats, MeadowMeshes meshes, AudioSource sfx)
    {
        GameObject shrine = new GameObject("Checkpoint_Shrine_Sunlit");
        shrine.transform.SetParent(parent);
        shrine.transform.position = baseCenter;

        // Pillars stand on the meadow's outer borders so the checkpoint pad and
        // the path onward to the boulder steps are fully visible through the
        // centre lane. There is no lintel or ring strung across the lane: the
        // floating Sun-Romb beacon marks the checkpoint from above instead.
        const float pillarSpacing = 4.0f;
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(shrine.transform, $"Pillar_{side}", meshes.flutedPillar,
                new Vector3(side * pillarSpacing, 1.95f, 0.2f), new Vector3(0.55f, 3.9f, 0.55f), mats.trypillianIvory);
            CreateMeshChild(shrine.transform, $"PillarCap_{side}", PrimitiveType.Cube,
                new Vector3(side * pillarSpacing, 3.95f, 0.2f), new Vector3(1.1f, 0.3f, 1.1f), mats.trypillianClay);
        }

        GameObject leftFlame = CreateCustomMeshChild(shrine.transform, "BeaconFlame_L", meshes.crystalOcta,
            new Vector3(-pillarSpacing, 4.65f, 0.2f), new Vector3(0.55f, 0.85f, 0.55f), mats.crystalCyan);
        GameObject rightFlame = CreateCustomMeshChild(shrine.transform, "BeaconFlame_R", meshes.crystalOcta,
            new Vector3(pillarSpacing, 4.65f, 0.2f), new Vector3(0.55f, 0.85f, 0.55f), mats.crystalCyan);
        // Beacons are raised high and thin: the Sun-Romb floats above the pad at
        // 6.6 m, clear of Dim's head and the sightline beyond.
        GameObject centerRomb = CreateCustomMeshChild(shrine.transform, "CenterRombBeacon", meshes.crystalOcta,
            new Vector3(0f, 6.6f, 0.2f), new Vector3(0.85f, 1.15f, 0.85f), mats.crystalCyan);
        AddAmbientSpin(centerRomb, new Vector3(0f, 48f, 0f), 0.18f);

        GameObject pad = CreateMeshChild(shrine.transform, "RombPad", PrimitiveType.Cube,
            new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 2.4f), mats.sunGold);
        pad.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Checkpoint trigger volume
        GameObject trig = new GameObject("CheckpointTrigger");
        trig.transform.SetParent(shrine.transform, false);
        trig.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        BoxCollider col = trig.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(3.2f, 2.6f, 3.2f);
        Level03TriggerEvent evt = trig.AddComponent<Level03TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "CHECKPOINT";
        so.FindProperty("popupColor").colorValue = new Color(1.0f, 0.86f, 0.28f, 1f);
        so.FindProperty("popupDuration").floatValue = 2.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = shrine.transform;
        so.FindProperty("activateGlowRenderers").arraySize = 3;
        so.FindProperty("activateGlowRenderers").GetArrayElementAtIndex(0).objectReferenceValue = leftFlame.GetComponent<Renderer>();
        so.FindProperty("activateGlowRenderers").GetArrayElementAtIndex(1).objectReferenceValue = rightFlame.GetComponent<Renderer>();
        so.FindProperty("activateGlowRenderers").GetArrayElementAtIndex(2).objectReferenceValue = centerRomb.GetComponent<Renderer>();
        so.FindProperty("activatedColor").colorValue = new Color(1.0f, 0.82f, 0.20f, 1f);
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        GameObject respawnMarker = new GameObject("CheckpointRespawnMarker");
        respawnMarker.transform.SetParent(shrine.transform, false);
        respawnMarker.transform.localPosition = new Vector3(0f, 0.9f, -1.8f);
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = respawnMarker.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildFinishArch(Transform parent, Vector3 baseCenter, MeadowMats mats, MeadowMeshes meshes)
    {
        GameObject arch = new GameObject("SunlitFinishArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        // Twin sandstone & terracotta Trypillian gate pillars
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(arch.transform, $"ArchPillar_{side}", meshes.flutedPillar,
                new Vector3(side * 2.6f, 2.5f, 0f), new Vector3(0.66f, 5.0f, 0.66f), mats.shrineSandstone);
            CreateMeshChild(arch.transform, $"ArchBase_{side}", PrimitiveType.Cube,
                new Vector3(side * 2.6f, 0.3f, 0f), new Vector3(1.25f, 0.6f, 1.25f), mats.trypillianClay);
            CreateMeshChild(arch.transform, $"ArchBand_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 2.6f, 2.6f, 0f), new Vector3(0.95f, 0.11f, 0.95f), mats.trypillianPainted);
            CreateMeshChild(arch.transform, $"ArchCap_{side}", PrimitiveType.Cube,
                new Vector3(side * 2.6f, 5.15f, 0f), new Vector3(1.3f, 0.34f, 1.3f), mats.trypillianClay);
            GameObject brazier = CreateCustomMeshChild(arch.transform, $"BrazierFlame_{side}", meshes.crystalOcta,
                new Vector3(side * 2.6f, 5.75f, 0f), new Vector3(0.62f, 1.0f, 0.62f), mats.crystalGold);
            AddAmbientSpin(brazier, new Vector3(0f, 55f, 0f), 0.16f);
        }

        // Sandstone lintel + compact golden Sun-Ring halo mounted on the lintel:
        // it stays up in the arch's crown, so the final jump below is never obscured.
        CreateMeshChild(arch.transform, "ArchLintel", PrimitiveType.Cube,
            new Vector3(0f, 5.6f, 0f), new Vector3(6.8f, 0.5f, 1.0f), mats.trypillianClay);
        // Golden Sun-Ring crest mounted vertically at the arch crown, well above
        // the portal opening so the final jump reads straight through it.
        GameObject halo = CreateCustomMeshChild(arch.transform, "FinishSunHalo", meshes.torusRing,
            new Vector3(0f, 6.95f, 0.55f), new Vector3(1.25f, 1.25f, 1.6f), mats.sunGold);
        halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddAmbientSpin(halo, new Vector3(0f, 0f, 14f), 0f);

        // Flag pole + Ukrainian azure & gold hero flag (matching Level 3's pride of place)
        CreateMeshChild(arch.transform, "FlagPole", PrimitiveType.Cylinder,
            new Vector3(0f, 3.3f, 0.55f), new Vector3(0.20f, 3.3f, 0.20f), mats.sunGold);
        GameObject tryzubTop = CreateCustomMeshChild(arch.transform, "Tryzub_Crest_Finial", meshes.tryzub,
            new Vector3(0f, 6.75f, 0.55f), new Vector3(1.0f, 1.0f, 1.0f), mats.ukraineGold);
        AddAmbientBobAndSway(tryzubTop, 0.08f, 1.6f, new Vector3(0f, 14f, 0f), 1.1f, 0f);

        GameObject flagPivot = new GameObject("HeroFlagPivot");
        flagPivot.transform.SetParent(arch.transform, false);
        flagPivot.transform.localPosition = new Vector3(0.12f, 4.9f, 0.55f);
        AddAmbientBobAndSway(flagPivot, 0f, 1f, new Vector3(0f, 10f, 0f), 2.4f, 0f);
        // The banner flies from the top of the arch mast, clear of the portal.
        CreateCustomMeshChild(flagPivot.transform, "Flag_TopAzure", meshes.flagWave,
            new Vector3(1.25f, 0.32f, 0f), new Vector3(2.4f, 0.62f, 1f), mats.flagAzure);
        CreateCustomMeshChild(flagPivot.transform, "Flag_BottomGold", meshes.flagWave,
            new Vector3(1.25f, -0.32f, 0f), new Vector3(2.4f, 0.62f, 1f), mats.flagGold);

        // Finish Trigger using existing Finish.cs (buildIndex + 1 -> Level02!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(arch.transform, false);
        finish.transform.localPosition = new Vector3(0f, 1.9f, 0.3f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(4.6f, 3.6f, 2.6f);
        finish.AddComponent<Finish>();

        // Glowing golden portal threshold: a compact, properly proportioned ring
        // lying flat at the arch's foot, marking the finish line without ever
        // reaching up into the follow camera's centre lane on the last jump.
        GameObject beam = CreateCustomMeshChild(finish.transform, "FinishPortalRing", meshes.torusRing,
            new Vector3(0f, -1.78f, 0f), new Vector3(0.90f, 0.90f, 0.90f), mats.crystalGold);
        beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddAmbientSpin(beam, new Vector3(0f, 0f, 40f), 0.12f);
    }

    // =========================================================================
    // COLLECTIBLES, ENEMIES
    // =========================================================================
    private static void CreatePysankaCompass(Transform parent, Vector3 pos, MeadowMats mats, MeadowMeshes meshes, float phase)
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
        AddCollectibleRotation(visual, 0.20f);

        // Egg-shaped Pysanka core with golden Trypillian band
        CreateCustomMeshChild(visual.transform, "EggBody", meshes.pysankaEgg,
            Vector3.zero, new Vector3(0.46f, 0.56f, 0.46f), mats.trypillianClay);
        CreateCustomMeshChild(visual.transform, "EggBand", meshes.torusRing,
            Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Orbiting brass compass ring + 4 cardinal sun-points.
        // Kept compact (radius ~0.29) so the collectible's ring reads as a jewel
        // and never behaves like a large hoop in front of the camera.
        GameObject ring = CreateCustomMeshChild(visual.transform, "CompassRing", meshes.torusRing,
            Vector3.zero, new Vector3(0.40f, 0.40f, 0.40f), mats.crystalGold);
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

    private static void CreateBonusCrystalGem(Transform parent, Vector3 pos, Material gemMat, MeadowMeshes meshes, float phase)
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
        AddCollectibleRotation(visual, 0.24f);

        CreateCustomMeshChild(visual.transform, "GemBody", meshes.crystalOcta,
            Vector3.zero, new Vector3(0.46f, 0.72f, 0.46f), gemMat);
        GameObject halo = CreateCustomMeshChild(visual.transform, "GemHalo", meshes.torusRing,
            Vector3.zero, new Vector3(0.36f, 0.36f, 0.36f), gemMat);
        halo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }

    private static void CreatePatrollingEnemy(Transform parent, string name, bool solarVariant, Vector3[] waypoints, float speed, MeadowMats mats)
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

        // Low-poly toon body
        Material bodyMat = solarVariant ? mats.enemySolar : mats.enemyMeadow;
        CreateMeshChild(enemy.transform, "BodyCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.36f, 0f), new Vector3(1.16f, 0.68f, 1.16f), bodyMat);

        // Cute-fierce eyes & side horns
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(enemy.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.46f), new Vector3(0.22f, 0.20f, 0.16f), mats.eyeGlow);
            CreateMeshChild(enemy.transform, $"Pupil_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.53f), new Vector3(0.10f, 0.12f, 0.08f), mats.eyeDark);
            CreateMeshChild(enemy.transform, $"Horn_{side}", PrimitiveType.Cube,
                new Vector3(side * 0.58f, 0.42f, 0f), new Vector3(0.24f, 0.26f, 0.24f), mats.enemyHorn)
                .transform.localRotation = Quaternion.Euler(0f, 0f, side * 38f);
        }

        // Forgiving stompable "Enemy Head" cap above the body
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

    private static void BuildWavingMeadowSnail(Vector3 basePos, Transform root, MeadowMats mats, MeadowMeshes meshes, Font pixelFont, AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("EasterEgg_WavingSnail");
        snailRoot.transform.SetParent(root);
        snailRoot.transform.position = basePos;
        snailRoot.transform.localRotation = Quaternion.Euler(0f, 135f, 0f);

        CreateMeshChild(snailRoot.transform, "SnailPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(1.65f, 0.14f, 1.65f), mats.graniteRock);

        GameObject bodyRig = new GameObject("SnailBodyRig");
        bodyRig.transform.SetParent(snailRoot.transform, false);
        bodyRig.transform.localPosition = new Vector3(0f, 0.30f, 0f);
        AddAmbientBobAndSway(bodyRig, 0.04f, 2.1f, new Vector3(0f, 4f, 0f), 1.4f, 0f);

        CreateMeshChild(bodyRig.transform, "BodyFoot", PrimitiveType.Capsule,
            new Vector3(0f, 0.08f, -0.05f), new Vector3(0.46f, 0.56f, 0.42f), mats.enemyHeadCap)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreateMeshChild(bodyRig.transform, "Head", PrimitiveType.Sphere,
            new Vector3(0f, 0.38f, 0.40f), new Vector3(0.46f, 0.44f, 0.44f), mats.enemyHeadCap);

        GameObject shell = CreateMeshChild(bodyRig.transform, "ShellOuter", PrimitiveType.Sphere,
            new Vector3(0f, 0.50f, -0.18f), new Vector3(0.78f, 0.78f, 0.52f), mats.trypillianClay);
        shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        CreateCustomMeshChild(bodyRig.transform, "ShellSpiralTrim", meshes.torusRing,
            new Vector3(0.24f, 0.50f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        CreateCustomMeshChild(bodyRig.transform, "ShellSpiralTrimL", meshes.torusRing,
            new Vector3(-0.24f, 0.50f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(bodyRig.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 0.14f, 0.65f, 0.46f), new Vector3(0.06f, 0.16f, 0.06f), mats.enemyHeadCap);
            CreateMeshChild(bodyRig.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f, 0.80f, 0.48f), new Vector3(0.14f, 0.14f, 0.14f), mats.eyeDark);
            CreateMeshChild(bodyRig.transform, $"EyeGlint_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f + 0.03f, 0.83f, 0.54f), new Vector3(0.045f, 0.045f, 0.045f), mats.eyeGlow);
        }

        // Waving leaf-arm
        GameObject waveArmPivot = new GameObject("WavingArmPivot");
        waveArmPivot.transform.SetParent(bodyRig.transform, false);
        waveArmPivot.transform.localPosition = new Vector3(0.24f, 0.38f, 0.36f);
        CreateMeshChild(waveArmPivot.transform, "Arm", PrimitiveType.Capsule,
            new Vector3(0.12f, 0.14f, 0.04f), new Vector3(0.10f, 0.22f, 0.10f), mats.enemyHeadCap)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        CreateMeshChild(waveArmPivot.transform, "TinyHand", PrimitiveType.Sphere,
            new Vector3(0.24f, 0.29f, 0.06f), new Vector3(0.16f, 0.16f, 0.14f), mats.sunflowerPetal);
        AddAmbientBobAndSway(waveArmPivot, 0f, 1f, new Vector3(0f, 0f, 32f), 5.6f, 0.2f);

        // Mini stack of BACON PANCAKES beside the snail
        GameObject plate = new GameObject("BaconPancakesStack");
        plate.transform.SetParent(snailRoot.transform, false);
        plate.transform.localPosition = new Vector3(-0.78f, 0.28f, 0.35f);
        CreateMeshChild(plate.transform, "Plate", PrimitiveType.Cylinder,
            Vector3.zero, new Vector3(0.75f, 0.04f, 0.75f), mats.trypillianIvory);
        for (int p = 0; p < 3; p++)
        {
            CreateMeshChild(plate.transform, $"Pancake_{p}", PrimitiveType.Cylinder,
                new Vector3(0f, 0.08f + p * 0.085f, 0f), new Vector3(0.56f, 0.04f, 0.56f), mats.logEndGrain);
        }
        CreateMeshChild(plate.transform, "MapleSyrup", PrimitiveType.Sphere,
            new Vector3(0f, 0.31f, 0f), new Vector3(0.38f, 0.08f, 0.38f), mats.sunGold);
        GameObject bacon1 = CreateMeshChild(plate.transform, "BaconStrip_1", PrimitiveType.Cube,
            new Vector3(-0.08f, 0.35f, 0.06f), new Vector3(0.42f, 0.04f, 0.14f), mats.enemyHorn);
        bacon1.transform.localRotation = Quaternion.Euler(8f, 22f, 0f);
        GameObject bacon2 = CreateMeshChild(plate.transform, "BaconStrip_2", PrimitiveType.Cube,
            new Vector3(0.08f, 0.36f, -0.06f), new Vector3(0.40f, 0.04f, 0.13f), mats.enemyHorn);
        bacon2.transform.localRotation = Quaternion.Euler(-5f, -34f, 0f);

        // World-space retro popup label
        GameObject worldLabel = CreateWorldPopupText(snailRoot.transform, "BACON PANCAKES!", new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.78f, 0.22f, 1f), 0.19f);
        worldLabel.SetActive(false);

        // Secret trigger volume
        GameObject trig = new GameObject("SecretSnailTrigger");
        trig.transform.SetParent(root, false);
        trig.transform.position = basePos + new Vector3(0f, 1.5f, 0f);
        BoxCollider col = trig.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.4f, 3.0f, 5.0f);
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

    // =========================================================================
    // ATMOSPHERE, LIGHTING, VISTA
    // =========================================================================
    private static void SetupAtmosphereAndLighting(MeadowMats mats, MeadowMeshes meshes)
    {
        Transform envRoot = NewGroup("SkyAtmosphere");
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.96f);
        RenderSettings.ambientEquatorColor = new Color(0.56f, 0.66f, 0.58f);
        RenderSettings.ambientGroundColor = new Color(0.40f, 0.36f, 0.26f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.72f, 0.84f, 0.94f);
        RenderSettings.fogDensity = 0.0032f;

        GameObject lightObj = new GameObject("Sunlit Directional Light");
        Light sun = lightObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.95f, 0.82f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.62f;
        lightObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
        RenderSettings.sun = sun;

        // Warm noon Sun glow disc high in the sky (soft emissive sphere, no shadow)
        GameObject sunDisc = CreateMeshChild(envRoot, "NoonSunGlow", PrimitiveType.Sphere,
            new Vector3(-26f, 46f, 96f), new Vector3(11f, 11f, 11f), mats.sunGlow);
        MeshRenderer sr = sunDisc.GetComponent<MeshRenderer>();
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }

    private static void BuildDistantVista(Transform parent, MeadowMats mats, MeadowMeshes meshes)
    {
        Transform vista = NewGroup("DistantMountainPeaks", parent);

        // Rolling green foothills around the meadow world (read as Canadian Rockies, kept low
        // so the floating islets and far peaks stay visible around the play corridor)
        Vector3[] hillPositions =
        {
            new Vector3(-64f, -22f, 46f),
            new Vector3(70f, -24f, 74f),
            new Vector3(-80f, -20f, 112f),
            new Vector3(82f, -18f, 142f),
            new Vector3(-70f, -14f, 178f),
            new Vector3(72f, -12f, 184f),
            new Vector3(0f, -24f, 226f)
        };
        float[] hillScales = { 26f, 28f, 32f, 30f, 34f, 36f, 46f };

        for (int i = 0; i < hillPositions.Length; i++)
        {
            float s = hillScales[i];
            GameObject hill = CreateCustomMeshChild(vista, $"Foothill_{i}", meshes.hillDome,
                hillPositions[i], new Vector3(s, s * 0.55f, s), mats.meadowGrass);
            hill.transform.localRotation = Quaternion.Euler(0f, i * 41f, 0f);

            // Rocky shoulder boulder on the slope
            GameObject rock = CreateCustomMeshChild(vista, $"FoothillRock_{i}", meshes.cragIsland,
                hillPositions[i] + Vector3.up * (s * 0.20f) + new Vector3(s * 0.12f, 0f, s * 0.06f),
                new Vector3(s * 0.22f, s * 0.30f, s * 0.20f), mats.graniteRock);
            rock.transform.localRotation = Quaternion.Euler(180f, i * 37f, 0f);
        }

        // Far peaks with snow caps on the horizon
        Vector3[] peakPositions =
        {
            new Vector3(-54f, -6f, 232f),
            new Vector3(58f, -4f, 238f),
            new Vector3(2f, -2f, 262f),
            new Vector3(-72f, -8f, 196f),
            new Vector3(74f, -8f, 200f)
        };
        float[] peakScales = { 36f, 40f, 50f, 34f, 36f };

        for (int i = 0; i < peakPositions.Length; i++)
        {
            float s = peakScales[i];
            GameObject peak = CreateCustomMeshChild(vista, $"Peak_{i}", meshes.crystalOcta,
                peakPositions[i], new Vector3(s * 0.70f, s * 1.10f, s * 0.66f), mats.distantMountain);
            peak.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);

            GameObject cap = CreateCustomMeshChild(vista, $"PeakSnow_{i}", meshes.crystalOcta,
                peakPositions[i] + Vector3.up * (s * 0.54f), new Vector3(s * 0.32f, s * 0.52f, s * 0.30f), mats.distantMountainSnow);
            cap.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
        }

        // Floating distant meadow islets with pines
        Vector3[] farIsles =
        {
            new Vector3(-26f, 6f, 22f),
            new Vector3(28f, 10f, 50f),
            new Vector3(-30f, 15f, 82f),
            new Vector3(32f, 17f, 110f),
            new Vector3(-28f, 20f, 146f),
            new Vector3(30f, 22f, 154f)
        };
        for (int i = 0; i < farIsles.Length; i++)
        {
            GameObject isle = new GameObject($"DistantFloatIsle_{i}");
            isle.transform.SetParent(vista, false);
            isle.transform.position = farIsles[i];
            CreateCustomMeshChild(isle.transform, "Rock", meshes.cragIsland,
                Vector3.zero, new Vector3(4.5f, 5.5f, 4.5f), mats.rockCrag);
            CreateCustomMeshChild(isle.transform, "GrassCap", meshes.meadowIsland,
                new Vector3(0f, 0.42f, 0f), new Vector3(3.6f, 0.65f, 3.6f), mats.meadowGrass);
            PlacePineTree(isle.transform, new Vector3(1.4f, 0.5f, 0.6f), 0.85f, mats);
            PlacePineTree(isle.transform, new Vector3(-1.2f, 0.5f, -0.8f), 1.0f, mats);
            AddAmbientBobAndSway(isle, 0.5f, 0.6f, Vector3.zero, 1f, i * 1.1f);
        }
    }

    private static void PlacePineTree(Transform parent, Vector3 basePos, float scale, MeadowMats mats)
    {
        // basePos is expressed in the parent island's local space (e.g. on the
        // floating vista isles). Using world `position` here collapsed every
        // isle's pines onto the world origin beside the spawn point, right in
        // front of the camera, so `localPosition` is the correct assignment.
        GameObject pine = new GameObject("PineTree");
        pine.transform.SetParent(parent, false);
        pine.transform.localPosition = basePos;
        pine.transform.localScale = Vector3.one * scale;

        CreateMeshChild(pine.transform, "Trunk", PrimitiveType.Cylinder,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.16f, 0.55f, 0.16f), mats.pineTrunk);
        for (int i = 0; i < 3; i++)
        {
            float r = 0.62f - i * 0.14f;
            CreateMeshChild(pine.transform, $"Cone_{i}", PrimitiveType.Cylinder,
                new Vector3(0f, 1.25f + i * 0.42f, 0f), new Vector3(r, 0.36f, r), mats.pineGreen);
        }
    }

    private static void CreateAmbientPollenMotes(Transform parent)
    {
        GameObject psObj = new GameObject("MeadowPollenMotes");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 10f, 70f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.20f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
        main.maxParticles = 160;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.95f, 0.62f, 0.85f),
            new Color(1.0f, 0.82f, 0.30f, 0.85f)
        );
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 16f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 16f, 130f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"))
        {
            color = new Color(1.0f, 0.94f, 0.72f, 0.85f)
        };
    }

    // =========================================================================
    // HUD, AUDIO, PLAYER, CAMERA
    // =========================================================================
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

        // Level Title HUD pill (top-right)
        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(460f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Level 1 · Sunlit Meadow Glade", pixelFont, 14,
            new Color(0.62f, 1.0f, 0.70f, 1f), TextAnchor.MiddleCenter);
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
        so.FindProperty("initialZoneTitle").stringValue = "Level 1 · Sunlit Meadow Glade";
        so.FindProperty("openingPopup").stringValue = "";
        so.FindProperty("openingPopupColor").colorValue = new Color(1.0f, 0.86f, 0.30f, 1f);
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
        img.color = new Color(0.10f, 0.16f, 0.08f, 0.62f);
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
        cam.backgroundColor = new Color(0.72f, 0.84f, 0.94f, 1f);
        cam.fieldOfView = CameraFieldOfView;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 900f;
        cam.depth = 0f;

        camObj.AddComponent<AudioListener>();

        DimCameraFollow follow = camObj.AddComponent<DimCameraFollow>();
        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("followOffset").vector3Value = CameraFollowOffset;
        so.FindProperty("lookAheadDistance").floatValue = CameraLookAheadDistance;
        so.FindProperty("lookAtHeight").floatValue = CameraLookAtHeight;
        so.FindProperty("positionSmoothTime").floatValue = 0.16f;
        so.FindProperty("rotationSmoothSpeed").floatValue = 8f;
        so.FindProperty("maxLeadSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Frame Dim cleanly from the very first rendered frame.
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

        // The prefab's legacy child camera would otherwise render over the dedicated follow camera.
        foreach (Camera legacyCamera in player.GetComponentsInChildren<Camera>(true))
        {
            legacyCamera.gameObject.SetActive(false);
        }

        ApplyMeadowGrip(player);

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

    private static void ApplyMeadowGrip(GameObject player)
    {
        EnsureDirectory("Assets/Physics Material");
        PhysicMaterial grip = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(GripMaterialPath);
        if (grip == null)
        {
            grip = new PhysicMaterial("MeadowGrip");
            AssetDatabase.CreateAsset(grip, GripMaterialPath);
        }

        // Moving logs need traction in Level 1; Level 3 applies its ice material separately.
        grip.dynamicFriction = 0.6f;
        grip.staticFriction = 0.6f;
        grip.bounciness = 0f;
        grip.frictionCombine = PhysicMaterialCombine.Maximum;
        EditorUtility.SetDirty(grip);

        foreach (CapsuleCollider capsule in player.GetComponentsInChildren<CapsuleCollider>(true))
        {
            SerializedObject so = new SerializedObject(capsule);
            so.FindProperty("m_Material").objectReferenceValue = grip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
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

    // =========================================================================
    // BUILD SETTINGS & VERIFICATION SCREENSHOTS
    // =========================================================================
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
                Debug.LogWarning($"[Level01SunlitMeadowBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level01SunlitMeadowBuilder] Updated EditorBuildSettings with Level01 at index 1 (Level02 at index 2).");
    }

    private static void CaptureVerificationScreenshots(GameObject player)
    {
        Directory.CreateDirectory(ScreenshotDir);

        GameObject camObj = new GameObject("_TempVerifyCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = CameraFieldOfView;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 600f;

        // 01 mirrors the exact runtime Main Camera framing at spawn (same follow
        // offset, look-at point and FOV as DimCameraFollow) so the sightline test
        // shows precisely what the player sees on frame one.
        Vector3 spawnAnchor = player.transform.position;
        Vector3 spawnCamPos = spawnAnchor + CameraFollowOffset;
        RenderShot(cam, "01_zone1_spawn_view.png",
            spawnCamPos,
            spawnAnchor + Vector3.up * CameraLookAtHeight);

        // Gameplay-path sightline audit: one follow-cam shot from the approach to
        // every zone, looking down the exact route the player must read.
        RenderShot(cam, "02_zone1_log_crossing_followcam.png",
            new Vector3(0.0f, 1.0f, 25.0f) + CameraFollowOffset,
            new Vector3(0.0f, 2.2f, 38.2f));

        RenderShot(cam, "03_zone2_log_crossing.png",
            new Vector3(0.0f, 2.2f, 38.2f) + CameraFollowOffset,
            new Vector3(0.0f, 3.0f, 50.6f));

        RenderShot(cam, "04_zone3_stomp_meadow.png",
            new Vector3(0.0f, 4.3f, 64.6f) + CameraFollowOffset,
            new Vector3(0.0f, 5.2f, 72.4f));

        RenderShot(cam, "05_zone4_sunflower_glade.png",
            new Vector3(0.0f, 5.7f, 86.6f) + CameraFollowOffset,
            new Vector3(0.0f, 6.3f, 99.6f));

        // Elevated companion views that show the flanking props as a whole.
        RenderShot(cam, "05b_secret_snail.png",
            new Vector3(-4.0f, 9.6f, 98.0f),
            new Vector3(-9.0f, 7.9f, 102.4f));

        RenderShot(cam, "06_zone5_finish_arch.png",
            new Vector3(0.0f, 6.6f, 108.4f) + CameraFollowOffset,
            new Vector3(0.0f, 9.2f, 128.0f));

        RenderShot(cam, "07_overview_panoramic.png",
            new Vector3(-56f, 46f, 42f),
            new Vector3(2.0f, 6.0f, 84.0f));

        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level01SunlitMeadowBuilder] Captured 8 verification screenshots to {ScreenshotDir}");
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

    // =========================================================================
    // JUMP REACHABILITY VALIDATION (same thresholds as Level 3)
    // =========================================================================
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

    // =========================================================================
    // SIGHTLINE AUDIT
    // =========================================================================
    // Excludes FinishPortalRing, which is a flat ground threshold decal inside
    // the Finish Arch rather than a standing ring/arch/lintel.
    private static readonly string[] SightlineChordMarkers =
    {
        "ArchBeam", "SunEmblem", "TrypillianLintel", "TrypillianLintelSun",
        "ArchLintel", "FinishSunHalo", "Lintel", "QueenHalo", "SunRing"
    };

    // Anything smaller than this (collectible compass rings, gem halos, petal
    // trims) is a jewel-scale pick-up, not an architectural hoop.
    private const float SightlineMinChordSpan = 0.55f;

    private static bool IsSightlineChordMarker(GameObject obj)
    {
        string n = obj.name;
        foreach (string marker in SightlineChordMarkers)
        {
            if (n == marker || n.StartsWith(marker)) return true;
        }
        return false;
    }

    // A flat ring lying on the floor at the end portal is a landing threshold
    // marker, not a hoop that stands up across the lens. Rings whose height is
    // under this fraction of their width are treated as flat threshold markers.
    private const float SightlineFlatRingAspect = 0.35f;

    /// <summary>
    /// Walks the follow camera along every platform sample and flags any large ring,
    /// arch beam or lintel protruding into the central 40% of the camera frame. Runs
    /// on every build. Returns the number of flagged chord pieces.
    /// </summary>
    private static int AuditCameraSightlineCorridor(Transform worldRoot)
    {
        float halfV = Mathf.Tan(CameraFieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfH = halfV * 16f / 9f;
        int flagged = 0;

        foreach (Renderer r in worldRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (!IsSightlineChordMarker(r.gameObject)) continue;
            Bounds b = r.bounds;
            if (b.size.x < SightlineMinChordSpan && b.size.y < SightlineMinChordSpan) continue;
            // Skip flat floor-level threshold rings (e.g. FinishPortalRing): they mark
            // the landing pad, they do not stand vertically across the sightline.
            float flatSpan = Mathf.Max(b.size.x, b.size.z);
            if (b.size.y <= flatSpan * SightlineFlatRingAspect) continue;

            foreach (Vector3 sample in SightlineSamples)
            {
                Vector3 camPos = sample + CameraFollowOffset;
                Vector3 forward = sample + Vector3.up * CameraLookAtHeight - camPos;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 up = Vector3.Cross(forward, right).normalized;

                float minX = float.MaxValue, maxX = float.MinValue;
                float minY = float.MaxValue, maxY = float.MinValue;
                bool anyInFront = false;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(
                        (i & 1) == 0 ? b.min.x : b.max.x,
                        (i & 2) == 0 ? b.min.y : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z);
                    Vector3 d = corner - camPos;
                    float z = Vector3.Dot(d, forward);
                    if (z <= 0.5f) continue;
                    anyInFront = true;
                    float nx = Vector3.Dot(d, right) / (z * halfH);
                    float ny = Vector3.Dot(d, up) / (z * halfV);
                    minX = Mathf.Min(minX, nx); maxX = Mathf.Max(maxX, nx);
                    minY = Mathf.Min(minY, ny); maxY = Mathf.Max(maxY, ny);
                }
                if (!anyInFront) continue;
                if (maxX <= -0.4f || minX >= 0.4f || maxY <= -0.4f || minY >= 0.4f) continue;

                flagged++;
                Debug.LogWarning($"[Level01 Sightline] '{r.name}' overlaps the camera centre lane " +
                    $"from sample ({sample.x:F1},{sample.y:F1},{sample.z:F1}): " +
                    $"x[{minX:F2},{maxX:F2}] y[{minY:F2},{maxY:F2}]");
                break;
            }
        }

        if (flagged == 0)
        {
            Debug.Log("[Level01 Sightline] PASS: no ring, arch beam or lintel cuts the centre lane of the follow camera.");
        }
        else
        {
            Debug.LogError($"[Level01 Sightline] FAIL: {flagged} ring/arch/lintel piece(s) overlap the camera centre lane.");
        }
        return flagged;
    }

    // =========================================================================
    // HELPERS
    // =========================================================================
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
        if (type == PrimitiveType.Cube)
        {
            // BeveledSlab is authored at 2x2 in XZ; preserve primitive-cube scale semantics.
            Vector3 unitScale = new Vector3(localScale.x * 0.5f, localScale.y, localScale.z * 0.5f);
            return CreateCustomMeshChild(parent, name, beveledCubeMesh, localPos, unitScale, mat);
        }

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

    private static void AddCollectibleRotation(GameObject obj, float speedY)
    {
        Rotate rotate = obj.AddComponent<Rotate>();
        SerializedObject so = new SerializedObject(rotate);
        so.FindProperty("speedX").floatValue = 0f;
        so.FindProperty("speedY").floatValue = speedY;
        so.FindProperty("speedZ").floatValue = 0f;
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

    private static void AddSunflowerHeadSway(GameObject head, float phase)
    {
        Level01SunflowerSway sway = head.AddComponent<Level01SunflowerSway>();
        SerializedObject so = new SerializedObject(sway);
        so.FindProperty("swayAmplitude").floatValue = 7f;
        so.FindProperty("swaySpeed").floatValue = 1.1f;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.FindProperty("baseEuler").vector3Value = head.transform.localEulerAngles;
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
        if (tagName == "Player" || tagName == "MainCamera") return;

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

    // =========================================================================
    // MATERIALS (DimToon, DimToonSoft, DaySky)
    // =========================================================================
    private static MeadowMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/DaySky");

        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/DaySky");

        MeadowMats m = new MeadowMats();

        m.skybox = SaveMat("DaySky", sky, mat =>
        {
            mat.SetColor("_ZenithColor", new Color(0.16f, 0.44f, 0.86f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.34f, 0.62f, 0.94f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.72f, 0.87f, 0.98f, 1f));
            mat.SetColor("_NadirColor", new Color(0.36f, 0.56f, 0.76f, 1f));
            mat.SetColor("_CloudColor", new Color(1.0f, 0.98f, 0.94f, 1f));
            mat.SetColor("_CloudShadeColor", new Color(0.78f, 0.86f, 0.96f, 1f));
            mat.SetColor("_SunColor", new Color(1.0f, 0.95f, 0.80f, 1f));
            mat.SetVector("_SunDirection", new Vector4(-0.30f, 0.72f, 0.62f, 0f));
            mat.SetFloat("_CloudSpeed", 0.012f);
            mat.SetFloat("_CloudAmount", 0.55f);
        });
        m.sunGlow = MakeSoftGlowMat("SunGlow", toonSoft, new Color(1.0f, 0.92f, 0.58f), 0.85f);

        m.meadowGrass = MakeToonMat("MeadowGrass", toon, new Color(0.38f, 0.72f, 0.26f), new Color(0.14f, 0.40f, 0.20f), 0.020f);
        m.meadowGrassLight = MakeToonMat("MeadowGrassLight", toon, new Color(0.56f, 0.80f, 0.30f), new Color(0.22f, 0.46f, 0.22f), 0.016f);
        m.graniteTop = MakeToonMat("GraniteTop", toon, new Color(0.58f, 0.60f, 0.60f), new Color(0.28f, 0.30f, 0.40f), 0.020f);
        m.graniteRock = MakeToonMat("GraniteRock", toon, new Color(0.44f, 0.44f, 0.46f), new Color(0.20f, 0.22f, 0.32f), 0.022f);
        m.rockCrag = MakeToonMat("RockCrag", toon, new Color(0.36f, 0.36f, 0.40f), new Color(0.16f, 0.18f, 0.28f), 0.022f);
        m.rockSunlit = MakeToonMat("RockSunlit", toon, new Color(0.62f, 0.56f, 0.44f), new Color(0.30f, 0.26f, 0.24f), 0.020f);

        m.beaverLog = MakeToonMat("BeaverLog", toon, new Color(0.62f, 0.38f, 0.19f), new Color(0.30f, 0.16f, 0.10f), 0.020f);
        m.logEndGrain = MakeToonMat("LogEndGrain", toon, new Color(0.92f, 0.78f, 0.52f), new Color(0.60f, 0.44f, 0.26f), 0.016f);
        m.ropeBind = MakeToonMat("RopeBind", toon, new Color(0.84f, 0.70f, 0.40f), new Color(0.50f, 0.38f, 0.20f), 0.016f);

        m.trypillianClay = MakeToonMat("TrypillianClay", toon, new Color(0.86f, 0.40f, 0.20f), new Color(0.44f, 0.18f, 0.14f), 0.020f);
        m.trypillianIvory = MakeToonMat("TrypillianIvory", toon, new Color(0.96f, 0.90f, 0.76f), new Color(0.62f, 0.54f, 0.46f), 0.018f);
        m.trypillianDark = MakeToonMat("TrypillianDark", toon, new Color(0.32f, 0.18f, 0.14f), new Color(0.16f, 0.08f, 0.08f), 0.022f);
        m.trypillianPainted = MakeToonMat("TrypillianPainted", toon, new Color(0.92f, 0.36f, 0.14f), new Color(0.52f, 0.16f, 0.10f), 0.016f);
        m.sunGold = MakeToonMat("SunGold", toon, new Color(1.00f, 0.80f, 0.18f), new Color(0.72f, 0.44f, 0.08f), 0.018f, 0.42f);

        m.sunflowerPetal = MakeToonMat("SunflowerPetal", toon, new Color(1.00f, 0.84f, 0.10f), new Color(0.76f, 0.52f, 0.08f), 0.014f);
        m.sunflowerCenter = MakeToonMat("SunflowerCenter", toon, new Color(0.28f, 0.16f, 0.08f), new Color(0.14f, 0.08f, 0.04f), 0.014f);
        m.sunflowerStem = MakeToonMat("SunflowerStem", toon, new Color(0.24f, 0.64f, 0.28f), new Color(0.10f, 0.32f, 0.16f), 0.014f);

        m.crystalGold = MakeSoftGlowMat("CrystalGold", toonSoft, new Color(1.00f, 0.84f, 0.24f), 0.50f);
        m.crystalCyan = MakeSoftGlowMat("CrystalCyan", toonSoft, new Color(0.26f, 0.90f, 1.00f), 0.42f);
        m.crystalMagenta = MakeSoftGlowMat("CrystalMagenta", toonSoft, new Color(0.96f, 0.34f, 0.88f), 0.42f);
        m.crystalEmerald = MakeSoftGlowMat("CrystalEmerald", toonSoft, new Color(0.18f, 0.96f, 0.66f), 0.42f);

        m.enemyHorn = MakeToonMat("EnemyHorn", toon, new Color(0.88f, 0.28f, 0.24f), new Color(0.50f, 0.10f, 0.12f), 0.020f, 0.30f);
        m.enemySolar = MakeToonMat("EnemySolar", toon, new Color(0.86f, 0.22f, 0.40f), new Color(0.42f, 0.08f, 0.24f), 0.024f);
        m.enemyMeadow = MakeToonMat("EnemyMeadow", toon, new Color(0.32f, 0.24f, 0.72f), new Color(0.14f, 0.08f, 0.40f), 0.024f);
        m.enemyHeadCap = MakeToonMat("EnemyHeadCap", toon, new Color(0.30f, 0.94f, 0.66f), new Color(0.12f, 0.54f, 0.40f), 0.018f);
        m.eyeDark = MakeToonMat("EyeDark", toon, new Color(0.06f, 0.08f, 0.16f), new Color(0.03f, 0.04f, 0.10f), 0.0f);
        m.eyeGlow = MakeSoftGlowMat("EyeGlow", toonSoft, new Color(1.00f, 0.98f, 0.88f), 0.60f);

        m.ukraineAzure = MakeToonMat("UkraineAzure", toon, new Color(0.10f, 0.56f, 0.98f), new Color(0.52f, 0.74f, 0.98f), 0.016f);
        m.ukraineGold = MakeToonMat("UkraineGold", toon, new Color(1.00f, 0.84f, 0.08f), new Color(0.74f, 0.52f, 0.06f), 0.016f, 0.40f);
        // Hero flag cloth: no outline shell (thin sheets) and lifted shadow tints
        m.flagAzure = MakeToonMat("FlagAzure", toon, new Color(0.10f, 0.56f, 0.98f), new Color(0.62f, 0.80f, 1.00f), 0.0f);
        m.flagGold = MakeToonMat("FlagGold", toon, new Color(1.00f, 0.84f, 0.08f), new Color(0.86f, 0.66f, 0.14f), 0.0f, 0.40f);
        m.shrineSandstone = MakeToonMat("ShrineSandstone", toon, new Color(0.94f, 0.86f, 0.68f), new Color(0.66f, 0.56f, 0.44f), 0.018f);

        m.distantMountain = MakeToonMat("DistantMountain", toon, new Color(0.44f, 0.50f, 0.58f), new Color(0.24f, 0.30f, 0.44f), 0.0f);
        m.distantMountainSnow = MakeToonMat("DistantMountainSnow", toon, new Color(0.94f, 0.97f, 1.00f), new Color(0.66f, 0.78f, 0.92f), 0.0f);
        m.pineGreen = MakeToonMat("PineGreen", toon, new Color(0.16f, 0.48f, 0.26f), new Color(0.06f, 0.24f, 0.16f), 0.016f);
        m.pineTrunk = MakeToonMat("PineTrunk", toon, new Color(0.40f, 0.26f, 0.16f), new Color(0.20f, 0.12f, 0.08f), 0.016f);

        return m;
    }

    private static Material MakeToonMat(string name, Shader shader, Color baseCol, Color shadowCol, float outlineWidth, float spec = 0.18f)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.90f, 0.75f));
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimStrength", 0.34f);
            mat.SetFloat("_RampThreshold", 0.06f);
            mat.SetFloat("_RampSmoothness", 0.07f);
            mat.SetFloat("_SpecularStrength", spec);
            mat.SetFloat("_SpecularSize", 0.11f);
            mat.SetColor("_OutlineColor", new Color(0.10f, 0.10f, 0.16f, 1f));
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

    // =========================================================================
    // PROCEDURAL MESHES (.asset)
    // =========================================================================
    private static MeadowMeshes CreateOrLoadMeshes()
    {
        beveledCubeMesh = SaveMesh("BeveledSlab", BuildBeveledSlabMesh());

        return new MeadowMeshes
        {
            cragIsland = SaveMesh("CragIsland", BuildCragIslandMesh()),
            meadowIsland = SaveMesh("MeadowIsland", BuildMeadowIslandMesh()),
            pysankaEgg = SaveMesh("PysankaEgg", BuildEggMesh()),
            crystalOcta = SaveMesh("CrystalOcta", BuildCrystalOctaMesh()),
            flutedPillar = SaveMesh("FlutedPillar", BuildFlutedPillarMesh()),
            torusRing = SaveMesh("TorusRing", BuildTorusMesh(1.0f, 0.11f, 28, 12)),
            tryzub = SaveMesh("TryzubCrest", BuildTryzubMesh()),
            flagWave = SaveMesh("FlagWave", BuildFlagWaveMesh()),
            logBark = SaveMesh("LogBark", BuildLogBarkMesh()),
            hillDome = SaveMesh("HillDome", BuildHillDomeMesh()),
            sunflowerHead = SaveMesh("SunflowerHead", BuildSunflowerHeadMesh()),
            grassTuft = SaveMesh("GrassTuft", BuildGrassTuftMesh())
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

    private static Mesh BuildBeveledSlabMesh()
    {
        // A chamfered rectangular prism, two units wide/deep and one unit high.
        // Every former cube visual uses this mesh, while colliders remain simple and stable.
        Vector2[] perimeter =
        {
            new Vector2(1.0f, -0.62f), new Vector2(0.62f, -1.0f),
            new Vector2(-0.62f, -1.0f), new Vector2(-1.0f, -0.62f),
            new Vector2(-1.0f, 0.62f), new Vector2(-0.62f, 1.0f),
            new Vector2(0.62f, 1.0f), new Vector2(1.0f, 0.62f)
        };
        float[] heights = { 0.5f, 0.34f, -0.34f, -0.5f };
        float[] inset = { 0.86f, 1.0f, 1.0f, 0.86f };
        int sides = perimeter.Length;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int ring = 0; ring < heights.Length; ring++)
        {
            for (int i = 0; i < sides; i++)
            {
                verts.Add(new Vector3(perimeter[i].x * inset[ring], heights[ring], perimeter[i].y * inset[ring]));
            }
        }

        for (int ring = 0; ring < heights.Length - 1; ring++)
        {
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int a = ring * sides + i;
                int b = ring * sides + next;
                int c = (ring + 1) * sides + i;
                int d = (ring + 1) * sides + next;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }

        int topCenter = verts.Count;
        verts.Add(new Vector3(0f, heights[0], 0f));
        int bottomCenter = verts.Count;
        verts.Add(new Vector3(0f, heights[heights.Length - 1], 0f));
        int bottomRing = (heights.Length - 1) * sides;
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            tris.Add(topCenter); tris.Add(i); tris.Add(next);
            tris.Add(bottomCenter); tris.Add(bottomRing + next); tris.Add(bottomRing + i);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        EnsureOutwardNormals(m);
        return m;
    }

    private static void EnsureOutwardNormals(Mesh mesh)
    {
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Vector3 center = mesh.bounds.center;
        float outwardScore = 0f;
        for (int i = 0; i < vertices.Length; i++)
        {
            outwardScore += Vector3.Dot(normals[i], vertices[i] - center);
        }
        if (outwardScore >= 0f) return;

        int[] triangles = mesh.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int swap = triangles[i + 1];
            triangles[i + 1] = triangles[i + 2];
            triangles[i + 2] = swap;
        }
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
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
        EnsureOutwardNormals(m);
        return m;
    }

    private static Mesh BuildMeadowIslandMesh()
    {
        // Sculpted grassy deck: a rounded, softly-undulating slab 2x2 in XZ
        // centered at origin with a gently domed top face (y from -0.05 to +0.08).
        int segX = 10;
        int segZ = 10;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        // Top grid (indexed grid, shared verts for smooth shading)
        for (int iz = 0; iz <= segZ; iz++)
        {
            for (int ix = 0; ix <= segX; ix++)
            {
                float u = ix / (float)segX;
                float v = iz / (float)segZ;
                float x = (u - 0.5f) * 2f;
                float z = (v - 0.5f) * 2f;
                Vector3 p = new Vector3(
                    x > 0.88f ? 0.88f + (x - 0.88f) * 0.55f : (x < -0.88f ? -0.88f + (x + 0.88f) * 0.55f : x),
                    0.08f + Mathf.Sin(x * 2.3f) * Mathf.Cos(z * 2.1f) * 0.055f,
                    z > 0.88f ? 0.88f + (z - 0.88f) * 0.55f : (z < -0.88f ? -0.88f + (z + 0.88f) * 0.55f : z)
                );
                verts.Add(p);
            }
        }
        int stride = segX + 1;
        for (int iz = 0; iz < segZ; iz++)
        {
            for (int ix = 0; ix < segX; ix++)
            {
                int a = iz * stride + ix;
                int b = a + 1;
                int c = (iz + 1) * stride + ix;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }

        // Skirt wall going down from the perimeter so the cap reads solid
        var ring = new List<Vector3>();
        for (int ix = 0; ix <= segX; ix++) ring.Add(new Vector3((ix / (float)segX - 0.5f) * 2f, 0f, -1f));
        for (int iz = 1; iz <= segZ; iz++) ring.Add(new Vector3(1f, 0f, (iz / (float)segZ - 0.5f) * 2f));
        for (int ix = segX - 1; ix >= 0; ix--) ring.Add(new Vector3((ix / (float)segX - 0.5f) * 2f, 0f, 1f));
        for (int iz = segZ - 1; iz >= 0; iz--) ring.Add(new Vector3(-1f, 0f, (iz / (float)segZ - 0.5f) * 2f));

        // Close the ring back onto itself with a duplicate closing vertex handled by wrapping
        int ringStart = verts.Count;
        float[] ringY =
        {
            0.06f, 0.06f, 0.05f, 0.05f, 0.06f, 0.06f, 0.07f, 0.07f, 0.06f, 0.05f,
            0.03f, 0.02f, 0.02f, 0.03f, 0.05f, 0.06f, 0.07f, 0.06f, 0.05f, 0.03f,
            0.02f, 0.02f, 0.03f, 0.05f
        };
        for (int i = 0; i < ring.Count; i++)
        {
            float y = ringY[i % ringY.Length];
            verts.Add(new Vector3(ring[i].x, y, ring[i].z));
            verts.Add(new Vector3(ring[i].x, -0.30f, ring[i].z));
        }
        int ringCount = ring.Count;
        for (int i = 0; i < ringCount; i++)
        {
            int j = (i + 1) % ringCount;
            int t0 = ringStart + i * 2;
            int b0 = t0 + 1;
            int t1 = ringStart + j * 2;
            int b1 = t1 + 1;
            tris.Add(t0); tris.Add(t1); tris.Add(b0);
            tris.Add(b0); tris.Add(t1); tris.Add(b1);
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
        EnsureOutwardNormals(m);
        return m;
    }

    private static Mesh BuildCrystalOctaMesh()
    {
        int sides = 6;
        var verts = new List<Vector3> { new Vector3(0f, 0.72f, 0f), new Vector3(0f, -0.58f, 0f) };
        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            float r = i % 2 == 0 ? 0.42f : 0.36f;
            verts.Add(new Vector3(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r));
        }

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
        // Sculpted 3D extruded Ukrainian Trident emblem (same proportions as Level 3)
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
            // Front cloth face (+Z): clockwise when viewed from +Z -> outward normal
            tris.Add(a + 0); tris.Add(n + 0); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(n + 0); tris.Add(n + 1);
            // Back cloth face (-Z)
            tris.Add(a + 2); tris.Add(a + 3); tris.Add(n + 2);
            tris.Add(a + 3); tris.Add(n + 3); tris.Add(n + 2);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildLogBarkMesh()
    {
        // Rounded timber log body 1 unit long along X with slight irregular gnarling
        int segs = 12;
        int rings = 5;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int r = 0; r < rings; r++)
        {
            float t = r / (float)(rings - 1);
            float x = t - 0.5f;
            float rad = 0.5f + 0.045f * Mathf.Sin(t * Mathf.PI);
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float gnarl = 1f + 0.07f * Mathf.Sin(a * 3f + r * 1.7f);
                verts.Add(new Vector3(x, Mathf.Cos(a) * rad * gnarl, Mathf.Sin(a) * rad * gnarl));
            }
        }
        for (int r = 0; r < rings - 1; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int a = r * segs + i;
                int b = r * segs + next;
                int c = (r + 1) * segs + i;
                int d = (r + 1) * segs + next;
                // Winding chosen so RecalculateNormals yields outward-facing normals
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        EnsureOutwardNormals(m);
        return m;
    }

    private static Mesh BuildHillDomeMesh()
    {
        // Soft stylized foothill dome (unit radius, height up to 0.9)
        int rings = 7;
        int sides = 16;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        verts.Add(new Vector3(0f, 0.9f, 0f));
        for (int r = 1; r <= rings; r++)
        {
            float t = r / (float)rings;
            float rad = Mathf.Sin(t * Mathf.PI * 0.5f);
            float y = Mathf.Cos(t * Mathf.PI * 0.5f) * 0.9f;
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                float lump = 1f + 0.06f * Mathf.Sin(a * 4f + r * 0.9f);
                verts.Add(new Vector3(Mathf.Cos(a) * rad * lump, y, Mathf.Sin(a) * rad * lump));
            }
        }
        for (int s = 0; s < sides; s++)
        {
            int next = (s + 1) % sides;
            tris.Add(0); tris.Add(1 + next); tris.Add(1 + s);
        }
        for (int r = 1; r < rings; r++)
        {
            int row = 1 + (r - 1) * sides;
            int nrow = 1 + r * sides;
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                int a = row + s;
                int b = row + next;
                int c = nrow + s;
                int d = nrow + next;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildSunflowerHeadMesh()
    {
        // Slightly domed seed disc for the Sunflower Queen
        int rings = 4;
        int sides = 18;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        verts.Add(new Vector3(0f, 0f, -0.10f));
        for (int r = 1; r <= rings; r++)
        {
            float t = r / (float)rings;
            float rad = t * 0.46f;
            float z = -0.10f * (1f - t * t);
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, z));
            }
        }
        for (int s = 0; s < sides; s++)
        {
            int next = (s + 1) % sides;
            tris.Add(0); tris.Add(1 + next); tris.Add(1 + s);
        }
        for (int r = 1; r < rings; r++)
        {
            int row = 1 + (r - 1) * sides;
            int nrow = 1 + r * sides;
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                int a = row + s;
                int b = row + next;
                int c = nrow + s;
                int d = nrow + next;
                // Winding chosen so the disc face points -Z (toward the viewer)
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildGrassTuftMesh()
    {
        // A tiny cluster of crossed grass blades, 1 unit tall
        var verts = new List<Vector3>();
        var tris = new List<int>();
        float[] angles = { 0f, 60f, 120f, 180f, 240f, 300f };
        for (int k = 0; k < angles.Length; k++)
        {
            float a = angles[k] * Mathf.Deg2Rad;
            float lean = 0.18f * (k % 2 == 0 ? 1f : -1f);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 side = new Vector3(-dir.z, 0f, dir.x) * 0.09f;
            Vector3 baseCenter = dir * 0.32f;
            Vector3 tip = baseCenter * 0.55f + Vector3.up * 1.0f + dir * lean;
            int s = verts.Count;
            verts.Add(baseCenter - side);
            verts.Add(baseCenter + side);
            verts.Add(tip);
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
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