using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Builds Multiverse Tryzub Core & Solar Citadel Finale.</summary>
public static partial class Level08SolarCitadelBuilder
{
    private const string ScenePath = "Assets/Scenes/Level08.unity";
    private const string Level07ScenePath = "Assets/Scenes/Level07.unity";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular.ttf";
    private const string MaterialsDir = "Assets/Materials/Level08";
    private const int GroundLayer = 6;
    private const float PlaneY = -1.8f;
    private const float DeckOffset = 0.03f;
    private const float MaxGap = 3.6f;
    private const float MaxRise = 0.55f;
    private const float PlayerMoveSpeed = 5.0f;
    private const float PlayerJumpForce = 5.0f;
    private const float Gravity = 9.81f;
    private static readonly Vector3 CameraFollowOffset = new Vector3(0f, 4.8f, -10.2f);

    private static int validationErrors;
    private static readonly List<string> validationLog = new List<string>();
    private static readonly List<PlatformRecord> mainRoute = new List<PlatformRecord>();
    private static readonly List<PlatformRecord> sightlinePlatforms = new List<PlatformRecord>();
    private static readonly List<Transform> offLaneMonuments = new List<Transform>();

    private struct Mats
    {
        public Material gold, goldLight, obsidian, terracotta, red, violet, maple, white, black;
        public Material log, logEnd, skybox, voidPlane, particleGold, particleMaple, enemy, checkpoint, portal;
    }

    private struct PlatformRecord
    {
        public string name;
        public Vector3[] centers;
        public float halfW, halfD;

        public PlatformRecord(string name, Vector3 center, float width, float depth)
            : this(name, new[] { center }, width, depth) { }

        public PlatformRecord(string name, Vector3[] centers, float width, float depth)
        {
            this.name = name;
            this.centers = centers;
            halfW = width * 0.5f;
            halfD = depth * 0.5f;
        }
    }

    [MenuItem("Dim Time/Build Level 8 (Multiverse Tryzub Core)")]
    public static void BuildLevel08() { BuildInternal(); }

    [MenuItem("Dim Time/Verify Level 8 (Batch Safe)")]
    public static void BuildAndVerify() { BuildInternal(); }

