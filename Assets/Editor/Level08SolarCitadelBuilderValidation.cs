using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class Level08SolarCitadelBuilder
{
    private static void ValidateMainRoute()
    {
        for (int i = 1; i < mainRoute.Count; i++)
            ValidateJump(mainRoute[i - 1].name + " -> " + mainRoute[i].name, mainRoute[i - 1], mainRoute[i]);
        Log("OK Main route contains " + mainRoute.Count + " platforms; all transitions checked.");
    }

    private static void ValidateJump(string label, PlatformRecord a, PlatformRecord b)
    {
        float worstGap = 0f;
        float worstRise = float.NegativeInfinity;
        bool failed = false;
        string failure = "";
        for (int i = 0; i < a.centers.Length; i++)
        {
            for (int j = 0; j < b.centers.Length; j++)
            {
                Vector3 ca = a.centers[i];
                Vector3 cb = b.centers[j];
                float dx = Mathf.Max(0f, Mathf.Abs(ca.x - cb.x) - (a.halfW + b.halfW));
                float dz = Mathf.Max(0f, Mathf.Abs(ca.z - cb.z) - (a.halfD + b.halfD));
                float gap = Mathf.Sqrt(dx * dx + dz * dz);
                float rise = cb.y - ca.y;
                worstGap = Mathf.Max(worstGap, gap);
                worstRise = Mathf.Max(worstRise, rise);
                if (cb.z < ca.z - 0.01f)
                {
                    failed = true;
                    failure = "backward route";
                }
                if (gap > MaxGap)
                {
                    failed = true;
                    failure = "edge gap " + gap.ToString("0.00") + "m";
                }
                if (rise > MaxRise)
                {
                    failed = true;
                    failure = "rise " + rise.ToString("0.00") + "m";
                }
                float discriminant = PlayerJumpForce * PlayerJumpForce - 2f * Gravity * rise;
                if (discriminant < 0f)
                {
                    failed = true;
                    failure = "jump height unreachable";
                }
                else
                {
                    float airTime = (PlayerJumpForce + Mathf.Sqrt(discriminant)) / Gravity;
                    float reach = PlayerMoveSpeed * airTime + 0.35f;
                    if (gap > Mathf.Min(MaxGap, reach * 0.88f))
                    {
                        failed = true;
                        failure = "physics reach exceeded";
                    }
                }
            }
        }
        if (failed)
        {
            validationErrors++;
            Log("FAIL " + label + ": " + failure + " (worst gap=" + worstGap.ToString("0.00") + "m, rise=" + worstRise.ToString("0.00") + "m)");
        }
        else Log("OK " + label + ": worst edge gap=" + worstGap.ToString("0.00") + "m, max rise=" + worstRise.ToString("0.00") + "m");
    }

    private static void AuditSightlines(Transform world)
    {
        int blockers = 0;
        string[] forbidden = { "ArchLintel", "Lintel", "OverheadBeam", "DecorativeRing", "GateBeam" };
        foreach (Transform t in world.GetComponentsInChildren<Transform>(true))
        {
            for (int i = 0; i < forbidden.Length; i++)
            {
                if (t.name.IndexOf(forbidden[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    blockers++;
                    Log("FAIL Sightline forbidden structure: " + t.name);
                }
            }
        }
        foreach (Transform monument in offLaneMonuments)
        {
            if (monument == null) continue;
            foreach (PlatformRecord platform in sightlinePlatforms)
            {
                foreach (Vector3 center in platform.centers)
                {
                    Vector3 eye = new Vector3(center.x, center.y + 1f, center.z);
                    Vector3 cam = eye + CameraFollowOffset;
                    Vector2 a = new Vector2(cam.x, cam.z);
                    Vector2 b = new Vector2(eye.x, eye.z);
                    Vector2 ab = b - a;
                    if (ab.sqrMagnitude < 0.001f) continue;
                    float u = Mathf.Clamp01(Vector2.Dot(new Vector2(monument.position.x, monument.position.z) - a, ab) / ab.sqrMagnitude);
                    if (u <= 0.03f || u >= 0.97f) continue;
                    Vector2 closest = a + ab * u;
                    float distance = Vector2.Distance(new Vector2(monument.position.x, monument.position.z), closest);
                    if (distance < 1.6f)
                    {
                        blockers++;
                        Log("FAIL Sightline corridor blocked at " + platform.name + " by " + monument.name + " (distance=" + distance.ToString("0.00") + "m)");
                    }
                }
            }
        }
        if (blockers == 0) Log("OK Camera sightline audit: no forbidden structures or off-lane monument intrusions.");
        else
        {
            validationErrors += blockers;
            Log("FAIL Camera sightline audit: " + blockers + " issue(s).");
        }
    }

    private static void AuditUnifiedAuroraPlane(Transform world)
    {
        int count = 0;
        bool valid = true;
        foreach (Transform t in world.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("AuroraEnergyVoid", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                count++;
                if (Mathf.Abs(t.position.y - PlaneY) > 0.001f || t.GetComponent<Collider>() != null) valid = false;
            }
        }
        if (count == 1 && valid) Log("OK Unified Aurora void: one continuous non-solid plane at Y=-1.80f.");
        else
        {
            validationErrors++;
            Log("FAIL Unified Aurora void audit: count=" + count + ", valid=" + valid);
        }
    }

    private static void AuditDeckOverlays(Transform world)
    {
        int count = 0;
        int bad = 0;
        foreach (Transform t in world.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("DeckOverlay", StringComparison.OrdinalIgnoreCase) < 0) continue;
            count++;
            if (t.localPosition.y < DeckOffset - 0.001f)
            {
                bad++;
                Log("FAIL Deck overlay below +0.03f offset: " + t.name);
            }
        }
        if (bad == 0) Log("OK Deck overlay audit: " + count + " overlays at or above +0.03f.");
        else
        {
            validationErrors += bad;
            Log("FAIL Deck overlay audit: " + bad + " issue(s).");
        }
    }

    private static PlatformRecord FindRecord(string name)
    {
        for (int i = 0; i < mainRoute.Count; i++) if (mainRoute[i].name == name) return mainRoute[i];
        throw new InvalidOperationException("Missing route record " + name);
    }

    private static void UpdateBuildSettings()
    {
        string[] paths =
        {
            "Assets/Scenes/StartScreen.unity", "Assets/Scenes/Level01.unity", "Assets/Scenes/Level02.unity",
            "Assets/Scenes/Level03.unity", "Assets/Scenes/Level04.unity", "Assets/Scenes/Level05.unity",
            "Assets/Scenes/Level06.unity", "Assets/Scenes/Level07.unity", ScenePath, "Assets/Scenes/EndScreen.unity"
        };
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        for (int i = 0; i < paths.Length; i++)
        {
            if (!File.Exists(paths[i]))
            {
                validationErrors++;
                Log("FAIL Missing build scene: " + paths[i]);
                continue;
            }
            scenes.Add(new EditorBuildSettingsScene(paths[i], true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorBuildSettingsScene[] actual = EditorBuildSettings.scenes;
        bool valid = actual.Length == paths.Length;
        for (int i = 0; valid && i < paths.Length; i++) valid = actual[i].enabled && actual[i].path == paths[i];
        if (!valid)
        {
            validationErrors++;
            Log("FAIL BuildSettings chain is not StartScreen -> Level01 ... Level08 -> EndScreen.");
        }
        else Log("OK BuildSettings chain: Level07 (7) -> Level08 (8) -> EndScreen (9).");
        if (validationErrors > 0) throw new InvalidOperationException("Level08 build settings validation failed.");
    }

    private static void UpdateLevel07Portal()
    {
        if (!File.Exists(Level07ScenePath)) throw new FileNotFoundException("Missing " + Level07ScenePath);
        Scene level07 = EditorSceneManager.OpenScene(Level07ScenePath, OpenSceneMode.Single);
        Finish[] finishes = UnityEngine.Object.FindObjectsOfType<Finish>(true);
        if (finishes.Length == 0) throw new InvalidOperationException("Level07 Finish component not found.");
        bool changed = false;
        for (int i = 0; i < finishes.Length; i++)
        {
            SerializedObject so = new SerializedObject(finishes[i]);
            SerializedProperty target = so.FindProperty("targetSceneName");
            if (target != null && target.stringValue != "Level08")
            {
                target.stringValue = "Level08";
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(finishes[i]);
                changed = true;
            }
        }
        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(level07);
            EditorSceneManager.SaveScene(level07, Level07ScenePath);
        }
        Log("OK Level07 Finish portal -> Level08.");
    }

    private static GameObject CreatePrimitiveChild(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        Collider col = obj.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj;
    }

    private static GameObject[] CreateWaypoints(Transform parent, Vector3[] positions)
    {
        GameObject[] result = new GameObject[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            result[i] = new GameObject("WP_" + i);
            result[i].transform.SetParent(parent, false);
            result[i].transform.position = positions[i];
        }
        return result;
    }

    private static void AssignWaypointsAndSpeed(WaypointFollower follower, GameObject[] waypoints, float speed, float waitSeconds)
    {
        SerializedObject so = new SerializedObject(follower);
        SerializedProperty array = so.FindProperty("waypoints");
        array.arraySize = waypoints.Length;
        for (int i = 0; i < waypoints.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
        so.FindProperty("speed").floatValue = speed;
        so.FindProperty("waitAtWaypointSeconds").floatValue = waitSeconds;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray(SerializedProperty property, List<GameObject> objects)
    {
        property.arraySize = objects.Count;
        for (int i = 0; i < objects.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
    }

    private static void SetRendererArray(SerializedProperty property, List<Renderer> renderers)
    {
        property.arraySize = renderers.Count;
        for (int i = 0; i < renderers.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
    }

    private static Transform NewGroup(string name, Transform parent = null)
    {
        GameObject obj = new GameObject(name);
        if (parent != null) obj.transform.SetParent(parent, false);
        return obj.transform;
    }

    private static void EnsureDirectory(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), path));
            AssetDatabase.Refresh();
        }
    }

    private static void EnsureTagExists(string tag)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0) return;
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Log(string message) { validationLog.Add(message); }
}
