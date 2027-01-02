using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level04CarpathianBuilder
{
    private const string ScenePath = "Assets/Scenes/Level04.unity";
    private const string ModelsDir = "Assets/Models/Level04";
    private const string MaterialsDir = "Assets/Materials/Level04";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";
    private const string MusicTrackPath = "Assets/Music Tracks/JumpyGame.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string UpdraftSfxPath = "Assets/CasualGameSounds/DM-CGS-20.wav";
    private const string CrumbleSfxPath = "Assets/CasualGameSounds/DM-CGS-07.wav";
    private const string ScreenshotDir = "/Users/dmytro/.gemini/antigravity-cli/brain/bde7c0e2-bdf7-4e65-b264-194026936b2c/scratch/level04_views";

    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;
    private const float MaxAllowedGap = 3.60f;
    private const float LakePlaneY = -1.80f;
    private const float DeckOverlayOffsetY = 0.03f;

    private static int collectibleCount;
    private static int enemyCount;
    private static int hazardCount;
    private static int movingPlatformCount;
    private static int geyserCount;
    private static int crumbleCount;
    private static int validationErrors;

    private struct CavernMats
    {
        public Material skybox;
        public Material lakeWater;
        public Material windRing;
        public Material windRingAmber;

        public Material graniteTop;
        public Material graniteDark;
        public Material slateEdge;
        public Material amberMoss;
        public Material cyanMoss;

        public Material pineBark;
        public Material pineNeedleDark;
        public Material pineNeedleTeal;
        public Material pineNeedleTip;

        public Material mushroomStem;
        public Material mushroomCapAmber;
        public Material mushroomCapCyan;

        public Material crystalCyan;
        public Material crystalAmber;
        public Material crystalMagenta;
        public Material crystalEmerald;
        public Material crystalViolet;
        public Material checkpointDormant;

        public Material pysankaClay;
        public Material pysankaGold;
        public Material runeStone;
        public Material starGold;
        public Material portalGlow;

        public Material hazardCrimson;
        public Material hazardCore;
        public Material enemyCavern;
        public Material enemyMoss;
        public Material enemyHeadCap;
        public Material eyeDark;
        public Material eyeGlow;

        public Material snailShell;
        public Material snailBody;
        public Material snailAccent;
        public Material distantPeak;
        public Material distantPeakRim;
    }

    private struct CavernMeshes
    {
        public Mesh rockSpire;
        public Mesh pineTier;
        public Mesh crystalShard;
        public Mesh stalactiteSlab;
        public Mesh geyserRing;
        public Mesh mushroomCap;
        public Mesh pysankaEgg;
        public Mesh torusRing;
        public Mesh forestSnailShell;
        public Mesh runeObelisk;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }

    [MenuItem("Dim Time/Build Level 4 (Carpathian Pine Caverns)")]
    public static void BuildLevel04()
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
            geyserCount = 0;
            crumbleCount = 0;
            validationErrors = 0;

            EnsureDirectory(ModelsDir);
            EnsureDirectory(MaterialsDir);
            EnsureTagExists("Enemy Body");
            EnsureTagExists("Enemy Head");
            EnsureTagExists("Coin");
            EnsureTagExists("Traps");

            CavernMeshes meshes = CreateOrLoadMeshes();
            CavernMats mats = CreateOrLoadMaterials();
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupAtmosphereAndLighting(mats);

            Transform envRoot = NewGroup("Environment");
            Transform worldRoot = NewGroup("Level04_World");
            Transform z1Root = NewGroup("Zone1_BioluminescentPineRidge", worldRoot);
            Transform z2Root = NewGroup("Zone2_UpdraftGeyserCanyon", worldRoot);
            Transform z3Root = NewGroup("Zone3_CrystalCavern_Checkpoint", worldRoot);
            Transform z4Root = NewGroup("Zone4_BioluminescentLake", worldRoot);
            Transform z4SecretRoot = NewGroup("Zone4_SecretBranch_ForestSnail", worldRoot);
            Transform z5Root = NewGroup("Zone5_StarlightPineSummit", worldRoot);
            Transform fxRoot = NewGroup("AmbientAtmosphere", envRoot);

            BuildDistantCarpathianVista(envRoot, mats, meshes);
            CreateBioluminescentSpores(fxRoot, mats);

            // HUD & Audio
            BuildHud(pixelFont, out Text coinsText);
            AudioSource checkpointAudio = CreateSfxSource(worldRoot, "SFX_Checkpoint", CheckpointSfxPath, 0.72f);
            AudioSource secretAudio = CreateSfxSource(worldRoot, "SFX_SecretSnail", SecretSfxPath, 0.78f);
            AudioSource respawnAudio = CreateSfxSource(worldRoot, "SFX_Respawn", RespawnSfxPath, 0.60f);
            AudioSource updraftAudio = CreateSfxSource(worldRoot, "SFX_Updraft", UpdraftSfxPath, 0.56f);
            AudioSource crumbleAudio = CreateSfxSource(worldRoot, "SFX_Crumble", CrumbleSfxPath, 0.65f);
            CreateBackgroundMusic();

            // Instantiate Dim cleanly & ensure only the smooth DimCameraFollow camera is active
            GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.62f, -1.2f), coinsText, respawnAudio);
            BuildMainCamera(player);

            var jumpLog = new List<string>();
            BuildZone1(z1Root, mats, meshes, jumpLog);
            BuildZone2(z2Root, mats, meshes, updraftAudio, jumpLog);
            BuildZone3(z3Root, mats, meshes, checkpointAudio, crumbleAudio, jumpLog);
            BuildZone4(z4Root, z4SecretRoot, mats, meshes, updraftAudio, pixelFont, secretAudio, jumpLog);
            BuildZone5(z5Root, mats, meshes, updraftAudio, crumbleAudio, jumpLog);

            foreach (string line in jumpLog)
            {
                Debug.Log("[Level04 JumpCheck] " + line);
            }

            if (validationErrors > 0)
            {
                Debug.LogError($"[Level04CarpathianBuilder] Found {validationErrors} jump reachability error(s)!");
            }

            player.transform.SetParent(null);
            player.transform.rotation = Quaternion.identity;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Level04CarpathianBuilder] Built '{ScenePath}' successfully! " +
                $"Collectibles={collectibleCount}, Enemies={enemyCount}, RotatingHazards={hazardCount}, " +
                $"MovingSlabs={movingPlatformCount}, UpdraftGeysers={geyserCount}, CrumbleSlabs={crumbleCount}, " +
                $"JumpErrors={validationErrors}"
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
            Debug.LogError("[Level04CarpathianBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }

    // -------------------------------------------------------------------------
    // ZONE 1: BIOLUMINESCENT PINE RIDGE (Z = 0 to 29, Y = 0 to 1.8)
    // -------------------------------------------------------------------------
    private static void BuildZone1(Transform root, CavernMats mats, CavernMeshes meshes, List<string> log)
    {
        // Spawn Cliff under tall flanking Carpathian pines (central 40% sightline 100% open!)
        PlatformRecord start = CreateGraniteCliff(root, "Z1_StartPineCliff", new Vector3(0f, 0f, 0f), 9.8f, 8.6f, 4.4f, mats, meshes, mats.amberMoss, true);
        PlaceCarpathianPine(root, new Vector3(-4.1f, 0f, 2.2f), 1.35f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(4.2f, 0f, 2.5f), 1.25f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(-6.4f, -0.4f, -0.6f), 1.55f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(6.6f, -0.3f, -0.4f), 1.48f, mats, meshes);
        PlaceMushroomCluster(root, new Vector3(-3.3f, 0f, -1.6f), 1.05f, mats.mushroomCapAmber, mats, meshes);
        PlaceMushroomCluster(root, new Vector3(3.4f, 0f, -1.8f), 0.95f, mats.mushroomCapCyan, mats, meshes);
        PlaceCrystalCluster(root, new Vector3(-3.9f, 0f, 3.3f), 0.95f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(3.8f, 0f, 3.2f), 0.92f, mats.crystalAmber, meshes);
        PlaceTrailLantern(root, new Vector3(-2.6f, 0f, 3.6f), mats.crystalAmber, mats, meshes);
        PlaceTrailLantern(root, new Vector3(2.6f, 0f, 3.6f), mats.crystalAmber, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 1.05f, 2.8f), mats, meshes, 0.0f);

        // Rhythmic stepping granite ridge with glowing amber moss
        PlatformRecord l1 = CreateGraniteCliff(root, "Z1_MossLedge_1", new Vector3(-2.2f, 0.45f, 7.2f), 5.0f, 4.4f, 3.4f, mats, meshes, mats.amberMoss, true);
        PlaceCarpathianPine(root, new Vector3(-6.8f, -0.2f, 7.8f), 1.45f, mats, meshes);
        PlaceMushroomCluster(root, new Vector3(-4.0f, 0.45f, 8.5f), 0.9f, mats.mushroomCapAmber, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-2.2f, 1.50f, 7.2f), mats, meshes, 0.8f);
        ValidateJump(log, "Z1 Start -> Moss Ledge 1", start, l1);

        PlatformRecord l2 = CreateGraniteCliff(root, "Z1_MossLedge_2", new Vector3(2.2f, 0.90f, 12.6f), 4.8f, 4.4f, 3.5f, mats, meshes, mats.amberMoss, true);
        PlaceCarpathianPine(root, new Vector3(6.8f, 0.2f, 12.8f), 1.5f, mats, meshes);
        PlaceMushroomCluster(root, new Vector3(3.9f, 0.90f, 13.9f), 0.95f, mats.mushroomCapCyan, mats, meshes);
        CreatePysankaCompass(root, new Vector3(2.2f, 1.95f, 12.6f), mats, meshes, 1.6f);
        ValidateJump(log, "Z1 Moss Ledge 1 -> Moss Ledge 2", l1, l2);

        PlatformRecord l3 = CreateGraniteCliff(root, "Z1_MossLedge_3", new Vector3(-1.4f, 1.35f, 18.0f), 5.2f, 4.4f, 3.8f, mats, meshes, mats.amberMoss, true);
        PlaceCrystalCluster(root, new Vector3(-3.3f, 1.35f, 19.3f), 1.1f, mats.crystalCyan, meshes);
        CreatePatrollingEnemy(
            root, "Z1_PineBeetle", false,
            new[] { new Vector3(-2.8f, 1.35f, 18.0f), new Vector3(0.4f, 1.35f, 18.0f) },
            0.18f, mats
        );
        ValidateJump(log, "Z1 Moss Ledge 2 -> Moss Ledge 3", l2, l3);

        // Ridge Outlook facing straight into Updraft Geyser Canyon (NO overhead lintel!)
        PlatformRecord outlook = CreateGraniteCliff(root, "Z1_RidgeOutlook", new Vector3(0f, 1.80f, 24.0f), 7.8f, 5.4f, 4.2f, mats, meshes, mats.cyanMoss, true);
        PlaceFlankingGateObelisk(root, new Vector3(-3.3f, 1.80f, 25.8f), 3.6f, mats.crystalCyan, mats, meshes);
        PlaceFlankingGateObelisk(root, new Vector3(3.3f, 1.80f, 25.8f), 3.6f, mats.crystalCyan, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(-6.8f, 0.9f, 24.6f), 1.6f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(6.8f, 0.9f, 24.6f), 1.6f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 2.85f, 24.0f), mats, meshes, 2.4f);
        ValidateJump(log, "Z1 Moss Ledge 3 -> Ridge Outlook", l3, outlook);
    }

    // -------------------------------------------------------------------------
    // ZONE 2: UPDRAFT GEYSER CANYON (Z = 29 to 61, Y = 1.8 to 8.4)
    // -------------------------------------------------------------------------
    private static void BuildZone2(Transform root, CavernMats mats, CavernMeshes meshes, AudioSource updraftAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z1_RidgeOutlook", center = new Vector3(0f, 1.80f, 24.0f), halfW = 3.9f, halfD = 2.7f, topY = 1.80f };

        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 3.2f, 29.8f), new Vector3(6.8f, 3.4f, 2.6f),
            "Zone 2 · Updraft Geyser Canyon", "UPDRAFT GEYSER CANYON", new Color(0.32f, 0.94f, 1.0f, 1f));

        // Flanking canyon rock walls far off-lane for dramatic vertical framing (upright peaks!)
        PlaceCanyonWallPillar(root, new Vector3(-13.2f, LakePlaneY - 0.5f, 35.0f), 5.2f, 18.0f, mats, meshes);
        PlaceCanyonWallPillar(root, new Vector3(13.6f, LakePlaneY - 0.5f, 37.5f), 5.4f, 19.5f, mats, meshes);
        PlaceCanyonWallPillar(root, new Vector3(-14.2f, LakePlaneY - 0.5f, 50.0f), 5.6f, 21.5f, mats, meshes);
        PlaceCanyonWallPillar(root, new Vector3(14.2f, LakePlaneY - 0.5f, 52.5f), 5.4f, 20.5f, mats, meshes);

        // Geyser Base 1 + Updraft Air Geyser #1
        PlatformRecord gBase1 = CreateGraniteCliff(root, "Z2_GeyserBase_1", new Vector3(0f, 1.80f, 31.2f), 7.2f, 5.8f, 4.6f, mats, meshes, mats.cyanMoss, false);
        CreateUpdraftGeyser(root, "Z2_UpdraftGeyser_1", new Vector3(0f, 1.80f, 32.5f), 1.45f, 5.4f, 7.6f, mats.windRing, mats, meshes, updraftAudio);
        PlaceCrystalCluster(root, new Vector3(-2.9f, 1.80f, 30.0f), 1.15f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(2.9f, 1.80f, 30.0f), 1.15f, mats.crystalCyan, meshes);
        ValidateJump(log, "Z1 Outlook -> Z2 Geyser Base 1", prev, gBase1);

        // High Canyon Ledge 1 with rotating crystal hazard gantry
        PlatformRecord h1 = CreateGraniteCliff(root, "Z2_HighCanyonLedge_1", new Vector3(0f, 5.00f, 38.4f), 6.8f, 5.4f, 5.4f, mats, meshes, mats.amberMoss, false);
        CreateRotatingCrystalGantry(root, "Z2_CrystalSpinner_1", new Vector3(0f, 5.00f, 38.4f), 2.15f, 0.28f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-2.4f, 6.05f, 38.4f), mats, meshes, 0.4f);
        CreatePysankaCompass(root, new Vector3(2.4f, 6.05f, 38.4f), mats, meshes, 1.2f);
        ValidateGeyserJump(log, "Z2 Geyser 1 -> High Canyon Ledge 1", gBase1, h1, 5.4f);

        // East Geyser Step with stompable Enemy Head guardian & Updraft Geyser #2
        PlatformRecord gBase2 = CreateGraniteCliff(root, "Z2_EastGeyserStep", new Vector3(3.6f, 5.40f, 44.8f), 5.6f, 5.2f, 5.0f, mats, meshes, mats.cyanMoss, false);
        CreatePatrollingEnemy(
            root, "Z2_CavernGolem", true,
            new[] { new Vector3(1.9f, 5.40f, 43.3f), new Vector3(5.3f, 5.40f, 43.3f) },
            0.20f, mats
        );
        CreateUpdraftGeyser(root, "Z2_UpdraftGeyser_2", new Vector3(3.6f, 5.40f, 46.2f), 1.40f, 5.2f, 7.6f, mats.windRingAmber, mats, meshes, updraftAudio);
        PlaceCarpathianPine(root, new Vector3(8.2f, 4.2f, 45.4f), 1.35f, mats, meshes);
        ValidateJump(log, "Z2 High Ledge 1 -> East Geyser Step", h1, gBase2);

        // Upper Wind Terrace (reached via Geyser #2, clearly visible forward-left!)
        PlatformRecord uTerrace = CreateGraniteCliff(root, "Z2_UpperWindTerrace", new Vector3(0.6f, 8.20f, 52.0f), 6.8f, 5.2f, 5.4f, mats, meshes, mats.amberMoss, false);
        CreateRotatingCrystalGantry(root, "Z2_CrystalSpinner_2", new Vector3(0.6f, 8.20f, 52.0f), 2.05f, -0.30f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0.6f, 9.85f, 52.0f), mats, meshes, 2.0f);
        PlaceCarpathianPine(root, new Vector3(-5.8f, 7.2f, 52.4f), 1.45f, mats, meshes);
        ValidateGeyserJump(log, "Z2 Geyser 2 -> Upper Wind Terrace", gBase2, uTerrace, 5.2f);

        // Canyon Bridge Edge leading cleanly into Zone 3 Crystal Cavern
        PlatformRecord exit2 = CreateGraniteCliff(root, "Z2_CavernMouthLedge", new Vector3(0f, 8.40f, 58.2f), 7.6f, 5.2f, 5.8f, mats, meshes, mats.cyanMoss, false);
        CreatePatrollingEnemy(
            root, "Z2_MouthSentinel", false,
            new[] { new Vector3(-2.4f, 8.40f, 58.2f), new Vector3(2.4f, 8.40f, 58.2f) },
            0.22f, mats
        );
        PlaceFlankingGateObelisk(root, new Vector3(-3.5f, 8.40f, 60.0f), 4.6f, mats.crystalMagenta, mats, meshes);
        PlaceFlankingGateObelisk(root, new Vector3(3.5f, 8.40f, 60.0f), 4.6f, mats.crystalMagenta, mats, meshes);
        ValidateJump(log, "Z2 Upper Terrace -> Cavern Mouth", uTerrace, exit2);
    }

    // -------------------------------------------------------------------------
    // ZONE 3: CRYSTAL CAVERN & CHECKPOINT SHRINE (Z = 62 to 98, Y = 7.6 -> 1.4)
    // -------------------------------------------------------------------------
    private static void BuildZone3(Transform root, CavernMats mats, CavernMeshes meshes, AudioSource checkpointAudio, AudioSource crumbleAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z2_CavernMouthLedge", center = new Vector3(0f, 8.40f, 58.2f), halfW = 3.8f, halfD = 2.6f, topY = 8.40f };

        // Huge off-lane cavern pillars framing the subterranean crystal descent (grounded in lake, upright peaks!)
        PlaceCanyonWallPillar(root, new Vector3(-14.5f, LakePlaneY - 0.5f, 68.0f), 6.2f, 26.0f, mats, meshes);
        PlaceCanyonWallPillar(root, new Vector3(14.8f, LakePlaneY - 0.5f, 70.0f), 6.2f, 26.0f, mats, meshes);
        PlaceCanyonWallPillar(root, new Vector3(-15.2f, LakePlaneY - 0.5f, 84.0f), 6.4f, 25.0f, mats, meshes);
        PlaceCanyonWallPillar(root, new Vector3(15.5f, LakePlaneY - 0.5f, 86.0f), 6.4f, 25.0f, mats, meshes);
        // Grounded glowing crystal formations rooted into rock bases at lake surface
        PlaceCanyonCrystalOutcrop(root, new Vector3(-10.8f, LakePlaneY, 74.5f), 2.8f, 5.8f, mats.crystalCyan, mats, meshes);
        PlaceCanyonCrystalOutcrop(root, new Vector3(11.0f, LakePlaneY, 78.0f), 3.0f, 5.2f, mats.crystalMagenta, mats, meshes);
        PlaceCanyonCrystalOutcrop(root, new Vector3(-10.6f, LakePlaneY, 90.0f), 2.7f, 4.2f, mats.crystalAmber, mats, meshes);
        PlaceCanyonCrystalOutcrop(root, new Vector3(11.2f, LakePlaneY, 92.0f), 2.6f, 3.8f, mats.crystalViolet, mats, meshes);

        // Side ceiling stalactites far left/right (NEVER in the central 40% camera corridor!)
        for (int i = 0; i < 4; i++)
        {
            float z = 68f + i * 8.5f;
            PlaceHangingStalactite(root, new Vector3(-8.8f - (i % 2) * 1.8f, 17.5f, z), 2.4f + (i % 2) * 0.5f, mats.crystalViolet, meshes);
            PlaceHangingStalactite(root, new Vector3(8.8f + ((i + 1) % 2) * 1.8f, 18.0f, z + 2.0f), 2.3f + ((i + 1) % 2) * 0.6f, mats.crystalCyan, meshes);
        }

        // Checkpoint Shrine Terrace (NO lintel beam across camera sightline!)
        PlatformRecord cp = CreateGraniteCliff(root, "Z3_CheckpointTerrace", new Vector3(0f, 7.60f, 64.8f), 8.2f, 5.6f, 5.2f, mats, meshes, mats.cyanMoss, false);
        BuildCheckpointShrine(root, new Vector3(0f, 7.60f, 65.0f), mats, meshes, checkpointAudio);
        ValidateJump(log, "Z2 Cavern Mouth -> Z3 Checkpoint", prev, cp);

        // Crumbling Crystal Stalactite Platforms descending toward the glowing bioluminescent lake
        PlatformRecord c1 = CreateCrumbleCrystalSlab(root, "Z3_CrumbleCrystal_1", new Vector3(-2.0f, 6.60f, 71.2f), 4.0f, 3.8f, mats.crystalCyan, mats, meshes, crumbleAudio);
        CreatePysankaCompass(root, new Vector3(-2.0f, 7.65f, 71.2f), mats, meshes, 0.3f);
        ValidateJump(log, "Z3 Checkpoint -> Crumble 1", cp, c1);

        PlatformRecord c2 = CreateCrumbleCrystalSlab(root, "Z3_CrumbleCrystal_2", new Vector3(2.0f, 5.40f, 76.8f), 4.0f, 3.8f, mats.crystalMagenta, mats, meshes, crumbleAudio);
        CreatePysankaCompass(root, new Vector3(2.0f, 6.45f, 76.8f), mats, meshes, 1.1f);
        ValidateJump(log, "Z3 Crumble 1 -> Crumble 2", c1, c2);

        // Solid mid-cavern breather anchor with stompable enemy
        PlatformRecord mid = CreateGraniteCliff(root, "Z3_CavernAnchorIsle", new Vector3(0f, 4.20f, 82.8f), 6.4f, 5.0f, 4.4f, mats, meshes, mats.amberMoss, false);
        PlaceMushroomCluster(root, new Vector3(-2.5f, 4.20f, 84.0f), 0.9f, mats.mushroomCapCyan, mats, meshes);
        PlaceMushroomCluster(root, new Vector3(2.5f, 4.20f, 84.0f), 0.9f, mats.mushroomCapAmber, mats, meshes);
        CreatePatrollingEnemy(
            root, "Z3_CrystalBeetle", true,
            new[] { new Vector3(-2.0f, 4.20f, 82.8f), new Vector3(2.0f, 4.20f, 82.8f) },
            0.22f, mats
        );
        ValidateJump(log, "Z3 Crumble 2 -> Anchor Isle", c2, mid);

        PlatformRecord c3 = CreateCrumbleCrystalSlab(root, "Z3_CrumbleCrystal_3", new Vector3(-2.0f, 2.80f, 88.6f), 4.0f, 3.8f, mats.crystalAmber, mats, meshes, crumbleAudio);
        CreatePysankaCompass(root, new Vector3(-2.0f, 3.85f, 88.6f), mats, meshes, 1.9f);
        ValidateJump(log, "Z3 Anchor Isle -> Crumble 3", mid, c3);

        PlatformRecord c4 = CreateCrumbleCrystalSlab(root, "Z3_CrumbleCrystal_4", new Vector3(2.0f, 1.40f, 94.0f), 4.0f, 3.8f, mats.crystalCyan, mats, meshes, crumbleAudio);
        CreatePysankaCompass(root, new Vector3(2.0f, 2.45f, 94.0f), mats, meshes, 2.7f);
        ValidateJump(log, "Z3 Crumble 3 -> Crumble 4", c3, c4);
    }

    // -------------------------------------------------------------------------
    // ZONE 4: BIOLUMINESCENT LAKE & SECRET BRANCH (Lake Plane Y = -1.8f)
    // -------------------------------------------------------------------------
    private static void BuildZone4(
        Transform root,
        Transform secretRoot,
        CavernMats mats,
        CavernMeshes meshes,
        AudioSource updraftAudio,
        Font pixelFont,
        AudioSource secretAudio,
        List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z3_CrumbleCrystal_4", center = new Vector3(2.0f, 1.40f, 94.0f), halfW = 2.0f, halfD = 1.9f, topY = 1.40f };

        // SINGLE UNIFIED BIOLUMINESCENT LAKE PLANE at Y = -1.80f (huge seamless expanse, zero edges!)
        GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lake.name = "Z4_BioluminescentLake";
        lake.transform.SetParent(root, false);
        lake.transform.position = new Vector3(4.0f, LakePlaneY, 118.0f);
        lake.transform.localScale = new Vector3(44.0f, 1.0f, 46.0f); // 440m x 460m continuous unified plane
        Collider lakeCol = lake.GetComponent<Collider>();
        if (lakeCol != null) UnityEngine.Object.DestroyImmediate(lakeCol);
        MeshRenderer lakeRend = lake.GetComponent<MeshRenderer>();
        lakeRend.sharedMaterial = mats.lakeWater;
        lakeRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lakeRend.receiveShadows = false;

        // Flanking giant glowing mushrooms & crystal spires rising directly from the unified lake
        Vector3[] shoreProps =
        {
            new Vector3(-11.5f, LakePlaneY, 106.0f),
            new Vector3(-12.5f, LakePlaneY, 122.0f),
            new Vector3(-9.8f, LakePlaneY, 134.0f),
            new Vector3(19.5f, LakePlaneY, 108.0f),
            new Vector3(20.5f, LakePlaneY, 126.0f)
        };
        for (int i = 0; i < shoreProps.Length; i++)
        {
            PlaceCanyonWallPillar(root, shoreProps[i], 3.4f, 12.0f + (i % 2) * 3.0f, mats, meshes);
            PlaceCrystalCluster(root, shoreProps[i] + new Vector3(i < 3 ? 2.2f : -2.2f, 0.2f, 1.4f), 2.2f,
                i % 2 == 0 ? mats.crystalCyan : mats.crystalAmber, meshes);
        }

        // Lake Shore landing dock (with clear forward-right breadcrumb toward the Secret Branch!)
        PlatformRecord shore = CreateGraniteCliff(root, "Z4_LakeShore", new Vector3(0f, 0.20f, 100.4f), 8.6f, 5.8f, 3.8f, mats, meshes, mats.cyanMoss, false);
        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 1.6f, 100.2f), new Vector3(7.6f, 3.4f, 2.8f),
            "Zone 4 · Bioluminescent Lake", "BIOLUMINESCENT LAKE", new Color(0.18f, 0.96f, 0.92f, 1f));
        PlaceMushroomCluster(root, new Vector3(-3.3f, 0.20f, 101.6f), 1.0f, mats.mushroomCapCyan, mats, meshes);
        PlaceCrystalCluster(root, new Vector3(3.6f, 0.20f, 101.8f), 1.05f, mats.crystalMagenta, meshes); // secret hint!
        PlaceTrailLantern(root, new Vector3(-3.2f, 0.20f, 102.6f), mats.crystalCyan, mats, meshes);
        ValidateJump(log, "Z3 Crumble 4 -> Z4 Lake Shore", prev, shore);

        // Moving Crystal Stepping Slab 1 (lateral slide across glowing lake)
        PlatformRecord s1 = CreateMovingCrystalSlab(
            root, "Z4_MovingCrystalSlab_1",
            new Vector3(-1.8f, 0.20f, 106.8f),
            new[] { new Vector3(-3.0f, 0.20f, 106.8f), new Vector3(1.8f, 0.20f, 106.8f) },
            4.2f, 3.4f, 0.20f, mats.crystalCyan, mats, meshes
        );
        CreatePysankaCompass(root, new Vector3(-0.6f, 1.25f, 106.8f), mats, meshes, 0.5f);
        ValidateJump(log, "Z4 Shore -> Moving Slab 1 (center)", shore,
            new PlatformRecord { name = s1.name, center = new Vector3(-0.6f, 0.20f, 106.8f), halfW = s1.halfW, halfD = s1.halfD, topY = 0.20f });

        // Mid-Lake Lantern Isle with rotating crystal hazard
        PlatformRecord isle = CreateGraniteCliff(root, "Z4_LakeLanternIsle", new Vector3(0f, 0.40f, 113.2f), 6.0f, 5.0f, 3.4f, mats, meshes, mats.amberMoss, false);
        CreateRotatingCrystalGantry(root, "Z4_LakeCrystalSpinner", new Vector3(0f, 0.40f, 113.2f), 1.95f, 0.26f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-2.1f, 1.45f, 113.2f), mats, meshes, 1.2f);
        CreatePysankaCompass(root, new Vector3(2.1f, 1.45f, 113.2f), mats, meshes, 2.0f);
        ValidateJump(log, "Z4 Moving Slab 1 (center) -> Lantern Isle",
            new PlatformRecord { name = s1.name, center = new Vector3(-0.6f, 0.20f, 106.8f), halfW = s1.halfW, halfD = s1.halfD, topY = 0.20f }, isle);

        // Moving Crystal Stepping Slab 2 (gentle diagonal sway)
        PlatformRecord s2 = CreateMovingCrystalSlab(
            root, "Z4_MovingCrystalSlab_2",
            new Vector3(0f, 0.55f, 119.8f),
            new[] { new Vector3(-2.2f, 0.55f, 119.8f), new Vector3(2.2f, 0.55f, 121.0f) },
            4.2f, 3.4f, 0.22f, mats.crystalAmber, mats, meshes
        );
        ValidateJump(log, "Z4 Lantern Isle -> Moving Slab 2 (mid)", isle,
            new PlatformRecord { name = s2.name, center = new Vector3(0f, 0.55f, 120.4f), halfW = s2.halfW, halfD = s2.halfD, topY = 0.55f });

        // Moving Crystal Stepping Slab 3
        PlatformRecord s3 = CreateMovingCrystalSlab(
            root, "Z4_MovingCrystalSlab_3",
            new Vector3(0f, 0.70f, 126.6f),
            new[] { new Vector3(2.6f, 0.70f, 126.6f), new Vector3(-2.6f, 0.70f, 126.6f) },
            4.2f, 3.4f, 0.24f, mats.crystalCyan, mats, meshes
        );
        CreatePysankaCompass(root, new Vector3(0f, 1.75f, 126.6f), mats, meshes, 2.8f);
        ValidateJump(log, "Z4 Moving Slab 2 (mid) -> Slab 3 (center)",
            new PlatformRecord { name = s2.name, center = new Vector3(0f, 0.55f, 120.4f), halfW = s2.halfW, halfD = s2.halfD, topY = 0.55f },
            new PlatformRecord { name = s3.name, center = new Vector3(0f, 0.70f, 126.6f), halfW = s3.halfW, halfD = s3.halfD, topY = 0.70f });

        // Lake Exit Dock
        PlatformRecord exitDock = CreateGraniteCliff(root, "Z4_LakeExitDock", new Vector3(0f, 0.85f, 133.2f), 8.2f, 5.8f, 3.8f, mats, meshes, mats.cyanMoss, false);
        PlaceTrailLantern(root, new Vector3(-3.2f, 0.85f, 135.2f), mats.crystalAmber, mats, meshes);
        PlaceTrailLantern(root, new Vector3(3.2f, 0.85f, 135.2f), mats.crystalAmber, mats, meshes);
        ValidateJump(log, "Z4 Moving Slab 3 (center) -> Exit Dock",
            new PlatformRecord { name = s3.name, center = new Vector3(0f, 0.70f, 126.6f), halfW = s3.halfW, halfD = s3.halfD, topY = 0.70f }, exitDock);

        // --- SECRET BRANCH: Optional Upper Ledge Path -> Waving Forest Snail Easter Egg ---
        PlatformRecord secGeyser = CreateGraniteCliff(secretRoot, "Z4_Secret_GeyserLedge", new Vector3(7.2f, 0.55f, 103.6f), 4.4f, 4.0f, 3.6f, mats, meshes, mats.amberMoss, false);
        CreateUpdraftGeyser(secretRoot, "Z4_Secret_Updraft", new Vector3(7.2f, 0.55f, 104.1f), 1.25f, 4.2f, 7.2f, mats.windRingAmber, mats, meshes, updraftAudio);
        CreateBonusPysankaGem(secretRoot, new Vector3(7.2f, 1.95f, 102.3f), mats.crystalMagenta, meshes, 0.2f);
        ValidateJump(log, "Z4 Shore -> Secret Geyser Ledge", shore, secGeyser);

        PlatformRecord sec1 = CreateGraniteCliff(secretRoot, "Z4_Secret_UpperPerch_1", new Vector3(11.0f, 2.85f, 108.8f), 4.2f, 4.0f, 4.8f, mats, meshes, mats.amberMoss, false);
        CreateBonusPysankaGem(secretRoot, new Vector3(11.0f, 3.90f, 108.8f), mats.crystalAmber, meshes, 1.0f);
        ValidateGeyserJump(log, "Z4 Secret Geyser -> Upper Perch 1", secGeyser, sec1, 4.2f);

        PlatformRecord sec2 = CreateGraniteCliff(secretRoot, "Z4_Secret_UpperPerch_2", new Vector3(13.0f, 3.45f, 114.2f), 4.0f, 4.0f, 5.2f, mats, meshes, mats.cyanMoss, false);
        CreateBonusPysankaGem(secretRoot, new Vector3(13.0f, 4.50f, 114.2f), mats.crystalCyan, meshes, 1.8f);
        ValidateJump(log, "Z4 Secret Perch 1 -> Perch 2", sec1, sec2);

        PlatformRecord snailGrotto = CreateGraniteCliff(secretRoot, "Z4_Secret_ForestSnailGrotto", new Vector3(13.0f, 3.90f, 120.8f), 7.0f, 6.2f, 5.8f, mats, meshes, mats.amberMoss, true);
        PlaceCarpathianPine(secretRoot, new Vector3(15.6f, 3.90f, 122.8f), 1.05f, mats, meshes);
        PlaceMushroomCluster(secretRoot, new Vector3(10.6f, 3.90f, 122.6f), 0.95f, mats.mushroomCapAmber, mats, meshes);
        PlaceMushroomCluster(secretRoot, new Vector3(15.2f, 3.90f, 118.9f), 0.85f, mats.mushroomCapCyan, mats, meshes);
        BuildWavingForestSnail(secretRoot, new Vector3(13.1f, 3.90f, 121.0f), mats, meshes, pixelFont, secretAudio);
        CreateBonusPysankaGem(secretRoot, new Vector3(10.2f, 4.95f, 119.9f), mats.crystalMagenta, meshes, 0.4f);
        CreateBonusPysankaGem(secretRoot, new Vector3(13.0f, 5.05f, 123.3f), mats.crystalAmber, meshes, 1.4f);
        CreateBonusPysankaGem(secretRoot, new Vector3(15.3f, 4.95f, 119.8f), mats.crystalEmerald, meshes, 2.4f);
        ValidateJump(log, "Z4 Secret Perch 2 -> Snail Grotto", sec2, snailGrotto);

        // Forward-diagonal return stones back to Z4_LakeExitDock (always in forward camera view!)
        PlatformRecord ret1 = CreateGraniteCliff(secretRoot, "Z4_Secret_Return_1", new Vector3(8.8f, 2.80f, 126.2f), 4.0f, 3.6f, 4.2f, mats, meshes, mats.cyanMoss, false);
        PlatformRecord ret2 = CreateGraniteCliff(secretRoot, "Z4_Secret_Return_2", new Vector3(4.8f, 1.80f, 130.0f), 4.0f, 3.6f, 3.6f, mats, meshes, mats.cyanMoss, false);
        ValidateJump(log, "Z4 Snail Grotto -> Return 1", snailGrotto, ret1);
        ValidateJump(log, "Z4 Return 1 -> Return 2", ret1, ret2);
        ValidateJump(log, "Z4 Return 2 -> Exit Dock", ret2, exitDock);
    }

    // -------------------------------------------------------------------------
    // ZONE 5: STARLIGHT PINE SUMMIT & FINISH ARCH (Z = 136 to 176, Y = 0.85 -> 7.2)
    // -------------------------------------------------------------------------
    private static void BuildZone5(Transform root, CavernMats mats, CavernMeshes meshes, AudioSource updraftAudio, AudioSource crumbleAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z4_LakeExitDock", center = new Vector3(0f, 0.85f, 133.2f), halfW = 4.1f, halfD = 2.9f, topY = 0.85f };

        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 2.2f, 138.8f), new Vector3(7.0f, 3.4f, 2.6f),
            "Zone 5 · Starlight Pine Summit", "STARLIGHT PINE SUMMIT", new Color(1.0f, 0.84f, 0.34f, 1f));

        // Cavern Exit Updraft Base
        PlatformRecord exitBase = CreateGraniteCliff(root, "Z5_ExitGeyserBase", new Vector3(0f, 0.85f, 139.6f), 7.4f, 5.2f, 4.2f, mats, meshes, mats.cyanMoss, false);
        CreateUpdraftGeyser(root, "Z5_SummitUpdraft", new Vector3(0f, 0.85f, 140.8f), 1.50f, 6.0f, 8.2f, mats.windRing, mats, meshes, updraftAudio);
        PlaceCarpathianPine(root, new Vector3(-5.8f, 0.5f, 141.0f), 1.55f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(5.8f, 0.5f, 141.0f), 1.55f, mats, meshes);
        ValidateJump(log, "Z4 Exit Dock -> Z5 Exit Geyser Base", prev, exitBase);

        // Starlight Ledge 1 under open starry night sky
        PlatformRecord st1 = CreateGraniteCliff(root, "Z5_StarlightLedge_1", new Vector3(0f, 4.40f, 146.4f), 6.6f, 5.0f, 5.4f, mats, meshes, mats.amberMoss, true);
        CreateRotatingCrystalGantry(root, "Z5_SummitSpinner", new Vector3(0f, 4.40f, 146.4f), 2.1f, -0.30f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-2.3f, 5.45f, 146.4f), mats, meshes, 0.6f);
        CreatePysankaCompass(root, new Vector3(2.3f, 5.45f, 146.4f), mats, meshes, 1.5f);
        PlaceCarpathianPine(root, new Vector3(-6.2f, 3.6f, 147.2f), 1.4f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(6.2f, 3.6f, 147.2f), 1.4f, mats, meshes);
        ValidateGeyserJump(log, "Z5 Exit Updraft -> Starlight Ledge 1", exitBase, st1, 6.0f);

        // Finale crumbling crystal slabs ascending to the Summit
        PlatformRecord sc1 = CreateCrumbleCrystalSlab(root, "Z5_SummitCrumble_1", new Vector3(-2.0f, 5.20f, 152.2f), 4.0f, 3.8f, mats.crystalCyan, mats, meshes, crumbleAudio);
        CreatePysankaCompass(root, new Vector3(-2.0f, 6.25f, 152.2f), mats, meshes, 2.1f);
        ValidateJump(log, "Z5 Starlight Ledge -> Crumble 1", st1, sc1);

        PlatformRecord sc2 = CreateCrumbleCrystalSlab(root, "Z5_SummitCrumble_2", new Vector3(2.0f, 6.00f, 157.8f), 4.0f, 3.8f, mats.crystalMagenta, mats, meshes, crumbleAudio);
        CreatePysankaCompass(root, new Vector3(2.0f, 7.05f, 157.8f), mats, meshes, 2.9f);
        ValidateJump(log, "Z5 Crumble 1 -> Crumble 2", sc1, sc2);

        // Summit Guard Ledge with elite patrolling enemy
        PlatformRecord guard = CreateGraniteCliff(root, "Z5_SummitGuardLedge", new Vector3(0f, 6.60f, 163.6f), 6.6f, 5.0f, 5.2f, mats, meshes, mats.amberMoss, true);
        CreatePatrollingEnemy(
            root, "Z5_SummitGuardian", true,
            new[] { new Vector3(-2.2f, 6.60f, 163.6f), new Vector3(2.2f, 6.60f, 163.6f) },
            0.25f, mats
        );
        PlaceTrailLantern(root, new Vector3(-2.7f, 6.60f, 165.4f), mats.crystalAmber, mats, meshes);
        PlaceTrailLantern(root, new Vector3(2.7f, 6.60f, 165.4f), mats.crystalAmber, mats, meshes);
        ValidateJump(log, "Z5 Crumble 2 -> Summit Guard", sc2, guard);

        // Grand Starlight Pine Summit Plaza & Open-Sightline Finish Portal!
        PlatformRecord plaza = CreateGraniteCliff(root, "Z5_StarlightSummitPlaza", new Vector3(0f, 7.20f, 172.0f), 11.4f, 9.8f, 6.6f, mats, meshes, mats.amberMoss, true);
        PlaceCarpathianPine(root, new Vector3(-4.8f, 7.20f, 169.8f), 1.45f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(4.8f, 7.20f, 169.8f), 1.45f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(-5.0f, 7.20f, 174.4f), 1.60f, mats, meshes);
        PlaceCarpathianPine(root, new Vector3(5.0f, 7.20f, 174.4f), 1.60f, mats, meshes);
        PlaceCrystalCluster(root, new Vector3(-3.9f, 7.20f, 175.4f), 1.65f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(3.9f, 7.20f, 175.4f), 1.65f, mats.crystalAmber, meshes);
        PlaceMushroomCluster(root, new Vector3(-4.2f, 7.20f, 168.4f), 1.1f, mats.mushroomCapAmber, mats, meshes);
        PlaceMushroomCluster(root, new Vector3(4.2f, 7.20f, 168.4f), 1.1f, mats.mushroomCapCyan, mats, meshes);
        BuildStarlightFinishPortal(root, new Vector3(0f, 7.20f, 173.4f), mats, meshes);
        ValidateJump(log, "Z5 Summit Guard -> Summit Plaza", guard, plaza);
    }

    // -------------------------------------------------------------------------
    // ARCHITECTURE, MECHANICS & PROPS
    // -------------------------------------------------------------------------
    private static PlatformRecord CreateGraniteCliff(
        Transform parent,
        string name,
        Vector3 center,
        float width,
        float depth,
        float spireHeight,
        CavernMats mats,
        CavernMeshes meshes,
        Material mossOverlayMat,
        bool addMossPatches)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.56f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);

        // Main dark granite cliff deck top at local Y = 0
        CreateMeshChild(root.transform, "DeckTop", PrimitiveType.Cube,
            new Vector3(0f, -0.15f, 0f), new Vector3(width, 0.30f, depth), mats.graniteTop);

        // Slate rock rim beneath top deck
        CreateMeshChild(root.transform, "RockRim", PrimitiveType.Cube,
            new Vector3(0f, -0.45f, 0f), new Vector3(width * 1.04f, 0.32f, depth * 1.04f), mats.slateEdge);

        // Tapered rock cliff underside
        GameObject spire = CreateCustomMeshChild(root.transform, "CliffUnderside", meshes.rockSpire,
            new Vector3(0f, -0.56f, 0f), new Vector3(width * 0.54f, spireHeight, depth * 0.54f), mats.graniteDark);
        spire.transform.localRotation = Quaternion.Euler(0f, (name.GetHashCode() & 7) * 45f, 0f);

        // Bioluminescent moss deck overlay with explicit +0.03f vertical offset (non-overlapping, ZERO Z-fighting!)
        if (mossOverlayMat != null)
        {
            PlaceDeckOverlay(root.transform, "MossTrimCenter", new Vector3(0f, 0f, 0f),
                new Vector2(width * 0.56f, depth * 0.50f), mossOverlayMat);

            if (addMossPatches)
            {
                PlaceDeckOverlay(root.transform, "MossPatch_L", new Vector3(-width * 0.34f, 0f, depth * 0.22f),
                    new Vector2(width * 0.16f, depth * 0.20f), mats.cyanMoss, 0.016f);
                PlaceDeckOverlay(root.transform, "MossPatch_R", new Vector3(width * 0.34f, 0f, -depth * 0.22f),
                    new Vector2(width * 0.15f, depth * 0.18f), mats.amberMoss, 0.016f);
            }
        }

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    /// <summary>
    /// Places a thin decorative overlay strictly above a deck's Y=0 surface using
    /// explicit +0.03f vertical center offset so no two faces are ever coplanar (zero Z-fighting).
    /// </summary>
    private static GameObject PlaceDeckOverlay(Transform parent, string name, Vector3 xzOffset, Vector2 sizeXZ, Material mat, float baseTopY = 0f)
    {
        return CreateMeshChild(parent, name, PrimitiveType.Cube,
            new Vector3(xzOffset.x, baseTopY + DeckOverlayOffsetY, xzOffset.z),
            new Vector3(sizeXZ.x, 0.024f, sizeXZ.y),
            mat);
    }

    private static PlatformRecord CreateCrumbleCrystalSlab(
        Transform parent,
        string name,
        Vector3 center,
        float width,
        float depth,
        Material crystalMat,
        CavernMats mats,
        CavernMeshes meshes,
        AudioSource crumbleAudio)
    {
        crumbleCount++;
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, 0.52f, depth);
        col.center = new Vector3(0f, -0.26f, 0f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);

        GameObject slab = CreateCustomMeshChild(visual.transform, "StalactiteSlab", meshes.stalactiteSlab,
            new Vector3(0f, 0f, 0f), new Vector3(width * 0.55f, 1.0f, depth * 0.55f), crystalMat);

        // Glowing warning rune strip strictly at +0.03f vertical offset
        GameObject inlay = PlaceDeckOverlay(visual.transform, "WarningRuneInlay", Vector3.zero,
            new Vector2(width * 0.42f, depth * 0.42f), mats.crystalAmber);
        inlay.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        Level04CrumblePlatform crumble = root.AddComponent<Level04CrumblePlatform>();
        SerializedObject so = new SerializedObject(crumble);
        so.FindProperty("warnDelay").floatValue = 0.65f;
        so.FindProperty("dropDuration").floatValue = 1.05f;
        so.FindProperty("respawnDelay").floatValue = 2.15f;
        so.FindProperty("shakeAmplitude").floatValue = 0.08f;
        so.FindProperty("dropDistance").floatValue = 6.5f;
        so.FindProperty("solidCollider").objectReferenceValue = col;
        so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
        so.FindProperty("warnColor").colorValue = new Color(1.00f, 0.42f, 0.16f, 1f);
        so.FindProperty("crackSound").objectReferenceValue = crumbleAudio;
        SerializedProperty rArr = so.FindProperty("tintRenderers");
        rArr.arraySize = 2;
        rArr.GetArrayElementAtIndex(0).objectReferenceValue = slab.GetComponent<Renderer>();
        rArr.GetArrayElementAtIndex(1).objectReferenceValue = inlay.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateMovingCrystalSlab(
        Transform parent,
        string name,
        Vector3 startPos,
        Vector3[] waypoints,
        float width,
        float depth,
        float speed,
        Material crystalMat,
        CavernMats mats,
        CavernMeshes meshes)
    {
        movingPlatformCount++;
        GameObject rig = new GameObject(name + "_Rig");
        rig.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(rig.transform, waypoints);

        GameObject slab = new GameObject(name);
        slab.transform.SetParent(rig.transform);
        slab.transform.position = startPos;
        slab.layer = GroundLayer;

        BoxCollider col = slab.AddComponent<BoxCollider>();
        col.size = new Vector3(width, 0.52f, depth);
        col.center = new Vector3(0f, -0.26f, 0f);

        slab.AddComponent<StickyPlatform>();
        WaypointFollower wf = slab.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed);

        CreateMeshChild(slab.transform, "SlabDeck", PrimitiveType.Cube,
            new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.28f, depth), crystalMat);
        CreateMeshChild(slab.transform, "SlateBase", PrimitiveType.Cube,
            new Vector3(0f, -0.40f, 0f), new Vector3(width * 0.94f, 0.26f, depth * 0.94f), mats.graniteDark);

        // Deck overlay at explicit +0.03f vertical offset
        PlaceDeckOverlay(slab.transform, "CrystalTrim", Vector3.zero,
            new Vector2(width * 0.58f, depth * 0.52f), mats.cyanMoss);

        // Small glowing corner beacons
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                CreateCustomMeshChild(slab.transform, $"CornerCrystal_{sx}_{sz}", meshes.crystalShard,
                    new Vector3(sx * (width * 0.42f), 0.14f, sz * (depth * 0.40f)),
                    new Vector3(0.20f, 0.30f, 0.20f), mats.crystalAmber);
            }
        }

        return new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
    }

    private static void CreateUpdraftGeyser(
        Transform parent,
        string name,
        Vector3 basePos,
        float radius,
        float height,
        float liftSpeed,
        Material ringMat,
        CavernMats mats,
        CavernMeshes meshes,
        AudioSource updraftAudio)
    {
        geyserCount++;
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent);
        obj.transform.position = basePos;

        // Carved stone vent rim seated cleanly above deck top (+0.03f)
        CreateCustomMeshChild(obj.transform, "VentRim", meshes.geyserRing,
            new Vector3(0f, DeckOverlayOffsetY + 0.04f, 0f),
            new Vector3(radius * 1.15f, radius * 1.15f, 0.55f), mats.slateEdge).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Glowing vent core disc at explicit +0.03f offset
        CreateMeshChild(obj.transform, "VentGlowDisc", PrimitiveType.Cylinder,
            new Vector3(0f, DeckOverlayOffsetY, 0f),
            new Vector3(radius * 1.48f, 0.015f, radius * 1.48f), mats.crystalCyan);

        // Trigger volume lifting Dim cleanly upward
        BoxCollider trig = obj.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.size = new Vector3(radius * 2.15f, height, radius * 2.15f);
        trig.center = new Vector3(0f, height * 0.5f, 0f);

        // Rising translucent wind rings inside the column (zero sightline obstruction!)
        Transform[] rings = new Transform[4];
        for (int i = 0; i < rings.Length; i++)
        {
            GameObject r = CreateCustomMeshChild(obj.transform, $"WindRing_{i}", meshes.torusRing,
                new Vector3(0f, 0.5f + i * (height / 4f), 0f),
                new Vector3(radius * 1.1f, radius * 1.1f, 0.28f), ringMat);
            r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MeshRenderer mr = r.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            rings[i] = r.transform;
        }

        Level04UpdraftGeyser geyser = obj.AddComponent<Level04UpdraftGeyser>();
        SerializedObject so = new SerializedObject(geyser);
        so.FindProperty("targetLiftSpeed").floatValue = liftSpeed;
        so.FindProperty("liftAcceleration").floatValue = 36f;
        so.FindProperty("maxUpSpeed").floatValue = liftSpeed + 1.4f;
        so.FindProperty("updraftSound").objectReferenceValue = updraftAudio;
        so.FindProperty("ringRiseHeight").floatValue = height - 0.6f;
        so.FindProperty("ringSpeed").floatValue = 3.0f;
        SerializedProperty rArr = so.FindProperty("windRings");
        rArr.arraySize = rings.Length;
        for (int i = 0; i < rings.Length; i++)
        {
            rArr.GetArrayElementAtIndex(i).objectReferenceValue = rings[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildCheckpointShrine(Transform parent, Vector3 baseCenter, CavernMats mats, CavernMeshes meshes, AudioSource sfx)
    {
        // OPEN-SIGHTLINE Shrine: twin crystal obelisks far left/right (NO lintel beam overhead!)
        GameObject shrine = new GameObject("Checkpoint_Shrine_CarpathianCaverns");
        shrine.transform.SetParent(parent);
        shrine.transform.position = baseCenter;

        GameObject leftFlame = null;
        GameObject rightFlame = null;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.35f;
            CreateCustomMeshChild(shrine.transform, $"Obelisk_{side}", meshes.runeObelisk,
                new Vector3(x, 0f, 0.2f), new Vector3(0.75f, 3.6f, 0.75f), mats.runeStone);

            GameObject flame = CreateCustomMeshChild(shrine.transform, $"BeaconCrystal_{side}", meshes.crystalShard,
                new Vector3(x, 4.15f, 0.2f), new Vector3(0.65f, 0.95f, 0.65f), mats.checkpointDormant);
            AddAmbientSpin(flame, new Vector3(0f, 52f * side, 0f), 0.14f);

            if (side < 0) leftFlame = flame;
            else rightFlame = flame;
        }

        // Ground rune rhombus pad strictly above MossTrimCenter (0.03 + 0.022 = 0.052, zero Z-fighting!)
        GameObject pad = PlaceDeckOverlay(shrine.transform, "CheckpointRunePad", Vector3.zero,
            new Vector2(2.6f, 2.6f), mats.checkpointDormant, 0.022f);
        pad.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        GameObject spawnPt = new GameObject("CheckpointSpawnPoint");
        spawnPt.transform.SetParent(shrine.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 0.85f, 0f);

        GameObject worldLabel = CreateWorldPopupText(shrine.transform, "CARPATHIAN CAVERNS", new Vector3(0f, 3.2f, 0.3f),
            new Color(0.28f, 0.96f, 1.0f, 1f), 0.18f);
        worldLabel.SetActive(false);

        GameObject trigObj = new GameObject("CheckpointTrigger");
        trigObj.transform.SetParent(shrine.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6.8f, 3.6f, 4.4f);
        col.center = new Vector3(0f, 1.8f, 0f);

        Level04TriggerEvent evt = trigObj.AddComponent<Level04TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Zone 3 · Crystal Cavern";
        so.FindProperty("popupMessage").stringValue = "CARPATHIAN CAVERNS";
        so.FindProperty("popupColor").colorValue = new Color(0.28f, 0.96f, 1.0f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = spawnPt.transform;
        so.FindProperty("activatedColor").colorValue = new Color(1.00f, 0.78f, 0.22f, 1f);
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = worldLabel;
        SerializedProperty arr = so.FindProperty("activateGlowRenderers");
        arr.arraySize = 3;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = leftFlame.GetComponent<Renderer>();
        arr.GetArrayElementAtIndex(1).objectReferenceValue = rightFlame.GetComponent<Renderer>();
        arr.GetArrayElementAtIndex(2).objectReferenceValue = pad.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildWavingForestSnail(
        Transform parent,
        Vector3 basePos,
        CavernMats mats,
        CavernMeshes meshes,
        Font pixelFont,
        AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("EasterEgg_WavingForestSnail");
        snailRoot.transform.SetParent(parent);
        snailRoot.transform.position = basePos;
        snailRoot.transform.localRotation = Quaternion.Euler(0f, -120f, 0f);

        // Cozy moss stone pedestal seated strictly at +0.03f offset
        CreateMeshChild(snailRoot.transform, "MossPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(1.8f, 0.14f, 1.8f), mats.amberMoss);

        GameObject bodyRig = new GameObject("ForestSnailRig");
        bodyRig.transform.SetParent(snailRoot.transform, false);
        bodyRig.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        AddAmbientBobAndSway(bodyRig, 0.05f, 2.0f, Vector3.zero, 1f, 0.4f);

        // Plump forest-green body
        CreateMeshChild(bodyRig.transform, "Body", PrimitiveType.Capsule,
            new Vector3(0f, 0.22f, 0.05f), new Vector3(0.58f, 0.62f, 0.58f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Coiled glowing amber spiral shell
        GameObject shell = CreateCustomMeshChild(bodyRig.transform, "ForestShell", meshes.forestSnailShell,
            new Vector3(0f, 0.54f, -0.18f), new Vector3(0.86f, 0.86f, 0.86f), mats.snailShell);
        shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject shellRim = CreateCustomMeshChild(bodyRig.transform, "ShellGoldBand", meshes.torusRing,
            new Vector3(0.28f, 0.52f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.pysankaGold);
        shellRim.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        // Glowing friendly eyes on stalks
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(bodyRig.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 0.14f, 0.65f, 0.45f), new Vector3(0.06f, 0.17f, 0.06f), mats.snailBody);
            CreateMeshChild(bodyRig.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f, 0.80f, 0.47f), new Vector3(0.14f, 0.14f, 0.14f), mats.eyeDark);
            CreateMeshChild(bodyRig.transform, $"EyeGlint_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f + 0.03f, 0.83f, 0.53f), new Vector3(0.05f, 0.05f, 0.05f), mats.eyeGlow);
        }

        // Animated waving leaf-hand!
        GameObject wavePivot = new GameObject("WavingLeafHand");
        wavePivot.transform.SetParent(bodyRig.transform, false);
        wavePivot.transform.localPosition = new Vector3(0.24f, 0.36f, 0.34f);
        CreateMeshChild(wavePivot.transform, "Arm", PrimitiveType.Capsule,
            new Vector3(0.11f, 0.14f, 0.03f), new Vector3(0.09f, 0.22f, 0.09f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        CreateMeshChild(wavePivot.transform, "LeafHand", PrimitiveType.Sphere,
            new Vector3(0.24f, 0.30f, 0.05f), new Vector3(0.18f, 0.14f, 0.12f), mats.snailAccent);
        AddAmbientBobAndSway(wavePivot, 0f, 1f, new Vector3(0f, 0f, 34f), 5.8f, 0.1f);

        GameObject worldLabel = CreateWorldPopupText(snailRoot.transform, "SECRET FOREST SNAIL!",
            new Vector3(0f, 1.9f, 0f), new Color(1.0f, 0.82f, 0.28f, 1f), 0.18f);
        worldLabel.SetActive(false);

        GameObject trig = new GameObject("SecretForestSnailTrigger");
        trig.transform.SetParent(parent, false);
        trig.transform.position = basePos + new Vector3(0f, 1.5f, 0f);
        BoxCollider col = trig.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6.0f, 3.0f, 5.4f);

        Level04TriggerEvent evt = trig.AddComponent<Level04TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "HELLO, MOSSY FRIEND!";
        so.FindProperty("popupColor").colorValue = new Color(1.0f, 0.82f, 0.28f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.4f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = worldLabel;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildStarlightFinishPortal(Transform parent, Vector3 baseCenter, CavernMats mats, CavernMeshes meshes)
    {
        // OPEN-SIGHTLINE FINISH PORTAL: zero overhead lintel/ring blocking the camera!
        GameObject portal = new GameObject("Starlight_FinishPortal");
        portal.transform.SetParent(parent);
        portal.transform.position = baseCenter;

        // Raised circular star dais (+0.03f trimmed overlay)
        CreateMeshChild(portal.transform, "PortalDais", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(5.8f, 0.12f, 5.8f), mats.runeStone);
        PlaceDeckOverlay(portal.transform, "PortalRunicCore", Vector3.zero,
            new Vector2(3.4f, 3.4f), mats.portalGlow, 0.24f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Twin flanking tall carved rune obelisks placed far off-lane (X = ±3.2)
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.25f;
            CreateCustomMeshChild(portal.transform, $"FinishObelisk_{side}", meshes.runeObelisk,
                new Vector3(x, 0.12f, 0f), new Vector3(0.95f, 5.2f, 0.95f), mats.runeStone);
            GameObject star = CreateCustomMeshChild(portal.transform, $"StarBeacon_{side}", meshes.crystalShard,
                new Vector3(x, 5.8f, 0f), new Vector3(0.75f, 1.15f, 0.75f), mats.starGold);
            AddAmbientSpin(star, new Vector3(0f, 62f * side, 0f), 0.18f);
        }

        // Open glowing vertical energy curtains on the left/right inner edges (central corridor clear!)
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject wisp = CreateMeshChild(portal.transform, $"PortalVein_{side}", PrimitiveType.Cube,
                new Vector3(side * 2.55f, 2.5f, 0f), new Vector3(0.18f, 4.4f, 0.18f), mats.portalGlow);
            wisp.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Finish trigger using existing Finish.cs (loads buildIndex + 1 -> EndScreen!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(portal.transform, false);
        finish.transform.localPosition = new Vector3(0f, 2.0f, 0.2f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.2f, 3.8f, 2.8f);
        finish.AddComponent<Finish>();

        // Orbiting small golden Pysanka star marker above portal center (high at Y=5.9, never blocking Dim)
        GameObject crown = CreateCustomMeshChild(finish.transform, "FinishStarCrown", meshes.crystalShard,
            new Vector3(0f, 3.95f, 0f), new Vector3(0.68f, 1.05f, 0.68f), mats.starGold);
        AddAmbientSpin(crown, new Vector3(0f, 80f, 0f), 0.20f);
    }

    private static void PlaceCarpathianPine(Transform parent, Vector3 basePos, float scale, CavernMats mats, CavernMeshes meshes)
    {
        GameObject tree = new GameObject("CarpathianPine");
        tree.transform.SetParent(parent);
        tree.transform.position = basePos;
        tree.transform.localScale = Vector3.one * scale;

        CreateMeshChild(tree.transform, "Trunk", PrimitiveType.Cylinder,
            new Vector3(0f, 1.05f, 0f), new Vector3(0.38f, 1.05f, 0.38f), mats.pineBark);

        Material[] tierMats = { mats.pineNeedleDark, mats.pineNeedleTeal, mats.pineNeedleDark, mats.pineNeedleTip };
        float[] tierY = { 1.35f, 2.25f, 3.10f, 3.88f };
        float[] tierR = { 1.48f, 1.22f, 0.94f, 0.64f };
        float[] tierH = { 1.40f, 1.32f, 1.18f, 1.08f };

        for (int i = 0; i < 4; i++)
        {
            GameObject whorl = CreateCustomMeshChild(tree.transform, $"Tier_{i}", meshes.pineTier,
                new Vector3(0f, tierY[i], 0f), new Vector3(tierR[i], tierH[i], tierR[i]), tierMats[i]);
            whorl.transform.localRotation = Quaternion.Euler(0f, i * 28f, 0f);
        }
    }

    private static void PlaceMushroomCluster(Transform parent, Vector3 basePos, float scale, Material capMat, CavernMats mats, CavernMeshes meshes)
    {
        GameObject cluster = new GameObject("BiolumMushroomCluster");
        cluster.transform.SetParent(parent);
        cluster.transform.position = basePos;
        cluster.transform.localScale = Vector3.one * scale;

        Vector3[] offsets = { Vector3.zero, new Vector3(0.45f, 0f, -0.25f), new Vector3(-0.38f, 0f, 0.30f) };
        float[] heights = { 0.85f, 0.56f, 0.44f };
        float[] capScales = { 0.64f, 0.44f, 0.36f };

        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject mush = new GameObject($"Mushroom_{i}");
            mush.transform.SetParent(cluster.transform, false);
            mush.transform.localPosition = offsets[i];

            CreateMeshChild(mush.transform, "Stem", PrimitiveType.Cylinder,
                new Vector3(0f, heights[i] * 0.5f, 0f), new Vector3(0.14f, heights[i] * 0.5f, 0.14f), mats.mushroomStem);
            CreateCustomMeshChild(mush.transform, "Cap", meshes.mushroomCap,
                new Vector3(0f, heights[i], 0f), new Vector3(capScales[i], capScales[i] * 0.72f, capScales[i]), capMat);
        }
    }

    private static void PlaceCrystalCluster(Transform parent, Vector3 pos, float scale, Material mat, CavernMeshes meshes)
    {
        GameObject cluster = new GameObject("CrystalCluster");
        cluster.transform.SetParent(parent);
        cluster.transform.position = pos;
        cluster.transform.localScale = Vector3.one * scale;

        GameObject main = CreateCustomMeshChild(cluster.transform, "ShardMain", meshes.crystalShard,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.44f, 0.90f, 0.44f), mat);
        main.transform.localRotation = Quaternion.Euler(8f, 18f, -6f);

        GameObject s1 = CreateCustomMeshChild(cluster.transform, "ShardSide1", meshes.crystalShard,
            new Vector3(0.28f, 0.36f, 0.14f), new Vector3(0.28f, 0.56f, 0.28f), mat);
        s1.transform.localRotation = Quaternion.Euler(-14f, 45f, 22f);

        GameObject s2 = CreateCustomMeshChild(cluster.transform, "ShardSide2", meshes.crystalShard,
            new Vector3(-0.24f, 0.30f, -0.14f), new Vector3(0.24f, 0.46f, 0.24f), mat);
        s2.transform.localRotation = Quaternion.Euler(18f, -28f, -26f);
    }

    private static void PlaceTrailLantern(Transform parent, Vector3 basePos, Material glowMat, CavernMats mats, CavernMeshes meshes)
    {
        GameObject post = new GameObject("TrailLantern");
        post.transform.SetParent(parent);
        post.transform.position = basePos;

        CreateMeshChild(post.transform, "Post", PrimitiveType.Cylinder,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.16f, 0.55f, 0.16f), mats.pineBark);
        GameObject gem = CreateCustomMeshChild(post.transform, "LanternCrystal", meshes.crystalShard,
            new Vector3(0f, 1.30f, 0f), new Vector3(0.26f, 0.38f, 0.26f), glowMat);
        AddAmbientSpin(gem, new Vector3(0f, 45f, 0f), 0.08f);
    }

    private static void PlaceFlankingGateObelisk(Transform parent, Vector3 basePos, float height, Material crystalMat, CavernMats mats, CavernMeshes meshes)
    {
        GameObject ob = new GameObject("GateObelisk_OffLane");
        ob.transform.SetParent(parent);
        ob.transform.position = basePos;

        CreateCustomMeshChild(ob.transform, "Stone", meshes.runeObelisk,
            Vector3.zero, new Vector3(0.75f, height, 0.75f), mats.runeStone);
        GameObject tip = CreateCustomMeshChild(ob.transform, "TipCrystal", meshes.crystalShard,
            new Vector3(0f, height + 0.55f, 0f), new Vector3(0.50f, 0.78f, 0.50f), crystalMat);
        AddAmbientSpin(tip, new Vector3(0f, 52f, 0f), 0.12f);
    }

    private static void PlaceCanyonWallPillar(Transform parent, Vector3 basePos, float radius, float height, CavernMats mats, CavernMeshes meshes)
    {
        // Rotate 180 on X so rockSpire's wide base rests firmly in the ground/lake and tapers UP into a jagged mountain crag!
        GameObject col = CreateCustomMeshChild(parent, "CanyonCliffPillar", meshes.rockSpire,
            basePos, new Vector3(radius, height, radius), mats.graniteDark);
        col.transform.localRotation = Quaternion.Euler(180f, basePos.z * 7f, 0f);
    }

    private static void PlaceCanyonCrystalOutcrop(Transform parent, Vector3 lakePos, float radius, float height, Material crystalMat, CavernMats mats, CavernMeshes meshes)
    {
        PlaceCanyonWallPillar(parent, lakePos - Vector3.up * 0.4f, radius, height, mats, meshes);
        PlaceCrystalCluster(parent, lakePos + Vector3.up * (height * 0.68f), 2.1f, crystalMat, meshes);
    }

    private static void PlaceHangingStalactite(Transform parent, Vector3 topPos, float scale, Material mat, CavernMeshes meshes)
    {
        GameObject st = CreateCustomMeshChild(parent, "HangingStalactite", meshes.crystalShard,
            topPos, new Vector3(scale * 0.6f, scale * 1.4f, scale * 0.6f), mat);
        st.transform.localRotation = Quaternion.Euler(180f, topPos.z * 5f, 0f);
    }

    // -------------------------------------------------------------------------
    // COLLECTIBLES, ENEMIES & HAZARDS
    // -------------------------------------------------------------------------
    private static void CreatePysankaCompass(Transform parent, Vector3 pos, CavernMats mats, CavernMeshes meshes, float phase)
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

        CreateCustomMeshChild(visual.transform, "EggBody", meshes.pysankaEgg,
            Vector3.zero, new Vector3(0.46f, 0.56f, 0.46f), mats.pysankaClay);
        CreateCustomMeshChild(visual.transform, "EggBand", meshes.torusRing,
            Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), mats.pysankaGold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        GameObject ring = CreateCustomMeshChild(visual.transform, "CompassRing", meshes.torusRing,
            Vector3.zero, new Vector3(0.68f, 0.68f, 0.68f), mats.crystalAmber);
        ring.transform.localRotation = Quaternion.Euler(28f, 0f, 18f);

        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            GameObject pt = CreateCustomMeshChild(ring.transform, $"SunPoint_{i}", meshes.crystalShard,
                new Vector3(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.52f, 0f),
                new Vector3(0.14f, 0.22f, 0.14f), mats.pysankaGold);
            pt.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
        }
    }

    private static void CreateBonusPysankaGem(Transform parent, Vector3 pos, Material gemMat, CavernMeshes meshes, float phase)
    {
        collectibleCount++;
        GameObject obj = new GameObject($"BonusPysankaGem_{collectibleCount:00}");
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.tag = "Coin";

        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.62f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(obj.transform, false);
        AddAmbientBobAndSway(visual, 0.20f, 2.5f, Vector3.zero, 1f, phase);
        AddAmbientSpin(visual, new Vector3(0f, 92f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "GemBody", meshes.crystalShard,
            Vector3.zero, new Vector3(0.46f, 0.72f, 0.46f), gemMat);
        GameObject halo = CreateCustomMeshChild(visual.transform, "GemHalo", meshes.torusRing,
            Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), gemMat);
        halo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }

    private static void CreatePatrollingEnemy(Transform parent, string name, bool cavernVariant, Vector3[] waypoints, float speed, CavernMats mats)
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

        Material bodyMat = cavernVariant ? mats.enemyCavern : mats.enemyMoss;
        CreateMeshChild(enemy.transform, "BodyCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.36f, 0f), new Vector3(1.16f, 0.68f, 1.16f), bodyMat);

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

        // Forgiving stompable "Enemy Head" cap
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
            new Vector3(0f, 0.82f, 0f), new Vector3(0.42f, 0.16f, 0.42f), mats.pysankaGold);
    }

    private static void CreateRotatingCrystalGantry(Transform parent, string name, Vector3 platformCenter, float radius, float speedY, CavernMats mats, CavernMeshes meshes)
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

        CreateMeshChild(hub.transform, "HubPost", PrimitiveType.Cylinder,
            new Vector3(0f, 0.15f, 0f), new Vector3(0.56f, 0.52f, 0.56f), mats.graniteDark);
        CreateCustomMeshChild(hub.transform, "HubCrystal", meshes.crystalShard,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.36f, 0.52f, 0.36f), mats.hazardCore);

        GameObject beam = new GameObject("CrystalHazardBeam");
        beam.transform.SetParent(hub.transform, false);
        beam.tag = "Traps";
        BoxCollider col = beam.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(radius * 2f, 0.28f, 0.34f);

        CreateMeshChild(beam.transform, "BeamBar", PrimitiveType.Cube,
            Vector3.zero, new Vector3(radius * 2f, 0.22f, 0.24f), mats.hazardCrimson);
        CreateMeshChild(beam.transform, "BeamCore", PrimitiveType.Cube,
            Vector3.zero, new Vector3(radius * 2f - 0.1f, 0.10f, 0.32f), mats.hazardCore);

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject tip = CreateCustomMeshChild(beam.transform, $"EndCrystal_{side}", meshes.crystalShard,
                new Vector3(side * radius, 0f, 0f), new Vector3(0.28f, 0.48f, 0.28f), mats.hazardCrimson);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * side);
        }
    }

    // -------------------------------------------------------------------------
    // ATMOSPHERE, DISTANT VISTA, HUD, CAMERA, PLAYER
    // -------------------------------------------------------------------------
    private static void SetupAtmosphereAndLighting(CavernMats mats)
    {
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.26f, 0.30f, 0.58f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.24f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.08f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.08f, 0.08f, 0.24f);
        RenderSettings.fogDensity = 0.0068f;

        GameObject lightObj = new GameObject("Directional Light");
        Light moon = lightObj.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.86f, 0.90f, 1.0f);
        moon.intensity = 1.12f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.65f;
        lightObj.transform.rotation = Quaternion.Euler(36f, -24f, 0f);
        RenderSettings.sun = moon;

        // Warm amber fill directional light (no shadows) so toon silhouettes pop cleanly at twilight!
        GameObject fillObj = new GameObject("TwilightAmberFill");
        Light fill = fillObj.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1.00f, 0.72f, 0.38f);
        fill.intensity = 0.38f;
        fill.shadows = LightShadows.None;
        fillObj.transform.rotation = Quaternion.Euler(22f, 145f, 0f);
    }

    private static void BuildDistantCarpathianVista(Transform parent, CavernMats mats, CavernMeshes meshes)
    {
        Transform vista = NewGroup("DistantCarpathianPeaks", parent);

        Vector3[] peakPositions =
        {
            new Vector3(-62f, -14f, 44f),
            new Vector3(64f, -12f, 58f),
            new Vector3(-76f, -10f, 118f),
            new Vector3(78f, -10f, 134f),
            new Vector3(-56f, -8f, 202f),
            new Vector3(58f, -6f, 208f),
            new Vector3(-22f, -12f, 260f)
        };
        float[] peakScales = { 26f, 30f, 36f, 34f, 38f, 40f, 42f };

        for (int i = 0; i < peakPositions.Length; i++)
        {
            float s = peakScales[i];
            GameObject peak = CreateCustomMeshChild(vista, $"Peak_{i}", meshes.crystalShard,
                peakPositions[i], new Vector3(s * 0.85f, s * 1.1f, s * 0.80f), mats.distantPeak);
            peak.transform.localRotation = Quaternion.Euler(0f, i * 33f, 0f);

            GameObject cap = CreateCustomMeshChild(vista, $"PeakRim_{i}", meshes.crystalShard,
                peakPositions[i] + Vector3.up * (s * 0.52f), new Vector3(s * 0.38f, s * 0.52f, s * 0.36f), mats.distantPeakRim);
            cap.transform.localRotation = Quaternion.Euler(0f, i * 33f, 0f);
        }
    }

    private static void CreateBioluminescentSpores(Transform parent, CavernMats mats)
    {
        GameObject psObj = new GameObject("BioluminescentSpores");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(2f, 4.5f, 88f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 8.0f;
        main.startSpeed = 0.45f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.24f, 0.96f, 0.94f, 0.85f),
            new Color(1.00f, 0.78f, 0.28f, 0.85f));
        main.maxParticles = 140;

        var emission = ps.emission;
        emission.rateOverTime = 18f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(42f, 18f, 190f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mats.crystalCyan;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Level04HudController BuildHud(Font pixelFont, out Text coinsText)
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
            new Vector2(22f, -20f), new Vector2(220f, 48f));
        coinsText = CreateUiText(coinsPill.transform, "Coins Text", "Coins: 0", pixelFont, 18,
            new Color(1.0f, 0.86f, 0.34f, 1f), TextAnchor.MiddleLeft);
        RectTransform coinsRt = coinsText.rectTransform;
        coinsRt.anchorMin = Vector2.zero;
        coinsRt.anchorMax = Vector2.one;
        coinsRt.offsetMin = new Vector2(16f, 0f);
        coinsRt.offsetMax = new Vector2(-12f, 0f);

        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(490f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 · Bioluminescent Pine Ridge", pixelFont, 13,
            new Color(0.36f, 0.96f, 0.96f, 1f), TextAnchor.MiddleCenter);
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
        prt.sizeDelta = new Vector2(960f, 96f);

        Text shadow = CreateUiText(popupRoot.transform, "PopupShadow", "", pixelFont, 32,
            new Color(0.03f, 0.03f, 0.12f, 0f), TextAnchor.MiddleCenter);
        RectTransform srt = shadow.rectTransform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.anchoredPosition = new Vector2(4f, -4f);

        Text main = CreateUiText(popupRoot.transform, "PopupText", "", pixelFont, 32,
            new Color(1f, 0.80f, 0.28f, 0f), TextAnchor.MiddleCenter);
        RectTransform mrt = main.rectTransform;
        mrt.anchorMin = Vector2.zero;
        mrt.anchorMax = Vector2.one;
        mrt.anchoredPosition = Vector2.zero;

        Level04HudController hud = canvasObj.AddComponent<Level04HudController>();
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
        pill.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.18f, 0.72f);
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
        cam.backgroundColor = new Color(0.06f, 0.08f, 0.22f, 1f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 900f;
        cam.depth = 0f;

        camObj.AddComponent<AudioListener>();

        DimCameraFollow follow = camObj.AddComponent<DimCameraFollow>();
        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("followOffset").vector3Value = new Vector3(0f, 6.4f, -8.8f);
        so.FindProperty("lookAheadDistance").floatValue = 3.2f;
        so.FindProperty("lookAtHeight").floatValue = 1.2f;
        so.FindProperty("positionSmoothTime").floatValue = 0.16f;
        so.FindProperty("rotationSmoothSpeed").floatValue = 8f;
        so.FindProperty("maxLeadSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();

        Vector3 startAnchor = player.transform.position;
        camObj.transform.position = startAnchor + new Vector3(0f, 6.4f, -8.8f);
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

        // Disable prefab's bundled child camera & AudioListener so DimCameraFollow is the sole active camera
        Camera[] childCams = player.GetComponentsInChildren<Camera>(true);
        foreach (Camera c in childCams)
        {
            c.gameObject.SetActive(false);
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

        Level04CheckpointRespawner respawner = player.AddComponent<Level04CheckpointRespawner>();
        SerializedObject rso = new SerializedObject(respawner);
        rso.FindProperty("fallCatchY").floatValue = -3.4f;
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

        Level04TriggerEvent evt = obj.AddComponent<Level04TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = zoneTitle;
        so.FindProperty("popupMessage").stringValue = popup;
        so.FindProperty("popupColor").colorValue = color;
        so.FindProperty("popupDuration").floatValue = 2.5f;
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
            "Assets/Scenes/Level04.unity",
            "Assets/Scenes/Level05.unity",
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
                Debug.LogWarning($"[Level04CarpathianBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level04CarpathianBuilder] Updated EditorBuildSettings: Level04 at index 4, Level05 at index 5, EndScreen at index 6.");
    }

    private static void CaptureVerificationScreenshots(GameObject player)
    {
        Directory.CreateDirectory(ScreenshotDir);

        GameObject camObj = new GameObject("_TempVerifyCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 650f;

        RenderShot(cam, "01_zone1_spawn_sightline.png",
            player.transform.position + new Vector3(0f, 6.4f, -8.8f),
            new Vector3(0f, 1.5f, 12.0f));

        RenderShot(cam, "02_zone2_updraft_canyon.png",
            new Vector3(13.5f, 11.2f, 26.5f),
            new Vector3(1.0f, 5.4f, 44.0f));

        RenderShot(cam, "03_zone3_cavern_checkpoint.png",
            new Vector3(0.0f, 12.8f, 55.2f),
            new Vector3(0.0f, 6.8f, 71.0f));

        RenderShot(cam, "04_zone4_biolum_lake_and_branch.png",
            new Vector3(-4.5f, 12.2f, 94.0f),
            new Vector3(4.5f, 1.4f, 118.0f));

        RenderShot(cam, "04b_secret_forest_snail_closeup.png",
            new Vector3(10.0f, 6.0f, 117.4f),
            new Vector3(13.1f, 4.4f, 121.0f));

        RenderShot(cam, "05_zone5_starlight_summit_finish.png",
            new Vector3(0.0f, 13.8f, 158.0f),
            new Vector3(0.0f, 10.2f, 173.4f));

        RenderShot(cam, "06_overview_panoramic.png",
            new Vector3(-76f, 48f, 68f),
            new Vector3(3.0f, 5.0f, 90.0f));

        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level04CarpathianBuilder] Captured 7 verification screenshots to {ScreenshotDir}");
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
    // JUMP REACHABILITY VALIDATION (Max gap <= 3.6m)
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

    private static void ValidateGeyserJump(List<string> log, string label, PlatformRecord a, PlatformRecord b, float geyserHeight)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(a.center.x - b.center.x) - (a.halfW + b.halfW));
        float dz = Mathf.Max(0f, Mathf.Abs(a.center.z - b.center.z) - (a.halfD + b.halfD));
        float edgeGap = Mathf.Sqrt(dx * dx + dz * dz);
        float dy = b.topY - a.topY;

        bool ok = edgeGap <= MaxAllowedGap && dy <= geyserHeight - 0.4f;
        if (!ok) validationErrors++;
        log.Add($"{(ok ? "OK" : "FAIL")} [GEYSER] {label}: gap={edgeGap:F2}m (<=3.60m), dy={dy:+0.00;-0.00;0.00}m, geyserH={geyserHeight:F2}m");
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
        var arr = new GameObject[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            GameObject wp = new GameObject($"WP_{i}");
            wp.transform.SetParent(parent);
            wp.transform.position = points[i];
            arr[i] = wp;
        }
        return arr;
    }

    private static void AssignWaypointsAndSpeed(WaypointFollower wf, GameObject[] wpObjs, float speed)
    {
        SerializedObject so = new SerializedObject(wf);
        SerializedProperty wpProp = so.FindProperty("waypoints");
        wpProp.arraySize = wpObjs.Length;
        for (int i = 0; i < wpObjs.Length; i++)
        {
            wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wpObjs[i];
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
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    private static GameObject CreateCustomMeshChild(Transform parent, string name, Mesh mesh, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return obj;
    }

    private static void AddAmbientSpin(GameObject obj, Vector3 spinDegPerSec, float bobAmp)
    {
        AddAmbientBobAndSway(obj, bobAmp, 2.2f, Vector3.zero, 1f, 0f);
        Level03AmbientMotion m = obj.GetComponent<Level03AmbientMotion>();
        if (m == null) m = obj.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(m);
        so.FindProperty("spinDegreesPerSecond").vector3Value = spinDegPerSec;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddAmbientBobAndSway(GameObject obj, float bobAmp, float bobFreq, Vector3 swayAmp, float swayFreq, float phase)
    {
        Level03AmbientMotion m = obj.GetComponent<Level03AmbientMotion>();
        if (m == null) m = obj.AddComponent<Level03AmbientMotion>();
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
    // MATERIALS (DimToon, DimToonSoft, CarpathianTwilightSky, BioluminescentLake)
    // -------------------------------------------------------------------------
    private static CavernMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/CarpathianTwilightSky");
        Shader lake = Shader.Find("PlayTime3D/BioluminescentLake");
        Shader wind = Shader.Find("PlayTime3D/UpdraftWindRing");

        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/CarpathianTwilightSky");
        if (lake == null) throw new InvalidOperationException("Missing shader PlayTime3D/BioluminescentLake");
        if (wind == null) throw new InvalidOperationException("Missing shader PlayTime3D/UpdraftWindRing");

        CavernMats m = new CavernMats();

        m.skybox = SaveMat("CarpathianTwilightSky", sky, mat =>
        {
            mat.SetColor("_ZenithColor", new Color(0.04f, 0.06f, 0.20f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.14f, 0.10f, 0.36f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.28f, 0.16f, 0.44f, 1f));
            mat.SetColor("_HorizonGlowColor", new Color(0.50f, 0.25f, 0.38f, 1f));
            mat.SetColor("_NadirColor", new Color(0.02f, 0.03f, 0.11f, 1f));
            mat.SetColor("_MoonColor", new Color(1.00f, 0.94f, 0.72f, 1f));
            mat.SetColor("_MoonGlowColor", new Color(0.42f, 0.58f, 0.98f, 1f));
            mat.SetVector("_MoonDirection", new Vector4(0.22f, 0.34f, 0.91f, 0f));
            mat.SetFloat("_StarDensity", 0.960f);
            mat.SetFloat("_NebulaIntensity", 0.38f);
        });

        m.lakeWater = SaveMat("BioluminescentLake", lake, mat =>
        {
            mat.SetColor("_DeepColor", new Color(0.02f, 0.05f, 0.16f, 1f));
            mat.SetColor("_ShallowColor", new Color(0.04f, 0.24f, 0.36f, 1f));
            mat.SetColor("_GlowCyan", new Color(0.12f, 0.90f, 0.96f, 1f));
            mat.SetColor("_GlowAmber", new Color(1.00f, 0.68f, 0.22f, 1f));
            mat.SetFloat("_RippleScale", 0.18f);
            mat.SetFloat("_RippleSpeed", 0.36f);
            mat.SetFloat("_GlowStrength", 0.72f);
        });

        m.windRing = SaveMat("UpdraftWindRing_Cyan", wind, mat =>
        {
            mat.SetColor("_Color", new Color(0.32f, 0.96f, 1.00f, 0.62f));
            mat.SetColor("_EdgeColor", new Color(1.00f, 0.88f, 0.44f, 0.38f));
            mat.SetFloat("_Speed", 2.8f);
        });

        m.windRingAmber = SaveMat("UpdraftWindRing_Amber", wind, mat =>
        {
            mat.SetColor("_Color", new Color(1.00f, 0.76f, 0.26f, 0.62f));
            mat.SetColor("_EdgeColor", new Color(0.32f, 0.96f, 1.00f, 0.40f));
            mat.SetFloat("_Speed", 3.1f);
        });

        m.graniteTop = MakeToonMat("GraniteTop", toon, new Color(0.28f, 0.32f, 0.44f), new Color(0.12f, 0.14f, 0.26f), 0.020f);
        m.graniteDark = MakeToonMat("GraniteDark", toon, new Color(0.19f, 0.22f, 0.34f), new Color(0.08f, 0.10f, 0.20f), 0.022f);
        m.slateEdge = MakeToonMat("SlateEdge", toon, new Color(0.34f, 0.38f, 0.50f), new Color(0.15f, 0.18f, 0.30f), 0.020f);
        m.amberMoss = MakeToonMat("AmberMoss", toon, new Color(0.76f, 0.56f, 0.18f), new Color(0.42f, 0.30f, 0.12f), 0.0f, 0.12f);
        m.cyanMoss = MakeToonMat("CyanMoss", toon, new Color(0.12f, 0.64f, 0.60f), new Color(0.06f, 0.34f, 0.36f), 0.0f, 0.14f);

        m.pineBark = MakeToonMat("PineBark", toon, new Color(0.36f, 0.22f, 0.16f), new Color(0.16f, 0.09f, 0.10f), 0.020f);
        m.pineNeedleDark = MakeToonMat("PineNeedleDark", toon, new Color(0.08f, 0.32f, 0.30f), new Color(0.04f, 0.14f, 0.19f), 0.018f);
        m.pineNeedleTeal = MakeToonMat("PineNeedleTeal", toon, new Color(0.12f, 0.46f, 0.40f), new Color(0.06f, 0.22f, 0.26f), 0.018f);
        m.pineNeedleTip = MakeToonMat("PineNeedleTip", toon, new Color(0.22f, 0.66f, 0.52f), new Color(0.10f, 0.34f, 0.32f), 0.016f);

        m.mushroomStem = MakeToonMat("MushroomStem", toon, new Color(0.86f, 0.82f, 0.72f), new Color(0.46f, 0.42f, 0.48f), 0.014f);
        m.mushroomCapAmber = MakeSoftGlowMat("MushroomCapAmber", toonSoft, new Color(0.94f, 0.56f, 0.14f), 0.22f);
        m.mushroomCapCyan = MakeSoftGlowMat("MushroomCapCyan", toonSoft, new Color(0.14f, 0.80f, 0.82f), 0.22f);

        m.crystalCyan = MakeToonMat("CrystalCyan", toon, new Color(0.20f, 0.90f, 0.98f), new Color(0.08f, 0.42f, 0.62f), 0.016f, 0.48f);
        m.crystalAmber = MakeToonMat("CrystalAmber", toon, new Color(1.00f, 0.72f, 0.20f), new Color(0.62f, 0.34f, 0.08f), 0.016f, 0.46f);
        m.crystalMagenta = MakeToonMat("CrystalMagenta", toon, new Color(0.92f, 0.32f, 0.92f), new Color(0.44f, 0.12f, 0.52f), 0.016f, 0.46f);
        m.crystalEmerald = MakeToonMat("CrystalEmerald", toon, new Color(0.22f, 0.94f, 0.62f), new Color(0.08f, 0.46f, 0.34f), 0.016f, 0.44f);
        m.crystalViolet = MakeToonMat("CrystalViolet", toon, new Color(0.58f, 0.36f, 0.98f), new Color(0.26f, 0.14f, 0.56f), 0.016f, 0.44f);
        m.checkpointDormant = MakeToonMat("CheckpointDormant", toon, new Color(0.32f, 0.56f, 0.68f), new Color(0.14f, 0.24f, 0.36f), 0.016f);

        m.pysankaClay = MakeToonMat("PysankaClay", toon, new Color(0.84f, 0.38f, 0.22f), new Color(0.44f, 0.16f, 0.16f), 0.018f);
        m.pysankaGold = MakeToonMat("PysankaGold", toon, new Color(1.00f, 0.82f, 0.20f), new Color(0.68f, 0.44f, 0.08f), 0.016f, 0.46f);
        m.runeStone = MakeToonMat("RuneStone", toon, new Color(0.42f, 0.44f, 0.58f), new Color(0.18f, 0.20f, 0.34f), 0.020f);
        m.starGold = MakeSoftGlowMat("StarGold", toonSoft, new Color(1.00f, 0.84f, 0.24f), 0.36f);
        m.portalGlow = MakeSoftGlowMat("PortalGlow", toonSoft, new Color(0.20f, 0.90f, 0.98f), 0.42f);

        m.hazardCrimson = MakeToonMat("HazardCrimson", toon, new Color(0.96f, 0.18f, 0.28f), new Color(0.48f, 0.06f, 0.18f), 0.020f, 0.38f);
        m.hazardCore = MakeSoftGlowMat("HazardCore", toonSoft, new Color(1.00f, 0.66f, 0.20f), 0.68f);
        m.enemyCavern = MakeToonMat("EnemyCavern", toon, new Color(0.56f, 0.20f, 0.76f), new Color(0.26f, 0.08f, 0.40f), 0.022f);
        m.enemyMoss = MakeToonMat("EnemyMoss", toon, new Color(0.20f, 0.56f, 0.42f), new Color(0.08f, 0.26f, 0.24f), 0.022f);
        m.enemyHeadCap = MakeToonMat("EnemyHeadCap", toon, new Color(1.00f, 0.74f, 0.24f), new Color(0.64f, 0.40f, 0.08f), 0.018f);
        m.eyeDark = MakeToonMat("EyeDark", toon, new Color(0.05f, 0.06f, 0.14f), new Color(0.02f, 0.03f, 0.08f), 0.0f);
        m.eyeGlow = MakeSoftGlowMat("EyeGlow", toonSoft, new Color(1.00f, 0.96f, 0.82f), 0.62f);

        m.snailShell = MakeToonMat("ForestSnailShell", toon, new Color(0.96f, 0.60f, 0.18f), new Color(0.52f, 0.26f, 0.08f), 0.018f, 0.36f);
        m.snailBody = MakeToonMat("ForestSnailBody", toon, new Color(0.54f, 0.88f, 0.62f), new Color(0.24f, 0.48f, 0.34f), 0.016f);
        m.snailAccent = MakeSoftGlowMat("ForestSnailAccent", toonSoft, new Color(0.32f, 0.98f, 0.82f), 0.45f);

        m.distantPeak = MakeToonMat("DistantCarpathianPeak", toon, new Color(0.12f, 0.15f, 0.32f), new Color(0.06f, 0.08f, 0.20f), 0.0f);
        m.distantPeakRim = MakeToonMat("DistantPeakRim", toon, new Color(0.28f, 0.34f, 0.62f), new Color(0.14f, 0.18f, 0.38f), 0.0f);

        return m;
    }

    private static Material MakeToonMat(string name, Shader shader, Color baseCol, Color shadowCol, float outlineWidth, float spec = 0.20f)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetColor("_RimColor", new Color(0.56f, 0.86f, 1.0f, 0.78f));
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimStrength", 0.42f);
            mat.SetFloat("_RampThreshold", 0.05f);
            mat.SetFloat("_RampSmoothness", 0.07f);
            mat.SetFloat("_SpecularStrength", spec);
            mat.SetFloat("_SpecularSize", 0.09f);
            mat.SetColor("_OutlineColor", new Color(0.06f, 0.07f, 0.18f, 1f));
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

    // -------------------------------------------------------------------------
    // PROCEDURAL MESHES (Assets/Models/Level04/*.asset)
    // -------------------------------------------------------------------------
    private static CavernMeshes CreateOrLoadMeshes()
    {
        CavernMeshes cm = new CavernMeshes();
        cm.rockSpire = SaveMesh("CavernRockSpire", BuildRockSpireMesh());
        cm.pineTier = SaveMesh("PineTier", BuildPineTierMesh());
        cm.crystalShard = SaveMesh("CrystalClusterShard", BuildCrystalShardMesh());
        cm.stalactiteSlab = SaveMesh("StalactiteSlab", BuildStalactiteSlabMesh());
        cm.geyserRing = SaveMesh("GeyserRing", BuildTorusMesh(0.95f, 0.18f, 20, 10));
        cm.mushroomCap = SaveMesh("GlowingMushroomCap", BuildMushroomCapMesh());
        cm.pysankaEgg = SaveMesh("PysankaEgg", BuildEggMesh());
        cm.torusRing = SaveMesh("TorusRing", BuildTorusMesh(0.92f, 0.09f, 24, 10));
        cm.forestSnailShell = SaveMesh("ForestSnailShell", BuildSnailShellMesh());
        cm.runeObelisk = SaveMesh("RuneObelisk", BuildRuneObeliskMesh());
        return cm;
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

    private static Mesh BuildRockSpireMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int segs = 9;
        float[] radii = { 1.0f, 0.84f, 0.56f, 0.24f };
        float[] ys = { 0f, -0.28f, -0.62f, -0.92f };
        Vector3 tip = new Vector3(0f, -1.0f, 0f);

        Vector3[][] rings = new Vector3[radii.Length][];
        for (int r = 0; r < radii.Length; r++)
        {
            rings[r] = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float jag = 0.84f + 0.28f * Mathf.Abs(Mathf.Sin(a * 2.5f + r * 1.4f));
                rings[r][i] = new Vector3(Mathf.Cos(a) * radii[r] * jag, ys[r], Mathf.Sin(a) * radii[r] * jag);
            }
        }

        for (int r = 0; r < radii.Length - 1; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                int n = (i + 1) % segs;
                AddFlatTri(verts, tris, rings[r][i], rings[r + 1][i], rings[r + 1][n]);
                AddFlatTri(verts, tris, rings[r][i], rings[r + 1][n], rings[r][n]);
            }
        }
        int last = radii.Length - 1;
        for (int i = 0; i < segs; i++)
        {
            int n = (i + 1) % segs;
            AddFlatTri(verts, tris, rings[last][i], tip, rings[last][n]);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildPineTierMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int segs = 12;
        Vector3 apex = new Vector3(0f, 1.0f, 0f);
        Vector3 center = new Vector3(0f, 0.0f, 0f);
        Vector3[] rim = new Vector3[segs];
        for (int i = 0; i < segs; i++)
        {
            float a = i * Mathf.PI * 2f / segs;
            float scallop = (i % 2 == 0) ? 1.06f : 0.78f;
            float droop = (i % 2 == 0) ? -0.06f : 0.08f;
            rim[i] = new Vector3(Mathf.Cos(a) * scallop, droop, Mathf.Sin(a) * scallop);
        }
        for (int i = 0; i < segs; i++)
        {
            int n = (i + 1) % segs;
            AddFlatTri(verts, tris, apex, rim[n], rim[i]);
            AddFlatTri(verts, tris, center, rim[i], rim[n]);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildCrystalShardMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 6;
        Vector3 top = new Vector3(0f, 1.0f, 0f);
        Vector3 bot = new Vector3(0f, -1.0f, 0f);
        Vector3[] upper = new Vector3[sides];
        Vector3[] lower = new Vector3[sides];

        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float rx = Mathf.Cos(a);
            float rz = Mathf.Sin(a);
            upper[i] = new Vector3(rx * 0.78f, 0.36f, rz * 0.78f);
            lower[i] = new Vector3(rx * 0.92f, -0.45f, rz * 0.92f);
        }

        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, top, upper[n], upper[i]);
            AddFlatTri(verts, tris, upper[i], upper[n], lower[n]);
            AddFlatTri(verts, tris, upper[i], lower[n], lower[i]);
            AddFlatTri(verts, tris, bot, lower[i], lower[n]);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildStalactiteSlabMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 6;
        Vector3 topCenter = new Vector3(0f, 0f, 0f);
        Vector3[] top = new Vector3[sides];
        Vector3[] mid = new Vector3[sides];
        Vector3 tip = new Vector3(0f, -1.85f, 0f);

        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides + Mathf.PI / 6f;
            float c = Mathf.Cos(a);
            float s = Mathf.Sin(a);
            top[i] = new Vector3(c * 1.0f, 0f, s * 1.0f);
            mid[i] = new Vector3(c * 0.86f, -0.42f, s * 0.86f);
        }

        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, topCenter, top[n], top[i]);
            AddFlatTri(verts, tris, top[i], top[n], mid[n]);
            AddFlatTri(verts, tris, top[i], mid[n], mid[i]);
            AddFlatTri(verts, tris, mid[i], mid[n], tip);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildMushroomCapMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int segs = 12;
        int rings = 5;
        Vector3 apex = new Vector3(0f, 0.72f, 0f);
        Vector3 botCenter = new Vector3(0f, 0.0f, 0f);

        Vector3[][] grid = new Vector3[rings][];
        for (int r = 0; r < rings; r++)
        {
            float t = (r + 1) / (float)rings;
            float rad = Mathf.Sin(t * Mathf.PI * 0.52f) * 1.0f;
            float y = Mathf.Cos(t * Mathf.PI * 0.52f) * 0.72f;
            grid[r] = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                grid[r][i] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
            }
        }

        for (int i = 0; i < segs; i++)
        {
            int n = (i + 1) % segs;
            AddFlatTri(verts, tris, apex, grid[0][n], grid[0][i]);
        }
        for (int r = 0; r < rings - 1; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                int n = (i + 1) % segs;
                AddFlatTri(verts, tris, grid[r][i], grid[r][n], grid[r + 1][n]);
                AddFlatTri(verts, tris, grid[r][i], grid[r + 1][n], grid[r + 1][i]);
            }
        }
        int last = rings - 1;
        for (int i = 0; i < segs; i++)
        {
            int n = (i + 1) % segs;
            AddFlatTri(verts, tris, botCenter, grid[last][i], grid[last][n]);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildEggMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rings = 10;
        int segs = 14;
        Vector3[][] grid = new Vector3[rings + 1][];
        for (int r = 0; r <= rings; r++)
        {
            float v = r / (float)rings;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi);
            float rad = Mathf.Sin(phi) * (0.82f + 0.18f * (1f - v));
            grid[r] = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                grid[r][i] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
            }
        }
        for (int r = 0; r < rings; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                int n = (i + 1) % segs;
                AddFlatTri(verts, tris, grid[r][i], grid[r][n], grid[r + 1][n]);
                AddFlatTri(verts, tris, grid[r][i], grid[r + 1][n], grid[r + 1][i]);
            }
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
        var uvs = new List<Vector2>();

        for (int i = 0; i <= majSegs; i++)
        {
            float u = i / (float)majSegs;
            float theta = u * Mathf.PI * 2f;
            float ct = Mathf.Cos(theta);
            float st = Mathf.Sin(theta);
            for (int j = 0; j <= minSegs; j++)
            {
                float v = j / (float)minSegs;
                float phi = v * Mathf.PI * 2f;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                float r = majorR + minorR * cp;
                verts.Add(new Vector3(r * ct, r * st, minorR * sp));
                uvs.Add(new Vector2(u, v));
            }
        }

        int stride = minSegs + 1;
        for (int i = 0; i < majSegs; i++)
        {
            for (int j = 0; j < minSegs; j++)
            {
                int a = i * stride + j;
                int b = (i + 1) * stride + j;
                int c = (i + 1) * stride + (j + 1);
                int d = i * stride + (j + 1);
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildSnailShellMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int steps = 28;
        int ringSegs = 10;
        Vector3[][] rings = new Vector3[steps][];

        for (int s = 0; s < steps; s++)
        {
            float t = s / (float)(steps - 1);
            float theta = t * Mathf.PI * 4.2f;
            float coilR = Mathf.Lerp(0.06f, 0.42f, t);
            float tubeR = Mathf.Lerp(0.05f, 0.24f, t);
            Vector3 center = new Vector3(Mathf.Cos(theta) * coilR, Mathf.Sin(theta) * coilR, Mathf.Lerp(0.18f, 0.0f, t));
            Vector3 radial = new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0f);
            Vector3 side = Vector3.forward;

            rings[s] = new Vector3[ringSegs];
            for (int j = 0; j < ringSegs; j++)
            {
                float phi = j * Mathf.PI * 2f / ringSegs;
                rings[s][j] = center + radial * (Mathf.Cos(phi) * tubeR) + side * (Mathf.Sin(phi) * tubeR * 1.15f);
            }
        }

        for (int s = 0; s < steps - 1; s++)
        {
            for (int j = 0; j < ringSegs; j++)
            {
                int n = (j + 1) % ringSegs;
                AddFlatTri(verts, tris, rings[s][j], rings[s + 1][j], rings[s + 1][n]);
                AddFlatTri(verts, tris, rings[s][j], rings[s + 1][n], rings[s][n]);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildRuneObeliskMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 4;
        Vector3 topTip = new Vector3(0f, 1.0f, 0f);
        Vector3[] upper = new Vector3[sides];
        Vector3[] lower = new Vector3[sides];

        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
            float c = Mathf.Cos(a);
            float s = Mathf.Sin(a);
            upper[i] = new Vector3(c * 0.42f, 0.85f, s * 0.42f);
            lower[i] = new Vector3(c * 0.68f, 0f, s * 0.68f);
        }

        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, topTip, upper[n], upper[i]);
            AddFlatTri(verts, tris, upper[i], upper[n], lower[n]);
            AddFlatTri(verts, tris, upper[i], lower[n], lower[i]);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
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