    private static void BuildInternal()
    {
        validationErrors = 0;
        validationLog.Clear();
        mainRoute.Clear();
        sightlinePlatforms.Clear();
        offLaneMonuments.Clear();
        EnsureDirectory(MaterialsDir);
        EnsureTagExists("Coin");
        EnsureTagExists("Enemy Body");
        EnsureTagExists("Traps");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Level08";
        Mats mats = CreateMaterials();
        SetupSkyAndLight(mats);

        Transform world = NewGroup("Multiverse Tryzub Core & Solar Citadel Finale");
        Transform vista = NewGroup("MapleAuroraVista", world);
        Transform z1 = NewGroup("Zone1_RiftCitadelGateway", world);
        Transform z2 = NewGroup("Zone2_SolarClockworkGantry", world);
        Transform z3 = NewGroup("Zone3_SolarCoreSentinelTrial", world);
        Transform z4 = NewGroup("Zone4_InuksukAuroraVoid", world);
        Transform z4secret = NewGroup("Zone4_GoldenSnailSecretBranch", world);
        Transform z5 = NewGroup("Zone5_MonumentalTryzubCore", world);
        Transform sfx = NewGroup("Level08_SFX");

        AudioSource checkpointAudio = CreateSfxSource(sfx, "CheckpointAudio", "Assets/CasualGameSounds/DM-CGS-18.wav", 0.85f);
        AudioSource secretAudio = CreateSfxSource(sfx, "SecretSnailAudio", "Assets/CasualGameSounds/DM-CGS-26.wav", 0.90f);
        AudioSource respawnAudio = CreateSfxSource(sfx, "RespawnAudio", "Assets/CasualGameSounds/DM-CGS-14.wav", 0.72f);
        AudioSource bossHitAudio = CreateSfxSource(sfx, "BossHitAudio", "Assets/CasualGameSounds/DM-CGS-22.wav", 0.80f);
        AudioSource bossDefeatAudio = CreateSfxSource(sfx, "BossDefeatAudio", "Assets/CasualGameSounds/DM-CGS-31.wav", 0.90f);
        AudioSource fanfareAudio = CreateSfxSource(sfx, "VictoryFanfareAudio", "Assets/CasualGameSounds/DM-CGS-50.wav", 0.95f);

        CreateUnifiedAuroraPlane(world, mats.voidPlane);
        CreateVista(vista, mats);
        CreateParticles(vista, mats);
        BuildZone1(z1, mats);
        BuildZone2(z2, mats);
        BuildZone3(z3, mats, checkpointAudio, bossHitAudio, bossDefeatAudio);
        BuildZone4(z4, z4secret, mats, secretAudio);
        BuildZone5(z5, mats, fanfareAudio);

        Font pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        BuildHud(pixelFont, out Text coinsText);
        GameObject player = InstantiatePlayer(new Vector3(0f, 0.55f, 0f), coinsText, respawnAudio);
        BuildCamera(player);
        CreateBackgroundMusic();
        ValidateMainRoute();
        AuditSightlines(world);
        AuditUnifiedAuroraPlane(world);
        AuditDeckOverlays(world);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        foreach (string line in validationLog)
        {
            if (line.StartsWith("FAIL")) Debug.LogError("[Level08SolarCitadelBuilder] " + line);
            else Debug.Log("[Level08SolarCitadelBuilder] " + line);
        }
        if (validationErrors > 0)
            throw new InvalidOperationException("Level08 validation failed with " + validationErrors + " error(s).");
        UpdateBuildSettings();
        UpdateLevel07Portal();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("[Level08SolarCitadelBuilder] Built and verified Level08: " + mainRoute.Count + " main route platforms.");
    }

    private static void BuildZone1(Transform root, Mats m)
    {
        CreatePlatform(root, "Z1_SolarDiscTerrace", new Vector3(0f, 0f, 0f), 8f, 6f, 0.8f, m.gold, m.obsidian);
        CreateSolarDisc(root, new Vector3(0f, 0.10f, 0f), 3.6f, 0.08f, m.goldLight);
        CreateTryzubFinial(root, new Vector3(-5.8f, 0f, 1.5f), 3.8f, m.goldLight, m.maple);
        CreateTryzubFinial(root, new Vector3(5.8f, 0f, 1.5f), 3.8f, m.goldLight, m.violet);
        Vector3[] rafts = { new Vector3(0f, 0.25f, 5.8f), new Vector3(-0.8f, 0.50f, 9f), new Vector3(0.8f, 0.75f, 12.2f), new Vector3(-0.8f, 1f, 15.4f) };
        for (int i = 0; i < rafts.Length; i++)
        {
            CreateBeaverRaft(root, "Z1_BeaverRaft_" + i, rafts[i], m);
            float side = i % 2 == 0 ? -1f : 1f;
            CreatePysanka(root, new Vector3(side * 4.8f, rafts[i].y + 0.35f, rafts[i].z), 0.65f, m);
        }
        CreatePlatform(root, "Z1_GraniteStepsOverlook", new Vector3(0f, 1.4f, 19f), 5.6f, 3.2f, 0.7f, m.obsidian, m.terracotta);
        CreatePysanka(root, new Vector3(-4.6f, 1.75f, 19f), 0.85f, m);
        CreatePysanka(root, new Vector3(4.6f, 1.75f, 19f), 0.85f, m);
        WorldPopup(root, "СЛАВА УКРАЇНІ!", new Vector3(0f, 5.2f, 12f), m.goldLight, 0.15f);
        WorldPopup(root, "MATHEMATICAL!", new Vector3(4.9f, 3f, 15.4f), m.maple, 0.12f);
    }

