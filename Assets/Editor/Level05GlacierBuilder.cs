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
/// Builds Assets/Scenes/Level05.unity ("Dnipro Glacier Ice Spire") for Dim Time.
/// Unique moonlit glacier architecture:
/// - Zone 1: Moonlit Ice Shelf (dual-lane speed-ice vs snow-bank split + momentum glide shelves)
/// - Zone 2: Glazed Spires & Frost Hazards (twin-spire switchback + vertical prism elevators + frost gantries)
/// - Zone 3: Ice Cavern & Checkpoint Shrine (horizontally sliding crystal stalactites + frozen rafts + "DNIPRO GLACIER")
/// - Zone 4: Frozen Lake & Secret Branch (unified lake plane at Y=-1.8f + figure-S floes + waving icy snail sanctuary)
/// - Zone 5: Starlight Ice Summit & Finish Arch (climactic ridge spine beneath giant silver moon + open-sightline finish)
/// </summary>
public static class Level05GlacierBuilder
{
    private const string ScenePath = "Assets/Scenes/Level05.unity";
    private const string ModelsDir = "Assets/Models/Level05";
    private const string MaterialsDir = "Assets/Materials/Level05";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string SlipperyPhysMatPath = "Assets/Physics Material/Slippery.physicMaterial";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";

    // Level 2 already uses Zephyr.wav; Potato.wav gives Level 5 its own unique soundtrack (explicitly allowed by spec).
    private const string MusicTrackPath = "Assets/Music Tracks/Potato.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string ScreenshotDir = "/Users/dmytro/.gemini/antigravity-cli/brain/11941b68-6da5-4af0-9cd1-bc22405af6ac/scratch/level05_views";

    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;
    private const float MaxAllowedGap = 3.60f;
    private const float LakePlaneY = -1.80f;
    private const float DeckOverlayOffsetY = 0.03f;

    private static readonly Vector4 MoonDirVec = new Vector4(0.04f, 0.148f, 0.988f, 0f);

    private static int collectibleCount;
    private static int enemyCount;
    private static int hazardCount;
    private static int movingPlatformCount;
    private static int slipperyShelfCount;
    private static int validationErrors;

    private struct GlacierMats
    {
        public Material skybox;
        public Material frozenLake;

        public Material glacialRock;
        public Material glacialRockDark;
        public Material iceDeck;
        public Material iceDeckDeep;
        public Material iceTrim;
        public Material snowPack;
        public Material snowEdge;

        public Material spireIceBright;
        public Material spireIceDeep;
        public Material crystalSilver;
        public Material crystalIceBlue;
        public Material crystalMagenta;
        public Material crystalCyan;
        public Material crystalGold;
        public Material checkpointDormant;

        public Material pysankaClay;
        public Material pysankaGold;
        public Material runeMarble;
        public Material moonSilver;
        public Material portalGlow;

        public Material hazardIceCrimson;
        public Material hazardCore;
        public Material enemyFrost;
        public Material enemyGlacier;
        public Material enemyHeadCap;
        public Material eyeDark;
        public Material eyeGlow;

        public Material snailShell;
        public Material snailBody;
        public Material distantSpire;
        public Material distantSpireCap;
    }

    private struct GlacierMeshes
    {
        public Mesh hexPrismPillar;
        public Mesh jaggedSpire;
        public Mesh spireSnowCap;
        public Mesh beveledIceFloe;
        public Mesh stalactiteBlade;
        public Mesh crystalShard;
        public Mesh pysankaEgg;
        public Mesh torusRing;
        public Mesh icySnailShell;
        public Mesh moonObelisk;
        public Mesh starParticle;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }

    [MenuItem("Dim Time/Build Level 5 (Dnipro Glacier Ice Spire)")]
    public static void BuildLevel05()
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
            slipperyShelfCount = 0;
            validationErrors = 0;

            EnsureDirectory(ModelsDir);
            EnsureDirectory(MaterialsDir);
            EnsureTagExists("Enemy Body");
            EnsureTagExists("Enemy Head");
            EnsureTagExists("Coin");
            EnsureTagExists("Traps");

