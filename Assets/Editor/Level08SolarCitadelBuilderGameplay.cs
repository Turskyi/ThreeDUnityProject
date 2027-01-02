using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class Level08SolarCitadelBuilder
{
    private static void CreateDoubleLaserGantry(Transform parent, string name, Vector3 platformCenter, float speed, Mats m)
    {
        GameObject gantry = new GameObject(name);
        gantry.transform.SetParent(parent, false);
        gantry.transform.position = new Vector3(platformCenter.x, platformCenter.y + 0.75f, platformCenter.z);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitiveChild(gantry.transform, "OffLaneLaserEmitter", PrimitiveType.Cylinder,
                new Vector3(side * 4.2f, -0.35f, 0f), new Vector3(0.55f, 1.4f, 0.55f), m.terracotta);
        }
        GameObject spinner = new GameObject("DoubleLaserSpinner");
        spinner.transform.SetParent(gantry.transform, false);
        Rotate rotate = spinner.AddComponent<Rotate>();
        SerializedObject so = new SerializedObject(rotate);
        so.FindProperty("speedY").floatValue = speed;
        so.ApplyModifiedPropertiesWithoutUndo();
        CreatePrimitiveChild(spinner.transform, "LaserHub", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.65f, 0.65f, 0.65f), m.red);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateHazardBeam(spinner.transform, "DoubleSolarLaser", side * 2.1f, 4.2f, m.red);
        }
    }

    private static void CreatePatrolSentinel(Transform parent, string name, Vector3 platformCenter, Mats m)
    {
        GameObject enemy = new GameObject(name);
        enemy.transform.SetParent(parent, false);
        enemy.transform.position = platformCenter;
        enemy.tag = "Enemy Body";
        BoxCollider bodyCol = enemy.AddComponent<BoxCollider>();
        bodyCol.size = new Vector3(1.2f, 0.9f, 1.2f);
        bodyCol.center = new Vector3(0f, 0.45f, 0f);
        CreatePrimitiveChild(enemy.transform, "PatrolBody", PrimitiveType.Capsule,
            new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.45f, 1.1f), m.enemy);
        GameObject head = new GameObject("SolarPatrolHead");
        head.transform.SetParent(enemy.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.0f, 0f);
        head.tag = "Enemy Head";
        BoxCollider headCol = head.AddComponent<BoxCollider>();
        headCol.size = new Vector3(1.4f, 0.35f, 1.4f);
        CreatePrimitiveChild(head.transform, "PatrolHeadVisual", PrimitiveType.Sphere,
            Vector3.zero, new Vector3(1.4f, 0.55f, 1.4f), m.goldLight);
        GameObject[] waypoints = CreateWaypoints(parent, new[]
        {
            platformCenter + Vector3.left * 2.5f,
            platformCenter + Vector3.right * 2.5f
        });
        WaypointFollower follower = enemy.AddComponent<WaypointFollower>();
        AssignWaypointsAndSpeed(follower, waypoints, 0.12f, 0.25f);
    }

    private static void CreateSolarCoreSentinel(Transform parent, PlatformRecord arena, Mats m, AudioSource hitAudio, AudioSource defeatAudio)
    {
        Vector3 center = arena.centers[0];
        GameObject bossRoot = new GameObject("SolarCoreSentinel_Boss");
        bossRoot.transform.SetParent(parent, false);
        bossRoot.transform.position = new Vector3(center.x, center.y, center.z + 2f);
        Level08BossSentinel boss = bossRoot.AddComponent<Level08BossSentinel>();
        List<GameObject> disableOnDefeat = new List<GameObject>();

        GameObject body = new GameObject("SolarCoreBody");
        body.transform.SetParent(bossRoot.transform, false);
        body.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        body.tag = "Enemy Body";
        BoxCollider bodyCol = body.AddComponent<BoxCollider>();
        bodyCol.size = new Vector3(4f, 3f, 4f);
        CreatePrimitiveChild(body.transform, "SolarCoreBodyVisual", PrimitiveType.Capsule,
            Vector3.zero, new Vector3(3.6f, 1.4f, 3.6f), m.obsidian);
        CreatePrimitiveChild(body.transform, "SolarCoreHeart", PrimitiveType.Sphere,
            new Vector3(0f, 1.5f, -1.9f), new Vector3(2.2f, 2.2f, 0.65f), m.goldLight);
        disableOnDefeat.Add(body);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12f;
            GameObject fin = CreatePrimitiveChild(body.transform, "SolarCoreFin", PrimitiveType.Cube,
                new Vector3(Mathf.Cos(angle) * 2.4f, 0f, Mathf.Sin(angle) * 2.4f),
                new Vector3(1.1f, 0.18f, 0.35f), m.terracotta);
            fin.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 25f);
        }

        for (int i = 0; i < 3; i++)
        {
            GameObject pivot = new GameObject("SolarCoreWeakPointPivot_" + i);
            pivot.transform.SetParent(bossRoot.transform, false);
            pivot.transform.localPosition = new Vector3((i - 1) * 3f, 1.4f, -3.6f);
            GameObject head = new GameObject("SolarCoreWeakPoint_" + i);
            head.transform.SetParent(pivot.transform, false);
            head.tag = "Enemy Head";
            BoxCollider headCol = head.AddComponent<BoxCollider>();
            headCol.size = new Vector3(1.5f, 0.75f, 1.5f);
            CreatePrimitiveChild(head.transform, "WeakPointGoldVisual", PrimitiveType.Sphere,
                Vector3.zero, new Vector3(1.5f, 0.75f, 1.5f), m.goldLight);
            Level08BossWeakPoint weakPoint = head.AddComponent<Level08BossWeakPoint>();
            SerializedObject wso = new SerializedObject(weakPoint);
            wso.FindProperty("boss").objectReferenceValue = boss;
            wso.FindProperty("hitIndex").intValue = i;
            wso.ApplyModifiedPropertiesWithoutUndo();
            disableOnDefeat.Add(pivot);
        }

        GameObject spinnerA = CreateEnergySpinner(bossRoot.transform, "SolarCoreEnergyBeamA", new Vector3(0f, 0.65f, -1f), 0.13f, m);
        GameObject spinnerB = CreateEnergySpinner(bossRoot.transform, "SolarCoreEnergyBeamB", new Vector3(0f, 0.65f, 2f), -0.11f, m);
        disableOnDefeat.Add(spinnerA);
        disableOnDefeat.Add(spinnerB);
        GameObject victoryLabel = WorldPopup(bossRoot.transform, "SOLAR CORE SENTINEL DEFEATED!", new Vector3(0f, 5.2f, 0f), m.goldLight, 0.13f);
        victoryLabel.SetActive(false);
        SerializedObject so = new SerializedObject(boss);
        so.FindProperty("requiredHits").intValue = 3;
        so.FindProperty("hitSound").objectReferenceValue = hitAudio;
        so.FindProperty("defeatSound").objectReferenceValue = defeatAudio;
        so.FindProperty("victoryLabel").objectReferenceValue = victoryLabel;
        SetObjectArray(so.FindProperty("disableOnDefeat"), disableOnDefeat);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateEnergySpinner(Transform parent, string name, Vector3 localPos, float speed, Mats m)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        GameObject spinner = new GameObject("RotatingEnergyBeams");
        spinner.transform.SetParent(root.transform, false);
        Rotate rotate = spinner.AddComponent<Rotate>();
        SerializedObject so = new SerializedObject(rotate);
        so.FindProperty("speedY").floatValue = speed;
        so.ApplyModifiedPropertiesWithoutUndo();
        CreatePrimitiveChild(spinner.transform, "EnergyHub", PrimitiveType.Sphere,
            Vector3.zero, new Vector3(0.8f, 0.8f, 0.8f), m.red);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateHazardBeam(spinner.transform, "RotatingEnergyBeam", side * 3.75f, 7.5f, m.red);
        }
        return root;
    }

    private static void CreateHazardBeam(Transform parent, string name, float centerX, float length, Material mat)
    {
        GameObject beam = new GameObject(name);
        beam.transform.SetParent(parent, false);
        beam.transform.localPosition = new Vector3(centerX, 0f, 0f);
        beam.tag = "Traps";
        BoxCollider col = beam.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(length, 0.22f, 0.22f);
        CreatePrimitiveChild(beam.transform, "LaserBeamVisual", PrimitiveType.Cube,
            Vector3.zero, new Vector3(length, 0.16f, 0.16f), mat);
    }

    private static void CreateCheckpointShrine(Transform parent, PlatformRecord checkpoint, Mats m, AudioSource audio)
    {
        Vector3 center = checkpoint.centers[0];
        GameObject shrine = new GameObject("SolarCore_CheckpointShrine");
        shrine.transform.SetParent(parent, false);
        shrine.transform.position = center;
        List<Renderer> glowRenderers = new List<Renderer>();
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject pillar = CreatePrimitiveChild(shrine.transform, "ShrinePillar_OffLane_" + side, PrimitiveType.Cylinder,
                new Vector3(side * 3.8f, 1.3f, 0f), new Vector3(0.65f, 2.6f, 0.65f), m.terracotta);
            offLaneMonuments.Add(pillar.transform);
            GameObject gem = CreatePrimitiveChild(shrine.transform, "CheckpointSolarGem_" + side, PrimitiveType.Sphere,
                new Vector3(side * 3.8f, 2.9f, 0f), new Vector3(0.65f, 0.65f, 0.65f), m.checkpoint);
            glowRenderers.Add(gem.GetComponent<Renderer>());
        }
        GameObject core = CreatePrimitiveChild(shrine.transform, "CheckpointSolarCore", PrimitiveType.Sphere,
            new Vector3(0f, 2.2f, 0f), new Vector3(1.2f, 1.2f, 1.2f), m.goldLight);
        glowRenderers.Add(core.GetComponent<Renderer>());
        GameObject spawn = new GameObject("CheckpointSpawnPoint");
        spawn.transform.SetParent(shrine.transform, false);
        spawn.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        GameObject label = WorldPopup(shrine.transform, "SOLAR CORE SENTINEL", new Vector3(0f, 3.8f, 0f), m.goldLight, 0.13f);
        label.SetActive(false);
        GameObject trigger = new GameObject("CheckpointTrigger");
        trigger.transform.SetParent(shrine.transform, false);
        trigger.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        BoxCollider col = trigger.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(7f, 4f, 5f);
        Level08TriggerEvent evt = trigger.AddComponent<Level08TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Zone 3 - Solar Core Checkpoint";
        so.FindProperty("popupMessage").stringValue = "SOLAR CORE SENTINEL";
        so.FindProperty("popupColor").colorValue = new Color(1f, 0.84f, 0.36f, 1f);
        so.FindProperty("popupDuration").floatValue = 3f;
        so.FindProperty("isCheckpoint").boolValue = true;
        so.FindProperty("checkpointSpawnPoint").objectReferenceValue = spawn.transform;
        so.FindProperty("triggerSound").objectReferenceValue = audio;
        so.FindProperty("worldPopupObject").objectReferenceValue = label;
        SetRendererArray(so.FindProperty("activateGlowRenderers"), glowRenderers);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateSecretTrigger(Transform parent, Vector3 terraceCenter, GameObject label, AudioSource audio)
    {
        GameObject trigger = new GameObject("GoldenSnailSecretTrigger");
        trigger.transform.SetParent(parent, false);
        trigger.transform.position = terraceCenter + new Vector3(0f, 1.5f, 0f);
        BoxCollider col = trigger.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6f, 4f, 6f);
        Level08TriggerEvent evt = trigger.AddComponent<Level08TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Secret - Golden Snail Finale Shrine";
        so.FindProperty("popupMessage").stringValue = "BACON PANCAKES! ALGEBRAIC!";
        so.FindProperty("popupColor").colorValue = new Color(1f, 0.32f, 0.42f, 1f);
        so.FindProperty("popupDuration").floatValue = 3.2f;
        so.FindProperty("triggerSound").objectReferenceValue = audio;
        so.FindProperty("worldPopupObject").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateFinishPortal(Transform parent, Vector3 shrineCenter, Mats m)
    {
        GameObject portal = new GameObject("TryzubHeroShrineFinishPortal");
        portal.transform.SetParent(parent, false);
        portal.transform.position = new Vector3(shrineCenter.x, shrineCenter.y, 119f);
        CreatePrimitiveChild(portal.transform, "TryzubPortalSolarDisc", PrimitiveType.Cylinder,
            new Vector3(0f, 0.08f, 0f), new Vector3(4.2f, 0.08f, 4.2f), m.portal);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject pillar = CreatePrimitiveChild(portal.transform, "OffLaneTryzubPortalPillar_" + side, PrimitiveType.Cylinder,
                new Vector3(side * 4.5f, 2.5f, 0f), new Vector3(0.85f, 5f, 0.85f), m.goldLight);
            offLaneMonuments.Add(pillar.transform);
            CreatePrimitiveChild(pillar.transform, "TryzubFlagCloth", PrimitiveType.Cube,
                new Vector3(side * 0.65f, 1.8f, 0f), new Vector3(1.2f, 0.75f, 0.06f), side < 0 ? m.maple : m.violet);
        }
        GameObject finish = new GameObject("Finish");
        finish.transform.SetParent(portal.transform, false);
        finish.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        BoxCollider col = finish.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(5.2f, 4f, 2.5f);
        Finish finishComp = finish.AddComponent<Finish>();
        SerializedObject so = new SerializedObject(finishComp);
        so.FindProperty("targetSceneName").stringValue = "EndScreen";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateVictoryFanfareTrigger(Transform parent, Vector3 position, AudioSource audio)
    {
        GameObject trigger = new GameObject("VictoryFanfareTrigger");
        trigger.transform.SetParent(parent, false);
        trigger.transform.position = position;
        BoxCollider col = trigger.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(7f, 4f, 2f);
        Level08TriggerEvent evt = trigger.AddComponent<Level08TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = "Final - Tryzub Hero Shrine";
        so.FindProperty("popupMessage").stringValue = "VICTORY FANFARE!";
        so.FindProperty("popupColor").colorValue = new Color(1f, 0.84f, 0.36f, 1f);
        so.FindProperty("popupDuration").floatValue = 2.5f;
        so.FindProperty("triggerSound").objectReferenceValue = audio;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateZoneTrigger(Transform parent, string name, Vector3 position, Vector3 size, string zoneTitle, string popup, Color color)
    {
        GameObject trigger = new GameObject(name);
        trigger.transform.SetParent(parent, false);
        trigger.transform.position = position;
        BoxCollider col = trigger.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = size;
        Level08TriggerEvent evt = trigger.AddComponent<Level08TriggerEvent>();
        SerializedObject so = new SerializedObject(evt);
        so.FindProperty("zoneTitleUpdate").stringValue = zoneTitle;
        so.FindProperty("popupMessage").stringValue = popup;
        so.FindProperty("popupColor").colorValue = color;
        so.FindProperty("popupDuration").floatValue = 2.6f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