    private static void BuildZone2(Transform root, Mats m)
    {
        Vector3[] gears = { new Vector3(-0.8f, 1.8f, 22.8f), new Vector3(0.8f, 2.2f, 26.2f), new Vector3(-0.8f, 2.6f, 29.6f), new Vector3(0.8f, 3f, 33f), new Vector3(-0.8f, 3.4f, 36.4f) };
        for (int i = 0; i < gears.Length; i++)
        {
            CreateSolarGear(root, "Z2_RotatingSolarGear_" + i, gears[i], i, m);
            if (i == 1 || i == 3) CreateDoubleLaserGantry(root, "Z2_DoubleLaserGantry_" + i, gears[i], i == 1 ? 0.12f : -0.14f, m);
        }
        PlatformRecord ridge = CreatePlatform(root, "Z2_SolarGearRidge", new Vector3(0f, 3.8f, 40.2f), 5.8f, 3.6f, 0.8f, m.terracotta, m.obsidian);
        CreatePatrolSentinel(root, "Z2_PatrollingSolarSentinel", ridge.centers[0], m);
        CreatePysanka(root, new Vector3(-4.8f, 4.15f, 40.2f), 0.85f, m);
        CreatePysanka(root, new Vector3(4.8f, 4.15f, 40.2f), 0.85f, m);
        WorldPopup(root, "РОМБІЧНО!", new Vector3(-5.2f, 7f, 33f), m.violet, 0.14f);
        CreateZoneTrigger(root, "Z2_ZoneTrigger", new Vector3(0f, 5f, 21.5f), new Vector3(7f, 4f, 2f), "Zone 2 - Solar Clockwork", "РОМБІЧНО!", new Color(0.72f, 0.42f, 1f, 1f));
    }

    private static void BuildZone3(Transform root, Mats m, AudioSource checkpointAudio, AudioSource hitAudio, AudioSource defeatAudio)
    {
        PlatformRecord arena = CreatePlatform(root, "Z3_SentinelArena", new Vector3(0f, 4.2f, 48f), 12f, 10f, 0.9f, m.obsidian, m.terracotta);
        PlatformRecord checkpoint = CreatePlatform(root, "Z3_CheckpointSolarTerrace", new Vector3(0f, 4.6f, 56.5f), 6f, 4f, 0.8f, m.gold, m.obsidian);
        CreateSolarCoreSentinel(root, arena, m, hitAudio, defeatAudio);
        CreateCheckpointShrine(root, checkpoint, m, checkpointAudio);
        CreatePysanka(root, new Vector3(-7.2f, 4.55f, 48f), 1.1f, m);
        CreatePysanka(root, new Vector3(7.2f, 4.55f, 48f), 1.1f, m);
        WorldPopup(root, "SOLAR CORE SENTINEL", new Vector3(0f, 9f, 48f), m.goldLight, 0.15f);
        WorldPopup(root, "СЛАВА УКРАЇНІ!", new Vector3(-6.8f, 7f, 56.5f), m.goldLight, 0.13f);
        CreateZoneTrigger(root, "Z3_BossArenaTrigger", new Vector3(0f, 5.7f, 43.8f), new Vector3(10f, 4f, 2f), "Zone 3 - Solar Core Sentinel Trial", "STOMP THE SOLAR CORE WEAK POINTS!", new Color(1f, 0.48f, 0.24f, 1f));
    }