            GlacierMeshes meshes = CreateOrLoadMeshes();
            GlacierMats mats = CreateOrLoadMaterials();
            PhysicMaterial slippery = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(SlipperyPhysMatPath);
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            if (slippery == null)
            {
                Debug.LogWarning($"[Level05GlacierBuilder] Slippery physics material not found at {SlipperyPhysMatPath}");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupAtmosphereAndLighting(mats);

            Transform worldRoot = NewGroup("World");
            Transform z1Root = NewGroup("Zone1_MoonlitIceShelf", worldRoot);
            Transform z2Root = NewGroup("Zone2_GlazedSpires", worldRoot);
            Transform z3Root = NewGroup("Zone3_IceCavernCheckpoint", worldRoot);
            Transform z4Root = NewGroup("Zone4_FrozenLake", worldRoot);
            Transform secretRoot = NewGroup("Zone4_SecretIcySnailBranch", worldRoot);
            Transform z5Root = NewGroup("Zone5_StarlightIceSummit", worldRoot);
            Transform vistaRoot = NewGroup("Backdrop_GlacierVista", worldRoot);
            Transform sfxRoot = NewGroup("SFX_Sources");

            AudioSource checkpointAudio = CreateSfxSource(sfxRoot, "SFX_Checkpoint", CheckpointSfxPath, 0.72f);
            AudioSource secretAudio = CreateSfxSource(sfxRoot, "SFX_Secret", SecretSfxPath, 0.78f);
            AudioSource respawnAudio = CreateSfxSource(sfxRoot, "SFX_Respawn", RespawnSfxPath, 0.58f);

            var jumpLog = new List<string>();
            BuildZone1(z1Root, mats, meshes, slippery, jumpLog);
            BuildZone2(z2Root, mats, meshes, slippery, jumpLog);
            BuildZone3(z3Root, mats, meshes, slippery, checkpointAudio, jumpLog);
            BuildZone4(z4Root, secretRoot, mats, meshes, slippery, pixelFont, secretAudio, jumpLog);
            BuildZone5(z5Root, mats, meshes, slippery, jumpLog);
            BuildDistantGlacierVista(vistaRoot, mats, meshes);
            CreateTwinklingStarParticles(vistaRoot, mats);
            CreateFrostDustParticles(vistaRoot, mats);

            // HUD, Music, Player & Camera
            BuildHud(pixelFont, out Text coinsText);
            CreateBackgroundMusic();
            GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.90f, -0.50f), coinsText, respawnAudio);
            BuildMainCamera(player);

            // Automated strict AGENTS.md compliance checks
            AuditSightlines(worldRoot, jumpLog);
            AuditUnifiedLake(worldRoot, jumpLog);
            AuditDeckOverlays(worldRoot, jumpLog);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                throw new IOException($"Failed to save scene to {ScenePath}");
            }

            AssetDatabase.Refresh();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Level05GlacierBuilder] Built {ScenePath} successfully! " +
                      $"Collectibles={collectibleCount}, Enemies={enemyCount}, Hazards={hazardCount}, " +
                      $"MovingPlatforms={movingPlatformCount}, SlipperyShelves={slipperyShelfCount}, " +
                      $"ValidationErrors={validationErrors}");

            foreach (string line in jumpLog)
            {
                if (line.StartsWith("FAIL"))
                {
                    Debug.LogError("[Level05 Verify] " + line);
                }
                else
                {
                    Debug.Log("[Level05 Verify] " + line);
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
            Debug.LogError("[Level05GlacierBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }

    // -------------------------------------------------------------------------
    // ZONE 1: MOONLIT ICE SHELF (Z = 0 to 34, Y = 0.0 -> 1.2)
    // Unique Dual-Lane Glacier Split: left speed-ice lane vs right snow-bank lane
    // -------------------------------------------------------------------------
    private static void BuildZone1(Transform root, GlacierMats mats, GlacierMeshes meshes, PhysicMaterial slippery, List<string> log)
    {
        // Spawn Shelf with firm snow-pack center so Dim starts steady, framed by far off-lane spires
        PlatformRecord start = CreateGlacierShelf(root, "Z1_StartMoonShelf", new Vector3(0f, 0f, 0f), 10.4f, 9.0f, 4.8f, mats, meshes, isSlippery: false, slippery: null);
        PlaceIceSpireProp(root, new Vector3(-6.8f, -1.2f, 2.2f), 2.1f, 8.2f, mats.spireIceBright, meshes);
        PlaceIceSpireProp(root, new Vector3(6.8f, -1.2f, 2.4f), 2.1f, 8.8f, mats.spireIceDeep, meshes);
        PlaceCrystalCluster(root, new Vector3(-4.2f, 0f, 3.4f), 0.95f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(4.2f, 0f, 3.4f), 0.95f, mats.crystalIceBlue, meshes);
        PlaceFrostLantern(root, new Vector3(-3.6f, 0f, 3.8f), mats.crystalSilver, mats, meshes);
        PlaceFrostLantern(root, new Vector3(3.6f, 0f, 3.8f), mats.crystalSilver, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 1.05f, 3.0f), mats, meshes, 0.0f);

        // Glide Shelf A: introduces slippery glacial ice momentum straight ahead
        PlatformRecord glideA = CreateGlacierShelf(root, "Z1_GlideShelf_A", new Vector3(0f, 0f, 8.6f), 6.8f, 5.4f, 4.2f, mats, meshes, isSlippery: true, slippery: slippery);
        PlaceFrostLantern(root, new Vector3(-2.9f, 0f, 8.6f), mats.crystalCyan, mats, meshes);
        PlaceFrostLantern(root, new Vector3(2.9f, 0f, 8.6f), mats.crystalCyan, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 1.05f, 7.6f), mats, meshes, 0.6f);
        CreatePysankaCompass(root, new Vector3(0f, 1.05f, 9.8f), mats, meshes, 1.2f);
        ValidateJump(log, "Z1 Start -> Glide Shelf A", start, glideA);

        // Dual-Lane Split — Left: narrow speed-ice lane (2 bonus compasses!)
        PlatformRecord iceWest = CreateGlacierShelf(root, "Z1_IceLane_West", new Vector3(-4.4f, 0.40f, 16.4f), 3.6f, 6.4f, 4.6f, mats, meshes, isSlippery: true, slippery: slippery);
        PlaceIceSpireProp(root, new Vector3(-9.2f, -1.0f, 16.8f), 2.4f, 10.6f, mats.spireIceBright, meshes);
        CreatePysankaCompass(root, new Vector3(-4.4f, 1.45f, 14.8f), mats, meshes, 1.8f);
        CreatePysankaCompass(root, new Vector3(-4.4f, 1.45f, 18.0f), mats, meshes, 2.4f);
        ValidateJump(log, "Z1 Glide A -> West Ice Lane", glideA, iceWest);

        // Dual-Lane Split — Right: safer wider snow-bank lane (1 compass)
        PlatformRecord snowEast = CreateGlacierShelf(root, "Z1_SnowLane_East", new Vector3(4.4f, 0.35f, 16.4f), 4.4f, 6.2f, 4.6f, mats, meshes, isSlippery: false, slippery: null);
        PlaceIceSpireProp(root, new Vector3(9.4f, -1.0f, 16.8f), 2.5f, 10.0f, mats.spireIceDeep, meshes);
        PlaceCrystalCluster(root, new Vector3(5.8f, 0.35f, 18.2f), 0.90f, mats.crystalSilver, meshes);
        CreatePysankaCompass(root, new Vector3(4.4f, 1.40f, 16.4f), mats, meshes, 2.0f);
        ValidateJump(log, "Z1 Glide A -> East Snow Lane", glideA, snowEast);

        // Merge Stop-Curb Terrace (snow traction brake island!)
        PlatformRecord merge = CreateGlacierShelf(root, "Z1_StopCurb_Merge", new Vector3(0f, 0.80f, 23.6f), 8.2f, 4.8f, 4.8f, mats, meshes, isSlippery: false, slippery: null);
        PlaceFrostLantern(root, new Vector3(-3.4f, 0.80f, 25.2f), mats.crystalSilver, mats, meshes);
        PlaceFrostLantern(root, new Vector3(3.4f, 0.80f, 25.2f), mats.crystalSilver, mats, meshes);
        ValidateJump(log, "Z1 West Ice Lane -> Stop Curb Merge", iceWest, merge);
        ValidateJump(log, "Z1 East Snow Lane -> Stop Curb Merge", snowEast, merge);

        // Final Slippery Momentum Pad with patrolling Frost Sentinel before Zone 2 spires
        PlatformRecord padFinal = CreateGlacierShelf(root, "Z1_MomentumPad_Final", new Vector3(0f, 1.20f, 30.2f), 6.4f, 4.6f, 4.8f, mats, meshes, isSlippery: true, slippery: slippery);
        CreatePatrollingFrostEnemy(
            root, "Z1_FrostSentinel_Entry", false,
            new[] { new Vector3(-2.1f, 1.20f, 30.2f), new Vector3(2.1f, 1.20f, 30.2f) },
            0.18f, mats
        );
        PlaceFlankingMoonObelisk(root, new Vector3(-4.2f, 1.20f, 31.8f), 4.0f, mats.crystalCyan, mats, meshes);
        PlaceFlankingMoonObelisk(root, new Vector3(4.2f, 1.20f, 31.8f), 4.0f, mats.crystalCyan, mats, meshes);
        ValidateJump(log, "Z1 Merge -> Momentum Pad Final", merge, padFinal);
    }

    // -------------------------------------------------------------------------
    // ZONE 2: GLAZED SPIRES & FROST HAZARDS (Z = 34 to 74, Y = 1.6 -> 7.2)
    // Unique twin-spire switchback climb using vertical ice-prism elevators
    // -------------------------------------------------------------------------
    private static void BuildZone2(Transform root, GlacierMats mats, GlacierMeshes meshes, PhysicMaterial slippery, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z1_MomentumPad_Final", center = new Vector3(0f, 1.20f, 30.2f), halfW = 3.2f, halfD = 2.3f, topY = 1.20f };

        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 2.8f, 35.8f), new Vector3(7.2f, 3.6f, 2.8f),
            "Zone 2 · Glazed Spires & Frost Hazards", "GLAZED ICE SPIRES", new Color(0.56f, 0.90f, 1.00f, 1f));

        // Colossal flanking twin cathedral blue-ice spires (strictly far off-lane!)
        PlaceIceSpireProp(root, new Vector3(-12.2f, LakePlaneY - 0.5f, 48.0f), 4.6f, 28.0f, mats.spireIceBright, meshes);
        PlaceIceSpireProp(root, new Vector3(12.6f, LakePlaneY - 0.5f, 52.0f), 4.8f, 30.0f, mats.spireIceDeep, meshes);
        PlaceIceSpireProp(root, new Vector3(-13.8f, LakePlaneY - 0.5f, 64.0f), 4.4f, 25.0f, mats.spireIceDeep, meshes);
        PlaceIceSpireProp(root, new Vector3(13.2f, LakePlaneY - 0.5f, 66.0f), 4.5f, 26.5f, mats.spireIceBright, meshes);

        // Spire Entry Shelf
        PlatformRecord entry = CreateGlacierShelf(root, "Z2_SpireEntry", new Vector3(0f, 1.60f, 36.8f), 7.4f, 4.8f, 5.2f, mats, meshes, isSlippery: false, slippery: null);
        PlaceCrystalCluster(root, new Vector3(-3.0f, 1.60f, 38.4f), 1.0f, mats.crystalIceBlue, meshes);
        PlaceCrystalCluster(root, new Vector3(3.0f, 1.60f, 38.4f), 1.0f, mats.crystalIceBlue, meshes);
        ValidateJump(log, "Z1 Final -> Z2 Spire Entry", prev, entry);

        // Vertical Crystal Ice-Prism Elevator 1 (West side)
        PlatformRecord lift1Low = CreateMovingIcePlatform(
            root, "Z2_IceLift_West",
            new Vector3(-3.8f, 1.80f, 43.2f),
            new[] { new Vector3(-3.8f, 1.80f, 43.2f), new Vector3(-3.8f, 3.60f, 43.2f) },
            4.0f, 3.8f, 0.16f, mats.crystalIceBlue, mats, meshes
        );
        PlatformRecord lift1High = new PlatformRecord { name = lift1Low.name, center = new Vector3(-3.8f, 3.60f, 43.2f), halfW = lift1Low.halfW, halfD = lift1Low.halfD, topY = 3.60f };
        ValidateJump(log, "Z2 Entry -> Ice Lift West (low)", entry, lift1Low);

        // West Spire Terrace with rotating crystal frost gantry
        PlatformRecord westTerrace = CreateGlacierShelf(root, "Z2_WestSpireTerrace", new Vector3(-3.8f, 3.80f, 49.0f), 6.0f, 4.8f, 6.2f, mats, meshes, isSlippery: false, slippery: null);
        CreateRotatingFrostGantry(root, "Z2_FrostGantry_West", new Vector3(-3.8f, 3.80f, 49.0f), 2.15f, 0.24f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-5.8f, 4.85f, 49.0f), mats, meshes, 0.4f);
        CreatePysankaCompass(root, new Vector3(-1.8f, 4.85f, 49.0f), mats, meshes, 1.1f);
        ValidateJump(log, "Z2 Ice Lift West (high) -> West Terrace", lift1High, westTerrace);

        // Center Slippery Frost Bridge with patrolling Frost Sentinel
        PlatformRecord centerBridge = CreateGlacierShelf(root, "Z2_CenterFrostBridge", new Vector3(0.6f, 4.30f, 54.4f), 5.8f, 4.4f, 6.4f, mats, meshes, isSlippery: true, slippery: slippery);
        CreatePatrollingFrostEnemy(
            root, "Z2_FrostSentinel_Bridge", true,
            new[] { new Vector3(-1.5f, 4.30f, 54.4f), new Vector3(2.7f, 4.30f, 54.4f) },
            0.20f, mats
        );
        ValidateJump(log, "Z2 West Terrace -> Center Frost Bridge", westTerrace, centerBridge);

        // Vertical Crystal Ice-Prism Elevator 2 (East side)
        PlatformRecord lift2Low = CreateMovingIcePlatform(
            root, "Z2_IceLift_East",
            new Vector3(4.0f, 4.50f, 60.2f),
            new[] { new Vector3(4.0f, 4.50f, 60.2f), new Vector3(4.0f, 6.60f, 60.2f) },
            4.0f, 3.8f, 0.17f, mats.crystalCyan, mats, meshes
        );
        PlatformRecord lift2High = new PlatformRecord { name = lift2Low.name, center = new Vector3(4.0f, 6.60f, 60.2f), halfW = lift2Low.halfW, halfD = lift2Low.halfD, topY = 6.60f };
        ValidateJump(log, "Z2 Center Bridge -> Ice Lift East (low)", centerBridge, lift2Low);

        // East Spire Perch with faster counter-rotating crystal frost gantry
        PlatformRecord eastPerch = CreateGlacierShelf(root, "Z2_EastSpirePerch", new Vector3(2.2f, 6.80f, 66.0f), 6.2f, 4.8f, 8.6f, mats, meshes, isSlippery: false, slippery: null);
        CreateRotatingFrostGantry(root, "Z2_FrostGantry_East", new Vector3(2.2f, 6.80f, 66.0f), 2.15f, -0.28f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0.2f, 7.85f, 66.0f), mats, meshes, 1.8f);
        CreatePysankaCompass(root, new Vector3(4.2f, 7.85f, 66.0f), mats, meshes, 2.5f);
        ValidateJump(log, "Z2 Ice Lift East (high) -> East Perch", lift2High, eastPerch);

        // Cavern Threshold framing entry into Zone 3 (central sightline wide open)
        PlatformRecord threshold = CreateGlacierShelf(root, "Z2_CavernThreshold", new Vector3(0f, 7.20f, 72.2f), 8.0f, 5.0f, 9.0f, mats, meshes, isSlippery: false, slippery: null);
        PlaceFlankingMoonObelisk(root, new Vector3(-4.2f, 7.20f, 73.6f), 5.0f, mats.crystalSilver, mats, meshes);
        PlaceFlankingMoonObelisk(root, new Vector3(4.2f, 7.20f, 73.6f), 5.0f, mats.crystalSilver, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 8.25f, 72.2f), mats, meshes, 3.0f);
        ValidateJump(log, "Z2 East Perch -> Cavern Threshold", eastPerch, threshold);
    }

    // -------------------------------------------------------------------------
    // ZONE 3: ICE CAVERN & CHECKPOINT SHRINE (Z = 75 to 108, Y = 6.8 -> 2.2)
    // Carved blue-ice cavern with sliding crystal stalactites & frozen rafts
    // -------------------------------------------------------------------------
    private static void BuildZone3(Transform root, GlacierMats mats, GlacierMeshes meshes, PhysicMaterial slippery, AudioSource checkpointAudio, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z2_CavernThreshold", center = new Vector3(0f, 7.20f, 72.2f), halfW = 4.0f, halfD = 2.5f, topY = 7.20f };

        // Massive off-lane cathedral ice cavern walls (grounded into lake, zero center blockers!)
        PlaceIceButtressWall(root, new Vector3(-13.8f, LakePlaneY - 0.5f, 82.0f), 5.6f, 24.0f, mats, meshes);
        PlaceIceButtressWall(root, new Vector3(14.0f, LakePlaneY - 0.5f, 84.0f), 5.6f, 24.0f, mats, meshes);
        PlaceIceButtressWall(root, new Vector3(-14.6f, LakePlaneY - 0.5f, 98.0f), 5.8f, 23.0f, mats, meshes);
        PlaceIceButtressWall(root, new Vector3(14.8f, LakePlaneY - 0.5f, 100.0f), 5.8f, 23.0f, mats, meshes);

        // Grounded soaring crystal rib outcrops flanking cavern walls (zero floating geometry, zero center blockers!)
        for (int i = 0; i < 4; i++)
        {
            float z = 79.5f + i * 7.8f;
            float sideOff = (i % 2) * 1.4f;
            PlaceIceSpireProp(root, new Vector3(-11.2f - sideOff, LakePlaneY - 0.5f, z), 2.4f, 16.5f + (i % 2) * 3.0f, mats.spireIceBright, meshes);
            PlaceIceSpireProp(root, new Vector3(11.4f + ((i + 1) % 2) * 1.4f, LakePlaneY - 0.5f, z + 1.4f), 2.4f, 17.0f + ((i + 1) % 2) * 3.0f, mats.crystalIceBlue, meshes);
        }

        // Spacious Checkpoint Shrine Terrace ("DNIPRO GLACIER")
        PlatformRecord cp = CreateGlacierShelf(root, "Z3_CheckpointShrine", new Vector3(0f, 6.80f, 79.4f), 9.0f, 6.0f, 8.6f, mats, meshes, isSlippery: false, slippery: null);
        BuildGlacierCheckpointShrine(root, new Vector3(0f, 6.80f, 79.6f), mats, meshes, checkpointAudio);
        ValidateJump(log, "Z2 Threshold -> Z3 Checkpoint Shrine", prev, cp);

        // Frozen Moving Raft 1 (lateral slide)
        PlatformRecord raft1 = CreateMovingIcePlatform(
            root, "Z3_IceRaft_1",
            new Vector3(-2.4f, 5.80f, 86.2f),
            new[] { new Vector3(-2.4f, 5.80f, 86.2f), new Vector3(2.4f, 5.80f, 86.2f) },
            4.8f, 3.8f, 0.21f, mats.iceDeck, mats, meshes
        );
        PlatformRecord raft1Mid = new PlatformRecord { name = raft1.name, center = new Vector3(0f, 5.80f, 86.2f), halfW = raft1.halfW, halfD = raft1.halfD, topY = 5.80f };
        ValidateJump(log, "Z3 Checkpoint -> Ice Raft 1 (mid)", cp, raft1Mid);

        // Sliding Crystal Stalactite Blade 1 sweeping laterally between Raft 1 and Step A
        CreateSlidingStalactiteHazard(root, "Z3_SlidingStalactite_1",
            new[] { new Vector3(-4.0f, 6.20f, 89.2f), new Vector3(4.0f, 6.20f, 89.2f) },
            0.34f, mats, meshes);

        // Cavern Ice Step A (slippery!)
        PlatformRecord stepA = CreateGlacierShelf(root, "Z3_CavernStep_A", new Vector3(-1.8f, 4.60f, 92.4f), 6.0f, 4.4f, 6.4f, mats, meshes, isSlippery: true, slippery: slippery);
        PlaceFrostLantern(root, new Vector3(-4.2f, 4.60f, 93.8f), mats.crystalCyan, mats, meshes);
        PlaceFrostLantern(root, new Vector3(0.6f, 4.60f, 93.8f), mats.crystalCyan, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-1.8f, 5.65f, 92.4f), mats, meshes, 0.9f);
        ValidateJump(log, "Z3 Ice Raft 1 (mid) -> Cavern Step A", raft1Mid, stepA);

        // Frozen Moving Raft 2 (gentle diagonal sweep)
        PlatformRecord raft2 = CreateMovingIcePlatform(
            root, "Z3_IceRaft_2",
            new Vector3(-2.0f, 3.40f, 98.4f),
            new[] { new Vector3(-2.0f, 3.40f, 98.4f), new Vector3(2.0f, 3.40f, 99.6f) },
            4.8f, 3.8f, 0.23f, mats.iceDeckDeep, mats, meshes
        );
        PlatformRecord raft2Mid = new PlatformRecord { name = raft2.name, center = new Vector3(0f, 3.40f, 99.0f), halfW = raft2.halfW, halfD = raft2.halfD, topY = 3.40f };
        ValidateJump(log, "Z3 Cavern Step A -> Ice Raft 2 (mid)", stepA, raft2Mid);

        // Sliding Crystal Stalactite Blade 2 sweeping laterally between Raft 2 and Step B
        CreateSlidingStalactiteHazard(root, "Z3_SlidingStalactite_2",
            new[] { new Vector3(4.2f, 3.80f, 102.0f), new Vector3(-4.2f, 3.80f, 102.0f) },
            0.38f, mats, meshes);

        // Cavern Step B with patrolling Frost Sentinel before Frozen Lake vista
        PlatformRecord stepB = CreateGlacierShelf(root, "Z3_CavernStep_B", new Vector3(1.6f, 2.20f, 105.0f), 6.2f, 4.4f, 4.4f, mats, meshes, isSlippery: false, slippery: null);
        CreatePatrollingFrostEnemy(
            root, "Z3_FrostSentinel_Exit", true,
            new[] { new Vector3(-0.6f, 2.20f, 105.0f), new Vector3(3.8f, 2.20f, 105.0f) },
            0.21f, mats
        );
        CreatePysankaCompass(root, new Vector3(1.6f, 3.25f, 105.0f), mats, meshes, 2.0f);
        ValidateJump(log, "Z3 Ice Raft 2 (mid) -> Cavern Step B", raft2Mid, stepB);
    }

    // -------------------------------------------------------------------------
    // ZONE 4: FROZEN LAKE & SECRET BRANCH (Unified Lake Plane Y = -1.80f)
    // Figure-S moving ice-floe archipelago + stepped secret path to Icy Snail
    // -------------------------------------------------------------------------
    private static void BuildZone4(
        Transform root,
        Transform secretRoot,
        GlacierMats mats,
        GlacierMeshes meshes,
        PhysicMaterial slippery,
        Font pixelFont,
        AudioSource secretAudio,
        List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z3_CavernStep_B", center = new Vector3(1.6f, 2.20f, 105.0f), halfW = 3.1f, halfD = 2.2f, topY = 2.20f };

        // SINGLE UNIFIED CONTINUOUS FROZEN LAKE PLANE at Y = -1.80f (zero floating water quads!)
        GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lake.name = "Z4_FrozenGlacierLake";
        lake.transform.SetParent(root, false);
        lake.transform.position = new Vector3(4.0f, LakePlaneY, 130.0f);
        lake.transform.localScale = new Vector3(96.0f, 1.0f, 104.0f); // 960m x 1040m seamless horizon-to-horizon sheet
        Collider lakeCol = lake.GetComponent<Collider>();
        if (lakeCol != null) UnityEngine.Object.DestroyImmediate(lakeCol);
        MeshRenderer lakeRend = lake.GetComponent<MeshRenderer>();
        lakeRend.sharedMaterial = mats.frozenLake;
        lakeRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lakeRend.receiveShadows = false;

        // Flanking glacial ice outcrops rooted directly into the unified frozen lake
        Vector3[] shoreSpires =
        {
            new Vector3(-12.5f, LakePlaneY, 118.0f),
            new Vector3(-14.0f, LakePlaneY, 136.0f),
            new Vector3(-11.2f, LakePlaneY, 148.0f),
            new Vector3(21.5f, LakePlaneY, 122.0f),
            new Vector3(22.0f, LakePlaneY, 142.0f)
        };
        for (int i = 0; i < shoreSpires.Length; i++)
        {
            PlaceIceSpireProp(root, shoreSpires[i] - Vector3.up * 0.4f, 3.2f, 13.5f + (i % 2) * 3.5f,
                i % 2 == 0 ? mats.spireIceBright : mats.spireIceDeep, meshes);
            PlaceCrystalCluster(root, shoreSpires[i] + new Vector3(i < 3 ? 2.4f : -2.4f, 0.1f, 1.2f), 1.85f,
                i % 2 == 0 ? mats.crystalCyan : mats.crystalSilver, meshes);
        }

        // Lake Landing Dock (shows clear forward-right breadcrumb toward Secret Branch!)
        PlatformRecord dock = CreateGlacierShelf(root, "Z4_LakeLandingDock", new Vector3(0f, 0.40f, 112.0f), 9.0f, 5.8f, 3.6f, mats, meshes, isSlippery: false, slippery: null);
        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 1.9f, 112.0f), new Vector3(8.0f, 3.6f, 2.8f),
            "Zone 4 · Frozen Lake & Secret Branch", "FROZEN GLACIER LAKE", new Color(0.68f, 0.94f, 1.00f, 1f));
        PlaceFrostLantern(root, new Vector3(-3.6f, 0.40f, 114.0f), mats.crystalIceBlue, mats, meshes);
        PlaceCrystalCluster(root, new Vector3(4.0f, 0.40f, 113.6f), 1.05f, mats.crystalMagenta, meshes); // secret breadcrumb!
        ValidateJump(log, "Z3 Cavern Step B -> Z4 Lake Dock", prev, dock);

        // Moving Ice Slab 1 (lateral slide across lake cracks)
        PlatformRecord slab1 = CreateMovingIcePlatform(
            root, "Z4_MovingIceSlab_1",
            new Vector3(-3.4f, 0.30f, 118.4f),
            new[] { new Vector3(-3.4f, 0.30f, 118.4f), new Vector3(1.6f, 0.30f, 118.4f) },
            4.4f, 3.6f, 0.20f, mats.crystalIceBlue, mats, meshes
        );
        PlatformRecord slab1Mid = new PlatformRecord { name = slab1.name, center = new Vector3(-0.9f, 0.30f, 118.4f), halfW = slab1.halfW, halfD = slab1.halfD, topY = 0.30f };
        CreatePysankaCompass(root, new Vector3(-1.2f, 1.35f, 118.4f), mats, meshes, 0.5f);
        ValidateJump(log, "Z4 Lake Dock -> Moving Slab 1 (mid)", dock, slab1Mid);

        // Frost Windmill Isle with twin-blade rotating crystal frost hazard
        PlatformRecord windIsle = CreateGlacierShelf(root, "Z4_FrostWindmillIsle", new Vector3(-2.2f, 0.50f, 124.8f), 6.4f, 5.2f, 3.8f, mats, meshes, isSlippery: false, slippery: null);
        CreateRotatingFrostGantry(root, "Z4_LakeFrostWindmill", new Vector3(-2.2f, 0.50f, 124.8f), 2.10f, 0.25f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-4.3f, 1.55f, 124.8f), mats, meshes, 1.1f);
        CreatePysankaCompass(root, new Vector3(-0.1f, 1.55f, 124.8f), mats, meshes, 1.7f);
        ValidateJump(log, "Z4 Moving Slab 1 (mid) -> Windmill Isle", slab1Mid, windIsle);

        // Moving Ice Slab 2 (diagonal drift toward east frozen rink)
        PlatformRecord slab2 = CreateMovingIcePlatform(
            root, "Z4_MovingIceSlab_2",
            new Vector3(-1.0f, 0.50f, 130.6f),
            new[] { new Vector3(-1.0f, 0.50f, 130.6f), new Vector3(3.6f, 0.50f, 131.8f) },
            4.4f, 3.6f, 0.22f, mats.crystalCyan, mats, meshes
        );
        PlatformRecord slab2Mid = new PlatformRecord { name = slab2.name, center = new Vector3(1.3f, 0.50f, 131.2f), halfW = slab2.halfW, halfD = slab2.halfD, topY = 0.50f };
        ValidateJump(log, "Z4 Windmill Isle -> Moving Slab 2 (mid)", windIsle, slab2Mid);

        // Frozen Rink Isle (slippery skating ice + patrolling Frost Sentinel!)
        PlatformRecord rink = CreateGlacierShelf(root, "Z4_FrozenRinkIsle", new Vector3(2.0f, 0.60f, 137.8f), 6.2f, 5.2f, 3.8f, mats, meshes, isSlippery: true, slippery: slippery);
        CreatePatrollingFrostEnemy(
            root, "Z4_FrostSentinel_Rink", false,
            new[] { new Vector3(-0.2f, 0.60f, 137.8f), new Vector3(4.2f, 0.60f, 137.8f) },
            0.22f, mats
        );
        CreatePysankaCompass(root, new Vector3(2.0f, 1.65f, 139.2f), mats, meshes, 2.3f);
        ValidateJump(log, "Z4 Moving Slab 2 (mid) -> Frozen Rink", slab2Mid, rink);

        // Moving Ice Slab 3 (sweeping back to center exit)
        PlatformRecord slab3 = CreateMovingIcePlatform(
            root, "Z4_MovingIceSlab_3",
            new Vector3(2.8f, 0.70f, 144.2f),
            new[] { new Vector3(2.8f, 0.70f, 144.2f), new Vector3(-2.8f, 0.70f, 144.2f) },
            4.6f, 3.6f, 0.22f, mats.crystalSilver, mats, meshes
        );
        PlatformRecord slab3Mid = new PlatformRecord { name = slab3.name, center = new Vector3(0f, 0.70f, 144.2f), halfW = slab3.halfW, halfD = slab3.halfD, topY = 0.70f };
        CreatePysankaCompass(root, new Vector3(0f, 1.75f, 144.2f), mats, meshes, 2.8f);
        ValidateJump(log, "Z4 Frozen Rink -> Moving Slab 3 (mid)", rink, slab3Mid);

        // Lake Exit Dock
        PlatformRecord exitDock = CreateGlacierShelf(root, "Z4_LakeExitDock", new Vector3(0f, 0.80f, 150.8f), 8.8f, 5.6f, 4.0f, mats, meshes, isSlippery: false, slippery: null);
        PlaceFrostLantern(root, new Vector3(-3.6f, 0.80f, 152.8f), mats.crystalSilver, mats, meshes);
        PlaceFrostLantern(root, new Vector3(3.6f, 0.80f, 152.8f), mats.crystalSilver, mats, meshes);
        ValidateJump(log, "Z4 Moving Slab 3 (mid) -> Exit Dock", slab3Mid, exitDock);

        // --- SECRET BRANCH: Stepped Glacier Ledge + Mini Ice Lift -> Waving Icy Snail Easter Egg ---
        PlatformRecord sec1 = CreateGlacierShelf(secretRoot, "Z4_Secret_Ledge1", new Vector3(7.4f, 1.05f, 116.2f), 4.4f, 4.0f, 4.2f, mats, meshes, isSlippery: false, slippery: null);
        CreateBonusPysankaGem(secretRoot, new Vector3(7.4f, 2.10f, 116.2f), mats.crystalMagenta, meshes, 0.2f);
        ValidateJump(log, "Z4 Dock -> Secret Ledge 1", dock, sec1);

        PlatformRecord secLiftLow = CreateMovingIcePlatform(
            secretRoot, "Z4_Secret_IceLift",
            new Vector3(11.4f, 1.65f, 121.4f),
            new[] { new Vector3(11.4f, 1.65f, 121.4f), new Vector3(11.4f, 3.45f, 121.4f) },
            4.0f, 3.8f, 0.16f, mats.crystalMagenta, mats, meshes
        );
        PlatformRecord secLiftHigh = new PlatformRecord { name = secLiftLow.name, center = new Vector3(11.4f, 3.45f, 121.4f), halfW = secLiftLow.halfW, halfD = secLiftLow.halfD, topY = 3.45f };
        ValidateJump(log, "Z4 Secret Ledge 1 -> Ice Lift (low)", sec1, secLiftLow);

        PlatformRecord sec2 = CreateGlacierShelf(secretRoot, "Z4_Secret_Ledge2", new Vector3(13.2f, 3.70f, 127.0f), 4.4f, 4.0f, 6.2f, mats, meshes, isSlippery: false, slippery: null);
        CreateBonusPysankaGem(secretRoot, new Vector3(13.2f, 4.75f, 127.0f), mats.crystalCyan, meshes, 1.0f);
        ValidateJump(log, "Z4 Secret Ice Lift (high) -> Ledge 2", secLiftHigh, sec2);

        PlatformRecord snailSanctuary = CreateGlacierShelf(secretRoot, "Z4_Secret_IcySnailSanctuary", new Vector3(13.4f, 4.10f, 134.0f), 7.4f, 6.4f, 6.6f, mats, meshes, isSlippery: false, slippery: null);
        PlaceIceSpireProp(secretRoot, new Vector3(16.6f, 4.10f, 136.4f), 1.4f, 5.2f, mats.spireIceBright, meshes);
        PlaceCrystalCluster(secretRoot, new Vector3(10.6f, 4.10f, 136.0f), 1.05f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(secretRoot, new Vector3(16.0f, 4.10f, 131.8f), 1.0f, mats.crystalMagenta, meshes);
        BuildWavingIcySnail(secretRoot, new Vector3(13.5f, 4.10f, 134.2f), mats, meshes, pixelFont, secretAudio);
        CreateBonusPysankaGem(secretRoot, new Vector3(10.8f, 5.15f, 133.0f), mats.crystalMagenta, meshes, 0.3f);
        CreateBonusPysankaGem(secretRoot, new Vector3(13.4f, 5.25f, 136.4f), mats.crystalGold, meshes, 1.2f);
        CreateBonusPysankaGem(secretRoot, new Vector3(15.8f, 5.15f, 133.0f), mats.crystalCyan, meshes, 2.1f);
        CreateBonusPysankaGem(secretRoot, new Vector3(13.4f, 5.15f, 131.6f), mats.crystalSilver, meshes, 2.9f);
        ValidateJump(log, "Z4 Secret Ledge 2 -> Icy Snail Sanctuary", sec2, snailSanctuary);

        // Forward-diagonal return glacier steps back to Exit Dock (always in forward camera view!)
        PlatformRecord ret1 = CreateGlacierShelf(secretRoot, "Z4_Secret_Return1", new Vector3(9.6f, 3.00f, 140.4f), 4.2f, 3.8f, 5.4f, mats, meshes, isSlippery: false, slippery: null);
        PlatformRecord ret2 = CreateGlacierShelf(secretRoot, "Z4_Secret_Return2", new Vector3(6.0f, 1.85f, 145.6f), 4.2f, 3.8f, 4.2f, mats, meshes, isSlippery: false, slippery: null);
        ValidateJump(log, "Z4 Icy Snail Sanctuary -> Return 1", snailSanctuary, ret1);
        ValidateJump(log, "Z4 Return 1 -> Return 2", ret1, ret2);
        ValidateJump(log, "Z4 Return 2 -> Exit Dock", ret2, exitDock);
    }

    // -------------------------------------------------------------------------
    // ZONE 5: STARLIGHT ICE SUMMIT & FINISH ARCH (Z = 154 to 202, Y = 1.4 -> 7.0)
    // Climactic ascent directly beneath the giant full silver moon
    // -------------------------------------------------------------------------
    private static void BuildZone5(Transform root, GlacierMats mats, GlacierMeshes meshes, PhysicMaterial slippery, List<string> log)
    {
        PlatformRecord prev = new PlatformRecord { name = "Z4_LakeExitDock", center = new Vector3(0f, 0.80f, 150.8f), halfW = 4.4f, halfD = 2.8f, topY = 0.80f };

        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 2.6f, 156.6f), new Vector3(7.4f, 3.6f, 2.8f),
            "Zone 5 · Starlight Ice Summit", "STARLIGHT ICE SUMMIT", new Color(0.86f, 0.96f, 1.00f, 1f));

        // Flanking towering silver-lit ice spires lining the summit ridge far off-lane
        PlaceIceSpireProp(root, new Vector3(-11.8f, LakePlaneY - 0.5f, 168.0f), 4.2f, 24.0f, mats.spireIceBright, meshes);
        PlaceIceSpireProp(root, new Vector3(12.2f, LakePlaneY - 0.5f, 170.0f), 4.4f, 25.0f, mats.spireIceDeep, meshes);
        PlaceIceSpireProp(root, new Vector3(-12.5f, LakePlaneY - 0.5f, 190.0f), 4.8f, 28.0f, mats.spireIceDeep, meshes);
        PlaceIceSpireProp(root, new Vector3(12.8f, LakePlaneY - 0.5f, 192.0f), 4.8f, 28.0f, mats.spireIceBright, meshes);

        // Sprint Slippery Ice Shelf
        PlatformRecord sprint = CreateGlacierShelf(root, "Z5_SprintIceShelf", new Vector3(0f, 1.40f, 157.4f), 5.2f, 5.2f, 4.8f, mats, meshes, isSlippery: true, slippery: slippery);
        CreatePysankaCompass(root, new Vector3(0f, 2.45f, 157.4f), mats, meshes, 0.4f);
        ValidateJump(log, "Z4 Exit Dock -> Z5 Sprint Ice Shelf", prev, sprint);

        // Vertical Summit Ice-Prism Lift
        PlatformRecord sumLiftLow = CreateMovingIcePlatform(
            root, "Z5_SummitIceLift",
            new Vector3(0f, 1.90f, 163.8f),
            new[] { new Vector3(0f, 1.90f, 163.8f), new Vector3(0f, 4.30f, 163.8f) },
            4.6f, 4.0f, 0.17f, mats.crystalSilver, mats, meshes
        );
        PlatformRecord sumLiftHigh = new PlatformRecord { name = sumLiftLow.name, center = new Vector3(0f, 4.30f, 163.8f), halfW = sumLiftLow.halfW, halfD = sumLiftLow.halfD, topY = 4.30f };
        ValidateJump(log, "Z5 Sprint Shelf -> Summit Lift (low)", sprint, sumLiftLow);

        // Spinner Terrace with fastest frost gantry
        PlatformRecord spinT = CreateGlacierShelf(root, "Z5_SpinnerTerrace", new Vector3(0f, 4.60f, 169.8f), 6.8f, 5.2f, 7.2f, mats, meshes, isSlippery: false, slippery: null);
        CreateRotatingFrostGantry(root, "Z5_SummitFrostGantry", new Vector3(0f, 4.60f, 169.8f), 2.25f, -0.32f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(-2.3f, 5.65f, 169.8f), mats, meshes, 1.1f);
        CreatePysankaCompass(root, new Vector3(2.3f, 5.65f, 169.8f), mats, meshes, 1.8f);
        ValidateJump(log, "Z5 Summit Lift (high) -> Spinner Terrace", sumLiftHigh, spinT);

        // Zig-zag slippery ridge steps
        PlatformRecord rW = CreateGlacierShelf(root, "Z5_RidgeIceStep_W", new Vector3(-2.8f, 5.20f, 175.8f), 4.4f, 4.0f, 7.6f, mats, meshes, isSlippery: true, slippery: slippery);
        CreatePysankaCompass(root, new Vector3(-2.8f, 6.25f, 175.8f), mats, meshes, 2.4f);
        ValidateJump(log, "Z5 Spinner Terrace -> Ridge Step W", spinT, rW);

        PlatformRecord rE = CreateGlacierShelf(root, "Z5_RidgeIceStep_E", new Vector3(2.8f, 5.80f, 181.0f), 4.4f, 4.0f, 8.2f, mats, meshes, isSlippery: true, slippery: slippery);
        CreatePysankaCompass(root, new Vector3(2.8f, 6.85f, 181.0f), mats, meshes, 3.0f);
        ValidateJump(log, "Z5 Ridge Step W -> Ridge Step E", rW, rE);

        // Twin Frost Sentinel Guard Terrace
        PlatformRecord guard = CreateGlacierShelf(root, "Z5_SummitGuardTerrace", new Vector3(0f, 6.40f, 187.2f), 7.6f, 5.2f, 8.8f, mats, meshes, isSlippery: false, slippery: null);
        CreatePatrollingFrostEnemy(
            root, "Z5_SummitSentinel_L", true,
            new[] { new Vector3(-3.0f, 6.40f, 186.6f), new Vector3(-0.3f, 6.40f, 186.6f) },
            0.23f, mats
        );
        CreatePatrollingFrostEnemy(
            root, "Z5_SummitSentinel_R", false,
            new[] { new Vector3(3.0f, 6.40f, 188.0f), new Vector3(0.3f, 6.40f, 188.0f) },
            0.25f, mats
        );
        PlaceFrostLantern(root, new Vector3(-3.2f, 6.40f, 189.0f), mats.crystalGold, mats, meshes);
        PlaceFrostLantern(root, new Vector3(3.2f, 6.40f, 189.0f), mats.crystalGold, mats, meshes);
        ValidateJump(log, "Z5 Ridge Step E -> Summit Guard Terrace", rE, guard);

        // Grand Starlight Ice Summit Plaza & Open-Sightline Moonlit Glacier Finish Arch!
        PlatformRecord plaza = CreateGlacierShelf(root, "Z5_StarlightIceSummitPlaza", new Vector3(0f, 7.00f, 196.4f), 12.6f, 10.6f, 9.6f, mats, meshes, isSlippery: false, slippery: null);
        PlaceIceSpireProp(root, new Vector3(-5.2f, 7.00f, 198.6f), 1.8f, 7.2f, mats.spireIceBright, meshes);
        PlaceIceSpireProp(root, new Vector3(5.2f, 7.00f, 198.6f), 1.8f, 7.2f, mats.spireIceBright, meshes);
        PlaceCrystalCluster(root, new Vector3(-4.5f, 7.00f, 193.2f), 1.35f, mats.crystalCyan, meshes);
        PlaceCrystalCluster(root, new Vector3(4.5f, 7.00f, 193.2f), 1.35f, mats.crystalSilver, meshes);
        BuildMoonlitFinishArch(root, new Vector3(0f, 7.00f, 197.8f), mats, meshes);
        ValidateJump(log, "Z5 Summit Guard -> Ice Summit Plaza", guard, plaza);
    }

    // -------------------------------------------------------------------------
    // ARCHITECTURE, MECHANICS & PROPS
    // -------------------------------------------------------------------------
    private static PlatformRecord CreateGlacierShelf(
        Transform parent,
        string name,
        Vector3 center,
        float width,
        float depth,
        float spireHeight,
        GlacierMats mats,
        GlacierMeshes meshes,
        bool isSlippery,
        PhysicMaterial slippery)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;

        float slabH = 0.56f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);
        if (isSlippery && slippery != null)
        {
            col.material = slippery;
        }

        // Main deck slab top strictly at local Y = 0
        Material topMat = isSlippery ? mats.iceDeck : mats.snowPack;
        Material rimMat = isSlippery ? mats.iceDeckDeep : mats.snowEdge;

        CreateMeshChild(root.transform, "DeckTop", PrimitiveType.Cube,
            new Vector3(0f, -0.15f, 0f), new Vector3(width, 0.30f, depth), topMat);

        CreateMeshChild(root.transform, "FrostRim", PrimitiveType.Cube,
            new Vector3(0f, -0.45f, 0f), new Vector3(width * 1.04f, 0.32f, depth * 1.04f), rimMat);

        // Faceted glacial rock underside
        GameObject under = CreateCustomMeshChild(root.transform, "GlacierUnderside", meshes.hexPrismPillar,
            new Vector3(0f, -0.56f, 0f), new Vector3(width * 0.56f, spireHeight, depth * 0.56f), mats.glacialRockDark);
        under.transform.localRotation = Quaternion.Euler(0f, (Mathf.Abs(name.GetHashCode()) % 6) * 30f, 0f);

        // Explicit +0.03f vertical deck overlay (ZERO Z-fighting!)
        if (isSlippery)
        {
            slipperyShelfCount++;
            // Twin glossy lane stripes marking slippery ice visually!
            PlaceDeckOverlay(root.transform, "IceLaneOverlay_L", new Vector3(-width * 0.24f, 0f, 0f),
                new Vector2(width * 0.14f, depth * 0.82f), mats.crystalSilver);
            PlaceDeckOverlay(root.transform, "IceLaneOverlay_R", new Vector3(width * 0.24f, 0f, 0f),
                new Vector2(width * 0.14f, depth * 0.82f), mats.crystalSilver);

            // Level05IceSlide trigger volume hovering directly above deck
            GameObject slideObj = new GameObject("IceSlideVolume");
            slideObj.transform.SetParent(root.transform, false);
            BoxCollider trig = slideObj.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(width, 1.35f, depth);
            trig.center = new Vector3(0f, 0.68f, 0f);
            slideObj.AddComponent<Level05IceSlide>();
        }
        else
        {
            PlaceDeckOverlay(root.transform, "SnowPadOverlay", Vector3.zero,
                new Vector2(width * 0.60f, depth * 0.54f), mats.iceTrim);
        }

        return new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
    }

    private static PlatformRecord CreateMovingIcePlatform(
        Transform parent,
        string name,
        Vector3 startPos,
        Vector3[] waypoints,
        float width,
        float depth,
        float speed,
        Material crystalMat,
        GlacierMats mats,
        GlacierMeshes meshes)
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
        AssignWaypointsAndSpeed(wf, wpObjs, speed);
        plat.AddComponent<StickyPlatform>();

        // Beveled floating glacier ice slab + explicit +0.03f snow grip strip so player reads moving deck clearly
        CreateCustomMeshChild(plat.transform, "IceFloeSlab", meshes.beveledIceFloe,
            Vector3.zero, new Vector3(width * 0.54f, 0.58f, depth * 0.54f), crystalMat);

        PlaceDeckOverlay(plat.transform, "RaftSnowGripOverlay", Vector3.zero,
            new Vector2(width * 0.64f, depth * 0.58f), mats.snowPack);

        // Side glowing frost bumper crystals outside deck center
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(plat.transform, $"FloeCorner_{side}", meshes.crystalShard,
                new Vector3(side * (width * 0.44f), 0.14f, 0f), new Vector3(0.22f, 0.34f, 0.22f), mats.crystalSilver);
        }

        return new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
    }

    private static GameObject PlaceDeckOverlay(Transform parent, string name, Vector3 xzOffset, Vector2 sizeXZ, Material mat, float baseTopY = 0f)
    {
        return CreateMeshChild(parent, name, PrimitiveType.Cube,
            new Vector3(xzOffset.x, baseTopY + DeckOverlayOffsetY, xzOffset.z),
            new Vector3(sizeXZ.x, 0.024f, sizeXZ.y),
            mat);
    }

    private static void BuildGlacierCheckpointShrine(Transform parent, Vector3 basePos, GlacierMats mats, GlacierMeshes meshes, AudioSource sfx)
    {
        GameObject shrine = new GameObject("GlacierCheckpointShrine");
        shrine.transform.SetParent(parent);
        shrine.transform.position = basePos;

        // Raised runic ice dais (+0.03f overlay!)
        CreateMeshChild(shrine.transform, "ShrineDais", PrimitiveType.Cylinder,
            new Vector3(0f, 0.10f, 0f), new Vector3(4.8f, 0.10f, 4.8f), mats.runeMarble);
        PlaceDeckOverlay(shrine.transform, "ShrineMoonInlay", Vector3.zero,
            new Vector2(2.6f, 2.6f), mats.checkpointDormant, 0.20f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Twin flanking frost obelisk braziers far off-lane (X = ±3.4m, ZERO lintel beam!)
        GameObject leftFlame = null;
        GameObject rightFlame = null;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.4f;
            CreateCustomMeshChild(shrine.transform, $"BrazierPillar_{side}", meshes.moonObelisk,
                new Vector3(x, 0.0f, 0f), new Vector3(0.68f, 2.6f, 0.68f), mats.runeMarble);
            GameObject flame = CreateCustomMeshChild(shrine.transform, $"BrazierCrystal_{side}", meshes.crystalShard,
                new Vector3(x, 3.05f, 0f), new Vector3(0.46f, 0.72f, 0.46f), mats.checkpointDormant);
            AddAmbientSpin(flame, new Vector3(0f, 58f * side, 0f), 0.12f);
            if (side < 0) leftFlame = flame;
            else rightFlame = flame;
        }

        // Glow core pad
        Renderer padRend = shrine.transform.Find("ShrineMoonInlay").GetComponent<Renderer>();

        GameObject spawnPt = new GameObject("CheckpointSpawnPoint");
        spawnPt.transform.SetParent(shrine.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 0.85f, 0f);

        GameObject worldLabel = CreateWorldPopupText(shrine.transform, "DNIPRO GLACIER", new Vector3(0f, 3.3f, 0.2f),
            new Color(0.76f, 0.96f, 1.00f, 1f), 0.20f);
        worldLabel.SetActive(false);

        GameObject trigObj = new GameObject("CheckpointTrigger");
        trigObj.transform.SetParent(shrine.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(7.4f, 3.8f, 4.6f);
        col.center = new Vector3(0f, 1.9f, 0f);

        Level05TriggerEvent evt = trigObj.AddComponent<Level05TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Zone 3 · Ice Cavern & Checkpoint";
        so.FindProperty("popupMessage").stringValue = "DNIPRO GLACIER";
        so.FindProperty("popupColor").colorValue = new Color(0.72f, 0.96f, 1.00f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = spawnPt.transform;
        so.FindProperty("activatedColor").colorValue = new Color(1.00f, 0.90f, 0.42f, 1f);
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = worldLabel;
        SerializedProperty arr = so.FindProperty("activateGlowRenderers");
        arr.arraySize = 3;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = leftFlame.GetComponent<Renderer>();
        arr.GetArrayElementAtIndex(1).objectReferenceValue = rightFlame.GetComponent<Renderer>();
        arr.GetArrayElementAtIndex(2).objectReferenceValue = padRend;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildWavingIcySnail(
        Transform parent,
        Vector3 basePos,
        GlacierMats mats,
        GlacierMeshes meshes,
        Font pixelFont,
        AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("EasterEgg_WavingIcySnail");
        snailRoot.transform.SetParent(parent);
        snailRoot.transform.position = basePos;
        snailRoot.transform.localRotation = Quaternion.Euler(0f, -125f, 0f);

        // Frosted pedestal seated cleanly above deck
        CreateMeshChild(snailRoot.transform, "FrostPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(1.9f, 0.14f, 1.9f), mats.runeMarble);
        PlaceDeckOverlay(snailRoot.transform, "PedestalIceStar", Vector3.zero,
            new Vector2(1.1f, 1.1f), mats.crystalSilver, 0.28f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        GameObject bodyRig = new GameObject("IcySnailRig");
        bodyRig.transform.SetParent(snailRoot.transform, false);
        bodyRig.transform.localPosition = new Vector3(0f, 0.30f, 0f);
        AddAmbientBobAndSway(bodyRig, 0.05f, 2.0f, Vector3.zero, 1f, 0.3f);

        // Chubby frost-white snail body
        CreateMeshChild(bodyRig.transform, "Body", PrimitiveType.Capsule,
            new Vector3(0f, 0.22f, 0.06f), new Vector3(0.58f, 0.62f, 0.58f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Coiled translucent sapphire-silver ice spiral shell
        GameObject shell = CreateCustomMeshChild(bodyRig.transform, "IcySpiralShell", meshes.icySnailShell,
            new Vector3(0f, 0.56f, -0.18f), new Vector3(0.88f, 0.88f, 0.88f), mats.snailShell);
        shell.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        GameObject shellTrim = CreateCustomMeshChild(bodyRig.transform, "ShellSilverBand", meshes.torusRing,
            new Vector3(0.28f, 0.54f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.crystalSilver);
        shellTrim.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        // Tiny sparkling ice-crown atop the snail's shell
        CreateCustomMeshChild(bodyRig.transform, "FrostCrownCrystal", meshes.crystalShard,
            new Vector3(0f, 1.02f, -0.14f), new Vector3(0.16f, 0.28f, 0.16f), mats.crystalGold);

        // Friendly glowing eyes on frost stalks
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(bodyRig.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 0.14f, 0.66f, 0.45f), new Vector3(0.06f, 0.18f, 0.06f), mats.snailBody);
            CreateMeshChild(bodyRig.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f, 0.82f, 0.47f), new Vector3(0.14f, 0.14f, 0.14f), mats.eyeDark);
            CreateMeshChild(bodyRig.transform, $"EyeGlint_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f + 0.03f, 0.85f, 0.53f), new Vector3(0.05f, 0.05f, 0.05f), mats.eyeGlow);
        }

        // Animated waving frost flipper!
        GameObject wavePivot = new GameObject("WavingFrostFlipper");
        wavePivot.transform.SetParent(bodyRig.transform, false);
        wavePivot.transform.localPosition = new Vector3(0.24f, 0.36f, 0.34f);
        CreateMeshChild(wavePivot.transform, "Flipper", PrimitiveType.Capsule,
            new Vector3(0.11f, 0.14f, 0.03f), new Vector3(0.09f, 0.22f, 0.09f), mats.snailBody)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
        CreateMeshChild(wavePivot.transform, "FrostMitten", PrimitiveType.Sphere,
            new Vector3(0.18f, 0.28f, 0.04f), new Vector3(0.13f, 0.13f, 0.13f), mats.crystalCyan);

        Level03AmbientMotion wave = wavePivot.AddComponent<Level03AmbientMotion>();
        SerializedObject wso = new SerializedObject(wave);
        wso.FindProperty("swayEulerAmplitude").vector3Value = new Vector3(0f, 0f, 36f);
        wso.FindProperty("swayFrequency").floatValue = 5.4f;
        wso.ApplyModifiedPropertiesWithoutUndo();

        // Floating discovery label + trigger
        GameObject label = CreateWorldPopupText(snailRoot.transform, "FROST SNAIL FOUND!",
            new Vector3(0f, 2.25f, 0f), new Color(0.76f, 0.96f, 1.00f, 1f), 0.14f);
        label.SetActive(false);

        GameObject trigObj = new GameObject("IcySnailSecretTrigger");
        trigObj.transform.SetParent(snailRoot.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6.8f, 3.6f, 6.2f);
        col.center = new Vector3(0f, 1.5f, 0f);

        Level05TriggerEvent evt = trigObj.AddComponent<Level05TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("popupMessage").stringValue = "SECRET: WAVING ICY SNAIL!";
        so.FindProperty("popupColor").colorValue = new Color(0.72f, 0.96f, 1.00f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildMoonlitFinishArch(Transform parent, Vector3 baseCenter, GlacierMats mats, GlacierMeshes meshes)
    {
        // OPEN-SIGHTLINE FINISH ARCH: twin flanking spires far off-lane (X = ±3.8m), ZERO lintel beam across camera sightline!
        GameObject arch = new GameObject("MoonlitGlacier_FinishArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;

        // Raised frosty marble dais (+0.03f trimmed overlay)
        CreateMeshChild(arch.transform, "SummitDais", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(6.4f, 0.12f, 6.4f), mats.runeMarble);
        PlaceDeckOverlay(arch.transform, "SummitRunicCore", Vector3.zero,
            new Vector2(3.6f, 3.6f), mats.portalGlow, 0.24f).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        // Twin sculpted off-lane glacier obelisk pylons (X = ±3.8m)
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.80f;
            CreateCustomMeshChild(arch.transform, $"FinishSpire_{side}", meshes.moonObelisk,
                new Vector3(x, 0.12f, 0f), new Vector3(1.10f, 5.8f, 1.10f), mats.spireIceBright);
            GameObject moonShard = CreateCustomMeshChild(arch.transform, $"MoonBeacon_{side}", meshes.crystalShard,
                new Vector3(x, 6.45f, 0f), new Vector3(0.78f, 1.25f, 0.78f), mats.crystalGold);
            AddAmbientSpin(moonShard, new Vector3(0f, 64f * side, 0f), 0.18f);

            // Narrow vertical silver-cyan frost veil flanking inner edge (central 40% wide open!)
            GameObject veil = CreateMeshChild(arch.transform, $"FrostVeil_{side}", PrimitiveType.Cube,
                new Vector3(side * 2.95f, 2.7f, 0f), new Vector3(0.18f, 4.8f, 0.18f), mats.portalGlow);
            veil.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Finish trigger using existing Finish.cs (buildIndex 5 + 1 = index 6 -> EndScreen.unity!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(arch.transform, false);
        finish.transform.localPosition = new Vector3(0f, 2.1f, 0.2f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.8f, 4.0f, 2.8f);
        finish.AddComponent<Finish>();

        // High hovering golden moon-star beacon (well above player height!)
        GameObject crown = CreateCustomMeshChild(finish.transform, "FinishMoonCrown", meshes.crystalShard,
            new Vector3(0f, 4.5f, 0f), new Vector3(0.72f, 1.12f, 0.72f), mats.crystalGold);
        AddAmbientSpin(crown, new Vector3(0f, 84f, 0f), 0.22f);
    }

    // -------------------------------------------------------------------------
    // COLLECTIBLES, ENEMIES & HAZARDS
    // -------------------------------------------------------------------------
    private static void CreatePysankaCompass(Transform parent, Vector3 pos, GlacierMats mats, GlacierMeshes meshes, float phase)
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
        AddAmbientSpin(visual, new Vector3(0f, 74f, 0f), 0f);

        CreateCustomMeshChild(visual.transform, "EggBody", meshes.pysankaEgg,
            Vector3.zero, new Vector3(0.46f, 0.56f, 0.46f), mats.pysankaClay);
        CreateCustomMeshChild(visual.transform, "EggBand", meshes.torusRing,
            Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), mats.pysankaGold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        GameObject ring = CreateCustomMeshChild(visual.transform, "CompassRing", meshes.torusRing,
            Vector3.zero, new Vector3(0.70f, 0.70f, 0.70f), mats.crystalSilver);
        ring.transform.localRotation = Quaternion.Euler(26f, 0f, 18f);

        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            GameObject pt = CreateCustomMeshChild(ring.transform, $"SunPoint_{i}", meshes.crystalShard,
                new Vector3(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.52f, 0f),
                new Vector3(0.14f, 0.22f, 0.14f), mats.pysankaGold);
            pt.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
        }
    }

    private static void CreateBonusPysankaGem(Transform parent, Vector3 pos, Material gemMat, GlacierMeshes meshes, float phase)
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
            Vector3.zero, new Vector3(0.46f, 0.74f, 0.46f), gemMat);
        CreateCustomMeshChild(visual.transform, "GemHalo", meshes.torusRing,
            Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), gemMat).transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }

    private static void CreatePatrollingFrostEnemy(Transform parent, string name, bool darkVariant, Vector3[] waypoints, float speed, GlacierMats mats)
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

        Material bodyMat = darkVariant ? mats.enemyGlacier : mats.enemyFrost;
        CreateMeshChild(enemy.transform, "BodyCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.36f, 0f), new Vector3(1.16f, 0.68f, 1.16f), bodyMat);

        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(enemy.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.46f), new Vector3(0.22f, 0.20f, 0.16f), mats.eyeGlow);
            CreateMeshChild(enemy.transform, $"Pupil_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.24f, 0.42f, -0.53f), new Vector3(0.10f, 0.12f, 0.08f), mats.eyeDark);
            CreateMeshChild(enemy.transform, $"FrostHorn_{side}", PrimitiveType.Cube,
                new Vector3(side * 0.58f, 0.44f, 0f), new Vector3(0.22f, 0.30f, 0.22f), mats.crystalIceBlue)
                .transform.localRotation = Quaternion.Euler(0f, 0f, side * 34f);
        }

        // Forgiving stompable "Enemy Head" cap
        GameObject head = new GameObject("Head");
        head.transform.SetParent(enemy.transform, false);
        head.tag = "Enemy Head";
        BoxCollider headCol = head.AddComponent<BoxCollider>();
        headCol.isTrigger = false;
        headCol.size = new Vector3(1.32f, 0.36f, 1.32f);
        headCol.center = new Vector3(0f, 0.80f, 0f);

        CreateMeshChild(head.transform, "StompCapVisual", PrimitiveType.Cylinder,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.96f, 0.11f, 0.96f), mats.enemyHeadCap);
    }

    private static void CreateRotatingFrostGantry(Transform parent, string name, Vector3 basePos, float armLength, float speedY, GlacierMats mats, GlacierMeshes meshes)
    {
        hazardCount++;
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = basePos;

        CreateMeshChild(root.transform, "HubPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.35f, 0f), new Vector3(0.68f, 0.35f, 0.68f), mats.runeMarble);
        CreateCustomMeshChild(root.transform, "HubCrystal", meshes.crystalShard,
            new Vector3(0f, 1.05f, 0f), new Vector3(0.42f, 0.60f, 0.42f), mats.hazardCore);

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
            GameObject arm = new GameObject($"FrostBlade_{side}");
            arm.transform.SetParent(spinner.transform, false);
            arm.transform.localPosition = new Vector3(side * (armLength * 0.5f), 0f, 0f);
            arm.tag = "Traps";

            BoxCollider col = arm.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(armLength, 0.36f, 0.34f);

            CreateMeshChild(arm.transform, "Beam", PrimitiveType.Cube,
                Vector3.zero, new Vector3(armLength, 0.24f, 0.24f), mats.hazardIceCrimson);
            GameObject tip = CreateCustomMeshChild(arm.transform, "BladeTip", meshes.crystalShard,
                new Vector3(side * (armLength * 0.46f), 0f, 0f), new Vector3(0.32f, 0.48f, 0.32f), mats.hazardCore);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * side);
        }
    }

    private static void CreateSlidingStalactiteHazard(Transform parent, string name, Vector3[] waypoints, float speed, GlacierMats mats, GlacierMeshes meshes)
    {
        hazardCount++;
        GameObject rig = new GameObject(name + "_Rig");
        rig.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(rig.transform, waypoints);

        GameObject blade = new GameObject(name);
        blade.transform.SetParent(rig.transform);
        blade.transform.position = waypoints[0];
        blade.tag = "Traps";

        BoxCollider col = blade.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.82f, 1.85f, 0.82f);

        WaypointFollower wf = blade.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(wf, wpObjs, speed);

        GameObject meshObj = CreateCustomMeshChild(blade.transform, "StalactiteBlade", meshes.stalactiteBlade,
            Vector3.zero, new Vector3(0.80f, 1.35f, 0.80f), mats.hazardIceCrimson);
        meshObj.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        CreateCustomMeshChild(blade.transform, "CoreWarning", meshes.torusRing,
            new Vector3(0f, 0.15f, 0f), new Vector3(0.56f, 0.56f, 0.56f), mats.hazardCore)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // -------------------------------------------------------------------------
    // OFF-LANE PROPS
    // -------------------------------------------------------------------------
    private static void PlaceIceSpireProp(Transform parent, Vector3 basePos, float radius, float height, Material mat, GlacierMeshes meshes)
    {
        GameObject spire = CreateCustomMeshChild(parent, "IceSpire_OffLane", meshes.jaggedSpire,
            basePos, new Vector3(radius, height, radius), mat);
        spire.transform.localRotation = Quaternion.Euler(0f, (basePos.x * 11f + basePos.z * 7f) % 360f, 0f);
    }

    private static void PlaceIceButtressWall(Transform parent, Vector3 basePos, float radius, float height, GlacierMats mats, GlacierMeshes meshes)
    {
        GameObject wall = CreateCustomMeshChild(parent, "CavernButtress_OffLane", meshes.jaggedSpire,
            basePos, new Vector3(radius, height, radius), mats.spireIceDeep);
        wall.transform.localRotation = Quaternion.Euler(0f, basePos.z * 5f, 0f);
        PlaceCrystalCluster(parent, basePos + new Vector3(basePos.x < 0 ? 2.6f : -2.6f, 1.5f, 0f), 1.9f, mats.crystalCyan, meshes);
    }

    private static void PlaceHangingStalactite(Transform parent, Vector3 topPos, float scale, Material mat, GlacierMeshes meshes)
    {
        GameObject st = CreateCustomMeshChild(parent, "HangingStalactite_OffLane", meshes.stalactiteBlade,
            topPos, new Vector3(scale * 0.58f, scale * 1.45f, scale * 0.58f), mat);
        st.transform.localRotation = Quaternion.Euler(180f, topPos.z * 6f, 0f);
    }

    private static void PlaceCrystalCluster(Transform parent, Vector3 pos, float scale, Material mat, GlacierMeshes meshes)
    {
        GameObject cluster = new GameObject("FrostCrystalCluster");
        cluster.transform.SetParent(parent);
        cluster.transform.position = pos;
        cluster.transform.localScale = Vector3.one * scale;

        GameObject main = CreateCustomMeshChild(cluster.transform, "ShardMain", meshes.crystalShard,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.42f, 0.90f, 0.42f), mat);
        main.transform.localRotation = Quaternion.Euler(7f, 20f, -6f);

        GameObject s1 = CreateCustomMeshChild(cluster.transform, "ShardSide1", meshes.crystalShard,
            new Vector3(0.26f, 0.34f, 0.14f), new Vector3(0.26f, 0.54f, 0.26f), mat);
        s1.transform.localRotation = Quaternion.Euler(-14f, 45f, 22f);

        GameObject s2 = CreateCustomMeshChild(cluster.transform, "ShardSide2", meshes.crystalShard,
            new Vector3(-0.24f, 0.28f, -0.14f), new Vector3(0.24f, 0.46f, 0.24f), mat);
        s2.transform.localRotation = Quaternion.Euler(16f, -26f, -24f);
    }

    private static void PlaceFrostLantern(Transform parent, Vector3 basePos, Material glowMat, GlacierMats mats, GlacierMeshes meshes)
    {
        GameObject post = new GameObject("FrostLantern");
        post.transform.SetParent(parent);
        post.transform.position = basePos;

        CreateCustomMeshChild(post.transform, "Post", meshes.hexPrismPillar,
            new Vector3(0f, 1.05f, 0f), new Vector3(0.18f, 1.05f, 0.18f), mats.glacialRock);
        GameObject gem = CreateCustomMeshChild(post.transform, "LanternCrystal", meshes.crystalShard,
            new Vector3(0f, 1.38f, 0f), new Vector3(0.26f, 0.38f, 0.26f), glowMat);
        AddAmbientSpin(gem, new Vector3(0f, 48f, 0f), 0.08f);
    }

    private static void PlaceFlankingMoonObelisk(Transform parent, Vector3 basePos, float height, Material crystalMat, GlacierMats mats, GlacierMeshes meshes)
    {
        GameObject ob = new GameObject("MoonObelisk_OffLane");
        ob.transform.SetParent(parent);
        ob.transform.position = basePos;

        CreateCustomMeshChild(ob.transform, "ObeliskBody", meshes.moonObelisk,
            Vector3.zero, new Vector3(0.76f, height, 0.76f), mats.runeMarble);
        GameObject tip = CreateCustomMeshChild(ob.transform, "TipCrystal", meshes.crystalShard,
            new Vector3(0f, height + 0.56f, 0f), new Vector3(0.50f, 0.78f, 0.50f), crystalMat);
        AddAmbientSpin(tip, new Vector3(0f, 54f, 0f), 0.12f);
    }

    // -------------------------------------------------------------------------
    // ATMOSPHERE, LIGHTING, VISTA, PARTICLES, HUD, AUDIO, CAMERA, PLAYER
    // -------------------------------------------------------------------------
    private static void SetupAtmosphereAndLighting(GlacierMats mats)
    {
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.36f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.24f, 0.44f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.13f, 0.28f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.13f, 0.25f, 0.46f);
        RenderSettings.fogDensity = 0.0066f;

        // Crisp cool silver moonlight casting clean soft shadows without blowing out snow highlights
        GameObject moonObj = new GameObject("Directional Light");
        Light moon = moonObj.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.86f, 0.93f, 1.00f);
        moon.intensity = 0.92f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.68f;
        moonObj.transform.rotation = Quaternion.Euler(34f, -20f, 0f);
        RenderSettings.sun = moon;

        // Cold glacier cyan rim fill (no shadows) for crisp specular ice facets
        GameObject rimObj = new GameObject("GlacierCyanRimFill");
        Light rim = rimObj.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.color = new Color(0.36f, 0.68f, 0.96f);
        rim.intensity = 0.28f;
        rim.shadows = LightShadows.None;
        rimObj.transform.rotation = Quaternion.Euler(20f, 152f, 0f);
    }

    private static void BuildDistantGlacierVista(Transform parent, GlacierMats mats, GlacierMeshes meshes)
    {
        Transform vista = NewGroup("DistantGlacierPeaks", parent);

        Vector3[] peakPositions =
        {
            new Vector3(-66f, -12f, 48f),
            new Vector3(68f, -12f, 60f),
            new Vector3(-80f, -10f, 128f),
            new Vector3(84f, -10f, 146f),
            new Vector3(-60f, -10f, 224f),
            new Vector3(62f, -10f, 232f),
            new Vector3(-34f, -14f, 276f),
            new Vector3(36f, -14f, 280f)
        };
        float[] peakScales = { 28f, 32f, 38f, 36f, 42f, 40f, 44f, 42f };

        for (int i = 0; i < peakPositions.Length; i++)
        {
            float s = peakScales[i];
            Vector3 pScale = new Vector3(s * 0.65f, s * 1.45f, s * 0.62f);
            GameObject peak = CreateCustomMeshChild(vista, $"GlacierPeak_{i}", meshes.jaggedSpire,
                peakPositions[i], pScale, mats.distantSpire);
            peak.transform.localRotation = Quaternion.Euler(0f, i * 41f, 0f);

            GameObject cap = CreateCustomMeshChild(vista, $"PeakSnowCap_{i}", meshes.spireSnowCap,
                peakPositions[i], pScale, mats.distantSpireCap);
            cap.transform.localRotation = Quaternion.Euler(0f, i * 41f, 0f);
        }
    }

    private static void CreateTwinklingStarParticles(Transform parent, GlacierMats mats)
    {
        GameObject psObj = new GameObject("TwinklingStarParticles");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 34f, 118f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 8.0f);
        main.startSpeed = 0.05f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.84f, 0.94f, 1.00f, 0.95f),
            new Color(1.00f, 0.98f, 0.86f, 0.95f));
        main.maxParticles = 180;

        var emission = ps.emission;
        emission.rateOverTime = 26f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(170f, 26f, 260f);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.EaseInOut(0f, 0.1f, 0.5f, 1.0f));

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = CreateStarOctaMesh();
        renderer.sharedMaterial = mats.crystalSilver;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void CreateFrostDustParticles(Transform parent, GlacierMats mats)
    {
        GameObject psObj = new GameObject("FrostDustFlurries");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 6.5f, 102f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 7.5f;
        main.startSpeed = 0.65f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.76f, 0.94f, 1.00f, 0.78f),
            new Color(1.00f, 1.00f, 1.00f, 0.78f));
        main.maxParticles = 150;

        var emission = ps.emission;
        emission.rateOverTime = 20f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 18f, 210f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.40f, -0.15f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);

        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mats.snowPack;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Level05HudController BuildHud(Font pixelFont, out Text coinsText)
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
            new Color(1.00f, 0.90f, 0.42f, 1f), TextAnchor.MiddleLeft);
        RectTransform cRt = coinsText.rectTransform;
        cRt.anchorMin = Vector2.zero;
        cRt.anchorMax = Vector2.one;
        cRt.offsetMin = new Vector2(16f, 0f);
        cRt.offsetMax = new Vector2(-12f, 0f);

        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(520f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 · Moonlit Ice Shelf", pixelFont, 13,
            new Color(0.72f, 0.94f, 1.00f, 1f), TextAnchor.MiddleCenter);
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
        prt.sizeDelta = new Vector2(980f, 96f);

        Text shadow = CreateUiText(popupRoot.transform, "PopupShadow", "", pixelFont, 32,
            new Color(0.03f, 0.06f, 0.16f, 0f), TextAnchor.MiddleCenter);
        shadow.rectTransform.anchorMin = Vector2.zero;
        shadow.rectTransform.anchorMax = Vector2.one;
        shadow.rectTransform.anchoredPosition = new Vector2(4f, -4f);

        Text main = CreateUiText(popupRoot.transform, "PopupText", "", pixelFont, 32,
            new Color(0.72f, 0.94f, 1.00f, 0f), TextAnchor.MiddleCenter);
        main.rectTransform.anchorMin = Vector2.zero;
        main.rectTransform.anchorMax = Vector2.one;
        main.rectTransform.anchoredPosition = Vector2.zero;

        Level05HudController hud = canvasObj.AddComponent<Level05HudController>();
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
        pill.GetComponent<Image>().color = new Color(0.04f, 0.09f, 0.22f, 0.74f);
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
        cam.backgroundColor = new Color(0.06f, 0.14f, 0.30f, 1f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 950f;
        cam.depth = 0f;

        camObj.AddComponent<AudioListener>();

        // Slightly lower horizon-hugging framing so the giant full silver moon & blue-ice spires shine overhead
        Vector3 offset = new Vector3(0f, 4.6f, -9.8f);
        float lookHeight = 2.0f;

        DimCameraFollow follow = camObj.AddComponent<DimCameraFollow>();
        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("followOffset").vector3Value = offset;
        so.FindProperty("lookAheadDistance").floatValue = 3.2f;
        so.FindProperty("lookAtHeight").floatValue = lookHeight;
        so.FindProperty("positionSmoothTime").floatValue = 0.16f;
        so.FindProperty("rotationSmoothSpeed").floatValue = 8f;
        so.FindProperty("maxLeadSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();

        Vector3 startAnchor = player.transform.position;
        camObj.transform.position = startAnchor + offset;
        camObj.transform.rotation = Quaternion.LookRotation(
            (startAnchor + Vector3.up * lookHeight) - camObj.transform.position,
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

        Level05CheckpointRespawner respawner = player.AddComponent<Level05CheckpointRespawner>();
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

        Level05TriggerEvent evt = obj.AddComponent<Level05TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = zoneTitle;
        so.FindProperty("popupMessage").stringValue = popup;
        so.FindProperty("popupColor").colorValue = color;
        so.FindProperty("popupDuration").floatValue = 2.6f;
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
            "Assets/Scenes/Level06.unity",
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
                Debug.LogWarning($"[Level05GlacierBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level05GlacierBuilder] Updated EditorBuildSettings: Level05 at index 5, Level06 at index 6, EndScreen at index 7.");
    }

    private static void CaptureVerificationScreenshots(GameObject player)
    {
        Directory.CreateDirectory(ScreenshotDir);

        GameObject camObj = new GameObject("_TempVerifyCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 750f;

        RenderShot(cam, "01_zone1_spawn_sightline.png",
            player.transform.position + new Vector3(0f, 4.6f, -9.8f),
            new Vector3(0f, 2.0f, 10.0f));

        RenderShot(cam, "01b_zone1_dual_lane_split.png",
            new Vector3(0f, 6.4f, 6.0f),
            new Vector3(0f, 1.0f, 20.0f));

        RenderShot(cam, "02_zone2_glazed_spires.png",
            new Vector3(13.5f, 12.2f, 34.0f),
            new Vector3(0.0f, 4.8f, 56.0f));

        RenderShot(cam, "03_zone3_ice_cavern_checkpoint.png",
            new Vector3(0.0f, 11.4f, 69.8f),
            new Vector3(0.0f, 6.4f, 84.0f));

        RenderShot(cam, "04_zone4_frozen_lake_and_branch.png",
            new Vector3(-4.0f, 12.4f, 104.0f),
            new Vector3(4.5f, 1.2f, 130.0f));

        RenderShot(cam, "04b_secret_icy_snail_closeup.png",
            new Vector3(9.4f, 6.2f, 129.8f),
            new Vector3(13.5f, 4.7f, 134.2f));

        RenderShot(cam, "05_zone5_starlight_summit_moon.png",
            new Vector3(0.0f, 11.2f, 182.0f),
            new Vector3(0.0f, 9.2f, 198.0f));

        RenderShot(cam, "06_overview_panoramic.png",
            new Vector3(-86f, 54f, 76f),
            new Vector3(2.0f, 5.0f, 102.0f));

        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level05GlacierBuilder] Captured 8 verification screenshots to {ScreenshotDir}");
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
    // AUTOMATED VALIDATION (Jump Reach, Sightlines, Unified Lake, Z-Fighting)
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

            if (t.name.Contains("_OffLane") && Mathf.Abs(t.position.x) < 3.4f && t.position.z > 0f && t.position.z < 200f)
            {
                blockers++;
                validationErrors++;
                log.Add($"FAIL Sightline off-lane prop encroaching center: {t.name} at x={t.position.x:F2}");
            }
        }
        log.Add(blockers == 0 ? "OK Sightline Audit: 0 obstructions in central 40% corridor." : $"FAIL Sightline Audit: {blockers} issues.");
    }

    private static void AuditUnifiedLake(Transform worldRoot, List<string> log)
    {
        int lakeCount = 0;
        bool yOk = true;
        foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("FrozenGlacierLake"))
            {
                lakeCount++;
                if (Mathf.Abs(t.position.y - LakePlaneY) > 0.001f)
                {
                    yOk = false;
                }
            }
        }
        if (lakeCount == 1 && yOk)
        {
            log.Add($"OK Unified Lake Audit: 1 continuous FrozenGlacierLake at Y={LakePlaneY:F2}m.");
        }
        else
        {
            validationErrors++;
            log.Add($"FAIL Unified Lake Audit: count={lakeCount}, yOk={yOk}");
        }
    }

    private static void AuditDeckOverlays(Transform worldRoot, List<string> log)
    {
        int checkedCount = 0;
        int badCount = 0;
        foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("Overlay") || t.name.Contains("Inlay") || t.name.Contains("RunicCore") || t.name.Contains("IceStar"))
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
    // MATERIALS (DimToon, DimToonSoft, DniproMoonSky, FrozenGlacierLake)
    // -------------------------------------------------------------------------
    private static GlacierMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/DniproMoonSky");
        Shader lake = Shader.Find("PlayTime3D/FrozenGlacierLake");

        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/DniproMoonSky");
        if (lake == null) throw new InvalidOperationException("Missing shader PlayTime3D/FrozenGlacierLake");

        GlacierMats m = new GlacierMats();

        m.skybox = SaveMat("DniproMoonSky", sky, mat =>
        {
            mat.SetColor("_ZenithColor", new Color(0.01f, 0.04f, 0.14f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.04f, 0.12f, 0.30f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.14f, 0.29f, 0.52f, 1f));
            mat.SetColor("_HorizonGlowColor", new Color(0.40f, 0.60f, 0.84f, 1f));
            mat.SetColor("_NadirColor", new Color(0.01f, 0.03f, 0.10f, 1f));
            mat.SetColor("_MoonColor", new Color(0.95f, 0.98f, 1.00f, 1f));
            mat.SetColor("_MoonCraterColor", new Color(0.68f, 0.77f, 0.90f, 1f));
            mat.SetColor("_MoonHaloColor", new Color(0.44f, 0.68f, 0.96f, 1f));
            mat.SetVector("_MoonDirection", MoonDirVec);
            mat.SetFloat("_MoonCosRadius", 0.9962f);
            mat.SetFloat("_StarDensity", 0.950f);
        });

        m.frozenLake = SaveMat("FrozenGlacierLake", lake, mat =>
        {
            mat.SetColor("_DeepIceColor", new Color(0.05f, 0.16f, 0.36f, 1f));
            mat.SetColor("_SurfaceIceColor", new Color(0.24f, 0.52f, 0.78f, 1f));
            mat.SetColor("_FrostRidgeColor", new Color(0.74f, 0.88f, 0.98f, 1f));
            mat.SetColor("_MoonReflectionColor", new Color(0.84f, 0.94f, 1.00f, 1f));
            mat.SetVector("_MoonDirection", MoonDirVec);
            mat.SetFloat("_PlateScale", 0.16f);
            mat.SetFloat("_SparkleStrength", 0.90f);
            mat.SetColor("_FogColor", new Color(0.13f, 0.25f, 0.46f, 1f));
            mat.SetFloat("_FogDensity", 0.0066f);
        });

        m.glacialRock = MakeToonMat("GlacialRock", toon, new Color(0.20f, 0.30f, 0.46f), new Color(0.09f, 0.14f, 0.26f), 0.020f, 0.24f);
        m.glacialRockDark = MakeToonMat("GlacialRockDark", toon, new Color(0.13f, 0.21f, 0.34f), new Color(0.06f, 0.10f, 0.20f), 0.022f, 0.20f);
        m.iceDeck = MakeToonMat("IceDeck", toon, new Color(0.24f, 0.62f, 0.90f), new Color(0.11f, 0.32f, 0.58f), 0.016f, 0.70f);
        m.iceDeckDeep = MakeToonMat("IceDeckDeep", toon, new Color(0.18f, 0.46f, 0.76f), new Color(0.08f, 0.24f, 0.46f), 0.018f, 0.56f);
        m.iceTrim = MakeToonMat("IceTrim", toon, new Color(0.46f, 0.68f, 0.88f), new Color(0.24f, 0.40f, 0.64f), 0.0f, 0.36f);
        m.snowPack = MakeToonMat("SnowPack", toon, new Color(0.68f, 0.79f, 0.92f), new Color(0.32f, 0.46f, 0.68f), 0.014f, 0.20f);
        m.snowEdge = MakeToonMat("SnowEdge", toon, new Color(0.44f, 0.60f, 0.80f), new Color(0.20f, 0.34f, 0.54f), 0.018f, 0.24f);

        m.spireIceBright = MakeToonMat("SpireIceBright", toon, new Color(0.34f, 0.68f, 0.94f), new Color(0.14f, 0.34f, 0.62f), 0.018f, 0.72f);
        m.spireIceDeep = MakeToonMat("SpireIceDeep", toon, new Color(0.18f, 0.44f, 0.78f), new Color(0.07f, 0.20f, 0.44f), 0.020f, 0.62f);
        m.crystalSilver = MakeSoftGlowMat("CrystalSilver", toonSoft, new Color(0.76f, 0.90f, 1.00f), 0.35f);
        m.crystalIceBlue = MakeToonMat("CrystalIceBlue", toon, new Color(0.28f, 0.72f, 0.98f), new Color(0.12f, 0.34f, 0.66f), 0.016f, 0.78f);
        m.crystalCyan = MakeToonMat("CrystalCyan", toon, new Color(0.22f, 0.84f, 0.96f), new Color(0.08f, 0.40f, 0.64f), 0.016f, 0.72f);
        m.crystalMagenta = MakeToonMat("CrystalMagenta", toon, new Color(0.78f, 0.46f, 0.98f), new Color(0.38f, 0.18f, 0.60f), 0.016f, 0.64f);
        m.crystalGold = MakeSoftGlowMat("CrystalGold", toonSoft, new Color(1.00f, 0.86f, 0.36f), 0.38f);
        m.checkpointDormant = MakeToonMat("CheckpointDormant", toon, new Color(0.30f, 0.60f, 0.86f), new Color(0.12f, 0.28f, 0.52f), 0.012f, 0.45f);

        m.pysankaClay = MakeToonMat("PysankaClay", toon, new Color(0.96f, 0.72f, 0.26f), new Color(0.56f, 0.34f, 0.12f), 0.014f, 0.42f);
        m.pysankaGold = MakeSoftGlowMat("PysankaGold", toonSoft, new Color(1.00f, 0.84f, 0.28f), 0.34f);
        m.runeMarble = MakeToonMat("RuneMarble", toon, new Color(0.56f, 0.68f, 0.84f), new Color(0.26f, 0.38f, 0.58f), 0.018f, 0.34f);
        m.moonSilver = MakeSoftGlowMat("MoonSilver", toonSoft, new Color(0.86f, 0.94f, 1.00f), 0.44f);
        m.portalGlow = MakeSoftGlowMat("PortalGlow", toonSoft, new Color(0.46f, 0.86f, 1.00f), 0.50f);

        m.hazardIceCrimson = MakeToonMat("HazardIceCrimson", toon, new Color(0.90f, 0.20f, 0.44f), new Color(0.46f, 0.07f, 0.22f), 0.018f, 0.66f);
        m.hazardCore = MakeSoftGlowMat("HazardCore", toonSoft, new Color(1.00f, 0.40f, 0.60f), 0.46f);
        m.enemyFrost = MakeToonMat("EnemyFrost", toon, new Color(0.22f, 0.46f, 0.82f), new Color(0.09f, 0.20f, 0.44f), 0.020f, 0.46f);
        m.enemyGlacier = MakeToonMat("EnemyGlacier", toon, new Color(0.46f, 0.26f, 0.74f), new Color(0.20f, 0.10f, 0.38f), 0.020f, 0.46f);
        m.enemyHeadCap = MakeToonMat("EnemyHeadCap", toon, new Color(0.96f, 0.84f, 0.28f), new Color(0.60f, 0.44f, 0.12f), 0.016f, 0.38f);
        m.eyeDark = MakeToonMat("EyeDark", toon, new Color(0.06f, 0.08f, 0.16f), new Color(0.02f, 0.03f, 0.08f), 0.0f, 0.20f);
        m.eyeGlow = MakeSoftGlowMat("EyeGlow", toonSoft, new Color(0.86f, 0.98f, 1.00f), 0.42f);

        m.snailShell = MakeToonMat("SnailShellIce", toon, new Color(0.32f, 0.74f, 0.98f), new Color(0.14f, 0.36f, 0.68f), 0.016f, 0.78f);
        m.snailBody = MakeToonMat("SnailBodyFrost", toon, new Color(0.86f, 0.94f, 1.00f), new Color(0.50f, 0.64f, 0.84f), 0.014f, 0.30f);
        m.distantSpire = MakeToonMat("DistantSpire", toon, new Color(0.12f, 0.24f, 0.44f), new Color(0.05f, 0.11f, 0.24f), 0.0f, 0.18f);
        m.distantSpireCap = MakeToonMat("DistantSpireCap", toon, new Color(0.58f, 0.76f, 0.94f), new Color(0.28f, 0.44f, 0.68f), 0.0f, 0.28f);

        return m;
    }

    private static Material MakeToonMat(string name, Shader shader, Color baseCol, Color shadowCol, float outlineWidth, float specularStrength = 0.25f)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetColor("_RimColor", new Color(0.82f, 0.94f, 1.00f, 0.78f));
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimStrength", 0.52f);
            mat.SetFloat("_RampThreshold", 0.06f);
            mat.SetFloat("_RampSmoothness", 0.06f);
            mat.SetFloat("_SpecularStrength", specularStrength);
            mat.SetFloat("_SpecularSize", 0.10f);
            mat.SetColor("_OutlineColor", new Color(0.06f, 0.14f, 0.28f, 1f));
            mat.SetFloat("_OutlineWidth", outlineWidth);
        });
    }

    private static Material MakeSoftGlowMat(string name, Shader shader, Color baseCol, float rimStrength)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", baseCol * 0.78f);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.92f, 0.98f, 1.00f, 0.9f));
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);
        });
    }

    private static Material SaveMat(string name, Shader shader, Action<Material> configure)
    {
        string path = $"{MaterialsDir}/{name}.mat";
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
        configure?.Invoke(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // -------------------------------------------------------------------------
    // PROCEDURAL GLACIER MESHES (Assets/Models/Level05/)
    // -------------------------------------------------------------------------
    private static GlacierMeshes CreateOrLoadMeshes()
    {
        GlacierMeshes m = new GlacierMeshes
        {
            hexPrismPillar = SaveMesh("HexPrismPillar", BuildTaperedHexPrism),
            jaggedSpire = SaveMesh("JaggedIceSpire", BuildJaggedSpireMesh),
            spireSnowCap = SaveMesh("SpireSnowCap", BuildSpireSnowCapMesh),
            beveledIceFloe = SaveMesh("BeveledIceFloe", BuildBeveledIceFloeMesh),
            stalactiteBlade = SaveMesh("StalactiteBlade", BuildStalactiteBladeMesh),
            crystalShard = SaveMesh("CrystalShard", BuildCrystalShardMesh),
            pysankaEgg = SaveMesh("PysankaEgg", BuildPysankaEggMesh),
            torusRing = SaveMesh("TorusRing", () => BuildTorusMesh(0.85f, 0.12f, 20, 10)),
            icySnailShell = SaveMesh("IcySnailShell", BuildSnailShellMesh),
            moonObelisk = SaveMesh("MoonObelisk", BuildMoonObeliskMesh),
            starParticle = SaveMesh("StarParticle", CreateStarOctaMesh)
        };
        return m;
    }

    private static Mesh SaveMesh(string name, Func<Mesh> generator)
    {
        string path = $"{ModelsDir}/{name}.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            return existing;
        }
        Mesh m = generator();
        m.name = name;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static Mesh BuildTaperedHexPrism()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 6;
        Vector3[] top = new Vector3[sides];
        Vector3[] bot = new Vector3[sides];
        Vector3 tip = new Vector3(0f, -1.0f, 0f);

        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float r = i % 2 == 0 ? 1.0f : 0.90f;
            top[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            bot[i] = new Vector3(Mathf.Cos(a) * r * 0.48f, -0.68f, Mathf.Sin(a) * r * 0.48f);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, Vector3.zero, top[n], top[i]);
            AddFlatTri(verts, tris, top[i], top[n], bot[n]);
            AddFlatTri(verts, tris, top[i], bot[n], bot[i]);
            AddFlatTri(verts, tris, bot[i], bot[n], tip);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildJaggedSpireMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 7;
        Vector3 tip = new Vector3(0.06f, 1.0f, -0.04f);
        Vector3[] mid = new Vector3[sides];
        Vector3[] baseRing = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float rBase = 0.92f + 0.14f * Mathf.Sin(i * 2.1f);
            float rMid = 0.44f + 0.10f * Mathf.Cos(i * 1.7f);
            float yMid = 0.42f + 0.08f * Mathf.Sin(i * 3.1f);
            baseRing[i] = new Vector3(Mathf.Cos(a) * rBase, 0f, Mathf.Sin(a) * rBase);
            mid[i] = new Vector3(Mathf.Cos(a) * rMid, yMid, Mathf.Sin(a) * rMid);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, mid[i], mid[n], baseRing[n]);
            AddFlatTri(verts, tris, mid[i], baseRing[n], baseRing[i]);
            AddFlatTri(verts, tris, tip, mid[n], mid[i]);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildSpireSnowCapMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 7;
        Vector3 tip = new Vector3(0.06f, 1.005f, -0.04f);
        Vector3[] capBase = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float rMid = 0.44f + 0.10f * Mathf.Cos(i * 1.7f);
            float yMid = 0.42f + 0.08f * Mathf.Sin(i * 3.1f);
            Vector3 midPt = new Vector3(Mathf.Cos(a) * rMid, yMid, Mathf.Sin(a) * rMid);
            // Jagged snow line between t=0.22..0.38 along exact spire slope from mid->tip (flush, ZERO overhang!)
            float t = 0.28f + 0.09f * Mathf.Cos(i * 2.5f);
            Vector3 pt = Vector3.Lerp(midPt, tip, t);
            // Tiny radial push (+0.8%) so snow cap sits cleanly over the peak without Z-fighting
            capBase[i] = new Vector3(pt.x * 1.008f, pt.y, pt.z * 1.008f);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, tip, capBase[n], capBase[i]);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildBeveledIceFloeMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 8;
        Vector3[] top = new Vector3[sides];
        Vector3[] mid = new Vector3[sides];
        Vector3[] bot = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides + Mathf.PI / 8f;
            float r = 1.0f;
            top[i] = new Vector3(Mathf.Cos(a) * r * 0.92f, 0f, Mathf.Sin(a) * r * 0.92f);
            mid[i] = new Vector3(Mathf.Cos(a) * r * 1.04f, -0.32f, Mathf.Sin(a) * r * 1.04f);
            bot[i] = new Vector3(Mathf.Cos(a) * r * 0.56f, -1.0f, Mathf.Sin(a) * r * 0.56f);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, Vector3.zero, top[n], top[i]);
            AddFlatTri(verts, tris, top[i], top[n], mid[n]);
            AddFlatTri(verts, tris, top[i], mid[n], mid[i]);
            AddFlatTri(verts, tris, mid[i], mid[n], bot[n]);
            AddFlatTri(verts, tris, mid[i], bot[n], bot[i]);
            AddFlatTri(verts, tris, new Vector3(0f, -1.0f, 0f), bot[i], bot[n]);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildStalactiteBladeMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int sides = 6;
        Vector3 tip = new Vector3(0f, 1.0f, 0f);
        Vector3[] upper = new Vector3[sides];
        Vector3[] lower = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float rx = Mathf.Cos(a) * 0.52f;
            float rz = Mathf.Sin(a) * 0.34f; // sharper blade cross-section
            upper[i] = new Vector3(rx * 0.72f, 0.36f, rz * 0.72f);
            lower[i] = new Vector3(rx, -0.58f, rz);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, tip, upper[n], upper[i]);
            AddFlatTri(verts, tris, upper[i], upper[n], lower[n]);
            AddFlatTri(verts, tris, upper[i], lower[n], lower[i]);
            AddFlatTri(verts, tris, new Vector3(0f, -0.58f, 0f), lower[i], lower[n]);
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
        Vector3 top = new Vector3(0f, 0.90f, 0f);
        Vector3 bot = new Vector3(0f, -0.75f, 0f);
        Vector3[] mid = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            mid[i] = new Vector3(Mathf.Cos(a) * 0.48f, 0.14f, Mathf.Sin(a) * 0.48f);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            AddFlatTri(verts, tris, top, mid[n], mid[i]);
            AddFlatTri(verts, tris, mid[i], mid[n], bot);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildPysankaEggMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rings = 8;
        int segs = 12;
        Vector3[][] grid = new Vector3[rings + 1][];
        for (int r = 0; r <= rings; r++)
        {
            float v = r / (float)rings;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi) * 0.65f;
            float eggTaper = Mathf.Lerp(0.68f, 1.04f, 1f - v);
            float rad = Mathf.Sin(phi) * 0.48f * eggTaper;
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
                float r = majorR + minorR * Mathf.Cos(phi);
                verts.Add(new Vector3(r * ct, r * st, minorR * Mathf.Sin(phi)));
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
            rings[s] = new Vector3[ringSegs];
            for (int j = 0; j < ringSegs; j++)
            {
                float phi = j * Mathf.PI * 2f / ringSegs;
                rings[s][j] = center + radial * (Mathf.Cos(phi) * tubeR) + Vector3.forward * (Mathf.Sin(phi) * tubeR * 1.15f);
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

    private static Mesh BuildMoonObeliskMesh()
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
            upper[i] = new Vector3(Mathf.Cos(a) * 0.36f, 0.84f, Mathf.Sin(a) * 0.36f);
            lower[i] = new Vector3(Mathf.Cos(a) * 0.68f, 0f, Mathf.Sin(a) * 0.68f);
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

    private static Mesh CreateStarOctaMesh()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        Vector3 px = new Vector3(0.5f, 0f, 0f), nx = new Vector3(-0.5f, 0f, 0f);
        Vector3 py = new Vector3(0f, 0.5f, 0f), ny = new Vector3(0f, -0.5f, 0f);
        Vector3 pz = new Vector3(0f, 0f, 0.5f), nz = new Vector3(0f, 0f, -0.5f);
        AddFlatTri(verts, tris, py, px, pz); AddFlatTri(verts, tris, py, pz, nx);
        AddFlatTri(verts, tris, py, nx, nz); AddFlatTri(verts, tris, py, nz, px);
        AddFlatTri(verts, tris, ny, pz, px); AddFlatTri(verts, tris, ny, nx, pz);
        AddFlatTri(verts, tris, ny, nz, nx); AddFlatTri(verts, tris, ny, px, nz);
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
