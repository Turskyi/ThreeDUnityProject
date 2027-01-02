using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class Level08SolarCitadelBuilder
{
    private static void CreateTryzubFinial(Transform parent, Vector3 basePos, float height, Material gold, Material flagMat)
    {
        GameObject root = new GameObject("TryzubHeroFinial_OffLane");
        root.transform.SetParent(parent, false);
        root.transform.position = basePos;
        offLaneMonuments.Add(root.transform);
        CreatePrimitiveChild(root.transform, "TryzubShaft", PrimitiveType.Cylinder,
            new Vector3(0f, height * 0.5f, 0f), new Vector3(0.30f, height, 0.30f), gold);
        for (int i = -1; i <= 1; i++)
        {
            GameObject prong = CreatePrimitiveChild(root.transform, "TryzubProng", PrimitiveType.Cube,
                new Vector3(i * 0.65f, height * 0.92f, 0f),
                new Vector3(0.30f, i == 0 ? height * 0.30f : height * 0.20f, 0.30f), gold);
            prong.transform.localRotation = Quaternion.Euler(0f, 0f, i * -12f);
        }
        GameObject flagPivot = new GameObject("FlyingTryzubFlagPivot");
        flagPivot.transform.SetParent(root.transform, false);
        flagPivot.transform.localPosition = new Vector3(0.65f, height * 0.72f, 0f);
        CreatePrimitiveChild(flagPivot.transform, "TryzubFlagCloth", PrimitiveType.Cube,
            new Vector3(0.75f, 0f, 0f), new Vector3(1.5f, 0.85f, 0.06f), flagMat);
        Level03AmbientMotion motion = flagPivot.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(motion);
        so.FindProperty("swayEulerAmplitude").vector3Value = new Vector3(0f, 0f, 12f);
        so.FindProperty("swayFrequency").floatValue = 2.2f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePysanka(Transform parent, Vector3 position, float scale, Mats m)
    {
        GameObject root = new GameObject("PysankaSunCompass_OffLane");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        offLaneMonuments.Add(root.transform);
        CreatePrimitiveChild(root.transform, "PysankaEgg", PrimitiveType.Sphere,
            new Vector3(0f, scale * 0.55f, 0f), new Vector3(scale * 0.72f, scale, scale * 0.72f), m.terracotta);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 2f / 8f;
            GameObject spoke = CreatePrimitiveChild(root.transform, "PysankaSunSpoke", PrimitiveType.Cube,
                new Vector3(Mathf.Cos(angle) * scale, 0.08f, Mathf.Sin(angle) * scale),
                new Vector3(scale * 0.55f, 0.10f, 0.10f), i % 2 == 0 ? m.goldLight : m.maple);
            spoke.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
        }
        CreatePrimitiveChild(root.transform, "PysankaSunCore", PrimitiveType.Sphere,
            new Vector3(0f, 0.12f, 0f), new Vector3(scale * 0.42f, scale * 0.22f, scale * 0.42f), m.goldLight);
    }

    private static void CreateInuksuk(Transform parent, string name, Vector3 basePos, float height, Material stone, Material accent)
    {
        GameObject root = new GameObject(name + "_OffLane");
        root.transform.SetParent(parent, false);
        root.transform.position = basePos;
        offLaneMonuments.Add(root.transform);
        float s = height / 10f;
        CreatePrimitiveChild(root.transform, "InuksukBaseStone", PrimitiveType.Cube,
            new Vector3(0f, 0.6f * s, 0f), new Vector3(2.8f * s, 1.2f * s, 1.8f * s), stone);
        CreatePrimitiveChild(root.transform, "InuksukTorsoStone", PrimitiveType.Cube,
            new Vector3(0f, 2.1f * s, 0f), new Vector3(2.1f * s, 1.8f * s, 1.4f * s), stone);
        CreatePrimitiveChild(root.transform, "InuksukArmStone", PrimitiveType.Cube,
            new Vector3(0f, 2.8f * s, 0f), new Vector3(4.4f * s, 0.5f * s, 0.65f * s), accent);
        CreatePrimitiveChild(root.transform, "InuksukHeadStone", PrimitiveType.Cube,
            new Vector3(0f, 3.8f * s, 0f), new Vector3(1.4f * s, 1.1f * s, 1.1f * s), stone);
        CreatePrimitiveChild(root.transform, "InuksukSolarHeart", PrimitiveType.Sphere,
            new Vector3(0f, 2.2f * s, -0.75f * s), new Vector3(0.55f * s, 0.55f * s, 0.25f * s), accent);
    }

    private static void CreateGoldenSnail(Transform parent, Vector3 basePos, Mats m)
    {
        GameObject snail = new GameObject("GoldenSnailFinaleShrine");
        snail.transform.SetParent(parent, false);
        snail.transform.position = basePos;
        CreatePrimitiveChild(snail.transform, "GoldenSnailBody", PrimitiveType.Capsule,
            new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.65f, 1.1f), m.gold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreatePrimitiveChild(snail.transform, "GoldenSnailShell", PrimitiveType.Sphere,
            new Vector3(-0.5f, 1.35f, -0.25f), new Vector3(2.8f, 2.8f, 1.3f), m.goldLight);
        CreatePrimitiveChild(snail.transform, "GoldenSnailHead", PrimitiveType.Sphere,
            new Vector3(1.25f, 0.75f, 0.45f), new Vector3(0.85f, 0.75f, 0.85f), m.gold);
        GameObject wave = new GameObject("GoldenSnailWavingArm");
        wave.transform.SetParent(snail.transform, false);
        wave.transform.localPosition = new Vector3(1.3f, 0.85f, 0.65f);
        CreatePrimitiveChild(wave.transform, "WavingArm", PrimitiveType.Cylinder,
            new Vector3(0.25f, 0.45f, 0f), new Vector3(0.16f, 0.9f, 0.16f), m.goldLight).transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        Level03AmbientMotion motion = wave.AddComponent<Level03AmbientMotion>();
        SerializedObject so = new SerializedObject(motion);
        so.FindProperty("swayEulerAmplitude").vector3Value = new Vector3(0f, 0f, 28f);
        so.FindProperty("swayFrequency").floatValue = 4.5f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePancakeStack(Transform parent, Vector3 basePos, Mats m)
    {
        GameObject stack = new GameObject("BaconPancakeStack");
        stack.transform.SetParent(parent, false);
        stack.transform.position = basePos;
        for (int i = 0; i < 7; i++)
        {
            CreatePrimitiveChild(stack.transform, "BaconPancake", PrimitiveType.Cylinder,
                new Vector3(0f, 0.15f + i * 0.34f, 0f), new Vector3(2.1f - i * 0.05f, 0.16f, 2.1f - i * 0.05f), i % 2 == 0 ? m.gold : m.terracotta);
            if (i % 2 == 1)
            {
                CreatePrimitiveChild(stack.transform, "BaconStrip", PrimitiveType.Cube,
                    new Vector3(0f, 0.29f + i * 0.34f, 0f), new Vector3(0.20f, 0.08f, 1.3f), m.maple);
            }
        }
    }

    private static void CreateSolarDisc(Transform parent, Vector3 position, float radius, float thickness, Material mat)
    {
        CreatePrimitiveChild(parent, "PureGoldSolarDisc", PrimitiveType.Cylinder,
            position, new Vector3(radius * 2f, thickness, radius * 2f), mat);
    }

    private static void CreateVista(Transform root, Mats m)
    {
        for (int i = 0; i < 16; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float height = 8f + (i % 4) * 3f;
            Vector3 pos = new Vector3(side * (18f + (i % 3) * 5f), PlaneY, -8f + i * 10f);
            CreatePrimitiveChild(root, "TrypillianTerracottaSpire", PrimitiveType.Cube,
                pos + Vector3.up * height * 0.5f, new Vector3(2.8f, height, 2.8f), m.terracotta).transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            CreatePrimitiveChild(root, "TrypillianSolarCap", PrimitiveType.Cylinder,
                pos + Vector3.up * (height + 0.3f), new Vector3(2.2f, 0.35f, 2.2f), m.gold);
        }
        for (int i = 0; i < 8; i++)
        {
            CreateSolarDisc(root, new Vector3(i % 2 == 0 ? -13f : 13f, 14f + i * 1.5f, 8f + i * 17f), 1.8f + i * 0.15f, 0.18f, m.goldLight);
        }
        for (int i = 0; i < 8; i++)
        {
            CreateTryzubFinial(root, new Vector3(-24f + i * 6.8f, 12f + (i % 3) * 2f, 145f), 5f, m.gold, i % 2 == 0 ? m.maple : m.violet);
        }
    }

    private static void CreateParticles(Transform root, Mats m)
    {
        GameObject dust = new GameObject("SolarAuroraSunDust");
        dust.transform.SetParent(root, false);
        dust.transform.position = new Vector3(0f, 12f, 60f);
        ParticleSystem ps = dust.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 9f;
        main.startSpeed = 0.35f;
        main.startSize = 0.12f;
        main.startColor = new Color(1f, 0.82f, 0.42f, 0.85f);
        main.maxParticles = 900;
        var emission = ps.emission;
        emission.rateOverTime = 55f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 22f, 150f);
        ParticleSystemRenderer renderer = dust.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = m.particleGold;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GameObject leaves = new GameObject("MapleLeafParticleMotes");
        leaves.transform.SetParent(root, false);
        System.Random random = new System.Random(8);
        for (int i = 0; i < 24; i++)
        {
            Vector3 pos = new Vector3((float)(random.NextDouble() - 0.5f) * 30f,
                2f + (float)random.NextDouble() * 18f, (float)random.NextDouble() * 135f);
            GameObject leaf = CreatePrimitiveChild(leaves.transform, "MapleLeafMote", PrimitiveType.Cube,
                pos, new Vector3(0.18f, 0.025f, 0.28f), i % 3 == 0 ? m.particleGold : m.particleMaple);
            leaf.transform.localRotation = Quaternion.Euler(random.Next(0, 180), random.Next(0, 180), 45f);
            Level03AmbientMotion motion = leaf.AddComponent<Level03AmbientMotion>();
            SerializedObject so = new SerializedObject(motion);
            so.FindProperty("bobAmplitude").floatValue = 0.35f;
            so.FindProperty("bobFrequency").floatValue = 1.2f + i * 0.04f;
            so.FindProperty("spinDegreesPerSecond").vector3Value = new Vector3(12f, 35f + i, 18f);
            so.FindProperty("phaseOffset").floatValue = i * 0.37f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Mats CreateMaterials()
    {
        Shader toon = Shader.Find("PlayTime3D/DimToon");
        Shader soft = Shader.Find("PlayTime3D/DimToonSoft");
        Shader sky = Shader.Find("PlayTime3D/AuroraSky");
        Shader plane = Shader.Find("PlayTime3D/NebulaAbyssPlane");
        Shader standard = Shader.Find("Standard");
        if (toon == null || soft == null || sky == null || plane == null || standard == null)
            throw new FileNotFoundException("A required Level08 shader could not be found.");
        Mats m = new Mats
        {
            gold = CreateMat("SolarCoreGold.mat", toon, new Color(0.92f, 0.66f, 0.12f)),
            goldLight = CreateMat("PureGoldSolar.mat", toon, new Color(1f, 0.88f, 0.38f)),
            obsidian = CreateMat("Obsidian.mat", toon, new Color(0.08f, 0.06f, 0.14f)),
            terracotta = CreateMat("TrypillianTerracotta.mat", toon, new Color(0.62f, 0.24f, 0.12f)),
            red = CreateMat("SolarRedLaser.mat", standard, new Color(1f, 0.12f, 0.24f)),
            violet = CreateMat("AuroraViolet.mat", soft, new Color(0.48f, 0.22f, 0.92f)),
            maple = CreateMat("CanadianMaple.mat", toon, new Color(0.78f, 0.08f, 0.12f)),
            white = CreateMat("CitadelWhite.mat", toon, new Color(0.92f, 0.88f, 0.72f)),
            black = CreateMat("CitadelBlack.mat", toon, new Color(0.03f, 0.03f, 0.06f)),
            log = CreateMat("BeaverLog.mat", toon, new Color(0.52f, 0.30f, 0.14f)),
            logEnd = CreateMat("LogEndGrain.mat", toon, new Color(0.72f, 0.42f, 0.18f)),
            skybox = CreateMat("MapleAuroraSky.mat", sky, Color.white),
            voidPlane = CreateMat("UnifiedMapleAuroraVoid.mat", plane, Color.white),
            particleGold = CreateMat("SolarParticle.mat", standard, new Color(1f, 0.78f, 0.30f)),
            particleMaple = CreateMat("MapleParticle.mat", standard, new Color(0.90f, 0.08f, 0.16f)),
            enemy = CreateMat("SolarEnemy.mat", toon, new Color(0.30f, 0.08f, 0.16f)),
            checkpoint = CreateMat("CheckpointSolar.mat", soft, new Color(1f, 0.72f, 0.22f)),
            portal = CreateMat("TryzubPortalGold.mat", standard, new Color(1f, 0.82f, 0.30f))
        };
        SetColor(m.skybox, "_ZenithColor", new Color(0.10f, 0.025f, 0.20f));
        SetColor(m.skybox, "_MidSkyColor", new Color(0.34f, 0.035f, 0.20f));
        SetColor(m.skybox, "_HorizonColor", new Color(0.95f, 0.28f, 0.10f));
        SetColor(m.skybox, "_NadirColor", new Color(0.08f, 0.015f, 0.16f));
        SetColor(m.skybox, "_AuroraColorA", new Color(1f, 0.12f, 0.24f));
        SetColor(m.skybox, "_AuroraColorB", new Color(0.55f, 0.16f, 0.95f));
        SetColor(m.skybox, "_AuroraColorC", new Color(1f, 0.72f, 0.24f));
        SetColor(m.skybox, "_SunColor", new Color(1f, 0.82f, 0.38f));
        SetVector(m.skybox, "_SunDirection", new Vector4(0f, 0.28f, 0.96f, 0f));
        SetFloat(m.skybox, "_AuroraSpeed", 0.34f);
        SetFloat(m.skybox, "_AuroraIntensity", 1.25f);
        SetColor(m.voidPlane, "_DeepVoidColor", new Color(0.12f, 0.015f, 0.20f));
        SetColor(m.voidPlane, "_NebulaPurple", new Color(0.42f, 0.055f, 0.48f));
        SetColor(m.voidPlane, "_NebulaMagenta", new Color(0.82f, 0.10f, 0.28f));
        SetColor(m.voidPlane, "_StardustGold", new Color(1f, 0.72f, 0.26f));
        SetColor(m.voidPlane, "_FogColor", new Color(0.24f, 0.035f, 0.24f));
        SetFloat(m.voidPlane, "_NebulaScale", 0.055f);
        SetFloat(m.voidPlane, "_DriftSpeed", 0.24f);
        SetFloat(m.voidPlane, "_FogDensity", 0.0045f);
        SetEmission(m.red, new Color(1f, 0.05f, 0.16f));
        SetEmission(m.particleGold, new Color(1f, 0.62f, 0.16f));
        SetEmission(m.particleMaple, new Color(0.8f, 0.02f, 0.08f));
        SetEmission(m.portal, new Color(1f, 0.68f, 0.16f));
        return m;
    }

    private static Material CreateMat(string fileName, Shader shader, Color color)
    {
        string path = MaterialsDir + "/" + fileName;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else mat.shader = shader;
        SetColor(mat, "_Color", color);
        SetColor(mat, "_BaseColor", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void SetColor(Material mat, string property, Color color)
    {
        if (mat != null && mat.HasProperty(property)) mat.SetColor(property, color);
    }

    private static void SetVector(Material mat, string property, Vector4 value)
    {
        if (mat != null && mat.HasProperty(property)) mat.SetVector(property, value);
    }

    private static void SetFloat(Material mat, string property, float value)
    {
        if (mat != null && mat.HasProperty(property)) mat.SetFloat(property, value);
    }

    private static void SetEmission(Material mat, Color color)
    {
        SetColor(mat, "_EmissionColor", color);
        SetFloat(mat, "_EmissionScale", 1.4f);
    }

    private static void SetupSkyAndLight(Mats m)
    {
        RenderSettings.skybox = m.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.20f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.90f, 0.32f, 0.30f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.04f, 0.20f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.28f, 0.055f, 0.26f);
        RenderSettings.fogStartDistance = 38f;
        RenderSettings.fogEndDistance = 190f;
        GameObject sun = new GameObject("WarmHeroicSolarLight");
        Light sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.color = new Color(1f, 0.82f, 0.58f);
        sunLight.intensity = 1.35f;
        sunLight.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        GameObject fill = new GameObject("MapleAuroraRimLight");
        Light fillLight = fill.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.color = new Color(0.62f, 0.38f, 1f);
        fillLight.intensity = 0.50f;
        fillLight.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(42f, 152f, 0f);
    }

    private static void CreateUnifiedAuroraPlane(Transform parent, Material mat)
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "AuroraEnergyVoid_Unified";
        plane.transform.SetParent(parent, false);
        plane.transform.position = new Vector3(0f, PlaneY, 60f);
        plane.transform.localScale = new Vector3(80f, 1f, 90f);
        Collider col = plane.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        Renderer renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static GameObject InstantiatePlayer(Vector3 spawnPos, Text coinsText, AudioSource respawnAudio)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DimPrefabPath);
        if (prefab == null) throw new FileNotFoundException("Missing " + DimPrefabPath);
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.name = "DimPlayer";
        player.transform.position = spawnPos;
        foreach (Camera cam in player.GetComponentsInChildren<Camera>(true)) cam.gameObject.SetActive(false);
        foreach (AudioListener listener in player.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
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
            so.FindProperty("fallDeathY").floatValue = -5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Level08CheckpointRespawner respawner = player.AddComponent<Level08CheckpointRespawner>();
        SerializedObject rso = new SerializedObject(respawner);
        rso.FindProperty("fallCatchY").floatValue = -3.0f;
        rso.FindProperty("respawnSound").objectReferenceValue = respawnAudio;
        rso.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    private static void BuildCamera(GameObject player)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.08f, 0.02f, 0.16f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 700f;
        camObj.AddComponent<AudioListener>();
        DimCameraFollow follow = camObj.AddComponent<DimCameraFollow>();
        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("target").objectReferenceValue = player.transform;
        so.FindProperty("followOffset").vector3Value = CameraFollowOffset;
        so.FindProperty("lookAheadDistance").floatValue = 3.2f;
        so.FindProperty("lookAtHeight").floatValue = 2f;
        so.FindProperty("positionSmoothTime").floatValue = 0.16f;
        so.FindProperty("rotationSmoothSpeed").floatValue = 8f;
        so.FindProperty("maxLeadSpeed").floatValue = 9f;
        so.ApplyModifiedPropertiesWithoutUndo();
        follow.SetTarget(player.transform, true);
        camObj.transform.position = player.transform.position + CameraFollowOffset;
        camObj.transform.rotation = Quaternion.LookRotation((player.transform.position + Vector3.up * 2f) - camObj.transform.position, Vector3.up);
    }

    private static void CreateBackgroundMusic()
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music Tracks/InfiniteDoors.wav");
        if (clip == null)
        {
            Debug.LogWarning("[Level08SolarCitadelBuilder] Missing InfiniteDoors.wav; continuing without music.");
            return;
        }
        GameObject music = new GameObject("Level08_EpicMusic");
        AudioSource source = music.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = 0.30f;
        source.playOnAwake = true;
    }

    private static AudioSource CreateSfxSource(Transform parent, string name, string path, float volume)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        AudioSource source = obj.AddComponent<AudioSource>();
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        source.playOnAwake = false;
        source.loop = false;
        source.volume = volume;
        return source;
    }

    private static void BuildHud(Font pixelFont, out Text coinsText)
    {
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();
        GameObject coinsPill = CreateHudPill(canvasObj.transform, "CoinsPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -20f), new Vector2(224f, 48f));
        coinsText = CreateUiText(coinsPill.transform, "Coins Text", "Coins: 0", pixelFont, 18, new Color(1f, 0.84f, 0.36f, 1f), TextAnchor.MiddleLeft);
        RectTransform coinsRect = coinsText.rectTransform;
        coinsRect.anchorMin = Vector2.zero;
        coinsRect.anchorMax = Vector2.one;
        coinsRect.offsetMin = new Vector2(16f, 0f);
        coinsRect.offsetMax = new Vector2(-12f, 0f);
        GameObject zonePill = CreateHudPill(canvasObj.transform, "ZonePill", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -20f), new Vector2(600f, 48f));
        Text zoneText = CreateUiText(zonePill.transform, "Zone Title Text", "Zone 1 - Rift Citadel Gateway", pixelFont, 13, new Color(0.92f, 0.78f, 1f, 1f), TextAnchor.MiddleCenter);
        RectTransform zoneRect = zoneText.rectTransform;
        zoneRect.anchorMin = Vector2.zero;
        zoneRect.anchorMax = Vector2.one;
        zoneRect.offsetMin = new Vector2(12f, 0f);
        zoneRect.offsetMax = new Vector2(-12f, 0f);
        GameObject popupRoot = new GameObject("PopupRoot", typeof(RectTransform));
        popupRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform popupRect = popupRoot.GetComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(0.5f, 0.72f);
        popupRect.anchorMax = new Vector2(0.5f, 0.72f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.anchoredPosition = Vector2.zero;
        popupRect.sizeDelta = new Vector2(1120f, 96f);
        Text shadow = CreateUiText(popupRoot.transform, "PopupShadow", "", pixelFont, 30, new Color(0.08f, 0.03f, 0.14f, 0f), TextAnchor.MiddleCenter);
        shadow.rectTransform.anchorMin = Vector2.zero;
        shadow.rectTransform.anchorMax = Vector2.one;
        shadow.rectTransform.anchoredPosition = new Vector2(4f, -4f);
        Text main = CreateUiText(popupRoot.transform, "PopupText", "", pixelFont, 30, new Color(1f, 0.84f, 0.36f, 0f), TextAnchor.MiddleCenter);
        main.rectTransform.anchorMin = Vector2.zero;
        main.rectTransform.anchorMax = Vector2.one;
        main.rectTransform.anchoredPosition = Vector2.zero;
        Level08HudController hud = canvasObj.AddComponent<Level08HudController>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("zoneTitleText").objectReferenceValue = zoneText;
        so.FindProperty("popupText").objectReferenceValue = main;
        so.FindProperty("popupShadowText").objectReferenceValue = shadow;
        so.FindProperty("popupRoot").objectReferenceValue = popupRect;
        so.FindProperty("initialZoneTitle").stringValue = "Zone 1 - Rift Citadel Gateway";
        so.FindProperty("openingPopup").stringValue = "MULTIVERSE TRYZUB CORE & SOLAR CITADEL FINALE";
        so.FindProperty("openingPopupColor").colorValue = new Color(1f, 0.84f, 0.36f, 1f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateHudPill(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        obj.GetComponent<Image>().color = new Color(0.10f, 0.035f, 0.20f, 0.82f);
        return obj;
    }

    private static Text CreateUiText(Transform parent, string name, string text, Font font, int fontSize, Color color, TextAnchor alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text t = obj.GetComponent<Text>();
        t.text = text;
        if (font != null) t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = alignment;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private static GameObject WorldPopup(Transform parent, string text, Vector3 localPos, Material mat, float charSize)
    {
        GameObject obj = new GameObject("WorldPopup_" + text.Replace(" ", "_"));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.AddComponent<Level03Billboard>();
        TextMesh tm = obj.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 48;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = mat != null && mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
        Font font = null;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] > 127)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                break;
            }
        }
        if (font == null) font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font != null)
        {
            tm.font = font;
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            if (renderer != null && font.material != null) renderer.sharedMaterial = font.material;
        }
        return obj;
    }
}