    private static void BuildZone4(Transform root, Transform secretRoot, Mats m, AudioSource secretAudio)
    {
        CreatePlatform(root, "Z4_AuroraEntryPier", new Vector3(0f, 5f, 61.5f), 5.5f, 4f, 0.8f, m.gold, m.obsidian);
        Vector3[] starts = { new Vector3(-1f, 5.4f, 65.8f), new Vector3(1f, 5.8f, 69.4f), new Vector3(-1f, 6.2f, 73f), new Vector3(1f, 6.6f, 76.6f), new Vector3(-1f, 7f, 80.2f) };
        for (int i = 0; i < starts.Length; i++) CreateMovingSlab(root, "Z4_MovingGoldenSlab_" + i, starts[i], i, m);
        CreateInuksuk(root, "Z4_InuksukWest", new Vector3(-13.5f, 4f, 72f), 8.5f, m.obsidian, m.goldLight);
        CreateInuksuk(root, "Z4_InuksukEast", new Vector3(8.5f, 4f, 72f), 8.5f, m.obsidian, m.goldLight);
        CreatePlatform(root, "Z4_AuroraExit", new Vector3(0f, 7.4f, 84.5f), 6f, 4f, 0.8f, m.gold, m.terracotta);
        CreatePlatform(root, "Z4_MainSolarStep1", new Vector3(0f, 7.8f, 88f), 4.5f, 3.2f, 0.7f, m.goldLight, m.obsidian);
        CreatePlatform(root, "Z4_MainSolarStep2", new Vector3(0f, 8.2f, 91.5f), 4.5f, 3.2f, 0.7f, m.goldLight, m.terracotta);
        BuildGoldenSnailBranch(secretRoot, FindRecord("Z4_MovingGoldenSlab_2"), FindRecord("Z4_MainSolarStep2"), m, secretAudio);
        WorldPopup(root, "ALGEBRAIC!", new Vector3(5.2f, 9f, 76.6f), m.maple, 0.13f);
        CreateZoneTrigger(root, "Z4_ZoneTrigger", new Vector3(0f, 6.5f, 59.8f), new Vector3(7f, 4f, 2f), "Zone 4 - Inuksuk Aurora Void", "MATHEMATICAL!", new Color(1f, 0.32f, 0.42f, 1f));
    }

    private static void BuildGoldenSnailBranch(Transform root, PlatformRecord slab3, PlatformRecord mainStep2, Mats m, AudioSource secretAudio)
    {
        PlatformRecord branch1 = CreatePlatform(root, "Z4_SecretBranchStep1", new Vector3(-4.8f, 6.6f, 75f), 3f, 3f, 0.65f, m.gold, m.terracotta, false);
        PlatformRecord branch2 = CreatePlatform(root, "Z4_SecretBranchStep2", new Vector3(-7.2f, 7f, 78.2f), 3f, 3f, 0.65f, m.goldLight, m.obsidian, false);
        PlatformRecord terrace = CreatePlatform(root, "Z4_SecretUpperTerrace", new Vector3(-8.5f, 7.4f, 82f), 5f, 5f, 0.8f, m.gold, m.terracotta, false);
        PlatformRecord return1 = CreatePlatform(root, "Z4_SecretReturn1", new Vector3(-5f, 7.8f, 86f), 3.2f, 3f, 0.65f, m.goldLight, m.obsidian, false);
        PlatformRecord return2 = CreatePlatform(root, "Z4_SecretReturn2", new Vector3(-1.5f, 8.2f, 89.5f), 3.2f, 3f, 0.65f, m.gold, m.terracotta, false);
        CreateGoldenSnail(root, new Vector3(-9.4f, terrace.centers[0].y, 82f), m);
        CreatePancakeStack(root, new Vector3(-6.7f, terrace.centers[0].y, 82f), m);
        CreatePysanka(root, new Vector3(-12.8f, 7.75f, 80.5f), 0.8f, m);
        CreatePysanka(root, new Vector3(-12.8f, 7.75f, 84f), 0.8f, m);
        GameObject secretLabel = WorldPopup(root, "BACON PANCAKES! ALGEBRAIC!", new Vector3(-8.5f, 11f, 82f), m.maple, 0.12f);
        secretLabel.SetActive(false);
        CreateSecretTrigger(root, terrace.centers[0], secretLabel, secretAudio);
        PlatformRecord[] route = { slab3, branch1, branch2, terrace, return1, return2, mainStep2 };
        for (int i = 1; i < route.Length; i++) ValidateJump("Secret " + route[i - 1].name + " -> " + route[i].name, route[i - 1], route[i]);
    }

