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
/// Restyles Level 2 into "Trypillian Riverlands &amp; Ruins" for Dim Time.
/// Built on the same stair as Level 1 (Sunlit Meadow Glade) and Level 3
/// (Aurora Sun Peaks): DimToon clay/ivory Trypillian architecture, toon river
/// rocks, volumetric-feel turquoise river channels, beaver-dam log rafts,
/// rotating hazard gantries, stompable Sun Masks, a checkpoint shrine and a
/// white-water solar waterfall finish portal into Level 3.
///
/// Original Level 2 (a 36-object proof-of-concept) is replaced wholesale, but
/// the build-index contract is kept: EditorBuildSettings stays
/// StartScreen -> Level01 -> Level02 -> Level03 -> EndScreen.
/// </summary>
public static class Level02TrypillianRiverlandsBuilder
{
    private const string ScenePath = "Assets/Scenes/Level02.unity";
    private const string ModelsDir = "Assets/Models/Level02";
    private const string MaterialsDir = "Assets/Materials/Level02";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string GripMaterialPath = "Assets/Physics Material/RiverGrip.physicMaterial";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";
    private const string MusicTrackPath = "Assets/Music Tracks/Zephyr.wav";
    private const string CheckpointSfxPath = "Assets/CasualGameSounds/DM-CGS-18.wav";
    private const string SecretSfxPath = "Assets/CasualGameSounds/DM-CGS-26.wav";
    private const string RespawnSfxPath = "Assets/CasualGameSounds/DM-CGS-14.wav";
    private const string ScreenshotDir = "/Users/dmytro/development/unity/ThreeDGameProject/Logs/level02_views";
    private const int GroundLayer = 6;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;
    private const float MaxAllowedJumpGap = 3.6f;
    private static readonly Vector3 CameraFollowOffset = new Vector3(0f, 2.5f, -4.5f);
    private const float CameraLookAtHeight = 0.85f;
    private const float CameraLookAheadDistance = 3.2f;
    private const float CameraFieldOfView = 60f;
    private const float RiverSurfaceY = -1.8f;
    private const float DeckOverlayOffset = 0.03f;
    private static int collectibleCount;
    private static int enemyCount;
    private static int hazardCount;
    private static int movingPlatformCount;
    private static int validationErrors;
    private static int sightlineErrors;
    private static int occlusionErrors;
    private static readonly List<PlatformRecord> allPlatforms = new List<PlatformRecord>();
    private static Mesh sharedRiverGridMesh;
    private static readonly Vector3[] SightlineSamples =
    {
        // Zone 1: Riverbank Entrance
        new Vector3(0f, 0.62f, 0f),
        new Vector3(0f, 0.62f, 8.6f),
        new Vector3(0f, 0.62f, 14.2f),
        new Vector3(0f, 0.77f, 19.6f),
        new Vector3(0f, 1.07f, 25.4f),
        new Vector3(0f, 1.52f, 32.2f),
        // Zone 2: Trypillian Clay Ruins (outer-west helix, zero overhang over lower steps)
        new Vector3(0f, 1.82f, 39.6f),
        new Vector3(5.9f, 2.10f, 40.0f),
        new Vector3(7.6f, 2.37f, 44.0f),
        new Vector3(11.2f, 2.97f, 50.0f),
        new Vector3(9.4f, 3.57f, 56.6f),
        new Vector3(3.6f, 4.17f, 60.0f),
        new Vector3(-3.6f, 4.77f, 59.0f),
        new Vector3(-9.4f, 5.37f, 61.2f),
        new Vector3(-15.4f, 5.97f, 62.6f),
        new Vector3(-21.6f, 6.57f, 64.0f),
        new Vector3(-20.0f, 6.74f, 70.0f),
        new Vector3(-13.8f, 6.92f, 70.0f),
        new Vector3(-8.2f, 7.09f, 67.2f),
        // Zone 3: Beaver-Dam Rapids & Checkpoint Shrine
        new Vector3(-2.2f, 7.30f, 66.2f),
        new Vector3(2.4f, 7.22f, 68.0f),
        new Vector3(0f, 7.27f, 74.0f),
        new Vector3(0f, 7.47f, 80.6f),
        new Vector3(0f, 7.62f, 88.6f),
        new Vector3(0f, 8.02f, 96.6f),
        // Zone 4: Sunken Temple Plaza & Secret Branch
        new Vector3(0f, 8.42f, 104.2f),
        new Vector3(0f, 8.97f, 110.6f),
        new Vector3(0f, 9.52f, 119.0f),
        new Vector3(2.1f, 10.02f, 126.8f),
        new Vector3(0f, 10.52f, 134.2f),
        new Vector3(7.6f, 9.72f, 116.6f),
        new Vector3(10.6f, 10.42f, 111.2f),
        new Vector3(12.4f, 11.12f, 105.4f),
        new Vector3(13.6f, 11.82f, 99.6f),
        // Zone 5: Solar Pillar Falls & Finish Arch
        new Vector3(0f, 10.92f, 141.2f),
        new Vector3(-3.4f, 11.52f, 146.2f),
        new Vector3(-0.6f, 12.02f, 151.0f),
        new Vector3(0f, 12.52f, 155.8f),
        new Vector3(0f, 13.02f, 160.6f),
        new Vector3(-2.8f, 13.57f, 165.6f),
        new Vector3(0f, 14.12f, 172.4f)
    };
    private const string Level2Root = "Level02_World";
    private struct RiverMats
    {
        public Material skybox;
        public Material sunGlow;
        public Material riverDeep;
        public Material riverLight;
        public Material riverWaterfall;
        public Material riverMist;
        public Material riverbankGrass;
        public Material riverbankGrassLight;
        public Material riverMoss;
        public Material riverRock;
        public Material riverRockWarm;
        public Material riverRockSunlit;
        public Material riverSandstone;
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
        public Material checkpointDormant;
        public Material enemySolar;
        public Material enemyRiver;
        public Material enemyHeadCap;
        public Material eyeDark;
        public Material eyeGlow;
        public Material hazardCrimson;
        public Material hazardCore;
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
        public Material pineGreen;
        public Material pineTrunk;
        public Material reedGreen;
        public Material lilyPad;
        public Material lilyFlower;
        public Material cedarShingle;
        public Material beaverFur;
        public Material beaverTail;
        public Material duckYellow;
        public Material duckBill;
    }
    private struct RiverMeshes
    {
        public Mesh cragIsland;
        public Mesh riverbankIsland;
        public Mesh pysankaEgg;
        public Mesh crystalOcta;
        public Mesh flutedPillar;
        public Mesh torusRing;
        public Mesh tryzub;
        public Mesh flagWave;
        public Mesh logBark;
        public Mesh riverRock;
        public Mesh mossyBoulder;
        public Mesh reedClump;
        public Mesh cedarRoof;
        public Mesh riverArchRib;
        public Mesh sunDial;
        public Mesh snailShell;
        public Mesh lilyPad;
        public Mesh duckBody;
    }
    private struct PlatformRecord
    {
        public string name;
        public Vector3 center;
        public float halfW;
        public float halfD;
        public float topY;
    }
    [MenuItem("Dim Time/Build Level 2 (Trypillian Riverlands & Ruins)")]
    public static void BuildLevel02()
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
            sightlineErrors = 0;
            occlusionErrors = 0;
            allPlatforms.Clear();
            EnsureDirectory(ModelsDir);
            EnsureDirectory(MaterialsDir);
            EnsureTagExists("Enemy Body");
            EnsureTagExists("Enemy Head");
            EnsureTagExists("Coin");
            EnsureTagExists("Traps");
            EnsureTagExists("Player");
            EnsureTagExists("MainCamera");
            RiverMeshes meshes = CreateOrLoadMeshes();
            RiverMats mats = CreateOrLoadMaterials();
            Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphereAndLighting(mats, meshes);
            Transform envRoot = NewGroup("Environment");
            Transform worldRoot = NewGroup("Level02_World");
            Transform riverRoot = NewGroup("RiverChannels", envRoot);
            Transform z1Root = NewGroup("Zone1_RiverbankEntrance", worldRoot);
            Transform z2Root = NewGroup("Zone2_TrypillianClayRuins", worldRoot);
            Transform z3Root = NewGroup("Zone3_BeaverDamRapids_CheckpointShrine", worldRoot);
            Transform z4Root = NewGroup("Zone4_SunkenTemplePlaza", worldRoot);
            Transform z4SecretRoot = NewGroup("Zone4_SecretBranch_RiverSnail", worldRoot);
            Transform z5Root = NewGroup("Zone5_SolarPillarFalls_FinishArch", worldRoot);
            Transform fxRoot = NewGroup("MorningMistAndMotes", envRoot);
            BuildRiverSystem(riverRoot, envRoot, mats, meshes);
            CreateAmbientMist(fxRoot, mats, meshes);
            CreateAmbientSunMotes(fxRoot);
            BuildDistantVista(envRoot, mats, meshes);
            // HUD, audio and opening title banner
            Level03HudController hud = BuildHud(pixelFont, out Text coinsText);
            AudioSource checkpointAudio = CreateSfxSource(worldRoot, "SFX_Checkpoint", CheckpointSfxPath, 0.72f);
            AudioSource secretAudio = CreateSfxSource(worldRoot, "SFX_SecretSnail", SecretSfxPath, 0.78f);
            AudioSource respawnAudio = CreateSfxSource(worldRoot, "SFX_Respawn", RespawnSfxPath, 0.60f);
            CreateBackgroundMusic();
            CreateZoneTrigger(worldRoot, "Z1_LevelTitleTrigger", new Vector3(0f, 1.4f, -2.6f), new Vector3(8.5f, 4.5f, 5.0f),
                "Zone 1 · Riverbank Entrance", "TRYPILLIAN RIVERLANDS", new Color(0.42f, 0.95f, 0.86f, 1f));
            // Player spawns on the riverbank entrance (grounded, facing the log rafts)
            GameObject player = InstantiateDimPlayer(new Vector3(0f, 0.62f, 0f), coinsText, respawnAudio);
            ApplyRiverGrip(player);
            // Main camera smoothly tracks Dim through all five zones
            BuildMainCamera(player);
            var jumpLog = new List<string>();
            BuildZone1(z1Root, mats, meshes, jumpLog);
            BuildZone2(z2Root, mats, meshes, jumpLog);
            BuildZone3(z3Root, mats, meshes, checkpointAudio, jumpLog);
            BuildZone4(z4Root, z4SecretRoot, mats, meshes, secretAudio, pixelFont, jumpLog);
            BuildZone5(z5Root, mats, meshes, jumpLog);
            foreach (string line in jumpLog)
            {
                if (!line.StartsWith("FAIL "))
                {
                    Debug.Log("[Level02 JumpCheck] " + line);
                }
            }
            sightlineErrors = AuditCameraSightlineCorridor(worldRoot);
            occlusionErrors = AuditCameraOcclusion(worldRoot);
            validationErrors += sightlineErrors + occlusionErrors;
            if (validationErrors > 0)
            {
                Debug.LogError($"[Level02TrypillianRiverlandsBuilder] Found {validationErrors} validation error(s) (jump/sightline/occlusion)!");
            }
            player.transform.SetParent(null);
            player.transform.rotation = Quaternion.identity;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                $"[Level02TrypillianRiverlandsBuilder] Built '{ScenePath}' successfully! " +
                $"Collectibles={collectibleCount}, Enemies={enemyCount}, RotatingHazards={hazardCount}, " +
                $"MovingPlatforms={movingPlatformCount}, SightlineErrors={sightlineErrors}, OcclusionErrors={occlusionErrors}, ValidationErrors={validationErrors}"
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
            Debug.LogError("[Level02TrypillianRiverlandsBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }
    // =========================================================================
    // RIVER CHANNELS (turquoise flow + waterfalls + mist)
    // =========================================================================
    private static void BuildRiverSystem(Transform riverRoot, Transform envRoot, RiverMats mats, RiverMeshes meshes)
    {
        // Single unified horizontal river plane covering the entire valley at one consistent
        // riverbed height (Y = -1.8f). Replaces all prior overlapping/floating shallow, rapids,
        // basin, and foam quads so there are zero rectangular seams or mid-air water squares.
        const float riverWidth = 360f;
        const float riverLength = 460f;
        AddFlowingRiverSheet(riverRoot, "River_MainChannel",
            new Vector3(0f, RiverSurfaceY, 140f), new Vector3(riverWidth, 1f, riverLength),
            mats.riverDeep, new Vector2(0f, -0.34f), 0.85f, 0.44f, 0.58f, 1.85f, false, Vector2.zero,
            new Vector2(riverWidth / 60f, riverLength / 60f));
        // Grand Solar Pillar Falls: grounded cliff wall descending into the unified river plane
        // with a flush grass cap (no tilt or coplanar overlap) and a single continuous waterfall curtain.
        CreateMeshChild(riverRoot, "SolarFalls_CliffLip", PrimitiveType.Cube,
            new Vector3(0f, 1.60f, 199.0f), new Vector3(52f, 8.0f, 10f), mats.riverRockWarm);
        CreateMeshChild(riverRoot, "SolarFalls_CliffGrass", PrimitiveType.Cube,
            new Vector3(0f, 5.78f, 199.0f), new Vector3(52.4f, 0.40f, 10.2f), mats.riverbankGrass);
        // Single continuous curved waterfall curtain connecting the cliff top (Y=5.95)
        // cleanly down into the unified river plane below (Y=-1.85).
        float solarTopY = 5.95f;
        float solarBottomY = RiverSurfaceY - 0.05f;
        float solarH = solarTopY - solarBottomY;
        AddWaterfallRibbon(riverRoot, "SolarFalls_Curtain",
            new Vector3(0f, (solarTopY + solarBottomY) * 0.5f, 193.65f),
            new Vector3(16.5f, solarH, 1.6f), mats.riverWaterfall, new Vector2(0f, 2.2f), 0f);
        // Grounded cliff side-falls flanking the wider Trypillian ruins (far outside the play & camera lanes)
        BuildCliffSideFall(riverRoot, "Ruins_SideFall_West", -26.5f, 46.0f, 5.0f, mats, meshes);
        BuildCliffSideFall(riverRoot, "Ruins_SideFall_East", 22.5f, 52.0f, 5.0f, mats, meshes);
        // Riverbank boulders & reeds grounded directly into the unified Y=-1.8f river plane
        Vector3[] channelRocks =
        {
            new Vector3(-7.5f, -1.65f, 5.5f), new Vector3(8.2f, -1.65f, 12.5f), new Vector3(-10.5f, -1.65f, 24.5f),
            new Vector3(9.5f, -1.65f, 33.0f), new Vector3(-11.0f, -1.65f, 58.0f), new Vector3(12.0f, -1.65f, 72.0f),
            new Vector3(-13.0f, -1.65f, 88.0f), new Vector3(13.0f, -1.65f, 96.0f), new Vector3(-14.5f, -1.65f, 126.0f),
            new Vector3(14.5f, -1.65f, 136.0f), new Vector3(-15.5f, -1.65f, 160.0f), new Vector3(15.5f, -1.65f, 168.0f),
            new Vector3(-8.0f, -1.65f, 183.0f), new Vector3(8.5f, -1.65f, 190.0f)
        };
        for (int i = 0; i < channelRocks.Length; i++)
        {
            PlaceRiverBoulder(riverRoot, channelRocks[i], 0.9f + (i % 3) * 0.35f, mats, meshes, i * 47f);
            if (i % 2 == 0)
            {
                PlaceReedClump(riverRoot, new Vector3(channelRocks[i].x + 0.9f, RiverSurfaceY, channelRocks[i].z - 0.6f), 0.95f, mats, meshes, i * 31f);
            }
        }
        // Small decorative beaver lodge grounded in the river (foreshadowing Zone 3)
        CreateBeaverLodge(riverRoot, new Vector3(-9.2f, RiverSurfaceY + 0.02f, 70.5f), mats, 0.9f);
        // Floating lily pads + blooms resting just above the unified water plane (no Z-fighting, no hovering)
        for (int i = 0; i < 9; i++)
        {
            float lx = (i % 2 == 0 ? -1f : 1f) * (5.0f + (i % 3) * 1.8f);
            float lz = 6f + i * 7.4f;
            PlaceLilyPad(riverRoot, new Vector3(lx, RiverSurfaceY + 0.03f, lz), 0.9f + (i % 3) * 0.25f, mats, meshes, i * 41f);
        }
    }
    private static void BuildCliffSideFall(Transform riverRoot, string name, float x, float fallZ, float lipTopY, RiverMats mats, RiverMeshes meshes)
    {
        float cliffBottomY = RiverSurfaceY - 0.60f;
        float cliffH = lipTopY - cliffBottomY;
        CreateMeshChild(riverRoot, name + "_Cliff", PrimitiveType.Cube,
            new Vector3(x, (lipTopY + cliffBottomY) * 0.5f, fallZ + 2.0f),
            new Vector3(5.4f, cliffH, 4.0f), mats.riverRockWarm);
        CreateMeshChild(riverRoot, name + "_CliffGrass", PrimitiveType.Cube,
            new Vector3(x, lipTopY + 0.18f, fallZ + 2.0f),
            new Vector3(5.7f, 0.40f, 4.3f), mats.riverbankGrass);
        float ribTopY = lipTopY + 0.34f;
        float ribBottomY = RiverSurfaceY - 0.05f;
        float ribH = ribTopY - ribBottomY;
        AddWaterfallRibbon(riverRoot, name,
            new Vector3(x, (ribTopY + ribBottomY) * 0.5f, fallZ - 0.30f),
            new Vector3(2.8f, ribH, 1.2f), mats.riverWaterfall, new Vector2(0f, 2.0f), x < 0f ? 0.3f : 1.1f);
        PlaceRiverBoulder(riverRoot, new Vector3(x + (x < 0f ? -1.7f : 1.7f), RiverSurfaceY + 0.15f, fallZ - 0.1f),
            1.15f, mats, meshes, x < 0f ? 32f : 148f);
    }
    private static void PlaceLilyPad(Transform parent, Vector3 pos, float scale, RiverMats mats, RiverMeshes meshes, float yaw)
    {
        GameObject pad = CreateCustomMeshChild(parent, "LilyPad", meshes.lilyPad,
            pos, new Vector3(1.3f, 1f, 1.3f) * scale, mats.lilyPad);
        pad.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        MeshRenderer mr = pad.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        if (((int)yaw) % 3 == 0)
        {
            CreateMeshChild(pad.transform, "LilyBloom", PrimitiveType.Sphere,
                new Vector3(0.06f, 0.10f, 0.06f), new Vector3(0.22f, 0.16f, 0.22f), mats.lilyFlower);
        }
    }
    private static GameObject AddFlowingRiverSheet(Transform parent, string name, Vector3 center, Vector3 size,
        Material flowMat, Vector2 flowDir, float flowSpeed, float foamAmount, float rippleScale, float foamSpeed,
        bool waterfallMode, Vector2 waterfallScroll, Vector2 tileScale)
    {
        GameObject sheet = CreateMeshChild(parent, name, PrimitiveType.Quad,
            center, new Vector3(size.x, size.z, 1f), flowMat);
        sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        MeshRenderer mr = sheet.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        if (sharedRiverGridMesh == null) sharedRiverGridMesh = BuildRiverGridMesh(24, 36, tileScale);
        sheet.GetComponent<MeshFilter>().sharedMesh = sharedRiverGridMesh;
        sheet.transform.localScale = new Vector3(size.x, size.z, 1f);
        Level02FlowingRiver flow = sheet.AddComponent<Level02FlowingRiver>();
        flow.FlowDirection = flowDir;
        flow.FlowSpeed = flowSpeed;
        flow.FoamAmount = foamAmount;
        flow.RippleScale = rippleScale;
        flow.FoamSpeed = foamSpeed;
        flow.WaterfallMode = waterfallMode;
        flow.WaterfallScroll = waterfallScroll;
        return sheet;
    }
    private static GameObject AddWaterfallRibbon(Transform parent, string name, Vector3 center, Vector3 size,
        Material mat, Vector2 scroll, float phase)
    {
        GameObject ribbon = CreateMeshChild(parent, name, PrimitiveType.Quad,
            center, new Vector3(size.x, size.y, 1f), mat);
        ribbon.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        MeshRenderer mr = ribbon.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        ribbon.GetComponent<MeshFilter>().sharedMesh = BuildWaterfallRibbonMesh();
        ribbon.transform.localScale = new Vector3(size.x, size.y, 1f);
        Level02FlowingRiver flow = ribbon.AddComponent<Level02FlowingRiver>();
        flow.FlowDirection = new Vector2(0f, scroll.y);
        flow.FlowSpeed = 1f;
        flow.FoamAmount = 0.85f;
        flow.RippleScale = 0.9f;
        flow.FoamSpeed = 2.6f;
        flow.WaterfallMode = true;
        flow.WaterfallScroll = scroll;
        Level02WaterfallPulse pulse = ribbon.AddComponent<Level02WaterfallPulse>();
        SerializedObject pso = new SerializedObject(pulse);
        pso.FindProperty("pulseAmplitude").floatValue = 0.05f;
        pso.FindProperty("pulseFrequency").floatValue = 2.2f + phase;
        pso.FindProperty("phaseOffset").floatValue = phase;
        pso.ApplyModifiedPropertiesWithoutUndo();
        return ribbon;
    }
    private static Mesh BuildWaterfallRibbonMesh()
    {
        // A gently curved, lips-in waterfall sheet: a rounded cylinder-sector so it reads
        // as falling water with volume rather than a flat card when viewed from the side.
        int segX = 6;
        int segY = 10;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int y = 0; y <= segY; y++)
        {
            float v = y / (float)segY; // 0 bottom -> 1 top
            for (int x = 0; x <= segX; x++)
            {
                float u = x / (float)segX; // 0..1 across the fall
                float arc = (u - 0.5f) * 1.6f; // slight bow around the flow
                float z = Mathf.Cos(arc) * 0.22f - 0.22f;
                float lipOut = Mathf.SmoothStep(0f, 1f, Mathf.Pow(v, 4f)) * 0.28f;
                verts.Add(new Vector3(Mathf.Sin(arc) * 0.52f, v - 0.5f, z - lipOut));
                uvs.Add(new Vector2(u, v)); // v=0 bottom..1 top; shader scrolls -y
            }
        }
        int stride = segX + 1;
        for (int y = 0; y < segY; y++)
        {
            for (int x = 0; x < segX; x++)
            {
                int a = y * stride + x;
                int b = a + 1;
                int c = (y + 1) * stride + x;
                int d = c + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
        Mesh m = new Mesh();
        m.name = "WaterfallRibbon";
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static Mesh BuildRiverGridMesh(int segX, int segZ, Vector2 uvScale)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int z = 0; z <= segZ; z++)
        {
            for (int x = 0; x <= segX; x++)
            {
                float u = x / (float)segX;
                float v = z / (float)segZ;
                verts.Add(new Vector3(u - 0.5f, v - 0.5f, 0f));
                uvs.Add(new Vector2(u * uvScale.x, v * uvScale.y));
            }
        }
        int stride = segX + 1;
        for (int z = 0; z < segZ; z++)
        {
            for (int x = 0; x < segX; x++)
            {
                int a = z * stride + x;
                int b = a + 1;
                int c = (z + 1) * stride + x;
                int d = c + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
        Mesh m = new Mesh();
        m.name = "RiverQuad";
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static void CreateAmbientMist(Transform parent, RiverMats mats, RiverMeshes meshes)
    {
        // Layered low mist banks hovering over the river channels (soft translucent cards).
        Vector3[] mistSpots =
        {
            new Vector3(-6f, -0.2f, 6f), new Vector3(8f, -0.1f, 18f), new Vector3(-10f, 0.2f, 30f),
            new Vector3(7f, 0.6f, 46f), new Vector3(-9f, 0.4f, 62f), new Vector3(6f, 0.2f, 78f),
            new Vector3(-7f, 0.6f, 92f), new Vector3(9f, 0.8f, 104f), new Vector3(-10f, -0.4f, 122f),
            new Vector3(8f, -0.5f, 134f), new Vector3(-9f, -0.6f, 150f), new Vector3(10f, -0.4f, 162f),
            new Vector3(-6f, 0.6f, 176f), new Vector3(7f, 1.2f, 186f)
        };
        for (int i = 0; i < mistSpots.Length; i++)
        {
            GameObject puff = new GameObject($"RiverMistBank_{i:00}");
            puff.transform.SetParent(parent, false);
            puff.transform.position = mistSpots[i];
            puff.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
            GameObject card = CreateMeshChild(puff.transform, "MistVeil", PrimitiveType.Quad,
                Vector3.zero, new Vector3(11f + (i % 3) * 2.5f, 2.2f + (i % 2) * 0.6f, 1f), mats.riverMist);
            MeshRenderer mr = card.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            AddAmbientBobAndSway(puff, 0.22f, 0.28f, new Vector3(0f, 4f, 0f), 0.25f, i * 0.9f);
            Level02MistDrift drift = puff.AddComponent<Level02MistDrift>();
            SerializedObject dso = new SerializedObject(drift);
            dso.FindProperty("driftVector").vector3Value = new Vector3(0.8f, 0f, 0.25f);
            dso.FindProperty("bobAmplitude").floatValue = 0.18f;
            dso.FindProperty("bobFrequency").floatValue = 0.22f + (i % 4) * 0.03f;
            dso.FindProperty("phaseOffset").floatValue = i * 0.8f;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }
        // Spray mist cards hugging the plunge base where the waterfall enters the unified Y=-1.8f river
        for (int i = 0; i < 3; i++)
        {
            GameObject puff = new GameObject($"SolarFalls_SprayMist_{i}");
            puff.transform.SetParent(parent, false);
            puff.transform.position = new Vector3((i - 1) * 5.6f, RiverSurfaceY + 1.45f + (i % 2) * 0.35f, 192.2f);
            GameObject card = CreateMeshChild(puff.transform, "MistVeil", PrimitiveType.Quad,
                Vector3.zero, new Vector3(13f, 4.4f, 1f), mats.riverMist);
            MeshRenderer mr = card.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            AddAmbientBobAndSway(puff, 0.3f, 0.5f, new Vector3(0f, 6f, 0f), 0.4f, i * 1.3f);
        }
    }
    private static void CreateAmbientSunMotes(Transform parent)
    {
        GameObject psObj = new GameObject("Riverlands_SunMotes");
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(0f, 12f, 96f);
        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
        main.maxParticles = 180;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.94f, 0.68f, 0.85f),
            new Color(0.72f, 0.96f, 0.92f, 0.85f)
        );
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 18f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(42f, 18f, 185f);
        var renderer = psObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"))
        {
            color = new Color(1.0f, 0.95f, 0.78f, 0.85f)
        };
    }
    // =========================================================================
    // ZONE 1: RIVERBANK ENTRANCE (spawn, intro log-raft jumps, Pysanka lanes)
    // =========================================================================
    private static void BuildZone1(Transform root, RiverMats mats, RiverMeshes meshes, List<string> log)
    {
        // Entry riverbank island (Grass deck + mossy river rocks + Pysanka sun compasses)
        PlatformRecord start = CreateRiverbankIsland(root, "Z1_RiverbankEntrance", new Vector3(0f, 0f, 0f), 9.0f, 8.4f, 3.4f, mats, meshes, true);
        PlaceTrypillianPillar(root, new Vector3(-3.9f, 0f, 1.6f), 1.15f, mats, meshes, 20f);
        PlaceTrypillianPillar(root, new Vector3(3.9f, 0f, 1.6f), 1.15f, mats, meshes, -20f);
        PlaceRiverBoulder(root, new Vector3(-3.9f, 0.2f, -2.5f), 1.25f, mats, meshes, 18f);
        PlaceRiverBoulder(root, new Vector3(3.8f, 0.25f, -2.3f), 1.05f, mats, meshes, 122f);
        PlaceReedClump(root, new Vector3(-4.1f, 0.05f, -0.4f), 1.0f, mats, meshes, 0f);
        PlaceReedClump(root, new Vector3(4.0f, 0.05f, -0.2f), 0.9f, mats, meshes, 150f);
        PlaceSunflowerGlade(root, new Vector3(-2.9f, 0f, 3.0f), 0.78f, mats, 0.4f);
        PlaceSunflowerGlade(root, new Vector3(2.9f, 0f, 3.0f), 0.78f, mats, 1.7f);
        PlaceTrailSignpost(root, new Vector3(-1.9f, 0f, 3.4f), mats);
        CreatePysankaCompass(root, new Vector3(0f, 1.18f, 3.1f), mats, meshes, 0.0f);
        CreatePysankaCompass(root, new Vector3(-3.625f, 1.16f, 2.28f), mats, meshes, 0.6f);
        CreatePysankaCompass(root, new Vector3(3.625f, 1.16f, 2.28f), mats, meshes, 1.2f);
        // Intro floating log raft #1: gentle side-to-side drift over the first channel
        PlatformRecord raftA = CreateMovingLogPlatform(
            root, "Z1_BeaverLogRaft_RockAndRoll",
            new Vector3(0f, 0f, 8.6f),
            new[] { new Vector3(-3.4f, 0f, 8.6f), new Vector3(3.4f, 0f, 8.6f) },
            3.6f, 2.6f, 0.17f, mats, meshes, 0.0f
        );
        CreatePysankaCompass(root, new Vector3(0f, 1.24f, 8.6f), mats, meshes, 1.9f);
        ValidateJump(log, "Z1 Spawn -> LogRaft A (nearest)", start, new PlatformRecord { name = raftA.name, center = new Vector3(0f, 0f, 8.6f), halfW = raftA.halfW, halfD = raftA.halfD, topY = 0f });
        // Mid-channel river islet with mossy boulders and a secret Pysanka perch
        PlatformRecord isle = CreateRiverbankIsland(root, "Z1_MossyRiverIsle", new Vector3(0f, 0f, 14.2f), 6.2f, 5.4f, 3.0f, mats, meshes, true);
        PlaceRiverBoulder(root, new Vector3(-2.1f, 0f, 16.0f), 1.4f, mats, meshes, 44f);
        PlaceRiverBoulder(root, new Vector3(2.4f, 0f, 12.6f), 1.1f, mats, meshes, 208f);
        PlaceReedClump(root, new Vector3(-2.6f, 0f, 12.4f), 1.05f, mats, meshes, 30f);
        PlaceSunflowerGlade(root, new Vector3(1.9f, 0f, 15.6f), 0.8f, mats, 2.1f);
        PlaceWavingDuckDecor(root, new Vector3(-1.7f, 0f, 14.4f), 0.8f, mats, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 1.18f, 14.2f), mats, meshes, 2.5f);
        CreateBonusCrystalGem(root, new Vector3(-2.1f, 1.72f, 16.0f), mats.crystalCyan, meshes, 0.3f);
        ValidateJump(log, "Z1 LogRaft A -> Mossy River Isle", raftA, isle);
        // Floating log raft #2: drifting along the current, wider safe deck
        PlatformRecord raftB = CreateMovingLogPlatform(
            root, "Z1_BeaverLogRaft_Drift",
            new Vector3(0f, 0.15f, 19.6f),
            new[] { new Vector3(0f, 0.15f, 18.4f), new Vector3(0f, 0.15f, 20.8f) },
            3.4f, 2.8f, 0.14f, mats, meshes, 0.9f
        );
        PlaceLogRaftBeaver(root, new Vector3(0f, 0.15f, 20.4f), mats);
        ValidateJump(log, "Z1 Mossy River Isle -> LogRaft B", isle, raftB);
        // Second islet, elevated a touch to keep the intro climb rising
        PlatformRecord isle2 = CreateRiverbankIsland(root, "Z1_UpperRiverbankIsle", new Vector3(0f, 0.45f, 25.4f), 6.6f, 5.6f, 3.2f, mats, meshes, true);
        PlaceTrypillianPillar(root, new Vector3(-2.9f, 0.45f, 27.4f), 0.90f, mats, meshes, 12f);
        PlaceTrypillianPillar(root, new Vector3(2.9f, 0.45f, 27.4f), 0.90f, mats, meshes, -12f);
        PlaceRiverBoulder(root, new Vector3(2.5f, 0.45f, 23.4f), 1.15f, mats, meshes, 71f);
        PlaceReedClump(root, new Vector3(-2.5f, 0.45f, 23.4f), 0.95f, mats, meshes, 88f);
        PlaceSunflowerGlade(root, new Vector3(-1.3f, 0.45f, 22.8f), 0.72f, mats, 1.1f);
        CreatePysankaCompass(root, new Vector3(0f, 1.63f, 25.4f), mats, meshes, 3.1f);
        CreateBonusCrystalGem(root, new Vector3(-2.9f, 2.20f, 27.4f), mats.crystalGold, meshes, 1.6f);
        ValidateJump(log, "Z1 LogRaft B -> Upper Riverbank Isle", raftB, isle2);
        // Riverbank Gate Isle (Zone 1 exit -> Zone 2 ruins gate; pillars flanked to outer edges)
        PlatformRecord gate = CreateRiverbankIsland(root, "Z1_RuinsGateIsle", new Vector3(0f, 0.9f, 32.2f), 9.2f, 6.2f, 3.6f, mats, meshes, true);
        PlaceTrypillianGateArch(root, new Vector3(0f, 0.9f, 33.8f), 8.0f, 4.4f, mats, meshes);
        PlaceRiverBoulder(root, new Vector3(-3.65f, 0.9f, 30.0f), 1.25f, mats, meshes, 133f);
        PlaceRiverBoulder(root, new Vector3(3.65f, 0.9f, 30.0f), 1.20f, mats, meshes, 301f);
        PlaceReedClump(root, new Vector3(-3.8f, 0.9f, 33.6f), 1.0f, mats, meshes, 45f);
        PlaceSunflowerGlade(root, new Vector3(3.45f, 0.9f, 34.0f), 0.78f, mats, 0.6f);
        CreatePysankaCompass(root, new Vector3(0f, 2.05f, 31.6f), mats, meshes, 4.0f);
        ValidateJump(log, "Z1 Upper Isle -> Ruins Gate Isle", isle2, gate);
        // Decorative river beaver lodge grounded in the unified Y=-1.8f channel
        CreateBeaverLodge(root, new Vector3(-6.5f, RiverSurfaceY + 0.02f, 27.5f), mats, 1.15f);
    }
    // =========================================================================
    // ZONE 2: TRYPILLIAN CLAY RUINS (spiral around temple columns + hazards)
    // =========================================================================
    private static void BuildZone2(Transform root, RiverMats mats, RiverMeshes meshes, List<string> log)
    {
        PlatformRecord z1Exit = new PlatformRecord { name = "Z1_RuinsGateIsle", center = new Vector3(0f, 0.9f, 32.2f), halfW = 4.6f, halfD = 3.1f, topY = 0.9f };
        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 2.4f, 38.6f), new Vector3(7.0f, 3.2f, 2.5f),
            "Zone 2 · Trypillian Clay Ruins", "TRYPILLIAN CLAY RUINS", new Color(0.98f, 0.62f, 0.32f, 1f));
        // Central ruined temple ring: 8 spiral terraces winding counter-clockwise
        // around a fluted terracotta-and-ivory Trypillian temple column core, with
        // the upper exit bridge sweeping cleanly along the outer west edge so NO
        // upper platform slab, crag, or column ever enters a lower step's camera volume.
        Vector3 templeCenter = new Vector3(0.6f, 0f, 48.6f);
        // Ruined colonnade base: a collapsed temple platform nestled cleanly inside the spiral
        BuildRuinedColonnade(root, templeCenter, mats, meshes);
        // Base terrace (south entry into the ruins)
        PlatformRecord t0 = CreateTrypillianTerrace(root, "Z2_RuinsEntryTerrace", new Vector3(0f, 1.2f, 39.6f), 7.6f, 4.6f, mats, meshes);
        ValidateJump(log, "Z1 Gate -> Z2 Ruins Entry", z1Exit, t0);
        CreatePatrollingEnemy(root, "Z2_SunMask_Entry", true,
            new[] { new Vector3(-2.6f, 1.2f, 39.6f), new Vector3(2.6f, 1.2f, 39.6f) }, 0.17f, mats);
        CreatePysankaCompass(root, new Vector3(0f, 2.38f, 39.6f), mats, meshes, 0.5f);
        PlaceTrypillianPillar(root, new Vector3(-3.3f, 1.2f, 41.0f), 1.1f, mats, meshes, 25f);
        PlaceTrypillianPillar(root, new Vector3(3.3f, 1.2f, 41.0f), 1.1f, mats, meshes, -25f);
        // Stepping stone bridging Zone 2 entry east -> Spiral 1 north (eliminates razor-edge corner jump)
        PlatformRecord entryStep = CreateTrypillianTerrace(root, "Z2_EntrySteppingStone", new Vector3(5.9f, 1.48f, 40.0f), 2.6f, 2.6f, mats, meshes);
        ValidateJump(log, "Z2 Entry -> Entry Stepping Stone", t0, entryStep);
        CreatePysankaCompass(root, new Vector3(5.9f, 2.70f, 40.0f), mats, meshes, 0.95f);
        // Spiral step 1 — SE of the temple ring
        PlatformRecord t1 = CreateTrypillianTerrace(root, "Z2_Spiral_1_SE", new Vector3(7.6f, 1.75f, 44.0f), 4.6f, 4.2f, mats, meshes);
        ValidateJump(log, "Z2 Entry Stepping Stone -> Spiral 1", entryStep, t1);
        PlaceRiverBoulder(root, new Vector3(9.2f, 1.75f, 45.2f), 0.9f, mats, meshes, 20f);
        CreatePysankaCompass(root, new Vector3(7.6f, 3.0f, 44.0f), mats, meshes, 1.4f);
        // Spiral step 2 — East: Rotating spike gantry hazard!
        PlatformRecord t2 = CreateTrypillianTerrace(root, "Z2_Spiral_2_E", new Vector3(11.2f, 2.35f, 50.0f), 5.2f, 5.0f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 1 -> Spiral 2", t1, t2);
        CreateRotatingSpikeGantry(root, "Z2_SpikeGantry_East", new Vector3(11.2f, 2.35f, 50.0f), 2.2f, 0.24f, mats);
        PlaceTrypillianPillar(root, new Vector3(13.3f, 2.35f, 51.8f), 0.95f, mats, meshes, 30f);
        // Spiral step 3 — NE
        PlatformRecord t3 = CreateTrypillianTerrace(root, "Z2_Spiral_3_NE", new Vector3(9.4f, 2.95f, 56.6f), 4.6f, 4.2f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 2 -> Spiral 3", t2, t3);
        CreatePysankaCompass(root, new Vector3(9.4f, 4.2f, 56.6f), mats, meshes, 2.3f);
        // Spiral step 4 — North (enemy patrol gate)
        PlatformRecord t4 = CreateTrypillianTerrace(root, "Z2_Spiral_4_N", new Vector3(3.6f, 3.55f, 60.0f), 5.6f, 4.4f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 3 -> Spiral 4", t3, t4);
        CreatePatrollingEnemy(root, "Z2_SunMask_North", false,
            new[] { new Vector3(1.4f, 3.55f, 60.0f), new Vector3(5.8f, 3.55f, 60.0f) }, 0.19f, mats);
        PlaceTrypillianPillar(root, new Vector3(1.2f, 3.55f, 61.6f), 0.95f, mats, meshes, 10f);
        // Spiral step 5 — NW
        PlatformRecord t5 = CreateTrypillianTerrace(root, "Z2_Spiral_5_NW", new Vector3(-3.6f, 4.15f, 59.0f), 4.6f, 4.2f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 4 -> Spiral 5", t4, t5);
        CreatePysankaCompass(root, new Vector3(-3.6f, 5.4f, 59.0f), mats, meshes, 3.2f);
        PlaceReedClump(root, new Vector3(-2.0f, 4.15f, 60.2f), 0.9f, mats, meshes, 60f);
        PlaceDirectionArrowSign(root, new Vector3(-5.05f, 4.15f, 59.8f), -70f, mats);
        // Spiral step 6 — West-forward (stays clearly inside the +Z follow camera from Spiral 5!)
        PlatformRecord t6 = CreateTrypillianTerrace(root, "Z2_Spiral_6_W", new Vector3(-9.4f, 4.75f, 61.2f), 5.2f, 5.0f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 5 -> Spiral 6", t5, t6);
        CreateRotatingSpikeGantry(root, "Z2_SpikeGantry_West", new Vector3(-9.4f, 4.75f, 61.2f), 2.2f, -0.26f, mats);
        PlaceRiverBoulder(root, new Vector3(-11.4f, 4.75f, 63.0f), 0.95f, mats, meshes, 250f);
        // Spiral step 7 — West-forward
        PlatformRecord t7 = CreateTrypillianTerrace(root, "Z2_Spiral_7_SW", new Vector3(-15.4f, 5.35f, 62.6f), 4.6f, 4.2f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 6 -> Spiral 7", t6, t7);
        CreatePysankaCompass(root, new Vector3(-15.4f, 6.6f, 62.6f), mats, meshes, 4.1f);
        // Crown terrace — outer-west upper ruin gallery leading directly north to the exit bridge
        PlatformRecord crown = CreateTrypillianTerrace(root, "Z2_RuinsCrownGallery", new Vector3(-21.6f, 5.95f, 64.0f), 6.2f, 5.0f, mats, meshes);
        ValidateJump(log, "Z2 Spiral 7 -> Ruins Crown Gallery", t7, crown);
        PlaceTrypillianPillar(root, new Vector3(-24.0f, 5.95f, 65.8f), 1.1f, mats, meshes, 18f);
        PlaceTrypillianPillar(root, new Vector3(-19.2f, 5.95f, 65.8f), 1.05f, mats, meshes, -18f);
        PlaceSunflowerGlade(root, new Vector3(-23.4f, 5.95f, 62.6f), 0.78f, mats, 0.9f);
        CreatePatrollingEnemy(root, "Z2_SunMask_Crown", true,
            new[] { new Vector3(-23.6f, 5.95f, 64.0f), new Vector3(-19.6f, 5.95f, 64.0f) }, 0.22f, mats);
        CreatePysankaCompass(root, new Vector3(-21.6f, 7.15f, 64.0f), mats, meshes, 5.0f);
        // Zone 2 exit bridge curves north then east directly into the Zone 3 rapids log raft
        PlatformRecord promontory = CreateTrypillianTerrace(root, "Z2_RuinsPromontory", new Vector3(-20.0f, 6.12f, 70.0f), 5.0f, 4.2f, mats, meshes);
        ValidateJump(log, "Z2 Crown -> Ruins Promontory", crown, promontory);
        CreatePysankaCompass(root, new Vector3(-20.0f, 7.35f, 70.0f), mats, meshes, 5.6f);
        PlaceReedClump(root, new Vector3(-21.8f, 6.12f, 71.0f), 0.9f, mats, meshes, 25f);
        PlaceDirectionArrowSign(root, new Vector3(-18.2f, 6.12f, 70.0f), 90f, mats);
        PlatformRecord bridge = CreateTrypillianTerrace(root, "Z2_BrokenBridge_NE", new Vector3(-13.8f, 6.30f, 70.0f), 5.0f, 4.4f, mats, meshes);
        ValidateJump(log, "Z2 Promontory -> Broken Bridge", promontory, bridge);
        CreateBonusCrystalGem(root, new Vector3(-13.8f, 7.55f, 70.0f), mats.crystalEmerald, meshes, 1.8f);
        PlaceTrypillianPillar(root, new Vector3(-15.6f, 6.30f, 71.4f), 1.0f, mats, meshes, 22f);
        // Crossing terrace curving gently east toward the Zone 3 rapids log raft
        PlatformRecord crossing = CreateTrypillianTerrace(root, "Z2_DamApproachCrossing", new Vector3(-8.2f, 6.47f, 67.2f), 5.2f, 4.6f, mats, meshes);
        ValidateJump(log, "Z2 Broken Bridge -> Dam Approach Crossing", bridge, crossing);
        PlaceDirectionArrowSign(root, new Vector3(-6.4f, 6.47f, 66.8f), 100f, mats);
    }
    private static void BuildRuinedColonnade(Transform parent, Vector3 center, RiverMats mats, RiverMeshes meshes)
    {
        // Fallen temple ring: a broken circular dais + 6 fluted columns (2 toppled)
        GameObject ring = new GameObject("Trypillian_RuinedColonnade");
        ring.transform.SetParent(parent);
        ring.transform.position = center;
        CreateMeshChild(ring.transform, "TempleDais", PrimitiveType.Cylinder,
            new Vector3(0f, -1.2f, 0f), new Vector3(7.6f, 0.55f, 7.6f), mats.trypillianDark);
        CreateMeshChild(ring.transform, "TempleDaisBand", PrimitiveType.Cylinder,
            new Vector3(0f, -0.82f, 0f), new Vector3(9.0f, 0.22f, 9.0f), mats.trypillianClay);
        CreateMeshChild(ring.transform, "TempleDaisIvory", PrimitiveType.Cylinder,
            new Vector3(0f, -0.58f, 0f), new Vector3(6.8f, 0.24f, 6.8f), mats.trypillianIvory);
        for (int i = 0; i < 6; i++)
        {
            float a = i * (Mathf.PI * 2f / 6f) + 0.35f;
            float r = 2.8f;
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 3.3f, Mathf.Sin(a) * r);
            bool toppled = i == 2 || i == 5;
            Vector3 colPos = toppled ? new Vector3(Mathf.Cos(a) * (r * 0.85f), -0.05f, Mathf.Sin(a) * (r * 0.85f)) : p;
            GameObject pillar = CreateCustomMeshChild(ring.transform, $"TempleColumn_{i}", meshes.flutedPillar,
                colPos,
                toppled ? new Vector3(0.76f, 4.4f, 0.76f) : new Vector3(0.82f, 6.6f, 0.82f), mats.trypillianIvory);
            if (toppled)
            {
                pillar.transform.localRotation = Quaternion.Euler(86f, a * Mathf.Rad2Deg + 25f, 0f);
            }
            else
            {
                CreateMeshChild(ring.transform, $"TempleCap_{i}", PrimitiveType.Cube,
                    p + new Vector3(0f, 3.44f, 0f), new Vector3(1.5f, 0.4f, 1.5f), mats.trypillianClay);
                CreateMeshChild(ring.transform, $"TempleBand_{i}", PrimitiveType.Cylinder,
                    p + new Vector3(0f, 2.4f, 0f), new Vector3(1.22f, 0.16f, 1.22f), mats.trypillianPainted);
            }
        }
        // Central broken sun-column rising through the spiral
        CreateCustomMeshChild(ring.transform, "CentralSunColumn", meshes.flutedPillar,
            new Vector3(0f, 4.0f, 0f), new Vector3(1.05f, 9.0f, 1.05f), mats.trypillianIvory);
        for (int b = 0; b < 4; b++)
        {
            float y = 0.4f + b * 1.85f;
            CreateMeshChild(ring.transform, $"CentralBand_{b}", PrimitiveType.Cylinder,
                new Vector3(0f, y, 0f), new Vector3(2.2f, 0.2f, 2.2f), b % 2 == 0 ? mats.trypillianClay : mats.trypillianDark);
        }
        GameObject orb = CreateCustomMeshChild(ring.transform, "BrokenSunOrb", meshes.crystalOcta,
            new Vector3(0f, 8.9f, 0f), new Vector3(1.35f, 1.85f, 1.35f), mats.crystalGold);
        AddAmbientSpin(orb, new Vector3(0f, 30f, 8f), 0.3f);
        GameObject halo = CreateCustomMeshChild(ring.transform, "BrokenSunRing", meshes.torusRing,
            new Vector3(0f, 8.9f, 0f), new Vector3(1.9f, 1.9f), mats.sunGold);
        halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddAmbientSpin(halo, new Vector3(0f, 0f, 20f), 0f);
    }
    // =========================================================================
    // ZONE 3: BEAVER-DAM RAPIDS & CHECKPOINT SHRINE
    // =========================================================================
    private static void BuildZone3(Transform root, RiverMats mats, RiverMeshes meshes, AudioSource checkpointAudio, List<string> log)
    {
        PlatformRecord z2Exit = new PlatformRecord { name = "Z2_DamApproachCrossing", center = new Vector3(-8.2f, 6.47f, 67.2f), halfW = 2.6f, halfD = 2.3f, topY = 6.47f };
        CreateZoneTrigger(root, "Z3_ZoneTrigger", new Vector3(2.4f, 7.8f, 68.8f), new Vector3(6.4f, 3.2f, 2.5f),
            "Zone 3 · Beaver-Dam Rapids", "BEAVER-DAM RAPIDS", new Color(0.36f, 0.86f, 1.0f, 1f));
        // Rap Cranks / Damouth: jump in from the crossing log raft, then ride high-speed log rafts.
        PlatformRecord damStart = CreateTrypillianTerrace(root, "Z3_DamOutlook", new Vector3(2.4f, 6.6f, 68.0f), 5.4f, 4.0f, mats, meshes);
        // Crossing lift raft: bridges cleanly from the outer-west Zone 2 exit to Dam Outlook
        PlatformRecord liftRaft = CreateMovingLogPlatform(
            root, "Z3_DamCrossingLogRaft",
            new Vector3(-2.2f, 6.68f, 66.2f),
            new[] { new Vector3(-3.4f, 6.68f, 66.2f), new Vector3(-1.0f, 6.68f, 66.2f) },
            3.8f, 2.6f, 0.22f, mats, meshes, 0.4f
        );
        ValidateJump(log, "Z2 Crossing -> Rapids Crossing LogRaft", z2Exit, new PlatformRecord { name = liftRaft.name, center = new Vector3(-2.2f, 6.68f, 66.2f), halfW = liftRaft.halfW, halfD = liftRaft.halfD, topY = 6.68f });
        ValidateJump(log, "Z3 Crossing Raft -> Dam Outlook", new PlatformRecord { name = liftRaft.name, center = new Vector3(-1.0f, 6.68f, 66.2f), halfW = liftRaft.halfW, halfD = liftRaft.halfD, topY = 6.68f }, damStart);
        PlaceReedClump(root, new Vector3(4.0f, 6.6f, 69.0f), 0.9f, mats, meshes, 20f);
        CreatePysankaCompass(root, new Vector3(2.4f, 7.85f, 68.0f), mats, meshes, 0.4f);
        // High-speed raft A: sweeps across the rapids on an east-west shuttle
        PlatformRecord raftA = CreateMovingLogPlatform(
            root, "Z3_RapidLogRaft_SweepA",
            new Vector3(0.0f, 6.65f, 74.0f),
            new[] { new Vector3(-4.6f, 6.65f, 74.0f), new Vector3(4.6f, 6.65f, 74.0f) },
            4.2f, 2.8f, 0.30f, mats, meshes, 0.3f
        );
        PlaceLogRaftBeaver(root, new Vector3(1.2f, 6.65f, 75.4f), mats);
        CreatePysankaCompass(root, new Vector3(0.0f, 7.95f, 74.0f), mats, meshes, 1.5f);
        ValidateJump(log, "Z3 Dam Outlook -> Rapid Raft A", damStart, new PlatformRecord { name = raftA.name, center = new Vector3(0f, 6.65f, 74.0f), halfW = raftA.halfW, halfD = raftA.halfD, topY = 6.65f });
        // Rapids mid-station: log dam platform with a sweeping gantry
        PlatformRecord mid = CreateRiverbankIsland(root, "Z3_BeaverDamMidstation", new Vector3(0f, 6.85f, 80.6f), 6.4f, 5.2f, 3.0f, mats, meshes, true);
        ValidateJump(log, "Z3 Rapid Raft A -> Dam Midstation", raftA, mid);
        CreateRotatingSpikeGantry(root, "Z3_RapidsLogGantry", new Vector3(0f, 6.85f, 80.6f), 2.1f, 0.28f, mats);
        CreateBeaverLodge(root, new Vector3(-3.6f, 6.85f, 82.4f), mats, 0.95f);
        PlaceRiverBoulder(root, new Vector3(2.6f, 6.85f, 82.2f), 1.2f, mats, meshes, 88f);
        CreatePysankaCompass(root, new Vector3(0f, 8.1f, 80.6f), mats, meshes, 2.4f);
        // High-speed raft B: diagonal looping circuit out over the gorge
        PlatformRecord raftB = CreateMovingLogPlatform(
            root, "Z3_RapidLogRaft_LoopB",
            new Vector3(1.0f, 7.0f, 86.6f),
            new[]
            {
                new Vector3(1.0f, 7.0f, 86.6f),
                new Vector3(1.0f, 7.0f, 90.6f),
                new Vector3(-1.6f, 7.0f, 90.6f),
                new Vector3(-1.6f, 7.0f, 86.6f)
            },
            3.8f, 2.8f, 0.28f, mats, meshes, 1.6f
        );
        ValidateJump(log, "Z3 Dam Midstation -> Rapid Raft B", mid, new PlatformRecord { name = raftB.name, center = new Vector3(1.0f, 7.0f, 86.6f), halfW = raftB.halfW, halfD = raftB.halfD, topY = 7.0f });
        PlaceLogRaftBeaver(root, new Vector3(-1.6f, 7.0f, 90.6f), mats);
        CreatePysankaCompass(root, new Vector3(0.5f, 8.3f, 88.6f), mats, meshes, 3.0f);
        // Checkpoint Shrine terrace (mid-level save + "TRYPILLIAN RIVERLANDS" banner)
        PlatformRecord cp = CreateTrypillianTerrace(root, "Z3_CheckpointShrineTerrace", new Vector3(0.0f, 7.4f, 96.6f), 8.4f, 6.4f, mats, meshes, includeGoldInlay: false);
        ValidateJump(log, "Z3 Rapid Raft B -> Checkpoint Shrine Terrace",
            new PlatformRecord { name = raftB.name, center = new Vector3(-0.2f, 7.0f, 90.6f), halfW = raftB.halfW, halfD = raftB.halfD, topY = 7.0f }, cp);
        BuildCheckpointShrine(root, new Vector3(0.0f, 7.4f, 97.0f), mats, meshes, checkpointAudio);
        PlaceTrypillianPillar(root, new Vector3(-3.75f, 7.4f, 99.6f), 1.05f, mats, meshes, 14f);
        PlaceTrypillianPillar(root, new Vector3(3.75f, 7.4f, 99.6f), 1.05f, mats, meshes, -14f);
        PlaceSunflowerGlade(root, new Vector3(-3.0f, 7.4f, 94.6f), 0.82f, mats, 1.2f);
        PlaceSunflowerGlade(root, new Vector3(3.0f, 7.4f, 94.6f), 0.82f, mats, 2.6f);
        CreatePysankaCompass(root, new Vector3(-2.6f, 8.70f, 96.4f), mats, meshes, 4.2f);
    }
    // =========================================================================
    // ZONE 4: SUNKEN TEMPLE PLAZA & SECRET BRANCH
    // =========================================================================
    private static void BuildZone4(Transform root, Transform secretRoot, RiverMats mats, RiverMeshes meshes, AudioSource secretAudio, Font pixelFont, List<string> log)
    {
        PlatformRecord z3Exit = new PlatformRecord { name = "Z3_CheckpointShrineTerrace", center = new Vector3(0f, 7.4f, 97.0f), halfW = 4.2f, halfD = 3.2f, topY = 7.4f };
        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 8.8f, 100.4f), new Vector3(6.4f, 3.2f, 2.5f),
            "Zone 4 · Sunken Temple Plaza", "SUNKEN TEMPLE PLAZA", new Color(0.72f, 0.56f, 1.0f, 1f));
        // Sunken plaza entry terrace (west side of the basin)
        PlatformRecord p1 = CreateTrypillianTerrace(root, "Z4_SunkenPlazaWestTerrace", new Vector3(0.0f, 7.8f, 104.2f), 5.6f, 4.4f, mats, meshes);
        ValidateJump(log, "Z3 Shrine -> Z4 Sunken Plaza West", z3Exit, p1);
        PlaceTrypillianPillar(root, new Vector3(-2.4f, 7.8f, 106.2f), 1.1f, mats, meshes, 15f);
        PlaceTrypillianPillar(root, new Vector3(2.4f, 7.8f, 106.2f), 1.1f, mats, meshes, -15f);
        CreatePysankaCompass(root, new Vector3(0.0f, 9.05f, 104.2f), mats, meshes, 0.6f);
        // Moving stone platform loop A (triangular patrol over the deep basin)
        PlatformRecord loopA = CreateMovingStonePlatform(
            root, "Z4_PlazaMovingSlab_A",
            new Vector3(-3.2f, 8.35f, 110.6f),
            new[]
            {
                new Vector3(-3.2f, 8.35f, 110.6f),
                new Vector3(3.2f, 8.35f, 110.6f),
                new Vector3(0.0f, 8.75f, 115.8f)
            },
            3.8f, 3.2f, 0.25f, mats
        );
        CreatePysankaCompass(root, new Vector3(0.0f, 9.9f, 112.2f), mats, meshes, 1.4f);
        ValidateJump(log, "Z4 Sunken West -> Moving Slab A (west)", p1, new PlatformRecord { name = loopA.name, center = new Vector3(-3.2f, 8.35f, 110.6f), halfW = loopA.halfW, halfD = loopA.halfD, topY = 8.35f });
        // Sunken central temple island (rotating blades + enemy stomp)
        PlatformRecord center = CreateTrypillianTerrace(root, "Z4_SunkenTempleIsle", new Vector3(0.0f, 8.9f, 119.0f), 8.2f, 6.4f, mats, meshes);
        ValidateJump(log, "Z4 Slab A (north) -> Sunken Temple Isle",
            new PlatformRecord { name = loopA.name, center = new Vector3(0.0f, 8.75f, 115.8f), halfW = loopA.halfW, halfD = loopA.halfD, topY = 8.75f }, center);
        CreateRotatingSpikeGantry(root, "Z4_SunkenSunBlades", new Vector3(0.0f, 8.9f, 119.0f), 2.6f, 0.27f, mats);
        CreatePatrollingEnemy(root, "Z4_SunMask_TempleIsle", true,
            new[] { new Vector3(-2.8f, 8.9f, 121.2f), new Vector3(2.8f, 8.9f, 121.2f) }, 0.21f, mats);
        PlaceTrypillianPillar(root, new Vector3(-3.65f, 8.9f, 116.2f), 1.2f, mats, meshes, 12f);
        PlaceTrypillianPillar(root, new Vector3(3.65f, 8.9f, 116.2f), 1.2f, mats, meshes, -12f);
        CreatePysankaCompass(root, new Vector3(-2.8f, 10.15f, 119.4f), mats, meshes, 2.2f);
        CreatePysankaCompass(root, new Vector3(2.8f, 10.15f, 119.4f), mats, meshes, 3.4f);
        // Moving stone platform loop B (figure-8 sweep to the east)
        PlatformRecord loopB = CreateMovingStonePlatform(
            root, "Z4_PlazaMovingSlab_B",
            new Vector3(4.2f, 9.2f, 124.6f),
            new[]
            {
                new Vector3(4.2f, 9.2f, 124.6f),
                new Vector3(4.2f, 9.6f, 129.0f),
                new Vector3(0.0f, 9.6f, 129.0f),
                new Vector3(0.0f, 9.2f, 124.6f)
            },
            3.8f, 3.2f, 0.26f, mats
        );
        ValidateJump(log, "Z4 Sunken Temple Isle -> Moving Slab B", center, new PlatformRecord { name = loopB.name, center = new Vector3(4.2f, 9.2f, 124.6f), halfW = loopB.halfW, halfD = loopB.halfD, topY = 9.2f });
        // Plaza east exit terrace -> Zone 5
        PlatformRecord p2 = CreateTrypillianTerrace(root, "Z4_PlazaEastExitTerrace", new Vector3(0.0f, 9.9f, 134.2f), 6.6f, 5.0f, mats, meshes);
        ValidateJump(log, "Z4 Moving Slab B (north) -> Plaza East Exit",
            new PlatformRecord { name = loopB.name, center = new Vector3(0.0f, 9.6f, 129.0f), halfW = loopB.halfW, halfD = loopB.halfD, topY = 9.6f }, p2);
        PlaceTrypillianPillar(root, new Vector3(-3.0f, 9.9f, 136.4f), 1.2f, mats, meshes, 16f);
        PlaceTrypillianPillar(root, new Vector3(3.0f, 9.9f, 136.4f), 1.2f, mats, meshes, -16f);
        PlaceSunflowerGlade(root, new Vector3(-2.6f, 9.9f, 131.8f), 0.8f, mats, 0.7f);
        CreatePysankaCompass(root, new Vector3(0.0f, 11.15f, 134.2f), mats, meshes, 4.6f);
        CreatePatrollingEnemy(root, "Z4_SunMask_PlazaExit", false,
            new[] { new Vector3(-2.2f, 9.9f, 134.2f), new Vector3(2.2f, 9.9f, 134.2f) }, 0.2f, mats);
        // --- SECRET BRANCH: upper riverbank jumps along the east cliff to the waving river snail! ---
        PlatformRecord sec1 = CreateRiverbankIsland(secretRoot, "Z4_Secret_RiverbankRock_1", new Vector3(7.6f, 9.1f, 116.6f), 3.6f, 3.4f, 2.6f, mats, meshes, true);
        CreateBonusCrystalGem(secretRoot, new Vector3(7.6f, 10.25f, 116.6f), mats.crystalCyan, meshes, 0.3f);
        ValidateJump(log, "Z4 Sunken Temple Isle -> Secret Rock 1", center, sec1);
        PlatformRecord sec2 = CreateRiverbankIsland(secretRoot, "Z4_Secret_RiverbankRock_2", new Vector3(10.6f, 9.8f, 111.2f), 3.6f, 3.4f, 2.8f, mats, meshes, true);
        PlaceReedClump(secretRoot, new Vector3(11.6f, 9.8f, 110.2f), 0.9f, mats, meshes, 40f);
        CreateBonusCrystalGem(secretRoot, new Vector3(10.6f, 10.95f, 111.2f), mats.crystalMagenta, meshes, 1.2f);
        ValidateJump(log, "Z4 Secret Rock 1 -> Secret Rock 2", sec1, sec2);
        PlatformRecord sec3 = CreateRiverbankIsland(secretRoot, "Z4_Secret_RiverbankRock_3", new Vector3(12.4f, 10.5f, 105.4f), 3.6f, 3.4f, 3.0f, mats, meshes, true);
        PlaceRiverBoulder(secretRoot, new Vector3(13.6f, 10.5f, 104.4f), 1.0f, mats, meshes, 22f);
        CreateBonusCrystalGem(secretRoot, new Vector3(12.4f, 11.65f, 105.4f), mats.crystalGold, meshes, 2.1f);
        ValidateJump(log, "Z4 Secret Rock 2 -> Secret Rock 3", sec2, sec3);
        PlatformRecord snailPeak = CreateRiverbankIsland(secretRoot, "Z4_Secret_RiverSnailSanctuary", new Vector3(13.6f, 11.2f, 99.6f), 6.4f, 5.8f, 3.2f, mats, meshes, true);
        ValidateJump(log, "Z4 Secret Rock 3 -> River Snail Sanctuary", sec3, snailPeak);
        PlaceSunflowerGlade(secretRoot, new Vector3(11.4f, 11.2f, 97.8f), 0.8f, mats, 0.6f);
        PlaceRiverBoulder(secretRoot, new Vector3(16.2f, 11.2f, 101.4f), 1.35f, mats, meshes, 61f);
        PlaceReedClump(secretRoot, new Vector3(15.6f, 11.2f, 97.6f), 1.0f, mats, meshes, 12f);
        BuildWavingRiverSnailEasterEgg(secretRoot, new Vector3(13.8f, 11.2f, 100.2f), mats, meshes, pixelFont, secretAudio);
        CreateBonusCrystalGem(secretRoot, new Vector3(11.8f, 12.35f, 99.2f), mats.crystalEmerald, meshes, 0.5f);
        CreateBonusCrystalGem(secretRoot, new Vector3(13.6f, 12.4f, 97.6f), mats.crystalCyan, meshes, 1.6f);
        CreateBonusCrystalGem(secretRoot, new Vector3(15.6f, 12.35f, 99.6f), mats.crystalGold, meshes, 2.7f);
    }
    // =========================================================================
    // ZONE 5: SOLAR PILLAR FALLS & FINISH ARCH
    // =========================================================================
    private static void BuildZone5(Transform root, RiverMats mats, RiverMeshes meshes, List<string> log)
    {
        PlatformRecord z4Exit = new PlatformRecord { name = "Z4_PlazaEastExitTerrace", center = new Vector3(0f, 9.9f, 134.2f), halfW = 3.3f, halfD = 2.5f, topY = 9.9f };
        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 11.3f, 139.6f), new Vector3(6.0f, 3.2f, 2.5f),
            "Zone 5 · Solar Pillar Falls", "SOLAR PILLAR FALLS", new Color(1.0f, 0.82f, 0.36f, 1f));
        // Climbing terrace 1 — right at the foot of the roaring falls
        PlatformRecord f1 = CreateTrypillianTerrace(root, "Z5_FallsFootTerrace", new Vector3(0f, 10.3f, 141.2f), 4.2f, 3.6f, mats, meshes);
        ValidateJump(log, "Z4 Plaza Exit -> Z5 Falls Foot", z4Exit, f1);
        PlaceTrypillianPillar(root, new Vector3(-1.75f, 10.3f, 143.0f), 1.05f, mats, meshes, 8f);
        CreatePysankaCompass(root, new Vector3(0.0f, 11.55f, 141.2f), mats, meshes, 0.4f);
        // Climbing terrace 2 — west switchback (elevated)
        PlatformRecord f2 = CreateTrypillianTerrace(root, "Z5_SolarClimbStone_West", new Vector3(-3.4f, 10.9f, 146.2f), 3.8f, 3.4f, mats, meshes);
        ValidateJump(log, "Z5 Falls Foot -> Solar Climb Stone W", f1, f2);
        PlaceTrypillianPillar(root, new Vector3(-4.95f, 10.9f, 147.6f), 1.25f, mats, meshes, 20f);
        CreatePysankaCompass(root, new Vector3(-3.4f, 12.15f, 146.2f), mats, meshes, 1.5f);
        // Moving solar stone platform (east-west shuttle across the falls)
        PlatformRecord f3 = CreateMovingStonePlatform(
            root, "Z5_SolarFallsMovingStone",
            new Vector3(-0.6f, 11.4f, 151.0f),
            new[] { new Vector3(-2.4f, 11.4f, 151.0f), new Vector3(2.4f, 11.6f, 151.0f) },
            3.6f, 3.0f, 0.28f, mats
        );
        ValidateJump(log, "Z5 Climb Stone W -> Moving Solar Stone", f2, f3);
        // Solar Altar — twin sweeping sun-blade gantry + Pysanka companions
        PlatformRecord altar = CreateTrypillianTerrace(root, "Z5_SolarAltar", new Vector3(0f, 11.9f, 155.8f), 5.8f, 4.8f, mats, meshes);
        ValidateJump(log, "Z5 Moving Solar Stone -> Solar Altar",
            new PlatformRecord { name = f3.name, center = new Vector3(0.0f, 11.5f, 151.0f), halfW = f3.halfW, halfD = f3.halfD, topY = 11.5f }, altar);
        CreateRotatingSpikeGantry(root, "Z5_SolarAltarBlades", new Vector3(0f, 11.9f, 155.8f), 2.35f, 0.34f, mats);
        CreatePysankaCompass(root, new Vector3(-2.2f, 13.15f, 155.8f), mats, meshes, 2.2f);
        CreatePysankaCompass(root, new Vector3(2.2f, 13.15f, 155.8f), mats, meshes, 3.6f);
        // Heroic leap stone — elite Solar Mask stomp
        PlatformRecord f4 = CreateTrypillianTerrace(root, "Z5_HeroicLeapStone", new Vector3(0f, 12.4f, 160.6f), 4.6f, 3.6f, mats, meshes);
        ValidateJump(log, "Z5 Solar Altar -> Heroic Leap Stone", altar, f4);
        CreatePatrollingEnemy(root, "Z5_SunMask_Elite", true,
            new[] { new Vector3(-1.6f, 12.4f, 160.6f), new Vector3(1.6f, 12.4f, 160.6f) }, 0.25f, mats);
        // Final climb terraces beside the roaring falls
        PlatformRecord f5 = CreateTrypillianTerrace(root, "Z5_FallsTopClimb_West", new Vector3(-2.8f, 12.95f, 165.6f), 3.8f, 3.4f, mats, meshes);
        ValidateJump(log, "Z5 Leap Stone -> Falls Top Climb", f4, f5);
        CreatePysankaCompass(root, new Vector3(-2.8f, 14.2f, 165.6f), mats, meshes, 4.4f);
        PlaceTrypillianPillar(root, new Vector3(-4.35f, 12.95f, 167.0f), 1.25f, mats, meshes, 26f);
        // Grand Solar Arch summit — finish portal to Level 3 ("Aurora Sun Peaks")
        PlatformRecord summit = CreateTrypillianTerrace(root, "Z5_SolarArchSummit", new Vector3(0f, 13.5f, 172.4f), 10.6f, 8.6f, mats, meshes);
        ValidateJump(log, "Z5 Falls Top Climb -> Solar Arch Summit", f5, summit);
        BuildGrandSolarFinishArch(root, new Vector3(0f, 13.5f, 174.6f), mats, meshes);
        PlaceTrypillianPillar(root, new Vector3(-4.65f, 13.5f, 169.8f), 1.15f, mats, meshes, 10f);
        PlaceTrypillianPillar(root, new Vector3(4.65f, 13.5f, 169.8f), 1.15f, mats, meshes, -10f);
        PlaceSunflowerGlade(root, new Vector3(-4.2f, 13.5f, 173.0f), 1.0f, mats, 0.3f);
        PlaceSunflowerGlade(root, new Vector3(4.2f, 13.5f, 173.0f), 1.0f, mats, 1.5f);
        PlaceCrystalCluster(root, new Vector3(-4.8f, 13.5f, 176.6f), 1.5f, mats.crystalEmerald, meshes);
        PlaceCrystalCluster(root, new Vector3(4.8f, 13.5f, 176.6f), 1.5f, mats.crystalCyan, meshes);
        CreatePysankaCompass(root, new Vector3(0f, 14.75f, 169.6f), mats, meshes, 5.1f);
    }
    // =========================================================================
    // ARCHITECTURE & PROP BUILDERS
    // =========================================================================
    private static PlatformRecord CreateRiverbankIsland(Transform parent, string name, Vector3 center, float width, float depth, float cragHeight, RiverMats mats, RiverMeshes meshes, bool grassy)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = center;
        root.layer = GroundLayer;
        float slabH = 0.56f;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, slabH, depth);
        col.center = new Vector3(0f, -slabH * 0.5f, 0f);
        // Grassy mossy top deck (riverbank meadow)
        CreateMeshChild(root.transform, "BankTop", PrimitiveType.Cube,
            new Vector3(0f, -0.12f, 0f), new Vector3(width, 0.24f, depth), grassy ? mats.riverbankGrass : mats.riverMoss);
        // Offset inner grass strip (+0.03f above BankTop surface at Y=0) to eliminate Z-fighting
        CreateMeshChild(root.transform, "BankTrim", PrimitiveType.Cube,
            new Vector3(0f, DeckOverlayOffset - 0.05f, 0f), new Vector3(width * 0.72f, 0.10f, depth * 0.72f), mats.riverbankGrassLight);
        // Warm river-rock rim tucked 0.01f under the grass (no gap, no coplanar face)
        CreateMeshChild(root.transform, "BankRockRim", PrimitiveType.Cube,
            new Vector3(0f, -0.41f, 0f), new Vector3(width * 1.05f, 0.36f, depth * 1.05f), mats.riverRockWarm);
        // Faceted mossy underside crag
        GameObject crag = CreateCustomMeshChild(root.transform, "BankCrag", meshes.cragIsland,
            new Vector3(0f, -0.58f, 0f), new Vector3(width * 0.52f, cragHeight, depth * 0.52f), mats.riverRock);
        crag.transform.localRotation = Quaternion.Euler(0f, (name.GetHashCode() & 7) * 45f, 0f);
        PlatformRecord rec = new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
        allPlatforms.Add(rec);
        return rec;
    }
    private static PlatformRecord CreateTrypillianTerrace(Transform parent, string name, Vector3 center, float width, float depth, RiverMats mats, RiverMeshes meshes, bool includeGoldInlay = true)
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
        // Carved golden rhombus inlay raised +0.03f above IvoryDeck top (Y=0) so it renders cleanly with zero Z-fighting
        if (includeGoldInlay)
        {
            GameObject diamond = CreateMeshChild(root.transform, "GoldRombInlay", PrimitiveType.Cube,
                new Vector3(0f, DeckOverlayOffset - 0.02f, 0f), new Vector3(Mathf.Min(width, depth) * 0.34f, 0.04f, Mathf.Min(width, depth) * 0.34f), mats.sunGold);
            diamond.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }
        CreateCustomMeshChild(root.transform, "StoneUnderCrag", meshes.cragIsland,
            new Vector3(0f, -0.55f, 0f), new Vector3(width * 0.48f, 1.9f, depth * 0.48f), mats.trypillianDark);
        PlatformRecord rec = new PlatformRecord { name = name, center = center, halfW = width * 0.5f, halfD = depth * 0.5f, topY = center.y };
        allPlatforms.Add(rec);
        return rec;
    }
    private static PlatformRecord CreateMovingLogPlatform(Transform parent, string name, Vector3 startPos, Vector3[] waypoints, float width, float depth, float speed, RiverMats mats, RiverMeshes meshes, float phase = 0f)
    {
        movingPlatformCount++;
        GameObject wrapper = new GameObject(name + "_Rig");
        wrapper.transform.SetParent(parent);
        GameObject[] wpObjs = CreateWaypoints(wrapper.transform, waypoints);
        // Moving root keeps scale (1,1,1) so StickyPlatform parenting NEVER skews Dim.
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
            GameObject log = CreateCustomMeshChild(mover.transform, $"TimberLog_{i}", meshes.logBark,
                new Vector3(0f, -0.28f, zOff), new Vector3(width * 0.98f, logDia * 0.96f, logDia * 0.96f), mats.beaverLog);
        }
        // Cut end grains
        for (int i = 0; i < logCount; i++)
        {
            float zOff = -depth * 0.5f + logDia * (i + 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject cap = CreateMeshChild(mover.transform, $"LogEnd_{i}_{side}", PrimitiveType.Cylinder,
                    new Vector3(side * (width * 0.5f + 0.01f), -0.28f, zOff),
                    new Vector3(logDia * 0.80f, 0.03f, logDia * 0.80f), mats.logEndGrain);
                cap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }
        // Flax-lashing cross ropes binding the raft
        for (int rx = -1; rx <= 1; rx += 2)
        {
            CreateMeshChild(mover.transform, $"Rope_{rx}", PrimitiveType.Cube,
                new Vector3(rx * width * 0.30f, -0.26f, 0f), new Vector3(0.24f, 0.62f, depth + 0.1f), mats.ropeBind);
        }
        // A bright gold trim band near the leading edge so the raft reads from far away
        CreateMeshChild(mover.transform, "RaftGuideTrim", PrimitiveType.Cube,
            new Vector3(width * 0.44f, -0.02f, 0f), new Vector3(0.16f, 0.08f, depth * 0.92f), mats.sunGold);
        if (phase > 0.01f)
        {
            GameObject bobPivot = new GameObject("RaftBob");
            bobPivot.transform.SetParent(mover.transform, false);
        }
        PlatformRecord rec = new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
        allPlatforms.Add(rec);
        return rec;
    }
    private static PlatformRecord CreateMovingStonePlatform(Transform parent, string name, Vector3 startPos, Vector3[] waypoints, float width, float depth, float speed, RiverMats mats)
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
            new Vector3(0f, -0.40f, 0f), new Vector3(width * 1.05f, 0.28f, depth * 1.05f), mats.riverSandstone);
        CreateMeshChild(mover.transform, "GlowTrim", PrimitiveType.Cube,
            new Vector3(0f, -0.56f, 0f), new Vector3(width * 0.72f, 0.14f, depth * 0.72f), mats.crystalCyan);
        PlatformRecord rec = new PlatformRecord { name = name, center = startPos, halfW = width * 0.5f, halfD = depth * 0.5f, topY = startPos.y };
        allPlatforms.Add(rec);
        return rec;
    }
    private static void PlaceTrypillianPillar(Transform parent, Vector3 basePos, float scale, RiverMats mats, RiverMeshes meshes, float yaw)
    {
        GameObject pillar = new GameObject("Trypillian_Pillar");
        pillar.transform.SetParent(parent);
        pillar.transform.position = basePos;
        pillar.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        pillar.transform.localScale = Vector3.one * scale;
        // Step base (terracotta)
        CreateMeshChild(pillar.transform, "Base", PrimitiveType.Cylinder,
            new Vector3(0f, 0.15f, 0f), new Vector3(1.22f, 0.15f, 1.22f), mats.trypillianClay);
        CreateMeshChild(pillar.transform, "BaseIvory", PrimitiveType.Cylinder,
            new Vector3(0f, 0.34f, 0f), new Vector3(0.98f, 0.06f, 0.98f), mats.trypillianIvory);
        // Fluted ivory shaft
        CreateCustomMeshChild(pillar.transform, "FlutedShaft", meshes.flutedPillar,
            new Vector3(0f, 1.46f, 0f), new Vector3(0.72f, 2.24f, 0.72f), mats.trypillianIvory);
        // Painted Trypillian banding
        CreateMeshChild(pillar.transform, "PaintedBand", PrimitiveType.Cylinder,
            new Vector3(0f, 1.42f, 0f), new Vector3(0.80f, 0.10f, 0.80f), mats.trypillianPainted);
        CreateMeshChild(pillar.transform, "GoldBand", PrimitiveType.Cylinder,
            new Vector3(0f, 2.32f, 0f), new Vector3(0.80f, 0.07f, 0.80f), mats.sunGold);
        // Echinus + abacus capital
        CreateMeshChild(pillar.transform, "Echinus", PrimitiveType.Cylinder,
            new Vector3(0f, 2.62f, 0f), new Vector3(1.06f, 0.10f, 1.06f), mats.trypillianClay);
        CreateMeshChild(pillar.transform, "Abacus", PrimitiveType.Cube,
            new Vector3(0f, 2.76f, 0f), new Vector3(1.18f, 0.18f, 1.18f), mats.trypillianIvory);
        // Carved golden sun-diamond finial
        CreateMeshChild(pillar.transform, "SunFinial", PrimitiveType.Cube,
            new Vector3(0f, 2.94f, 0f), new Vector3(0.46f, 0.20f, 0.46f), mats.sunGold)
            .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
    }
    private static void PlaceTrypillianGateArch(Transform parent, Vector3 baseCenter, float width, float height, RiverMats mats, RiverMeshes meshes)
    {
        // Zone 1 boundary gateway: twin Trypillian pillars flanked wide to the left/right edges.
        // Spanning ArchBeam, ArchBeamIvory, SunEmblem ring, and SunGem were removed so the
        // center 40% camera-to-player sightline into Zone 2 stays completely unobstructed.
        GameObject arch = new GameObject("Trypillian_GateArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(arch.transform, $"Pillar_{side}", meshes.flutedPillar,
                new Vector3(side * width * 0.5f, height * 0.5f, 0f), new Vector3(0.62f, height, 0.62f), mats.trypillianIvory);
            CreateMeshChild(arch.transform, $"GateBase_{side}", PrimitiveType.Cube,
                new Vector3(side * width * 0.5f, 0.15f, 0f), new Vector3(1.05f, 0.3f, 1.05f), mats.trypillianClay);
            CreateMeshChild(arch.transform, $"Cap_{side}", PrimitiveType.Cube,
                new Vector3(side * width * 0.5f, height + 0.15f, 0f), new Vector3(1.15f, 0.3f, 1.15f), mats.trypillianClay);
            CreateMeshChild(arch.transform, $"PaintedBand_{side}", PrimitiveType.Cylinder,
                new Vector3(side * width * 0.5f, height * 0.55f, 0f), new Vector3(0.80f, 0.10f, 0.80f), mats.trypillianPainted);
            // Compact sun-gold finial orb atop each flanking pillar (no spanning ring or beam)
            CreateMeshChild(arch.transform, $"CapOrb_{side}", PrimitiveType.Sphere,
                new Vector3(side * width * 0.5f, height + 0.52f, 0f), new Vector3(0.36f, 0.36f, 0.36f), mats.sunGold);
        }
    }
    private static void PlaceSunflowerGlade(Transform parent, Vector3 basePos, float scale, RiverMats mats, float phase)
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
    private static void PlaceCrystalCluster(Transform parent, Vector3 pos, float scale, Material mat, RiverMeshes meshes)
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
    private static void PlaceTrailSignpost(Transform parent, Vector3 basePos, RiverMats mats)
    {
        GameObject post = new GameObject("TrailSignpost");
        post.transform.SetParent(parent);
        post.transform.position = basePos;
        CreateMeshChild(post.transform, "Post", PrimitiveType.Cylinder,
            new Vector3(0f, 0.72f, 0f), new Vector3(0.14f, 0.72f, 0.14f), mats.beaverLog);
        GameObject arrow = CreateMeshChild(post.transform, "Pointer", PrimitiveType.Cube,
            new Vector3(0f, 1.25f, 0.16f), new Vector3(0.22f, 0.34f, 0.92f), mats.sunGold);
        arrow.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
        // Small painted roof strip to read as a wooden river sign
        CreateMeshChild(post.transform, "SignBoard", PrimitiveType.Cube,
            new Vector3(0f, 1.25f, -0.22f), new Vector3(0.74f, 0.34f, 0.12f), mats.trypillianIvory);
    }
    private static void PlaceDirectionArrowSign(Transform parent, Vector3 basePos, float yaw, RiverMats mats)
    {
        GameObject sign = new GameObject("TrailDirectionArrow");
        sign.transform.SetParent(parent);
        sign.transform.position = basePos;
        sign.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        CreateMeshChild(sign.transform, "Post", PrimitiveType.Cylinder,
            new Vector3(0f, 0.56f, 0f), new Vector3(0.14f, 0.56f, 0.14f), mats.beaverLog);
        CreateMeshChild(sign.transform, "Shaft", PrimitiveType.Cube,
            new Vector3(0f, 1.12f, 0.08f), new Vector3(0.24f, 0.24f, 0.78f), mats.sunGold);
        GameObject tipL = CreateMeshChild(sign.transform, "TipL", PrimitiveType.Cube,
            new Vector3(-0.20f, 1.12f, 0.44f), new Vector3(0.18f, 0.24f, 0.52f), mats.sunGold);
        tipL.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        GameObject tipR = CreateMeshChild(sign.transform, "TipR", PrimitiveType.Cube,
            new Vector3(0.20f, 1.12f, 0.44f), new Vector3(0.18f, 0.24f, 0.52f), mats.sunGold);
        tipR.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
        CreateMeshChild(sign.transform, "BaseRing", PrimitiveType.Cylinder,
            new Vector3(0f, 0.08f, 0f), new Vector3(0.42f, 0.08f, 0.42f), mats.trypillianClay);
    }
    private static void PlaceRiverBoulder(Transform parent, Vector3 basePos, float scale, RiverMats mats, RiverMeshes meshes, float yaw)
    {
        GameObject boulder = CreateCustomMeshChild(parent, "MossyRiverBoulder", meshes.mossyBoulder,
            basePos + Vector3.up * (0.18f * scale), new Vector3(1.1f, 0.9f, 1.1f) * scale, mats.riverRock);
        boulder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        // Moss cap on top of the rock
        GameObject moss = CreateCustomMeshChild(boulder.transform, "MossCap", meshes.riverRock,
            new Vector3(0.05f, 0.46f, -0.04f), new Vector3(0.62f, 0.30f, 0.58f), mats.riverMoss);
        moss.transform.localRotation = Quaternion.Euler(0f, yaw * 2f, 0f);
        // A lighter sunlit facet chunk beside it
        if (scale > 1.0f)
        {
            CreateCustomMeshChild(boulder.transform, "SunlitFacet", meshes.riverRock,
                new Vector3(0.34f, 0.18f, 0.26f), new Vector3(0.42f, 0.36f, 0.40f), mats.riverRockSunlit);
        }
    }
    private static void PlaceReedClump(Transform parent, Vector3 basePos, float scale, RiverMats mats, RiverMeshes meshes, float yaw)
    {
        GameObject reeds = CreateCustomMeshChild(parent, "ReedClump", meshes.reedClump,
            basePos + Vector3.up * 0.02f, new Vector3(0.8f, 1.2f, 0.8f) * scale, mats.reedGreen);
        reeds.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        AddAmbientBobAndSway(reeds, 0f, 1f, new Vector3(1.6f, 0f, 2.4f), 0.9f, yaw * 0.05f);
    }
    private static void PlaceLogRaftBeaver(Transform parent, Vector3 pos, RiverMats mats)
    {
        GameObject beaver = new GameObject("RaftBeaver");
        beaver.transform.SetParent(parent);
        beaver.transform.position = pos;
        beaver.transform.localRotation = Quaternion.Euler(0f, 120f, 0f);
        CreateMeshChild(beaver.transform, "BeaverBody", PrimitiveType.Sphere,
            new Vector3(0f, 0.42f, 0f), new Vector3(0.56f, 0.44f, 0.72f), mats.beaverFur);
        CreateMeshChild(beaver.transform, "BeaverHead", PrimitiveType.Sphere,
            new Vector3(0f, 0.58f, 0.36f), new Vector3(0.36f, 0.34f, 0.36f), mats.beaverFur);
        CreateMeshChild(beaver.transform, "BeaverSnout", PrimitiveType.Sphere,
            new Vector3(0f, 0.50f, 0.52f), new Vector3(0.20f, 0.14f, 0.16f), mats.beaverTail);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(beaver.transform, $"BeaverEar_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.15f, 0.74f, 0.30f), new Vector3(0.10f, 0.10f, 0.06f), mats.beaverFur);
            CreateMeshChild(beaver.transform, $"BeaverEye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.11f, 0.62f, 0.51f), new Vector3(0.06f, 0.07f, 0.04f), mats.eyeDark);
        }
        // Flat beaver tail drags along the raft deck
        GameObject tail = CreateMeshChild(beaver.transform, "BeaverTail", PrimitiveType.Cube,
            new Vector3(0f, 0.16f, -0.44f), new Vector3(0.42f, 0.08f, 0.56f), mats.beaverTail);
        tail.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
        AddAmbientBobAndSway(beaver, 0.03f, 1.6f, new Vector3(0f, 3f, 0f), 0.8f, 0.4f);
    }
    private static void PlaceWavingDuckDecor(Transform parent, Vector3 pos, float scale, RiverMats mats, RiverMeshes meshes)
    {
        GameObject duck = new GameObject("RiverMallard");
        duck.transform.SetParent(parent);
        duck.transform.position = pos;
        duck.transform.localScale = Vector3.one * scale;
        CreateMeshChild(duck.transform, "DuckBody", PrimitiveType.Sphere,
            new Vector3(0f, 0.34f, 0f), new Vector3(0.54f, 0.40f, 0.74f), mats.duckYellow);
        CreateMeshChild(duck.transform, "DuckHead", PrimitiveType.Sphere,
            new Vector3(0f, 0.56f, 0.34f), new Vector3(0.32f, 0.32f, 0.32f), mats.duckYellow);
        CreateMeshChild(duck.transform, "DuckBill", PrimitiveType.Cube,
            new Vector3(0f, 0.52f, 0.55f), new Vector3(0.20f, 0.08f, 0.22f), mats.duckBill);
        CreateMeshChild(duck.transform, "DuckWing", PrimitiveType.Cube,
            new Vector3(0.26f, 0.38f, -0.05f), new Vector3(0.10f, 0.08f, 0.38f), mats.sunflowerPetal);
        CreateMeshChild(duck.transform, "DuckWingR", PrimitiveType.Cube,
            new Vector3(-0.26f, 0.38f, -0.05f), new Vector3(0.10f, 0.08f, 0.38f), mats.sunflowerPetal);
        AddAmbientBobAndSway(duck, 0.06f, 1.4f, new Vector3(0f, 12f, 0f), 0.6f, 0f);
    }
    private static void CreateBeaverLodge(Transform parent, Vector3 pos, RiverMats mats, float scale)
    {
        GameObject lodge = new GameObject("BeaverLodge");
        lodge.transform.SetParent(parent);
        lodge.transform.position = pos;
        lodge.transform.localScale = Vector3.one * scale;
        // Dome of crossed logs
        for (int i = 0; i < 7; i++)
        {
            float a = i * (Mathf.PI / 3.5f);
            GameObject log = CreateMeshChild(lodge.transform, $"LodgeLog_{i}", PrimitiveType.Cylinder,
                new Vector3(Mathf.Cos(a) * 1.3f, 0.36f + (i % 2) * 0.16f, Mathf.Sin(a) * 1.1f),
                new Vector3(0.44f, 1.25f, 0.44f), mats.beaverLog);
            log.transform.localRotation = Quaternion.Euler(78f, a * Mathf.Rad2Deg, i * 6f);
        }
        CreateMeshChild(lodge.transform, "LodgeCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.5f, 0f), new Vector3(1.9f, 1.2f, 1.7f), mats.beaverLog);
        CreateMeshChild(lodge.transform, "LodgeMud", PrimitiveType.Sphere,
            new Vector3(0.2f, 0.72f, 0.2f), new Vector3(1.3f, 0.7f, 1.2f), mats.riverMoss);
        CreateMeshChild(lodge.transform, "LodgeRoofCap", PrimitiveType.Sphere,
            new Vector3(0f, 1.06f, 0f), new Vector3(1.1f, 0.5f, 1.0f), mats.cedarShingle);
    }
    private static void BuildCheckpointShrine(Transform parent, Vector3 baseCenter, RiverMats mats, RiverMeshes meshes, AudioSource sfx)
    {
        GameObject shrine = new GameObject("Checkpoint_Shrine_Riverlands");
        shrine.transform.SetParent(parent);
        shrine.transform.position = baseCenter;
        // Twin carved Trypillian pillars flanked wide to the terrace outer edges.
        // Spanning Lintel, LintelIvory, and LintelSunRing were removed so the forward sightline stays clear.
        const float pillarSpacing = 3.75f;
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(shrine.transform, $"Pillar_{side}", meshes.flutedPillar,
                new Vector3(side * pillarSpacing, 1.95f, 0.2f), new Vector3(0.55f, 3.9f, 0.55f), mats.trypillianIvory);
            CreateMeshChild(shrine.transform, $"PillarBase_{side}", PrimitiveType.Cube,
                new Vector3(side * pillarSpacing, 0.16f, 0.2f), new Vector3(0.8f, 0.32f, 0.8f), mats.trypillianClay);
            CreateMeshChild(shrine.transform, $"PillarBand_{side}", PrimitiveType.Cylinder,
                new Vector3(side * pillarSpacing, 2.5f, 0.2f), new Vector3(0.66f, 0.1f, 0.66f), mats.trypillianPainted);
            CreateMeshChild(shrine.transform, $"PillarCap_{side}", PrimitiveType.Cube,
                new Vector3(side * pillarSpacing, 3.95f, 0.2f), new Vector3(1.1f, 0.3f, 1.1f), mats.trypillianClay);
        }
        // Glowing beacon diamonds that ignite from dormant teal to radiant gold
        GameObject leftFlame = CreateCustomMeshChild(shrine.transform, "BeaconFlame_L", meshes.crystalOcta,
            new Vector3(-pillarSpacing, 4.65f, 0.2f), new Vector3(0.55f, 0.85f, 0.55f), mats.checkpointDormant);
        GameObject rightFlame = CreateCustomMeshChild(shrine.transform, "BeaconFlame_R", meshes.crystalOcta,
            new Vector3(pillarSpacing, 4.65f, 0.2f), new Vector3(0.55f, 0.85f, 0.55f), mats.checkpointDormant);
        // Raised high above the lane so the shrine reads clearly without obstructing the camera
        GameObject centerRomb = CreateCustomMeshChild(shrine.transform, "CenterRombBeacon", meshes.crystalOcta,
            new Vector3(0f, 6.6f, 0.2f), new Vector3(0.85f, 1.15f, 0.85f), mats.checkpointDormant);
        AddAmbientSpin(centerRomb, new Vector3(0f, 48f, 0f), 0.18f);
        // Single crisp golden checkpoint diamond raised +0.03f above IvoryDeck (Y=0) to avoid Z-fighting
        GameObject pad = CreateMeshChild(shrine.transform, "RombPad", PrimitiveType.Cube,
            new Vector3(0f, DeckOverlayOffset - 0.02f, 0f), new Vector3(2.4f, 0.04f, 2.4f), mats.sunGold);
        pad.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        // Spawn point
        GameObject spawnPt = new GameObject("CheckpointSpawnPoint");
        spawnPt.transform.SetParent(shrine.transform, false);
        spawnPt.transform.localPosition = new Vector3(0f, 0.85f, -1.2f);
        // World-space floating label shown upon trigger
        GameObject worldLabel = CreateWorldPopupText(shrine.transform, "TRYPILLIAN RIVERLANDS", new Vector3(0f, 3.4f, 0.2f), new Color(1.0f, 0.88f, 0.20f, 1f), 0.22f);
        worldLabel.SetActive(false);
        // Trigger volume: activates checkpoint, plays chime and the zone banner
        GameObject trigObj = new GameObject("CheckpointTrigger");
        trigObj.transform.SetParent(shrine.transform, false);
        BoxCollider col = trigObj.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.6f, 3.4f, 4.2f);
        col.center = new Vector3(0f, 1.7f, 0f);
        Level03TriggerEvent evt = trigObj.AddComponent<Level03TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Zone 3 · Checkpoint Shrine";
        so.FindProperty("popupMessage").stringValue = "TRYPILLIAN RIVERLANDS";
        so.FindProperty("popupColor").colorValue = new Color(0.42f, 0.96f, 0.86f, 1f);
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
    private static void BuildWavingRiverSnailEasterEgg(Transform parent, Vector3 basePos, RiverMats mats, RiverMeshes meshes, Font pixelFont, AudioSource sfx)
    {
        GameObject snailRoot = new GameObject("EasterEgg_WavingRiverSnail");
        snailRoot.transform.SetParent(parent);
        snailRoot.transform.position = basePos;
        snailRoot.transform.localRotation = Quaternion.Euler(0f, -135f, 0f);
        // Cozy moss pedestal stone
        CreateMeshChild(snailRoot.transform, "SnailPedestal", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(1.65f, 0.14f, 1.65f), mats.riverRock);
        GameObject bodyRig = new GameObject("SnailBodyRig");
        bodyRig.transform.SetParent(snailRoot.transform, false);
        bodyRig.transform.localPosition = new Vector3(0f, 0.30f, 0f);
        AddAmbientBobAndSway(bodyRig, 0.04f, 2.1f, new Vector3(0f, 4f, 0f), 1.4f, 0f);
        CreateMeshChild(bodyRig.transform, "BodyFoot", PrimitiveType.Capsule,
            new Vector3(0f, 0.08f, -0.05f), new Vector3(0.46f, 0.56f, 0.42f), mats.snailBody).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreateMeshChild(bodyRig.transform, "Head", PrimitiveType.Sphere,
            new Vector3(0f, 0.38f, 0.40f), new Vector3(0.46f, 0.44f, 0.44f), mats.snailBody);
        // Spiraled Trypillian terracotta-and-gold shell
        GameObject shell = CreateCustomMeshChild(bodyRig.transform, "ShellOuter", meshes.snailShell,
            new Vector3(0f, 0.52f, -0.18f), new Vector3(0.96f, 0.96f, 0.96f), mats.snailShell);
        GameObject spiralRing = CreateCustomMeshChild(bodyRig.transform, "ShellSpiralTrim", meshes.torusRing,
            new Vector3(0.24f, 0.50f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold);
        spiralRing.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        GameObject spiralRing2 = CreateCustomMeshChild(bodyRig.transform, "ShellSpiralTrimL", meshes.torusRing,
            new Vector3(-0.24f, 0.50f, -0.18f), new Vector3(0.32f, 0.32f, 0.32f), mats.sunGold);
        spiralRing2.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateMeshChild(bodyRig.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(side * 0.14f, 0.65f, 0.46f), new Vector3(0.06f, 0.16f, 0.06f), mats.snailBody);
            CreateMeshChild(bodyRig.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f, 0.80f, 0.48f), new Vector3(0.14f, 0.14f, 0.14f), mats.eyeDark);
            CreateMeshChild(bodyRig.transform, $"EyeGlint_{side}", PrimitiveType.Sphere,
                new Vector3(side * 0.14f + 0.03f, 0.83f, 0.54f), new Vector3(0.045f, 0.045f, 0.045f), mats.eyeGlow);
        }
        // Animated WAVING hand / leaf-arm
        GameObject waveArmPivot = new GameObject("WavingArmPivot");
        waveArmPivot.transform.SetParent(bodyRig.transform, false);
        waveArmPivot.transform.localPosition = new Vector3(0.24f, 0.38f, 0.36f);
        CreateMeshChild(waveArmPivot.transform, "Arm", PrimitiveType.Capsule,
            new Vector3(0.12f, 0.14f, 0.04f), new Vector3(0.10f, 0.22f, 0.10f), mats.snailBody).transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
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
        GameObject worldLabel = CreateWorldPopupText(snailRoot.transform, "RIVER SNAIL!", new Vector3(0f, 1.9f, 0f), new Color(1.0f, 0.80f, 0.26f, 1f), 0.19f);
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
        so.FindProperty("popupMessage").stringValue = "SECRET RIVER SNAIL!";
        so.FindProperty("popupColor").colorValue = new Color(1.0f, 0.80f, 0.26f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.4f;
        so.FindProperty("triggerOnce").boolValue = true;
        so.FindProperty("triggerSound").objectReferenceValue = sfx;
        so.FindProperty("worldPopupObject").objectReferenceValue = worldLabel;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void BuildGrandSolarFinishArch(Transform parent, Vector3 baseCenter, RiverMats mats, RiverMeshes meshes)
    {
        GameObject arch = new GameObject("SolarPillar_FinishArch");
        arch.transform.SetParent(parent);
        arch.transform.position = baseCenter;
        // Grand twin Trypillian solar pillars flanked wide to the summit outer edges.
        // Spanning ArchLintel, ArchRibs, and giant FinishSunHalo ring were removed, and
        // the flagpole/flag/crest moved off center onto the right pillar so the portal
        // sightline into Level 3 is wide open.
        const float pillarSpacing = 4.45f;
        for (int side = -1; side <= 1; side += 2)
        {
            CreateCustomMeshChild(arch.transform, $"ArchPillar_{side}", meshes.flutedPillar,
                new Vector3(side * pillarSpacing, 3.0f, 0f), new Vector3(0.82f, 6.0f, 0.82f), mats.trypillianIvory);
            CreateMeshChild(arch.transform, $"ArchBase_{side}", PrimitiveType.Cube,
                new Vector3(side * pillarSpacing, 0.32f, 0f), new Vector3(1.5f, 0.64f, 1.5f), mats.trypillianClay);
            CreateMeshChild(arch.transform, $"ArchBand_{side}", PrimitiveType.Cylinder,
                new Vector3(side * pillarSpacing, 3.0f, 0f), new Vector3(1.08f, 0.16f, 1.08f), mats.trypillianPainted);
            CreateMeshChild(arch.transform, $"ArchGoldBand_{side}", PrimitiveType.Cylinder,
                new Vector3(side * pillarSpacing, 4.6f, 0f), new Vector3(0.96f, 0.10f, 0.96f), mats.sunGold);
            CreateMeshChild(arch.transform, $"ArchCap_{side}", PrimitiveType.Cube,
                new Vector3(side * pillarSpacing, 6.18f, 0f), new Vector3(1.6f, 0.38f, 1.6f), mats.trypillianClay);
            GameObject brazier = CreateCustomMeshChild(arch.transform, $"BrazierFlame_{side}", meshes.crystalOcta,
                new Vector3(side * pillarSpacing, 6.85f, 0f), new Vector3(0.68f, 1.1f, 0.68f), mats.crystalGold);
            AddAmbientSpin(brazier, new Vector3(0f, 55f, 0f), 0.16f);
        }
        // Sculpted solar dial crowning the left flanking pillar
        GameObject dial = CreateCustomMeshChild(arch.transform, "SolarDial", meshes.sunDial,
            new Vector3(-pillarSpacing, 8.05f, 0f), new Vector3(1.35f, 1.35f, 1.35f), mats.crystalGold);
        AddAmbientSpin(dial, new Vector3(0f, 22f, 0f), 0.12f);
        // Hero flagpole + Ukrainian azure & gold flag mounted on the right flanking pillar
        CreateMeshChild(arch.transform, "FlagPole", PrimitiveType.Cylinder,
            new Vector3(pillarSpacing, 4.6f, 0.85f), new Vector3(0.18f, 4.6f, 0.18f), mats.sunGold);
        GameObject tryzubTop = CreateCustomMeshChild(arch.transform, "Tryzub_Crest_Finial", meshes.tryzub,
            new Vector3(pillarSpacing, 9.8f, 0.85f), new Vector3(0.95f, 0.95f, 0.95f), mats.ukraineGold);
        AddAmbientBobAndSway(tryzubTop, 0.08f, 1.6f, new Vector3(0f, 14f, 0f), 1.1f, 0f);
        GameObject flagPivot = new GameObject("HeroFlagPivot");
        flagPivot.transform.SetParent(arch.transform, false);
        flagPivot.transform.localPosition = new Vector3(pillarSpacing + 0.12f, 7.6f, 0.85f);
        AddAmbientBobAndSway(flagPivot, 0f, 1f, new Vector3(0f, 10f, 0f), 2.4f, 0f);
        CreateCustomMeshChild(flagPivot.transform, "Flag_TopAzure", meshes.flagWave,
            new Vector3(1.35f, 0.42f, 0f), new Vector3(2.6f, 0.82f, 1f), mats.flagAzure);
        CreateCustomMeshChild(flagPivot.transform, "Flag_BottomGold", meshes.flagWave,
            new Vector3(1.35f, -0.42f, 0f), new Vector3(2.6f, 0.82f, 1f), mats.flagGold);
        // Finish Trigger using existing Finish.cs (loads buildIndex + 1 -> Level 3!)
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(arch.transform, false);
        finish.transform.localPosition = new Vector3(0f, 1.9f, 0.3f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.6f, 3.6f, 2.8f);
        finish.AddComponent<Finish>();
        // Compact flat golden portal threshold ring resting on the summit deck (+0.10f)
        GameObject beam = CreateCustomMeshChild(finish.transform, "FinishPortalRing", meshes.torusRing,
            new Vector3(0f, -1.80f, 0f), new Vector3(1.1f, 1.1f, 1.1f), mats.crystalGold);
        beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        AddAmbientSpin(beam, new Vector3(0f, 0f, 40f), 0.12f);
    }
    // =========================================================================
    // COLLECTIBLES, ENEMIES, HAZARDS
    // =========================================================================
    private static void CreatePysankaCompass(Transform parent, Vector3 pos, RiverMats mats, RiverMeshes meshes, float phase)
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
        GameObject ring = CreateCustomMeshChild(visual.transform, "CompassRing", meshes.torusRing,
            Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), mats.crystalGold);
        ring.transform.localRotation = Quaternion.Euler(28f, 0f, 18f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            GameObject pt = CreateCustomMeshChild(ring.transform, $"SunPoint_{i}", meshes.crystalOcta,
                new Vector3(Mathf.Cos(a) * 0.44f, Mathf.Sin(a) * 0.44f, 0f),
                new Vector3(0.14f, 0.20f, 0.14f), mats.sunGold);
            pt.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
        }
    }
    private static void CreateBonusCrystalGem(Transform parent, Vector3 pos, Material gemMat, RiverMeshes meshes, float phase)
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
            Vector3.zero, new Vector3(0.56f, 0.56f, 0.56f), gemMat);
        halo.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
    }
    private static void CreatePatrollingEnemy(Transform parent, string name, bool solarVariant, Vector3[] waypoints, float speed, RiverMats mats)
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
        Material bodyMat = solarVariant ? mats.enemySolar : mats.enemyRiver;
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
    private static void CreateRotatingSpikeGantry(Transform parent, string name, Vector3 platformCenter, float radius, float speedY, RiverMats mats)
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
            new Vector3(0f, 0.15f, 0f), new Vector3(0.56f, 0.52f, 0.56f), mats.trypillianDark);
        CreateMeshChild(hub.transform, "HubCap", PrimitiveType.Sphere,
            new Vector3(0f, 0.62f, 0f), new Vector3(0.52f, 0.30f, 0.52f), mats.sunGold);
        // Opposing crimson-amber sweeping spike arms (isTrigger so clean lethal hit)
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
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject spike = CreateMeshChild(beam.transform, $"EndSpike_{side}", PrimitiveType.Cube,
                new Vector3(side * radius, 0f, 0f), new Vector3(0.32f, 0.42f, 0.32f), mats.hazardCrimson);
            spike.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
        }
    }
    // =========================================================================
    // ATMOSPHERE, LIGHTING, VISTA, HUD, PLAYER
    // =========================================================================
    private static void SetupAtmosphereAndLighting(RiverMats mats, RiverMeshes meshes)
    {
        Transform envRoot = NewGroup("SkyAtmosphere");
        RenderSettings.skybox = mats.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.68f, 0.80f, 0.94f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.72f, 0.66f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.40f, 0.32f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.78f, 0.84f, 0.86f);
        RenderSettings.fogDensity = 0.0026f;
        GameObject lightObj = new GameObject("MorningSun Directional Light");
        Light sun = lightObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.90f, 0.74f);
        sun.intensity = 1.30f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.62f;
        lightObj.transform.rotation = Quaternion.Euler(40f, -42f, 0f);
        RenderSettings.sun = sun;
        // Low morning sun glow over the falls: a warm, soft, small disc set behind the horizon ridge.
        GameObject sunDisc = CreateMeshChild(envRoot, "MorningSunGlow", PrimitiveType.Sphere,
            new Vector3(46f, 30f, 250f), new Vector3(5.2f, 5.2f, 5.2f), mats.sunGlow);
        MeshRenderer sr = sunDisc.GetComponent<MeshRenderer>();
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }
    private static void BuildDistantVista(Transform parent, RiverMats mats, RiverMeshes meshes)
    {
        Transform vista = NewGroup("DistantRiverValley", parent);
        // Rolling river-valley foothills flanking the play corridor (crests rise above the waterline)
        Vector3[] hillPositions =
        {
            new Vector3(-72f, -12f, 40f), new Vector3(78f, -13f, 70f), new Vector3(-88f, -10f, 116f),
            new Vector3(90f, -9f, 146f), new Vector3(-78f, -6f, 182f), new Vector3(82f, -5f, 190f),
            new Vector3(0f, -14f, 240f)
        };
        float[] hillScales = { 44f, 48f, 56f, 52f, 60f, 62f, 86f };
        for (int i = 0; i < hillPositions.Length; i++)
        {
            float s = hillScales[i];
            GameObject hill = CreateCustomMeshChild(vista, $"ValleyHill_{i}", meshes.riverbankIsland,
                hillPositions[i], new Vector3(s, s * 0.55f, s), mats.riverbankGrass);
            hill.transform.localRotation = Quaternion.Euler(0f, i * 41f, 0f);
            GameObject rock = CreateCustomMeshChild(vista, $"ValleyRock_{i}", meshes.cragIsland,
                hillPositions[i] + Vector3.up * (s * 0.20f) + new Vector3(s * 0.12f, 0f, s * 0.06f),
                new Vector3(s * 0.22f, s * 0.30f, s * 0.20f), mats.riverRock);
            rock.transform.localRotation = Quaternion.Euler(180f, i * 37f, 0f);
        }
        // Far Carpathian peaks (rounded faceted hills rising from the valley floor)
        Vector3[] peakPositions =
        {
            new Vector3(-72f, -26f, 246f), new Vector3(74f, -25f, 252f), new Vector3(2f, -28f, 292f),
            new Vector3(-96f, -30f, 206f), new Vector3(98f, -30f, 210f)
        };
        float[] peakScales = { 60f, 66f, 92f, 54f, 58f };
        for (int i = 0; i < peakPositions.Length; i++)
        {
            float s = peakScales[i];
            GameObject peak = CreateCustomMeshChild(vista, $"Peak_{i}", meshes.riverbankIsland,
                peakPositions[i], new Vector3(s, s * 0.95f, s * 0.85f), mats.distantMountain);
            peak.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
        }
        // Distant river islets with pines seated solidly in the unified Y=-1.8f water plane
        Vector3[] farIsles =
        {
            new Vector3(-27f, -1.75f, 22f), new Vector3(29f, -1.75f, 50f), new Vector3(-31f, -1.75f, 82f),
            new Vector3(33f, -1.75f, 110f), new Vector3(-29f, -1.75f, 146f), new Vector3(31f, -1.75f, 154f)
        };
        for (int i = 0; i < farIsles.Length; i++)
        {
            GameObject isle = new GameObject($"DistantRiverIsle_{i}");
            isle.transform.SetParent(vista, false);
            isle.transform.position = farIsles[i];
            CreateCustomMeshChild(isle.transform, "Rock", meshes.cragIsland,
                Vector3.zero, new Vector3(4.5f, 5.5f, 4.5f), mats.riverRock);
            CreateCustomMeshChild(isle.transform, "GrassCap", meshes.riverbankIsland,
                new Vector3(0f, 0.05f, 0f), new Vector3(3.6f, 0.65f, 3.6f), mats.riverbankGrass);
            PlacePineTree(isle.transform, new Vector3(1.4f, 0.15f, 0.6f), 0.85f, mats);
            PlacePineTree(isle.transform, new Vector3(-1.2f, 0.15f, -0.8f), 1.0f, mats);
        }
    }
    private static void PlacePineTree(Transform parent, Vector3 basePos, float scale, RiverMats mats)
    {
        // basePos is in parent local space; using world position previously collapsed
        // every distant isle's pine trees onto the spawn island in front of the camera.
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
        // Zone Title HUD pill (top-right)
        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -20f), new Vector2(460f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 · Riverbank Entrance", pixelFont, 14,
            new Color(0.50f, 1.0f, 0.86f, 1f), TextAnchor.MiddleCenter);
        RectTransform zRt = zoneText.rectTransform;
        zRt.anchorMin = Vector2.zero;
        zRt.anchorMax = Vector2.one;
        zRt.offsetMin = new Vector2(12f, 0f);
        zRt.offsetMax = new Vector2(-12f, 0f);
        // Retro floating popup container (upper-center)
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
        so.FindProperty("initialZoneTitle").stringValue = "Zone 1 · Riverbank Entrance";
        so.FindProperty("openingPopup").stringValue = "TRYPILLIAN RIVERLANDS";
        so.FindProperty("openingPopupColor").colorValue = new Color(0.42f, 0.95f, 0.86f, 1f);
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
        img.color = new Color(0.06f, 0.14f, 0.20f, 0.68f);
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
        src.volume = 0.26f;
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
        cam.backgroundColor = new Color(0.72f, 0.84f, 0.92f, 1f);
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
        // The DimPlayer prefab ships with a legacy embedded "Main Camera" child.
        // Remove it so the level's own follow camera is the only Main Camera in scene.
        var legacyCameras = player.GetComponentsInChildren<Camera>(true);
        foreach (var legacyCam in legacyCameras)
        {
            if (legacyCam == null) continue;
            UnityEngine.Object.DestroyImmediate(legacyCam.gameObject);
        }
        var legacyListeners = player.GetComponentsInChildren<AudioListener>(true);
        foreach (var legacyListener in legacyListeners)
        {
            if (legacyListener == null) continue;
            UnityEngine.Object.DestroyImmediate(legacyListener);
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
    private static void ApplyRiverGrip(GameObject player)
    {
        EnsureDirectory("Assets/Physics Material");
        PhysicMaterial grip = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(GripMaterialPath);
        if (grip == null)
        {
            grip = new PhysicMaterial("RiverGrip");
            AssetDatabase.CreateAsset(grip, GripMaterialPath);
        }
        // Use full traction on the moving log rafts and stone slabs, like Level 1.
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
                Debug.LogWarning($"[Level02TrypillianRiverlandsBuilder] Build scene missing: {path}");
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Level02TrypillianRiverlandsBuilder] Updated EditorBuildSettings with Level02 at index 2 (Level03 at index 3).");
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
        Vector3 spawnAnchor = player.transform.position;
        RenderShot(cam, "01_zone1_spawn_view.png",
            spawnAnchor + CameraFollowOffset,
            spawnAnchor + Vector3.up * CameraLookAtHeight);
        RenderShot(cam, "02_zone1_log_rafts_and_gate.png",
            new Vector3(0.0f, 1.52f, 29.5f) + CameraFollowOffset,
            new Vector3(0.0f, 1.52f + CameraLookAtHeight, 29.5f));
        RenderShot(cam, "03_zone2_trypillian_ruins.png",
            new Vector3(21.0f, 15.5f, 38.0f),
            new Vector3(-3.0f, 5.2f, 54.0f));
        RenderShot(cam, "03b_zone2_spiral4_cam.png",
            new Vector3(1.4f, 4.17f, 60.0f) + CameraFollowOffset,
            new Vector3(1.4f, 4.17f + CameraLookAtHeight, 60.0f));
        RenderShot(cam, "03c_zone2_spiral3_cam.png",
            new Vector3(9.4f, 3.57f, 56.6f) + CameraFollowOffset,
            new Vector3(9.4f, 3.57f + CameraLookAtHeight, 56.6f));
        RenderShot(cam, "03d_zone2_entry_step_cam.png",
            new Vector3(0.0f, 1.82f, 39.6f) + CameraFollowOffset,
            new Vector3(4.6f, 1.95f, 41.8f));
        RenderShot(cam, "03e_zone2_spiral5_cam.png",
            new Vector3(-3.6f, 4.77f, 59.0f) + CameraFollowOffset,
            new Vector3(-3.6f, 4.77f + CameraLookAtHeight, 59.0f));
        RenderShot(cam, "03f_zone2_crown_cam.png",
            new Vector3(-21.6f, 6.57f, 64.0f) + CameraFollowOffset,
            new Vector3(-21.6f, 6.57f + CameraLookAtHeight, 64.0f));
        RenderShot(cam, "04_zone3_rapids_checkpoint.png",
            new Vector3(0.0f, 8.02f, 94.0f) + CameraFollowOffset,
            new Vector3(0.0f, 8.02f + CameraLookAtHeight, 94.0f));
        RenderShot(cam, "05_zone4_sunken_plaza.png",
            new Vector3(17.5f, 17.5f, 106.0f),
            new Vector3(0.0f, 9.2f, 121.0f));
        RenderShot(cam, "05b_secret_river_snail.png",
            new Vector3(10.2f, 13.6f, 104.0f),
            new Vector3(13.6f, 11.9f, 99.9f));
        RenderShot(cam, "06_zone5_solar_pillar_falls.png",
            new Vector3(0.0f, 14.12f, 170.0f) + CameraFollowOffset,
            new Vector3(0.0f, 14.12f + CameraLookAtHeight, 170.0f));
        RenderShot(cam, "07_overview_panoramic.png",
            new Vector3(-74f, 58f, 44f),
            new Vector3(2.0f, 8.0f, 112.0f));
        RenderShot(cam, "08_zone5_falls_angle.png",
            new Vector3(15.0f, 19.5f, 160.0f),
            new Vector3(0.0f, 11.5f, 182.0f));
        UnityEngine.Object.DestroyImmediate(camObj);
        Debug.Log($"[Level02TrypillianRiverlandsBuilder] Captured 14 verification screenshots to {ScreenshotDir}");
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
    // JUMP REACHABILITY VALIDATION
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
            string msg = $"FAIL {label}: dy={dy:F2}m exceeds safe height ({maxH - 0.15f:F2}m)";
            log.Add(msg);
            Debug.LogError("[Level02 JumpCheck] " + msg);
            return;
        }
        float disc = Mathf.Max(0f, PlayerJumpForce * PlayerJumpForce - 2f * Gravity * dy);
        float airTime = (PlayerJumpForce + Mathf.Sqrt(disc)) / Gravity;
        float maxReach = PlayerMoveSpeed * airTime + 0.35f;
        float maxSafeReach = Mathf.Min(maxReach * 0.84f, MaxAllowedJumpGap);
        bool withinGapLimit = edgeGap <= MaxAllowedJumpGap;
        bool ok = edgeGap <= maxSafeReach;
        string status = ok ? "OK" : "FAIL";
        string detail = $"{status} {label}: gap={edgeGap:F2}m (limit={maxSafeReach:F2}m), dy={dy:+0.00;-0.00;0.00}m, maxReach={maxReach:F2}m";
        if (!ok)
        {
            validationErrors++;
            Debug.LogError($"[Level02 JumpCheck] {detail}" + (withinGapLimit ? "" : $" [EXCEEDS {MaxAllowedJumpGap:F1}m LIMIT]"));
        }
        log.Add(detail);
    }
    // =========================================================================
    // SIGHTLINE AUDIT (adapted from Level01SunlitMeadowBuilder)
    // =========================================================================
    private static readonly string[] SightlineChordMarkers =
    {
        "ArchBeam", "ArchBeamIvory", "SunEmblem", "SunGem",
        "TrypillianLintel", "TrypillianLintelSun",
        "ArchLintel", "ArchRib", "FinishSunHalo",
        "Lintel", "LintelIvory", "LintelSunRing",
        "QueenHalo", "SunRing", "BrokenSunRing"
    };
    private static readonly string[] SightlineGatePillarMarkers =
    {
        "Pillar_", "ArchPillar_"
    };
    private const float SightlineMinChordSpan = 0.55f;
    private const float SightlineFlatRingAspect = 0.35f;
    private static bool IsSightlineChordMarker(GameObject obj)
    {
        string n = obj.name;
        foreach (string marker in SightlineChordMarkers)
        {
            if (n == marker || n.StartsWith(marker)) return true;
        }
        return false;
    }
    private static bool IsSightlineGatePillar(GameObject obj)
    {
        string n = obj.name;
        foreach (string marker in SightlineGatePillarMarkers)
        {
            if (n.StartsWith(marker)) return true;
        }
        return false;
    }
    /// <summary>
    /// Walks the follow camera along every platform sample and flags any large ring,
    /// arch beam or lintel protruding into the central 40% of the camera frame, plus
    /// checks that flanking gate/shrine pillars stay outside the center 40% lane on
    /// local approach (within 10 m ahead of the camera). Returns the number of flagged pieces.
    /// </summary>
    private static int AuditCameraSightlineCorridor(Transform worldRoot)
    {
        float halfV = Mathf.Tan(CameraFieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfH = halfV * 16f / 9f;
        int flagged = 0;
        foreach (Renderer r in worldRoot.GetComponentsInChildren<Renderer>(true))
        {
            bool isChord = IsSightlineChordMarker(r.gameObject);
            bool isGatePillar = IsSightlineGatePillar(r.gameObject);
            if (!isChord && !isGatePillar) continue;
            Bounds b = r.bounds;
            if (isChord)
            {
                if (b.size.x < SightlineMinChordSpan && b.size.y < SightlineMinChordSpan) continue;
                float flatSpan = Mathf.Max(b.size.x, b.size.z);
                if (b.size.y <= flatSpan * SightlineFlatRingAspect) continue;
            }
            foreach (Vector3 sample in SightlineSamples)
            {
                Vector3 camPos = sample + CameraFollowOffset;
                Vector3 forward = sample + Vector3.up * CameraLookAtHeight - camPos;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 up = Vector3.Cross(forward, right).normalized;
                float minX = float.MaxValue, maxX = float.MinValue;
                float minY = float.MaxValue, maxY = float.MinValue;
                float minZ = float.MaxValue;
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
                    minZ = Mathf.Min(minZ, z);
                    float nx = Vector3.Dot(d, right) / (z * halfH);
                    float ny = Vector3.Dot(d, up) / (z * halfV);
                    minX = Mathf.Min(minX, nx); maxX = Mathf.Max(maxX, nx);
                    minY = Mathf.Min(minY, ny); maxY = Mathf.Max(maxY, ny);
                }
                if (!anyInFront) continue;
                if (isGatePillar && minZ > 10.0f) continue;
                if (maxX <= -0.4f || minX >= 0.4f || maxY <= -0.4f || minY >= 0.4f) continue;
                flagged++;
                Debug.LogWarning($"[Level02 Sightline] '{r.name}' ({(isGatePillar ? "pillar" : "chord")}) overlaps the camera centre lane " +
                    $"from sample ({sample.x:F1},{sample.y:F1},{sample.z:F1}): " +
                    $"x[{minX:F2},{maxX:F2}] y[{minY:F2},{maxY:F2}] minZ={minZ:F2}");
                break;
            }
        }
        if (flagged == 0)
        {
            Debug.Log("[Level02 Sightline] PASS: no ring, arch beam, lintel, or gate pillar cuts the centre lane of the follow camera.");
        }
        else
        {
            Debug.LogError($"[Level02 Sightline] FAIL: {flagged} ring/arch/lintel/pillar piece(s) overlap the camera centre lane.");
        }
        return flagged;
    }
    /// <summary>
    /// Walks a 5x5 grid across every platform's walkable top surface and flags any
    /// platform slab, underside crag, or colonnade structure that contains the follow
    /// camera (near-clip black screen) or blocks the segment from camera to player.
    /// </summary>
    private static int AuditCameraOcclusion(Transform worldRoot)
    {
        const float camMargin = 0.45f;
        var occluders = new List<KeyValuePair<GameObject, Bounds>>();
        foreach (Renderer r in worldRoot.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name;
            bool isSolidPlatform = n == "BankTop" || n == "BankRockRim" || n == "BankCrag"
                || n == "IvoryDeck" || n == "TerracottaBand" || n == "StoneUnderCrag"
                || n == "SlabTop" || n == "SlabRim"
                || n == "TempleDais" || n == "TempleDaisBand" || n == "TempleDaisIvory"
                || n.StartsWith("TempleColumn_") || n == "CentralSunColumn" || n.StartsWith("TempleCap_");
            if (!isSolidPlatform) continue;
            Bounds b = r.bounds;
            b.Expand(camMargin * 2f);
            occluders.Add(new KeyValuePair<GameObject, Bounds>(r.gameObject, b));
        }

        int flagged = 0;
        var reported = new HashSet<string>();
        foreach (PlatformRecord plat in allPlatforms)
        {
            GameObject platObj = GameObject.Find(plat.name);
            Transform platTr = platObj != null ? platObj.transform : null;
            for (int ix = -2; ix <= 2; ix++)
            {
                for (int iz = -2; iz <= 2; iz++)
                {
                    float fx = ix * 0.225f;
                    float fz = iz * 0.225f;
                    Vector3 anchor = new Vector3(
                        plat.center.x + plat.halfW * 2f * fx,
                        plat.topY + 0.62f,
                        plat.center.z + plat.halfD * 2f * fz);
                    Vector3 camPos = anchor + CameraFollowOffset;
                    Vector3 target = anchor + Vector3.up * CameraLookAtHeight;
                    Vector3 dir = target - camPos;
                    float dist = dir.magnitude;
                    if (dist < 0.01f) continue;
                    Ray ray = new Ray(camPos, dir / dist);

                    foreach (var kv in occluders)
                    {
                        GameObject occ = kv.Key;
                        if (platTr != null && occ.transform.IsChildOf(platTr)) continue;
                        Bounds b = kv.Value;
                        bool inside = b.Contains(camPos);
                        bool hit = inside || (b.IntersectRay(ray, out float enter) && enter >= 0f && enter <= dist);
                        if (!hit) continue;
                        string key = plat.name + "<-" + occ.transform.parent.name + "/" + occ.name;
                        if (!reported.Add(key)) continue;
                        flagged++;
                        Debug.LogWarning($"[Level02 Occlusion] Player on '{plat.name}' at ({anchor.x:F1},{anchor.y:F1},{anchor.z:F1}): " +
                            $"'{occ.transform.parent.name}/{occ.name}' {(inside ? "CONTAINS CAMERA" : "BLOCKS RAY")}!");
                    }
                }
            }
        }
        if (flagged == 0)
        {
            Debug.Log("[Level02 Occlusion] PASS: zero platforms or colonnade columns clip or block the follow camera across all walkable surfaces.");
        }
        else
        {
            Debug.LogError($"[Level02 Occlusion] FAIL: {flagged} camera clipping/occlusion issue(s) found.");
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
    // =========================================================================
    // MATERIALS (DimToon / DimToonSoft / DawnRiverSky / FlowingRiver)
    // =========================================================================
    private static RiverMats CreateOrLoadMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader toonSoft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/DawnRiverSky");
        Shader river = Shader.Find("PlayTime3D/FlowingRiver");
        Shader mist = Shader.Find("PlayTime3D/RiverMist");
        if (toon == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToon");
        if (toonSoft == null) throw new InvalidOperationException("Missing shader PlayTime3D/DimToonSoft");
        if (sky == null) throw new InvalidOperationException("Missing shader PlayTime3D/DawnRiverSky");
        if (river == null) throw new InvalidOperationException("Missing shader PlayTime3D/FlowingRiver");
        if (mist == null) throw new InvalidOperationException("Missing shader PlayTime3D/RiverMist");
        RiverMats m = new RiverMats();
        m.skybox = SaveMat("DawnRiverSky", sky, mat =>
        {
            mat.SetColor("_ZenithColor", new Color(0.14f, 0.44f, 0.84f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.38f, 0.66f, 0.94f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.99f, 0.82f, 0.60f, 1f));
            mat.SetColor("_NadirColor", new Color(0.28f, 0.54f, 0.68f, 1f));
            mat.SetColor("_CloudColor", new Color(1.0f, 0.94f, 0.84f, 1f));
            mat.SetColor("_CloudShadeColor", new Color(0.80f, 0.78f, 0.90f, 1f));
            mat.SetColor("_SunColor", new Color(1.0f, 0.86f, 0.58f, 1f));
            mat.SetVector("_SunDirection", new Vector4(0.38f, 0.22f, 0.90f, 0f));
            mat.SetFloat("_CloudSpeed", 0.016f);
            mat.SetFloat("_CloudAmount", 0.52f);
            mat.SetFloat("_MistAmount", 0.55f);
        });
        m.sunGlow = MakeSoftGlowMat("MorningSunGlow", toonSoft, new Color(1.0f, 0.96f, 0.82f), 0.85f);
        m.riverDeep = MakeFlowMat("RiverDeep", river, new Color(0.04f, 0.34f, 0.50f), new Color(0.10f, 0.58f, 0.66f));
        m.riverLight = MakeFlowMat("RiverShallow", river, new Color(0.10f, 0.52f, 0.62f), new Color(0.20f, 0.74f, 0.78f));
        m.riverWaterfall = MakeFlowMat("RiverWaterfall", river, new Color(0.34f, 0.74f, 0.86f), new Color(0.94f, 0.99f, 1.0f));
        m.riverMist = SaveMat("RiverMist", mist, mat =>
        {
            mat.SetColor("_Color", new Color(0.93f, 0.98f, 1.0f, 0.40f));
            mat.SetFloat("_Tiling", 2.3f);
            mat.SetFloat("_Speed", 0.055f);
            mat.SetFloat("_Softness", 0.55f);
        });
        m.riverbankGrass = MakeToonMat("RiverbankGrass", toon, new Color(0.24f, 0.66f, 0.38f), new Color(0.10f, 0.34f, 0.26f), 0.018f);
        m.riverbankGrassLight = MakeToonMat("RiverbankGrassLight", toon, new Color(0.40f, 0.80f, 0.44f), new Color(0.16f, 0.48f, 0.30f), 0.012f);
        m.riverMoss = MakeToonMat("RiverMoss", toon, new Color(0.28f, 0.56f, 0.26f), new Color(0.10f, 0.30f, 0.16f), 0.014f);
        m.riverRock = MakeToonMat("RiverRock", toon, new Color(0.34f, 0.40f, 0.46f), new Color(0.14f, 0.20f, 0.28f), 0.022f);
        m.riverRockWarm = MakeToonMat("RiverRockWarm", toon, new Color(0.50f, 0.45f, 0.40f), new Color(0.24f, 0.20f, 0.22f), 0.022f);
        m.riverRockSunlit = MakeToonMat("RiverRockSunlit", toon, new Color(0.60f, 0.58f, 0.52f), new Color(0.28f, 0.28f, 0.30f), 0.018f);
        m.riverSandstone = MakeToonMat("RiverSandstone", toon, new Color(0.72f, 0.62f, 0.46f), new Color(0.38f, 0.30f, 0.26f), 0.020f);
        m.beaverLog = MakeToonMat("BeaverLog", toon, new Color(0.54f, 0.31f, 0.16f), new Color(0.26f, 0.14f, 0.09f), 0.020f);
        m.logEndGrain = MakeToonMat("LogEndGrain", toon, new Color(0.88f, 0.72f, 0.48f), new Color(0.58f, 0.42f, 0.24f), 0.016f);
        m.ropeBind = MakeToonMat("RopeBind", toon, new Color(0.80f, 0.65f, 0.38f), new Color(0.48f, 0.36f, 0.18f), 0.016f);
        m.trypillianClay = MakeToonMat("TrypillianClay", toon, new Color(0.82f, 0.36f, 0.20f), new Color(0.42f, 0.16f, 0.14f), 0.020f);
        m.trypillianIvory = MakeToonMat("TrypillianIvory", toon, new Color(0.94f, 0.88f, 0.75f), new Color(0.60f, 0.52f, 0.46f), 0.018f);
        m.trypillianDark = MakeToonMat("TrypillianDark", toon, new Color(0.28f, 0.16f, 0.14f), new Color(0.14f, 0.07f, 0.08f), 0.022f);
        m.trypillianPainted = MakeToonMat("TrypillianPainted", toon, new Color(0.90f, 0.52f, 0.22f), new Color(0.52f, 0.22f, 0.14f), 0.014f);
        m.sunGold = MakeToonMat("SunGold", toon, new Color(1.00f, 0.80f, 0.18f), new Color(0.72f, 0.44f, 0.08f), 0.018f, 0.42f);
        m.sunflowerPetal = MakeToonMat("SunflowerPetal", toon, new Color(1.00f, 0.84f, 0.10f), new Color(0.76f, 0.52f, 0.08f), 0.014f);
        m.sunflowerCenter = MakeToonMat("SunflowerCenter", toon, new Color(0.28f, 0.16f, 0.08f), new Color(0.14f, 0.08f, 0.04f), 0.014f);
        m.sunflowerStem = MakeToonMat("SunflowerStem", toon, new Color(0.22f, 0.62f, 0.28f), new Color(0.10f, 0.32f, 0.16f), 0.014f);
        m.crystalGold = MakeSoftGlowMat("CrystalGold", toonSoft, new Color(1.00f, 0.84f, 0.24f), 0.50f);
        m.crystalCyan = MakeSoftGlowMat("CrystalCyan", toonSoft, new Color(0.26f, 0.90f, 1.00f), 0.42f);
        m.crystalMagenta = MakeSoftGlowMat("CrystalMagenta", toonSoft, new Color(0.96f, 0.34f, 0.88f), 0.42f);
        m.crystalEmerald = MakeSoftGlowMat("CrystalEmerald", toonSoft, new Color(0.18f, 0.96f, 0.66f), 0.42f);
        m.checkpointDormant = MakeSoftGlowMat("CheckpointDormant", toonSoft, new Color(0.32f, 0.72f, 0.82f), 0.25f);
        m.enemySolar = MakeToonMat("EnemySolar", toon, new Color(0.78f, 0.18f, 0.38f), new Color(0.38f, 0.08f, 0.22f), 0.024f);
        m.enemyRiver = MakeToonMat("EnemyRiver", toon, new Color(0.16f, 0.42f, 0.56f), new Color(0.08f, 0.18f, 0.30f), 0.024f);
        m.enemyHeadCap = MakeToonMat("EnemyHeadCap", toon, new Color(0.28f, 0.94f, 0.66f), new Color(0.12f, 0.54f, 0.40f), 0.018f);
        m.eyeDark = MakeToonMat("EyeDark", toon, new Color(0.06f, 0.08f, 0.16f), new Color(0.03f, 0.04f, 0.10f), 0.0f);
        m.eyeGlow = MakeSoftGlowMat("EyeGlow", toonSoft, new Color(1.00f, 0.98f, 0.88f), 0.60f);
        m.hazardCrimson = MakeToonMat("HazardCrimson", toon, new Color(0.96f, 0.18f, 0.22f), new Color(0.52f, 0.06f, 0.14f), 0.022f, 0.32f);
        m.hazardCore = MakeSoftGlowMat("HazardCore", toonSoft, new Color(1.00f, 0.64f, 0.18f), 0.65f);
        m.ukraineAzure = MakeToonMat("UkraineAzure", toon, new Color(0.10f, 0.56f, 0.98f), new Color(0.52f, 0.74f, 0.98f), 0.016f);
        m.ukraineGold = MakeToonMat("UkraineGold", toon, new Color(1.00f, 0.84f, 0.08f), new Color(0.74f, 0.52f, 0.06f), 0.016f, 0.40f);
        m.flagAzure = MakeToonMat("FlagAzure", toon, new Color(0.10f, 0.56f, 0.98f), new Color(0.62f, 0.80f, 1.00f), 0.0f);
        m.flagGold = MakeToonMat("FlagGold", toon, new Color(1.00f, 0.84f, 0.08f), new Color(0.86f, 0.66f, 0.14f), 0.0f, 0.40f);
        m.shrineMarble = MakeToonMat("ShrineMarble", toon, new Color(0.94f, 0.95f, 0.98f), new Color(0.68f, 0.72f, 0.84f), 0.016f);
        m.snailShell = MakeToonMat("SnailShell", toon, new Color(0.88f, 0.44f, 0.20f), new Color(0.48f, 0.18f, 0.12f), 0.020f);
        m.snailBody = MakeToonMat("SnailBody", toon, new Color(0.84f, 0.94f, 0.74f), new Color(0.52f, 0.66f, 0.48f), 0.018f);
        m.pancakeGolden = MakeToonMat("PancakeGolden", toon, new Color(0.90f, 0.62f, 0.24f), new Color(0.56f, 0.34f, 0.12f), 0.016f);
        m.baconCrisp = MakeToonMat("BaconCrisp", toon, new Color(0.78f, 0.24f, 0.22f), new Color(0.44f, 0.12f, 0.12f), 0.014f);
        m.syrupAmber = MakeToonMat("SyrupAmber", toon, new Color(0.58f, 0.28f, 0.08f), new Color(0.32f, 0.14f, 0.04f), 0.012f, 0.45f);
        m.distantMountain = MakeToonMat("DistantMountain", toon, new Color(0.26f, 0.42f, 0.54f), new Color(0.14f, 0.24f, 0.36f), 0.0f);
        m.distantMountainSnow = MakeToonMat("DistantMountainSnow", toon, new Color(0.78f, 0.88f, 0.94f), new Color(0.44f, 0.58f, 0.72f), 0.0f);
        m.pineGreen = MakeToonMat("PineGreen", toon, new Color(0.18f, 0.48f, 0.30f), new Color(0.08f, 0.26f, 0.18f), 0.016f);
        m.pineTrunk = MakeToonMat("PineTrunk", toon, new Color(0.42f, 0.28f, 0.16f), new Color(0.20f, 0.12f, 0.08f), 0.016f);
        m.reedGreen = MakeToonMat("ReedGreen", toon, new Color(0.44f, 0.70f, 0.34f), new Color(0.20f, 0.40f, 0.18f), 0.012f);
        m.lilyPad = MakeToonMat("LilyPad", toon, new Color(0.22f, 0.60f, 0.34f), new Color(0.10f, 0.34f, 0.20f), 0.010f);
        m.lilyFlower = MakeToonMat("LilyFlower", toon, new Color(1.0f, 0.86f, 0.92f), new Color(0.72f, 0.42f, 0.56f), 0.010f);
        m.cedarShingle = MakeToonMat("CedarShingle", toon, new Color(0.50f, 0.34f, 0.20f), new Color(0.24f, 0.14f, 0.10f), 0.016f);
        m.beaverFur = MakeToonMat("BeaverFur", toon, new Color(0.42f, 0.28f, 0.16f), new Color(0.20f, 0.12f, 0.08f), 0.016f);
        m.beaverTail = MakeToonMat("BeaverTail", toon, new Color(0.26f, 0.18f, 0.12f), new Color(0.12f, 0.08f, 0.06f), 0.014f);
        m.duckYellow = MakeToonMat("DuckYellow", toon, new Color(1.00f, 0.78f, 0.18f), new Color(0.70f, 0.46f, 0.10f), 0.012f);
        m.duckBill = MakeToonMat("DuckBill", toon, new Color(0.96f, 0.52f, 0.12f), new Color(0.60f, 0.26f, 0.08f), 0.010f);
        return m;
    }
    private static Material MakeToonMat(string name, Shader shader, Color baseCol, Color shadowCol, float outlineWidth, float spec = 0.18f)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", baseCol);
            mat.SetColor("_ShadowColor", shadowCol);
            mat.SetColor("_RimColor", new Color(0.90f, 0.97f, 1.0f, 0.75f));
            mat.SetFloat("_RimPower", 2.8f);
            mat.SetFloat("_RimStrength", 0.38f);
            mat.SetFloat("_RampThreshold", 0.06f);
            mat.SetFloat("_RampSmoothness", 0.07f);
            mat.SetFloat("_SpecularStrength", spec);
            mat.SetFloat("_SpecularSize", 0.09f);
            mat.SetColor("_OutlineColor", new Color(0.08f, 0.12f, 0.20f, 1f));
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
    private static Material MakeFlowMat(string name, Shader shader, Color deep, Color shallow)
    {
        return SaveMat(name, shader, mat =>
        {
            mat.SetColor("_Color", deep);
            mat.SetColor("_ShallowColor", shallow);
            mat.SetColor("_SunGlitterColor", new Color(1.0f, 0.94f, 0.72f, 1f));
            mat.SetColor("_FoamColor", new Color(0.95f, 0.99f, 1.0f, 1f));
            mat.SetVector("_FlowDir", new Vector4(0f, -0.35f, 0f, 0f));
            mat.SetFloat("_FlowSpeed", 0.9f);
            mat.SetFloat("_RippleScale", 0.55f);
            mat.SetFloat("_FoamAmount", 0.42f);
            mat.SetFloat("_FoamSpeed", 1.8f);
            mat.SetFloat("_WaterfallMode", 0f);
            mat.SetVector("_WaterfallScroll", new Vector4(0f, 2.4f, 0f, 0f));
            mat.SetFloat("_FlowTime", 0f);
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
    private static RiverMeshes CreateOrLoadMeshes()
    {
        Mesh logBarkMesh = SaveMesh("LogBark", BuildLogBarkMesh());
        return new RiverMeshes
        {
            cragIsland = SaveMesh("CragIsland", BuildCragIslandMesh()),
            riverbankIsland = SaveMesh("RiverbankIsland", BuildRiverbankIslandMesh()),
            pysankaEgg = SaveMesh("PysankaEgg", BuildEggMesh()),
            crystalOcta = SaveMesh("CrystalOcta", BuildCrystalOctaMesh()),
            flutedPillar = SaveMesh("FlutedPillar", BuildFlutedPillarMesh()),
            torusRing = SaveMesh("TorusRing", BuildTorusMesh(1.0f, 0.11f, 28, 12)),
            tryzub = SaveMesh("TryzubCrest", BuildTryzubMesh()),
            flagWave = SaveMesh("FlagWave", BuildFlagWaveMesh()),
            logBark = logBarkMesh,
            riverRock = SaveMesh("RiverRock", BuildRiverRockMesh()),
            mossyBoulder = SaveMesh("MossyBoulder", BuildMossyBoulderMesh()),
            reedClump = SaveMesh("ReedClump", BuildReedClumpMesh()),
            cedarRoof = SaveMesh("CedarRoof", BuildCedarRoofMesh()),
            riverArchRib = SaveMesh("RiverArchRib", BuildRiverArchRibMesh()),
            sunDial = SaveMesh("SolarSunDial", BuildSunDialMesh()),
            snailShell = SaveMesh("RiverSnailShell", BuildSnailShellMesh()),
            lilyPad = SaveMesh("LilyPad", BuildLilyPadMesh()),
            duckBody = SaveMesh("DuckBody", BuildDuckBodyMesh())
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
        EnsureOutwardNormals(m);
        return m;
    }
    private static Mesh BuildRiverbankIslandMesh()
    {
        // Rounded mossy bank cap: a flattened dome sitting at y=0..0.2 used for slopes
        int seg = 12;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        verts.Add(new Vector3(0f, 0.20f, 0f));
        int rows = 4;
        for (int r = 1; r <= rows; r++)
        {
            float t = r / (float)rows;
            float rad = Mathf.Sin(t * Mathf.PI * 0.5f);
            float y = 0.20f * Mathf.Cos(t * Mathf.PI * 0.5f);
            for (int s = 0; s < seg; s++)
            {
                float a = (s / (float)seg) * Mathf.PI * 2f;
                float jag = 0.90f + 0.12f * Mathf.Sin(s * 1.9f + r * 1.3f);
                verts.Add(new Vector3(Mathf.Cos(a) * rad * jag, y, Mathf.Sin(a) * rad * jag));
            }
        }
        for (int s = 0; s < seg; s++)
        {
            tris.Add(0); tris.Add(1 + s); tris.Add(1 + (s + 1) % seg);
            tris.Add(0); tris.Add(1 + (s + 1) % seg); tris.Add(1 + s);
        }
        for (int r = 1; r < rows; r++)
        {
            int ringA = 1 + (r - 1) * seg;
            int ringB = 1 + r * seg;
            for (int s = 0; s < seg; s++)
            {
                int next = (s + 1) % seg;
                tris.Add(ringA + s); tris.Add(ringB + s); tris.Add(ringB + next);
                tris.Add(ringA + s); tris.Add(ringB + next); tris.Add(ringA + next);
            }
        }
        // Close the bottom so it reads solid from below
        int rimStart = 1 + (rows - 1) * seg;
        int bottomCenter = verts.Count;
        verts.Add(new Vector3(0f, -0.08f, 0f));
        for (int s = 0; s < seg; s++)
        {
            int next = (s + 1) % seg;
            tris.Add(rimStart + s); tris.Add(bottomCenter); tris.Add(rimStart + next);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        EnsureOutwardNormals(m);
        return m;
    }
    private static void EnsureOutwardNormals(Mesh mesh)
    {
        Vector3[] normals = mesh.normals;
        Vector3[] verts = mesh.vertices;
        bool flipped = false;
        int checkedCount = Mathf.Min(verts.Length, 24);
        for (int i = 0; i < checkedCount; i++)
        {
            if (Vector3.Dot(verts[i], normals[i]) < 0f)
            {
                flipped = true;
                break;
            }
        }
        if (!flipped) return;
        int[] tris = mesh.triangles;
        for (int i = 0; i < tris.Length; i += 3)
        {
            int tmp = tris[i + 1];
            tris[i + 1] = tris[i + 2];
            tris[i + 2] = tmp;
        }
        mesh.triangles = tris;
        for (int i = 0; i < normals.Length; i++) normals[i] = -normals[i];
        mesh.normals = normals;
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
        m.RecalculateNormals();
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
            tris.Add(a + 0); tris.Add(n + 0); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(n + 0); tris.Add(n + 1);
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
        // Cylinder lying along the X axis with faceted bark ridges, length 1, radius ~0.5
        int sides = 12;
        int rings = 5;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int r = 0; r < rings; r++)
        {
            float t = r / (float)(rings - 1);
            float x = t - 0.5f;
            float bump = 1.0f + 0.10f * Mathf.Sin(t * Mathf.PI * 4f);
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                float ridge = 1.0f + 0.12f * Mathf.Abs(Mathf.Sin(s * 3.1f + r * 0.9f));
                verts.Add(new Vector3(x, Mathf.Cos(a) * 0.5f * ridge * bump, Mathf.Sin(a) * 0.5f * ridge * bump));
            }
        }
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                int a = r * sides + s, b = r * sides + next;
                int c = (r + 1) * sides + s, d = (r + 1) * sides + next;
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
    private static Mesh BuildRiverRockMesh()
    {
        // Faceted river-worn boulder: flattened sphere with jittered facets
        int lat = 6, lon = 8;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= lat; i++)
        {
            float v = i / (float)lat;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi) * 0.5f;
            float rad = Mathf.Sin(phi) * 0.5f;
            for (int j = 0; j <= lon; j++)
            {
                float theta = (j / (float)lon) * Mathf.PI * 2f;
                float jag = 0.88f + 0.20f * Mathf.Abs(Mathf.Sin(theta * 3f + i * 1.7f));
                verts.Add(new Vector3(Mathf.Cos(theta) * rad * jag, y * (0.9f + 0.15f * Mathf.Sin(theta * 2f)), Mathf.Sin(theta) * rad * jag));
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
    private static Mesh BuildMossyBoulderMesh()
    {
        // Bigger, rougher boulder with flat-ish top for a moss cap
        int lat = 5, lon = 7;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= lat; i++)
        {
            float v = i / (float)lat;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi) * 0.52f;
            float rad = Mathf.Sin(phi) * 0.55f;
            for (int j = 0; j <= lon; j++)
            {
                float theta = (j / (float)lon) * Mathf.PI * 2f;
                float jag = 0.84f + 0.26f * Mathf.Abs(Mathf.Sin(theta * 2.3f + i * 2.1f));
                verts.Add(new Vector3(Mathf.Cos(theta) * rad * jag, y * (0.85f + 0.22f * Mathf.Cos(theta * 1.7f)), Mathf.Sin(theta) * rad * jag));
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
    private static Mesh BuildReedClumpMesh()
    {
        // Fan of 6 leaning reed blades (flat strips) for the riverbank rim
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int k = 0; k < 6; k++)
        {
            float a = k * (Mathf.PI * 2f / 6f);
            float lean = 0.12f + 0.06f * k;
            float h = 0.85f + 0.10f * (k % 3);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 side = Vector3.Cross(dir, Vector3.up) * 0.10f;
            Vector3 basePt = dir * 0.10f;
            Vector3 top = basePt + dir * lean + Vector3.up * h;
            Vector3 b0 = basePt - side;
            Vector3 b1 = basePt + side;
            Vector3 t0 = top - side * 0.4f;
            Vector3 t1 = top + side * 0.4f;
            int start = verts.Count;
            verts.Add(b0); verts.Add(b1); verts.Add(t0); verts.Add(t1);
            tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
            tris.Add(start + 1); tris.Add(start + 2); tris.Add(start + 3);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start + 1); tris.Add(start + 3); tris.Add(start + 2);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static Mesh BuildCedarRoofMesh()
    {
        int segX = 6;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= segX; i++)
        {
            float u = i / (float)segX;
            float x = u * 2f - 1f;
            float y = -Mathf.Abs(x) * 0.55f + 0.35f;
            verts.Add(new Vector3(x, y, 0.75f));
            verts.Add(new Vector3(x, y, -0.75f));
            verts.Add(new Vector3(x, y - 0.03f, 0.75f));
            verts.Add(new Vector3(x, y - 0.03f, -0.75f));
        }
        for (int i = 0; i < segX; i++)
        {
            int a = i * 4;
            int n = (i + 1) * 4;
            tris.Add(a + 0); tris.Add(n + 0); tris.Add(a + 2);
            tris.Add(a + 2); tris.Add(n + 0); tris.Add(n + 2);
            tris.Add(a + 1); tris.Add(a + 3); tris.Add(n + 1);
            tris.Add(a + 3); tris.Add(n + 3); tris.Add(n + 1);
            tris.Add(a + 2); tris.Add(a + 1); tris.Add(n + 2);
            tris.Add(a + 1); tris.Add(n + 3); tris.Add(n + 2);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static Mesh BuildRiverArchRibMesh()
    {
        // Curved arch segment block (a bent bar) for the Solar Pillar Falls finish arch
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int segs = 5;
        float halfThick = 0.40f;
        float halfDepth = 0.5f;
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float x = u - 0.5f;
            float y = Mathf.Sin(u * Mathf.PI) * 0.22f;
            verts.Add(new Vector3(x, y + halfThick, -halfDepth));
            verts.Add(new Vector3(x, y - halfThick, -halfDepth));
            verts.Add(new Vector3(x, y + halfThick, halfDepth));
            verts.Add(new Vector3(x, y - halfThick, halfDepth));
        }
        for (int i = 0; i < segs; i++)
        {
            int a = i * 4;
            int n = (i + 1) * 4;
            // top
            tris.Add(a + 0); tris.Add(a + 2); tris.Add(n + 0);
            tris.Add(a + 2); tris.Add(n + 2); tris.Add(n + 0);
            // bottom
            tris.Add(a + 1); tris.Add(n + 1); tris.Add(a + 3);
            tris.Add(a + 3); tris.Add(n + 1); tris.Add(n + 3);
            // front
            tris.Add(a + 2); tris.Add(a + 3); tris.Add(n + 2);
            tris.Add(a + 3); tris.Add(n + 3); tris.Add(n + 2);
            // back
            tris.Add(a + 0); tris.Add(n + 0); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(n + 0); tris.Add(n + 1);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static Mesh BuildSunDialMesh()
    {
        // Flat radiating sun emblem with 8 pointed rays + center disc
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rays = 8;
        for (int i = 0; i < rays; i++)
        {
            float a = i * (Mathf.PI * 2f / rays);
            float aNext = (i + 0.5f) * (Mathf.PI * 2f / rays);
            Vector3 tip = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0f);
            Vector3 left = new Vector3(Mathf.Cos(aNext - 0.22f) * 0.20f, Mathf.Sin(aNext - 0.22f) * 0.20f, 0f);
            Vector3 right = new Vector3(Mathf.Cos(aNext + 0.22f) * 0.20f, Mathf.Sin(aNext + 0.22f) * 0.20f, 0f);
            Vector3 backL = new Vector3(Mathf.Cos(a - 0.22f) * 0.20f, Mathf.Sin(a - 0.20f) * 0.20f, 0f);
            Vector3 backR = new Vector3(Mathf.Cos(a + 0.22f) * 0.20f, Mathf.Sin(a + 0.20f) * 0.20f, 0f);
            AddFlatTri(verts, tris, tip, left, backL);
            AddFlatTri(verts, tris, tip, backR, right);
            AddFlatTri(verts, tris, tip, backL, backR);
            AddFlatTri(verts, tris, tip, right, left);
        }
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static Mesh BuildSnailShellMesh()
    {
        // Swirled spiral shell: a growth-helix tube so the shell reads as a real snail
        var verts = new List<Vector3>();
        var tris = new List<int>();
        int rings = 14;
        int sides = 8;
        for (int i = 0; i <= rings; i++)
        {
            float t = i / (float)rings;
            float angle = t * Mathf.PI * 3.2f;
            float grow = Mathf.Lerp(0.05f, 0.44f, t);
            float radius = grow * 0.55f;
            Vector3 center = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius + 0.05f, Mathf.Lerp(-0.10f, 0.10f, t));
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0f).normalized;
            Vector3 normal = Vector3.forward;
            Vector3 binormal = Vector3.Cross(tangent, normal).normalized;
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                float tubeR = grow * 0.55f;
                Vector3 p = center + (normal * Mathf.Cos(a) + binormal * Mathf.Sin(a)) * tubeR;
                verts.Add(p);
            }
        }
        for (int i = 0; i < rings; i++)
        {
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                int a = i * sides + s, b = i * sides + next;
                int c = (i + 1) * sides + s, d = (i + 1) * sides + next;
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
    private static Mesh BuildLilyPadMesh()
    {
        int seg = 16;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        verts.Add(Vector3.zero);
        for (int s = 0; s < seg; s++)
        {
            float a = (s / (float)seg) * Mathf.PI * 2f;
            float r = 0.5f;
            if (s == 0 || s == 1) r = 0.32f; // notch cut in the leaf
            verts.Add(new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r));
        }
        for (int s = 0; s < seg - 1; s++)
        {
            tris.Add(0); tris.Add(1 + s); tris.Add(1 + (s + 1) % seg);
        }
        tris.Add(0); tris.Add(1 + seg - 1); tris.Add(1);
        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }
    private static Mesh BuildDuckBodyMesh()
    {
        // Teardrop body: fatter at the tail, pointed at the breast (float in water)
        int lat = 8, lon = 10;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= lat; i++)
        {
            float v = i / (float)lat;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi) * 0.30f;
            float rad = Mathf.Sin(phi) * 0.34f;
            for (int j = 0; j <= lon; j++)
            {
                float theta = (j / (float)lon) * Mathf.PI * 2f;
                float tail = 1.0f + 0.22f * Mathf.Sin(theta);
                verts.Add(new Vector3(Mathf.Cos(theta) * rad, y, Mathf.Sin(theta) * rad * tail));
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