    private static void BuildZone5(Transform root, Mats m, AudioSource fanfareAudio)
    {
        CreatePlatform(root, "Z5_TryzubApproach", new Vector3(0f, 8.6f, 95f), 5f, 3.5f, 0.8f, m.gold, m.obsidian);
        Vector3[] spires = { new Vector3(-0.8f, 9f, 98.5f), new Vector3(0.8f, 9.4f, 102f), new Vector3(-0.8f, 9.8f, 105.5f), new Vector3(0.8f, 10.2f, 109f), new Vector3(-0.8f, 10.6f, 112.5f) };
        for (int i = 0; i < spires.Length; i++) CreateCollapsingSpire(root, "Z5_CollapsingSolarSpire_" + i, spires[i], m);
        PlatformRecord shrine = CreatePlatform(root, "Z5_FinalTryzubShrine", new Vector3(0f, 11f, 118f), 9f, 7f, 0.9f, m.gold, m.terracotta);
        CreateInuksuk(root, "Z5_TwinInuksukWest", new Vector3(-8.5f, 11f, 118f), 12f, m.obsidian, m.goldLight);
        CreateInuksuk(root, "Z5_TwinInuksukEast", new Vector3(8.5f, 11f, 118f), 12f, m.obsidian, m.goldLight);
        CreateTryzubFinial(root, new Vector3(-5.4f, 11f, 118f), 7f, m.goldLight, m.maple);
        CreateTryzubFinial(root, new Vector3(5.4f, 11f, 118f), 7f, m.goldLight, m.violet);
        CreateFinishPortal(root, shrine.centers[0], m);
        CreateVictoryFanfareTrigger(root, new Vector3(0f, shrine.centers[0].y + 1.5f, 115.5f), fanfareAudio);
        WorldPopup(root, "MULTIVERSE TRYZUB CORE", new Vector3(0f, 17f, 118f), m.goldLight, 0.16f);
        WorldPopup(root, "SOLAR CITADEL FINALE", new Vector3(0f, 15.5f, 118f), m.violet, 0.13f);
        CreateZoneTrigger(root, "Z5_ZoneTrigger", new Vector3(0f, 10.1f, 93.8f), new Vector3(7f, 4f, 2f), "Zone 5 - Monumental Tryzub Core", "СЛАВА УКРАЇНІ!", new Color(1f, 0.84f, 0.36f, 1f));
    }

    private static PlatformRecord CreatePlatform(Transform parent, string name, Vector3 topCenter, float width, float depth, float thickness, Material topMat, Material bodyMat, bool registerMain = true)
    {
        return CreatePlatform(parent, name, new[] { topCenter }, width, depth, thickness, topMat, bodyMat, registerMain);
    }

    private static PlatformRecord CreatePlatform(Transform parent, string name, Vector3[] centers, float width, float depth, float thickness, Material topMat, Material bodyMat, bool registerMain = true)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = centers[0];
        root.layer = GroundLayer;
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(width, thickness, depth);
        col.center = new Vector3(0f, -thickness * 0.5f, 0f);
        CreatePrimitiveChild(root.transform, name + "_Body", PrimitiveType.Cube, new Vector3(0f, -thickness * 0.5f, 0f), new Vector3(width, thickness, depth), bodyMat);
        CreatePrimitiveChild(root.transform, name + "_DeckOverlay", PrimitiveType.Cube, new Vector3(0f, DeckOffset, 0f), new Vector3(width - 0.24f, 0.04f, depth - 0.24f), topMat);
        PlatformRecord record = new PlatformRecord(name, centers, width, depth);
        sightlinePlatforms.Add(record);
        if (registerMain) mainRoute.Add(record);
        return record;
    }

    private static void CreateBeaverRaft(Transform parent, string name, Vector3 topCenter, Mats m)
    {
        CreatePlatform(parent, name, topCenter, 3.6f, 2.4f, 0.45f, m.logEnd, m.log);
        Transform raft = parent.Find(name);
        for (int i = -2; i <= 2; i++)
        {
            GameObject log = CreatePrimitiveChild(raft, "DamLog", PrimitiveType.Cylinder, new Vector3(i * 0.62f, -0.28f, 0f), new Vector3(0.30f, 2.35f, 0.30f), m.log);
            log.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePrimitiveChild(log.transform, "LogEndGrain", PrimitiveType.Cylinder, new Vector3(0f, 0.51f, 0f), new Vector3(0.24f, 0.025f, 0.24f), m.logEnd);
        }
    }

    private static void CreateSolarGear(Transform parent, string name, Vector3 topCenter, int index, Mats m)
    {
        CreatePlatform(parent, name, topCenter, 3.4f, 3f, 0.55f, index % 2 == 0 ? m.goldLight : m.gold, m.obsidian);
        Transform gearRoot = parent.Find(name);
        GameObject visual = new GameObject("RotatingSolarGearVisual");
        visual.transform.SetParent(gearRoot, false);
        visual.transform.localPosition = new Vector3(0f, -0.30f, 0f);
        CreatePrimitiveChild(visual.transform, "SolarGearCore", PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.4f, 0.24f, 3.4f), index % 2 == 0 ? m.gold : m.terracotta);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 2f / 8f;
            GameObject tooth = CreatePrimitiveChild(visual.transform, "GearTooth", PrimitiveType.Cube, new Vector3(Mathf.Cos(angle) * 1.85f, 0f, Mathf.Sin(angle) * 1.85f), new Vector3(0.72f, 0.20f, 0.48f), m.goldLight);
            tooth.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
        }
        Rotate rotate = visual.AddComponent<Rotate>();
        SerializedObject so = new SerializedObject(rotate);
        so.FindProperty("speedY").floatValue = index % 2 == 0 ? 0.055f : -0.065f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateMovingSlab(Transform parent, string name, Vector3 start, int index, Mats m)
    {
        Vector3[] centers = { start, start + Vector3.right * 0.8f, start - Vector3.right * 0.8f };
        CreatePlatform(parent, name, centers, 3.6f, 3f, 0.45f, m.goldLight, m.gold);
        Transform slab = parent.Find(name);
        GameObject[] waypoints = CreateWaypoints(parent, new[] { centers[1], centers[2] });
        WaypointFollower follower = slab.gameObject.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(follower, waypoints, 0.10f + index * 0.008f, 0.35f);
        slab.gameObject.AddComponent<StickyPlatform>();
        CreatePrimitiveChild(slab, "SlabSolarKeel", PrimitiveType.Cylinder, new Vector3(0f, -0.65f, 0f), new Vector3(1.4f, 0.45f, 1.4f), m.obsidian);
    }

    private static void CreateCollapsingSpire(Transform parent, string name, Vector3 topCenter, Mats m)
    {
        CreatePlatform(parent, name, topCenter, 3.2f, 2.8f, 0.40f, m.goldLight, m.obsidian);
        Transform spire = parent.Find(name);
        GameObject visualRoot = new GameObject(name + "_VisualRoot");
        visualRoot.transform.SetParent(spire, false);
        List<Transform> visuals = new List<Transform>();
        for (int i = 0; i < spire.childCount; i++) if (spire.GetChild(i) != visualRoot.transform) visuals.Add(spire.GetChild(i));
        for (int i = 0; i < visuals.Count; i++) visuals[i].SetParent(visualRoot.transform, false);
        CreatePrimitiveChild(visualRoot.transform, "SolarSpireRootChunk", PrimitiveType.Cylinder, new Vector3(0f, -1.1f, 0f), new Vector3(1.8f, 1.6f, 1.8f), m.terracotta);
        Level08CrumblePlatform crumble = spire.gameObject.AddComponent<Level08CrumblePlatform>();
        SerializedObject so = new SerializedObject(crumble);
        so.FindProperty("solidCollider").objectReferenceValue = spire.GetComponent<Collider>();
        so.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
