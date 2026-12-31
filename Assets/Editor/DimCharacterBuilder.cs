using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DimCharacterBuilder
{
    private const string ModelsDir = "Assets/Models/Dim";
    private const string MaterialsDir = "Assets/Materials/Dim";
    private const string AnimationsDir = "Assets/Animations";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string DimPrefabPath = "Assets/Prefabs/DimPlayer.prefab";
    private const string OldPlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string AnimatorControllerPath = "Assets/Animations/Dim.controller";
    private const string SlipperyMaterialPath = "Assets/Physics Material/Slippery.physicMaterial";

    // Palette inspired by PlayTime.png color harmony & ticket requirements:
    // Bright blue tunic/shirt & trousers, signature white hero hood/hat,
    // light brown boots and adventurer backpack.
    private static readonly Color TunicBrightBlue = new Color(0.11f, 0.66f, 0.90f, 1f);
    private static readonly Color TrousersBlue = new Color(0.08f, 0.30f, 0.56f, 1f);
    private static readonly Color DrawstringWhite = new Color(0.92f, 0.96f, 0.99f, 1f);
    private static readonly Color HoodWhite = new Color(0.95f, 0.97f, 0.99f, 1f);
    private static readonly Color SkinColor = new Color(0.99f, 0.85f, 0.74f, 1f);
    private static readonly Color BootBrown = new Color(0.55f, 0.36f, 0.21f, 1f);
    private static readonly Color BootSoleDark = new Color(0.32f, 0.20f, 0.12f, 1f);
    private static readonly Color BackpackLightBrown = new Color(0.67f, 0.45f, 0.25f, 1f);
    private static readonly Color BackpackFlapBrown = new Color(0.49f, 0.31f, 0.16f, 1f);
    private static readonly Color EyeDark = new Color(0.07f, 0.10f, 0.17f, 1f);
    private static readonly Color EyeHighlight = new Color(0.98f, 0.99f, 1.00f, 1f);
    private static readonly Color CheekPink = new Color(0.98f, 0.64f, 0.66f, 1f);
    private static readonly Color StrapAccentGold = new Color(0.94f, 0.74f, 0.24f, 1f);

    [MenuItem("Play Time 3D/Rebuild Dim Character & Wire Scenes")]
    public static void BuildAll()
    {
        try
        {
            EnsureDirectories();
            UpdateProjectSettingsIdentity();
            EnsureTagExists("Traps");

            DimMaterials mats = CreateOrUpdateMaterials();
            DimMeshes meshes = CreateOrUpdateMeshes();
            AnimatorController controller = CreateOrUpdateAnimatorController();

            GameObject dimPrefab = BuildDimPrefab(mats, meshes, controller);
            WireScene(dimPrefab, "Assets/Scenes/Level01.unity");
            WireScene(dimPrefab, "Assets/Scenes/Level02.unity");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VerifyProjectSetup();

            Debug.Log("[DimCharacterBuilder] Completed Dim character build, prefab, and scene wiring successfully!");
        }
        catch (Exception ex)
        {
            Debug.LogError("[DimCharacterBuilder] FAILED: " + ex);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            throw;
        }
    }

    [MenuItem("Play Time 3D/Verify Dim Setup")]
    public static void VerifyProjectSetup()
    {
        bool ok = true;

        if (PlayerSettings.productName != "Play Time 3D")
        {
            Debug.LogError($"[Verify] Unexpected productName: '{PlayerSettings.productName}'");
            ok = false;
        }
        if (PlayerSettings.companyName != "Dmytro Turskyi")
        {
            Debug.LogError($"[Verify] Unexpected companyName: '{PlayerSettings.companyName}'");
            ok = false;
        }
        string standaloneId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Standalone);
        if (standaloneId != "com.turskyi.playtime3d")
        {
            Debug.LogError($"[Verify] Unexpected Standalone applicationIdentifier: '{standaloneId}'");
            ok = false;
        }

        GameObject dimPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DimPrefabPath);
        if (dimPrefab == null)
        {
            Debug.LogError($"[Verify] Missing prefab at {DimPrefabPath}");
            ok = false;
        }
        else
        {
            CheckComponent<Rigidbody>(dimPrefab, "Rigidbody", ref ok);
            CheckComponent<CapsuleCollider>(dimPrefab, "CapsuleCollider", ref ok);
            CheckComponent<PlayerMovement>(dimPrefab, "PlayerMovement", ref ok);
            CheckComponent<PlayerLife>(dimPrefab, "PlayerLife", ref ok);
            CheckComponent<ItemCollector>(dimPrefab, "ItemCollector", ref ok);
            CheckComponent<DimCharacterAnimator>(dimPrefab, "DimCharacterAnimator", ref ok);
            CheckComponentInChildren<Camera>(dimPrefab, "Main Camera", ref ok);
            CheckComponentInChildren<AudioListener>(dimPrefab, "AudioListener", ref ok);
            CheckComponentInChildren<Animator>(dimPrefab, "Animator", ref ok);

            var rb = dimPrefab.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.useGravity)
                {
                    Debug.LogError("[Verify] Rigidbody useGravity must be true");
                    ok = false;
                }
                if ((rb.constraints & RigidbodyConstraints.FreezeRotationX) == 0 ||
                    (rb.constraints & RigidbodyConstraints.FreezeRotationZ) == 0)
                {
                    Debug.LogError("[Verify] Rigidbody must freeze X and Z rotations");
                    ok = false;
                }
            }

            // Ensure no missing mesh or material references on Dim
            var filters = dimPrefab.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in filters)
            {
                if (mf.sharedMesh == null)
                {
                    Debug.LogError($"[Verify] Missing mesh on {mf.gameObject.name}");
                    ok = false;
                }
            }
            var renderers = dimPrefab.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var mr in renderers)
            {
                if (mr.sharedMaterial == null)
                {
                    Debug.LogError($"[Verify] Missing material on {mr.gameObject.name}");
                    ok = false;
                }
            }

            // Check serialized references on scripts
            CheckObjectProp(dimPrefab.GetComponent<PlayerMovement>(), "groundCheck", ref ok);
            CheckObjectProp(dimPrefab.GetComponent<PlayerMovement>(), "jumpSound", ref ok);
            CheckObjectProp(dimPrefab.GetComponent<PlayerMovement>(), "characterAnimator", ref ok);
            CheckObjectProp(dimPrefab.GetComponent<PlayerLife>(), "deathSound", ref ok);
            CheckObjectProp(dimPrefab.GetComponent<PlayerLife>(), "characterAnimator", ref ok);
            CheckObjectProp(dimPrefab.GetComponent<ItemCollector>(), "collectionSound", ref ok);
        }

        // Verify scenes
        foreach (string scenePath in new[] { "Assets/Scenes/Level01.unity", "Assets/Scenes/Level02.unity" })
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject player = GameObject.Find("DimPlayer");
            if (player == null)
            {
                Debug.LogError($"[Verify] {scenePath} is missing DimPlayer!");
                ok = false;
                continue;
            }

            var ic = player.GetComponent<ItemCollector>();
            if (ic != null)
            {
                var so = new SerializedObject(ic);
                if (so.FindProperty("coinsText").objectReferenceValue == null)
                {
                    Debug.LogError($"[Verify] {scenePath} DimPlayer ItemCollector.coinsText is NULL!");
                    ok = false;
                }
            }
            var pm = player.GetComponent<PlayerMovement>();
            if (pm != null)
            {
                var so = new SerializedObject(pm);
                int layerMask = so.FindProperty("ground").intValue;
                if (layerMask == 0)
                {
                    Debug.LogError($"[Verify] {scenePath} DimPlayer PlayerMovement.ground LayerMask is 0!");
                    ok = false;
                }
            }
            Debug.Log($"[Verify] {scenePath}: DimPlayer OK at {player.transform.position}, tag={player.tag}");
        }

        if (!ok)
        {
            throw new Exception("Dim character verification reported one or more errors.");
        }
        Debug.Log("[Verify] ALL checks passed with zero errors!");
    }

    private static void CheckComponent<T>(GameObject go, string label, ref bool ok) where T : Component
    {
        if (go.GetComponent<T>() == null)
        {
            Debug.LogError($"[Verify] Missing {label} on {go.name}");
            ok = false;
        }
    }

    private static void CheckComponentInChildren<T>(GameObject go, string label, ref bool ok) where T : Component
    {
        if (go.GetComponentInChildren<T>(true) == null)
        {
            Debug.LogError($"[Verify] Missing child {label} on {go.name}");
            ok = false;
        }
    }

    private static void CheckObjectProp(Component comp, string propName, ref bool ok)
    {
        if (comp == null) return;
        var so = new SerializedObject(comp);
        var prop = so.FindProperty(propName);
        if (prop == null || prop.objectReferenceValue == null)
        {
            Debug.LogError($"[Verify] Null serialized property '{propName}' on {comp.GetType().Name}");
            ok = false;
        }
    }

    private static void EnsureDirectories()
    {
        EnsureFolder("Assets", "Models");
        EnsureFolder("Assets/Models", "Dim");
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "Dim");
        EnsureFolder("Assets", "Animations");
        EnsureFolder("Assets", "Prefabs");
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string full = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void UpdateProjectSettingsIdentity()
    {
        PlayerSettings.companyName = "Dmytro Turskyi";
        PlayerSettings.productName = "Play Time 3D";
        PlayerSettings.macOS.buildNumber = "1";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.turskyi.playtime3d");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.turskyi.playtime3d");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.turskyi.playtime3d");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.tvOS, "com.turskyi.playtime3d");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.WebGL, "com.turskyi.playtime3d");
    }

    private static void EnsureTagExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]
        );
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
            {
                return;
            }
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private struct DimMaterials
    {
        public Material Tunic;
        public Material Trousers;
        public Material Hood;
        public Material Skin;
        public Material Boot;
        public Material BootSole;
        public Material Backpack;
        public Material BackpackFlap;
        public Material Drawstring;
        public Material Eye;
        public Material EyeHighlight;
        public Material Cheek;
        public Material Buckle;
    }

    private static DimMaterials CreateOrUpdateMaterials()
    {
        Shader toonShader = Shader.Find("PlayTime3D/DimToon");
        Shader softShader = Shader.Find("PlayTime3D/DimToonSoft");
        if (toonShader == null)
        {
            Debug.LogWarning("[DimCharacterBuilder] DimToon shader not found, falling back to Standard.");
            toonShader = Shader.Find("Standard");
        }
        if (softShader == null)
        {
            softShader = Shader.Find("Unlit/Color");
        }

        Color darkOutline = new Color(0.08f, 0.14f, 0.25f, 1f);
        Color warmOutline = new Color(0.18f, 0.11f, 0.08f, 1f);

        return new DimMaterials
        {
            Tunic = SaveToonMat("Dim_Tunic", toonShader, TunicBrightBlue, new Color(0.58f, 0.72f, 0.94f, 1f), darkOutline, 0.011f, 0.14f),
            Trousers = SaveToonMat("Dim_Trousers", toonShader, TrousersBlue, new Color(0.62f, 0.68f, 0.88f, 1f), darkOutline, 0.011f, 0.09f),
            Hood = SaveToonMat("Dim_Hood", toonShader, HoodWhite, new Color(0.74f, 0.82f, 0.94f, 1f), darkOutline, 0.012f, 0.08f),
            Skin = SaveToonMat("Dim_Skin", toonShader, SkinColor, new Color(0.86f, 0.74f, 0.72f, 1f), warmOutline, 0.006f, 0.04f),
            Boot = SaveToonMat("Dim_Boot", toonShader, BootBrown, new Color(0.72f, 0.60f, 0.56f, 1f), warmOutline, 0.009f, 0.12f),
            BootSole = SaveToonMat("Dim_BootSole", toonShader, BootSoleDark, new Color(0.65f, 0.58f, 0.58f, 1f), warmOutline, 0.006f, 0.04f),
            Backpack = SaveToonMat("Dim_Backpack", toonShader, BackpackLightBrown, new Color(0.74f, 0.60f, 0.52f, 1f), warmOutline, 0.011f, 0.08f),
            BackpackFlap = SaveToonMat("Dim_BackpackFlap", toonShader, BackpackFlapBrown, new Color(0.70f, 0.58f, 0.54f, 1f), warmOutline, 0.009f, 0.10f),
            Drawstring = SaveSoftMat("Dim_Drawstring", softShader, DrawstringWhite, new Color(0.78f, 0.86f, 0.95f, 1f), 0.12f),
            Eye = SaveSoftMat("Dim_Eye", softShader, EyeDark, EyeDark, 0.0f),
            EyeHighlight = SaveSoftMat("Dim_EyeHighlight", softShader, EyeHighlight, EyeHighlight, 0.45f),
            Cheek = SaveSoftMat("Dim_Cheek", softShader, CheekPink, new Color(0.92f, 0.56f, 0.60f, 1f), 0.18f),
            Buckle = SaveSoftMat("Dim_Buckle", softShader, StrapAccentGold, new Color(0.78f, 0.60f, 0.25f, 1f), 0.18f)
        };
    }

    private static Material SaveToonMat(
        string name,
        Shader shader,
        Color baseColor,
        Color shadowTint,
        Color outlineColor,
        float outlineWidth,
        float specStrength)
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

        mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowTint);
        if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.92f, 0.97f, 1f, 0.7f));
        if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 2.8f);
        if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.35f);
        if (mat.HasProperty("_RampThreshold")) mat.SetFloat("_RampThreshold", 0.05f);
        if (mat.HasProperty("_RampSmoothness")) mat.SetFloat("_RampSmoothness", 0.055f);
        if (mat.HasProperty("_SpecularStrength")) mat.SetFloat("_SpecularStrength", specStrength);
        if (mat.HasProperty("_SpecularSize")) mat.SetFloat("_SpecularSize", 0.08f);
        if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", outlineColor);
        if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material SaveSoftMat(string name, Shader shader, Color baseColor, Color shadowTint, float emissiveBoost)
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

        mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowTint);
        if (mat.HasProperty("_EmissiveBoost")) mat.SetFloat("_EmissiveBoost", emissiveBoost);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private struct DimMeshes
    {
        public Mesh Torso;
        public Mesh TunicHem;
        public Mesh HoodDome;
        public Mesh HoodEar;
        public Mesh FaceSphere;
        public Mesh Smile;
        public Mesh Arm;
        public Mesh Hand;
        public Mesh Leg;
        public Mesh Boot;
        public Mesh BootSole;
        public Mesh BackpackBody;
        public Mesh BackpackFlap;
        public Mesh BackpackPocket;
        public Mesh Strap;
        public Mesh Buckle;
        public Mesh Eye;
        public Mesh Drawstring;
    }

    private static DimMeshes CreateOrUpdateMeshes()
    {
        return new DimMeshes
        {
            Torso = SaveMesh("Dim_Torso", CreateRoundedBoxMesh(0.42f, 0.34f, 0.28f, 0.065f, 3)),
            TunicHem = SaveMesh("Dim_TunicHem", CreateTaperedCylinderMesh(0.245f, 0.225f, 0.095f, 14)),
            HoodDome = SaveMesh("Dim_HoodDome", CreateHoodDomeMesh(0.24f, 16, 10)),
            HoodEar = SaveMesh("Dim_HoodEar", CreateHoodEarMesh(0.068f, 0.145f, 10)),
            FaceSphere = SaveMesh("Dim_FaceSphere", CreateUVSphereMesh(0.185f, 14, 10)),
            Smile = SaveMesh("Dim_Smile", CreateSmileArcMesh(0.048f, 0.0085f, 10)),
            Arm = SaveMesh("Dim_Arm", CreateCapsuleMesh(0.058f, 0.23f, 10, 6)),
            Hand = SaveMesh("Dim_Hand", CreateUVSphereMesh(0.058f, 10, 8)),
            Leg = SaveMesh("Dim_Leg", CreateCapsuleMesh(0.072f, 0.21f, 10, 6)),
            Boot = SaveMesh("Dim_Boot", CreateBootMesh()),
            BootSole = SaveMesh("Dim_BootSole", CreateRoundedBoxMesh(0.130f, 0.030f, 0.202f, 0.01f, 2)),
            BackpackBody = SaveMesh("Dim_BackpackBody", CreateRoundedBoxMesh(0.32f, 0.31f, 0.16f, 0.045f, 3)),
            BackpackFlap = SaveMesh("Dim_BackpackFlap", CreateRoundedBoxMesh(0.335f, 0.12f, 0.175f, 0.04f, 2)),
            BackpackPocket = SaveMesh("Dim_BackpackPocket", CreateRoundedBoxMesh(0.21f, 0.13f, 0.055f, 0.02f, 2)),
            Strap = SaveMesh("Dim_Strap", CreateRoundedBoxMesh(0.044f, 0.24f, 0.030f, 0.012f, 2)),
            Buckle = SaveMesh("Dim_Buckle", CreateRoundedBoxMesh(0.058f, 0.048f, 0.026f, 0.008f, 1)),
            Eye = SaveMesh("Dim_Eye", CreateUVSphereMesh(0.030f, 10, 8)),
            Drawstring = SaveMesh("Dim_Drawstring", CreateCapsuleMesh(0.012f, 0.085f, 6, 4))
        };
    }

    private static Mesh SaveMesh(string name, Mesh mesh)
    {
        mesh.name = name;
        string path = $"{ModelsDir}/{name}.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            existing.Clear();
            existing.vertices = mesh.vertices;
            existing.normals = mesh.normals;
            existing.uv = mesh.uv;
            existing.triangles = mesh.triangles;
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static AnimatorController CreateOrUpdateAnimatorController()
    {
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(AnimatorControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle", new Vector3(240, 0, 0));
        AnimatorState runningState = sm.AddState("Running", new Vector3(500, 0, 0));
        AnimatorState jumpingState = sm.AddState("Jumping", new Vector3(240, 120, 0));
        AnimatorState fallingState = sm.AddState("Falling", new Vector3(500, 120, 0));
        AnimatorState deathState = sm.AddState("Death", new Vector3(370, 230, 0));
        sm.defaultState = idleState;

        AddTransition(idleState, runningState, AnimatorConditionMode.Greater, 0.15f, "Speed");
        AddTransition(runningState, idleState, AnimatorConditionMode.Less, 0.15f, "Speed");

        var idleJump = idleState.AddTransition(jumpingState);
        idleJump.hasExitTime = false;
        idleJump.duration = 0.08f;
        idleJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        idleJump.AddCondition(AnimatorConditionMode.Greater, 0.05f, "VerticalVelocity");

        var runJump = runningState.AddTransition(jumpingState);
        runJump.hasExitTime = false;
        runJump.duration = 0.08f;
        runJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        runJump.AddCondition(AnimatorConditionMode.Greater, 0.05f, "VerticalVelocity");

        var idleFall = idleState.AddTransition(fallingState);
        idleFall.hasExitTime = false;
        idleFall.duration = 0.08f;
        idleFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        idleFall.AddCondition(AnimatorConditionMode.Less, 0.05f, "VerticalVelocity");

        var runFall = runningState.AddTransition(fallingState);
        runFall.hasExitTime = false;
        runFall.duration = 0.08f;
        runFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        runFall.AddCondition(AnimatorConditionMode.Less, 0.05f, "VerticalVelocity");

        var jumpToFall = jumpingState.AddTransition(fallingState);
        jumpToFall.hasExitTime = false;
        jumpToFall.duration = 0.10f;
        jumpToFall.AddCondition(AnimatorConditionMode.Less, 0.05f, "VerticalVelocity");

        var fallToIdle = fallingState.AddTransition(idleState);
        fallToIdle.hasExitTime = false;
        fallToIdle.duration = 0.08f;
        fallToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        fallToIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");

        var fallToRun = fallingState.AddTransition(runningState);
        fallToRun.hasExitTime = false;
        fallToRun.duration = 0.08f;
        fallToRun.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        fallToRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

        var anyToDeath = sm.AddAnyStateTransition(deathState);
        anyToDeath.hasExitTime = false;
        anyToDeath.duration = 0.05f;
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0, "Die");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddTransition(
        AnimatorState from,
        AnimatorState to,
        AnimatorConditionMode mode,
        float threshold,
        string param)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.1f;
        t.AddCondition(mode, threshold, param);
    }

    private static GameObject BuildDimPrefab(DimMaterials mats, DimMeshes meshes, AnimatorController controller)
    {
        // Load original Player.prefab only to reuse exact AudioClips/volumes/pitches & camera framing
        GameObject oldPlayer = AssetDatabase.LoadAssetAtPath<GameObject>(OldPlayerPrefabPath);
        AudioSource[] oldAudios = oldPlayer != null ? oldPlayer.GetComponents<AudioSource>() : Array.Empty<AudioSource>();
        PhysicMaterial slippery = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(SlipperyMaterialPath);

        GameObject root = new GameObject("DimPlayer");
        root.tag = "Player";
        root.layer = 0;
        root.transform.localScale = Vector3.one;

        // Rigidbody matching baseline physics constraints
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.drag = 0f;
        rb.angularDrag = 0.05f;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        // CapsuleCollider tuned to Dim's dimensions (height 1.0, feet at y = -0.5)
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.27f;
        col.height = 1.0f;
        col.center = Vector3.zero;
        col.direction = 1;
        col.material = slippery;

        // Main Camera child preserving exact world framing of original Player.prefab
        // (old Player had scale 0.5 and camera localPos (-0.79, 13.14, -15.01))
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.SetParent(root.transform, false);
        camObj.transform.localPosition = new Vector3(-0.395f, 6.57f, -7.505f);
        camObj.transform.localRotation = new Quaternion(0.25770998f, 0.006421213f, 0.003868228f, 0.96619326f);
        camObj.transform.localScale = Vector3.one;
        Camera cam = camObj.AddComponent<Camera>();
        cam.fieldOfView = 59.94564f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1000f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.19215687f, 0.3019608f, 0.4745098f, 0f);
        camObj.AddComponent<AudioListener>();

        // Ground Check sphere transform right at Dim's feet
        GameObject groundCheckObj = new GameObject("Ground Check");
        groundCheckObj.transform.SetParent(root.transform, false);
        groundCheckObj.transform.localPosition = new Vector3(0f, -0.5f, 0f);

        // Visual Root (rotates smoothly to face movement direction without spinning Main Camera)
        GameObject visualRoot = new GameObject("VisualRoot");
        visualRoot.transform.SetParent(root.transform, false);
        visualRoot.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        Animator animator = visualRoot.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        // Body Pivot (for breathing, running bob, forward lean, squash & stretch, death spin)
        GameObject bodyPivot = new GameObject("BodyPivot");
        bodyPivot.transform.SetParent(visualRoot.transform, false);
        bodyPivot.transform.localPosition = new Vector3(0f, 0.465f, 0f);

        // Torso & bright blue tunic
        CreateMeshPart("Torso", bodyPivot.transform, meshes.Torso, mats.Tunic, new Vector3(0f, 0.0f, 0f), Quaternion.identity, Vector3.one);
        CreateMeshPart("TunicHem", bodyPivot.transform, meshes.TunicHem, mats.Tunic, new Vector3(0f, -0.145f, 0f), Quaternion.identity, Vector3.one);

        // Shorts / trousers waist band
        CreateMeshPart("ShortsBand", bodyPivot.transform, meshes.TunicHem, mats.Trousers, new Vector3(0f, -0.21f, 0f), Quaternion.identity, new Vector3(0.90f, 0.85f, 0.86f));
        // Cute white hoodie/shorts drawstrings peeking cleanly beneath the tunic hem
        CreateMeshPart("DrawstringLeft", bodyPivot.transform, meshes.Drawstring, mats.Drawstring, new Vector3(-0.026f, -0.215f, 0.205f), Quaternion.Euler(-12f, 0f, 10f), Vector3.one);
        CreateMeshPart("DrawstringRight", bodyPivot.transform, meshes.Drawstring, mats.Drawstring, new Vector3(0.026f, -0.215f, 0.205f), Quaternion.Euler(-12f, 0f, -10f), Vector3.one);

        // Adventurer Backpack (light brown with darker flap, pocket, straps, and gold buckle)
        GameObject backpack = new GameObject("Backpack");
        backpack.transform.SetParent(bodyPivot.transform, false);
        backpack.transform.localPosition = new Vector3(0f, 0.02f, -0.195f);
        CreateMeshPart("BackpackBody", backpack.transform, meshes.BackpackBody, mats.Backpack, Vector3.zero, Quaternion.identity, Vector3.one);
        CreateMeshPart("BackpackFlap", backpack.transform, meshes.BackpackFlap, mats.BackpackFlap, new Vector3(0f, 0.105f, -0.005f), Quaternion.Euler(8f, 0f, 0f), Vector3.one);
        CreateMeshPart("BackpackPocket", backpack.transform, meshes.BackpackPocket, mats.BackpackFlap, new Vector3(0f, -0.06f, -0.082f), Quaternion.identity, Vector3.one);
        CreateMeshPart("BackpackBuckle", backpack.transform, meshes.Buckle, mats.Buckle, new Vector3(0f, 0.045f, -0.092f), Quaternion.identity, Vector3.one);

        // Backpack shoulder straps draped cleanly onto front of tunic
        CreateMeshPart("StrapLeft", bodyPivot.transform, meshes.Strap, mats.BackpackFlap, new Vector3(-0.108f, 0.015f, 0.132f), Quaternion.Euler(4f, 0f, 2f), Vector3.one);
        CreateMeshPart("StrapRight", bodyPivot.transform, meshes.Strap, mats.BackpackFlap, new Vector3(0.108f, 0.015f, 0.132f), Quaternion.Euler(4f, 0f, -2f), Vector3.one);

        // Head Pivot (white hero hood with rounded ears + warm stylized face)
        GameObject headPivot = new GameObject("HeadPivot");
        headPivot.transform.SetParent(bodyPivot.transform, false);
        headPivot.transform.localPosition = new Vector3(0f, 0.19f, 0.01f);

        CreateMeshPart("WhiteHood", headPivot.transform, meshes.HoodDome, mats.Hood, new Vector3(0f, 0.21f, -0.005f), Quaternion.identity, new Vector3(1.06f, 1.02f, 1.05f));
        CreateMeshPart("HoodEarLeft", headPivot.transform, meshes.HoodEar, mats.Hood, new Vector3(-0.14f, 0.42f, -0.02f), Quaternion.Euler(-4f, 0f, 13f), Vector3.one);
        CreateMeshPart("HoodEarRight", headPivot.transform, meshes.HoodEar, mats.Hood, new Vector3(0.14f, 0.42f, -0.02f), Quaternion.Euler(-4f, 0f, -13f), Vector3.one);

        // Expressive Face inset inside the white hood opening
        CreateMeshPart("Face", headPivot.transform, meshes.FaceSphere, mats.Skin, new Vector3(0f, 0.205f, 0.110f), Quaternion.identity, new Vector3(0.95f, 0.82f, 0.72f));

        // Glossy cartoon eyes with crisp highlights
        CreateMeshPart("EyeLeft", headPivot.transform, meshes.Eye, mats.Eye, new Vector3(-0.068f, 0.222f, 0.232f), Quaternion.identity, new Vector3(1.0f, 1.15f, 0.55f));
        CreateMeshPart("EyeRight", headPivot.transform, meshes.Eye, mats.Eye, new Vector3(0.068f, 0.222f, 0.232f), Quaternion.identity, new Vector3(1.0f, 1.15f, 0.55f));
        CreateMeshPart("EyeGlintLeft", headPivot.transform, meshes.Eye, mats.EyeHighlight, new Vector3(-0.058f, 0.236f, 0.247f), Quaternion.identity, new Vector3(0.36f, 0.42f, 0.28f));
        CreateMeshPart("EyeGlintRight", headPivot.transform, meshes.Eye, mats.EyeHighlight, new Vector3(0.078f, 0.236f, 0.247f), Quaternion.identity, new Vector3(0.36f, 0.42f, 0.28f));

        // Rosy cheeks and friendly smile
        CreateMeshPart("CheekLeft", headPivot.transform, meshes.Eye, mats.Cheek, new Vector3(-0.098f, 0.172f, 0.216f), Quaternion.identity, new Vector3(0.95f, 0.52f, 0.35f));
        CreateMeshPart("CheekRight", headPivot.transform, meshes.Eye, mats.Cheek, new Vector3(0.098f, 0.172f, 0.216f), Quaternion.identity, new Vector3(0.95f, 0.52f, 0.35f));
        CreateMeshPart("Smile", headPivot.transform, meshes.Smile, mats.Eye, new Vector3(0f, 0.178f, 0.241f), Quaternion.Euler(0f, 0f, 180f), Vector3.one);

        // Arms (pivots at shoulders)
        GameObject leftArmPivot = new GameObject("LeftArmPivot");
        leftArmPivot.transform.SetParent(bodyPivot.transform, false);
        leftArmPivot.transform.localPosition = new Vector3(-0.235f, 0.11f, 0.0f);
        CreateMeshPart("LeftArm", leftArmPivot.transform, meshes.Arm, mats.Tunic, new Vector3(0f, -0.09f, 0f), Quaternion.Euler(0f, 0f, -12f), Vector3.one);
        CreateMeshPart("LeftHand", leftArmPivot.transform, meshes.Hand, mats.Skin, new Vector3(-0.025f, -0.195f, 0.005f), Quaternion.identity, Vector3.one);

        GameObject rightArmPivot = new GameObject("RightArmPivot");
        rightArmPivot.transform.SetParent(bodyPivot.transform, false);
        rightArmPivot.transform.localPosition = new Vector3(0.235f, 0.11f, 0.0f);
        CreateMeshPart("RightArm", rightArmPivot.transform, meshes.Arm, mats.Tunic, new Vector3(0f, -0.09f, 0f), Quaternion.Euler(0f, 0f, 12f), Vector3.one);
        CreateMeshPart("RightHand", rightArmPivot.transform, meshes.Hand, mats.Skin, new Vector3(0.025f, -0.195f, 0.005f), Quaternion.identity, Vector3.one);

        // Legs + light brown boots (pivots at hips)
        GameObject leftLegPivot = new GameObject("LeftLegPivot");
        leftLegPivot.transform.SetParent(bodyPivot.transform, false);
        leftLegPivot.transform.localPosition = new Vector3(-0.105f, -0.21f, 0.0f);
        CreateMeshPart("LeftLeg", leftLegPivot.transform, meshes.Leg, mats.Trousers, new Vector3(0f, -0.09f, 0f), Quaternion.identity, Vector3.one);
        CreateMeshPart("LeftBoot", leftLegPivot.transform, meshes.Boot, mats.Boot, new Vector3(0f, -0.195f, 0.028f), Quaternion.identity, Vector3.one);
        CreateMeshPart("LeftBootSole", leftLegPivot.transform, meshes.BootSole, mats.BootSole, new Vector3(0f, -0.235f, 0.028f), Quaternion.identity, Vector3.one);

        GameObject rightLegPivot = new GameObject("RightLegPivot");
        rightLegPivot.transform.SetParent(bodyPivot.transform, false);
        rightLegPivot.transform.localPosition = new Vector3(0.105f, -0.21f, 0.0f);
        CreateMeshPart("RightLeg", rightLegPivot.transform, meshes.Leg, mats.Trousers, new Vector3(0f, -0.09f, 0f), Quaternion.identity, Vector3.one);
        CreateMeshPart("RightBoot", rightLegPivot.transform, meshes.Boot, mats.Boot, new Vector3(0f, -0.195f, 0.028f), Quaternion.identity, Vector3.one);
        CreateMeshPart("RightBootSole", rightLegPivot.transform, meshes.BootSole, mats.BootSole, new Vector3(0f, -0.235f, 0.028f), Quaternion.identity, Vector3.one);

        // AudioSources (jump, collect, death) copied verbatim from original Player.prefab
        AudioSource jumpAudio = CloneAudioSource(root, oldAudios.Length > 0 ? oldAudios[0] : null);
        AudioSource collectAudio = CloneAudioSource(root, oldAudios.Length > 1 ? oldAudios[1] : null);
        AudioSource deathAudio = CloneAudioSource(root, oldAudios.Length > 2 ? oldAudios[2] : null);

        // DimCharacterAnimator wired to articulated rig
        DimCharacterAnimator dimAnim = root.AddComponent<DimCharacterAnimator>();
        dimAnim.ConfigureRig(
            visualRoot.transform,
            bodyPivot.transform,
            headPivot.transform,
            leftArmPivot.transform,
            rightArmPivot.transform,
            leftLegPivot.transform,
            rightLegPivot.transform,
            animator
        );

        // Gameplay scripts wired
        PlayerMovement movement = root.AddComponent<PlayerMovement>();
        SerializedObject pmSo = new SerializedObject(movement);
        pmSo.FindProperty("movementSpeed").floatValue = 5f;
        pmSo.FindProperty("jumpForce").floatValue = 5f;
        pmSo.FindProperty("groundCheck").objectReferenceValue = groundCheckObj.transform;
        pmSo.FindProperty("ground").intValue = 1 << LayerMask.NameToLayer("Ground");
        pmSo.FindProperty("groundCheckRadius").floatValue = 0.14f;
        pmSo.FindProperty("jumpSound").objectReferenceValue = jumpAudio;
        pmSo.FindProperty("characterAnimator").objectReferenceValue = dimAnim;
        pmSo.ApplyModifiedPropertiesWithoutUndo();

        PlayerLife life = root.AddComponent<PlayerLife>();
        SerializedObject lifeSo = new SerializedObject(life);
        lifeSo.FindProperty("deathSound").objectReferenceValue = deathAudio;
        lifeSo.FindProperty("fallDeathY").floatValue = -1f;
        lifeSo.FindProperty("characterAnimator").objectReferenceValue = dimAnim;
        lifeSo.ApplyModifiedPropertiesWithoutUndo();

        ItemCollector collector = root.AddComponent<ItemCollector>();
        SerializedObject colSo = new SerializedObject(collector);
        colSo.FindProperty("collectionSound").objectReferenceValue = collectAudio;
        colSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, DimPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log($"[DimCharacterBuilder] Saved Dim prefab to {DimPrefabPath}");
        return savedPrefab;
    }

    private static AudioSource CloneAudioSource(GameObject target, AudioSource template)
    {
        AudioSource src = target.AddComponent<AudioSource>();
        src.playOnAwake = false;
        if (template != null)
        {
            src.clip = template.clip;
            src.volume = template.volume;
            src.pitch = template.pitch;
            src.loop = template.loop;
            src.spatialBlend = template.spatialBlend;
        }
        return src;
    }

    private static GameObject CreateMeshPart(
        string name,
        Transform parent,
        Mesh mesh,
        Material mat,
        Vector3 localPos,
        Quaternion localRot,
        Vector3 localScale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
        return go;
    }

    private static void WireScene(GameObject dimPrefab, string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("DimPlayer");
        if (existing == null)
        {
            existing = GameObject.Find("Player");
        }

        if (existing == null)
        {
            Debug.LogError($"[DimCharacterBuilder] No Player or DimPlayer found in {scenePath}");
            return;
        }

        Vector3 savedPos = existing.transform.position;
        Quaternion savedRot = existing.transform.rotation;
        Transform savedParent = existing.transform.parent;
        int savedSiblingIndex = existing.transform.GetSiblingIndex();

        Text savedCoinsText = null;
        ItemCollector oldCollector = existing.GetComponent<ItemCollector>();
        if (oldCollector != null)
        {
            SerializedObject oldSo = new SerializedObject(oldCollector);
            savedCoinsText = oldSo.FindProperty("coinsText").objectReferenceValue as Text;
        }

        UnityEngine.Object.DestroyImmediate(existing);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(dimPrefab, scene);
        instance.name = "DimPlayer";
        instance.transform.SetParent(savedParent, false);
        instance.transform.position = savedPos;
        instance.transform.rotation = savedRot;
        instance.transform.localScale = Vector3.one;
        instance.transform.SetSiblingIndex(savedSiblingIndex);

        if (savedCoinsText != null)
        {
            ItemCollector newCollector = instance.GetComponent<ItemCollector>();
            SerializedObject newSo = new SerializedObject(newCollector);
            newSo.FindProperty("coinsText").objectReferenceValue = savedCoinsText;
            newSo.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(newCollector);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[DimCharacterBuilder] Wired DimPlayer into {scenePath} at {savedPos} (coinsText={(savedCoinsText != null ? savedCoinsText.name : "null")})");
    }

    #region Procedural Low-Poly Mesh Generators

    private static Mesh CreateRoundedBoxMesh(float width, float height, float depth, float radius, int smoothness)
    {
        // Build a smoothly bevelled low-poly cube by projecting subdivided unit cube vertices
        int seg = Mathf.Max(2, smoothness * 2);
        Vector3 half = new Vector3(width * 0.5f, height * 0.5f, depth * 0.5f);
        float r = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.95f);
        Vector3 inner = half - Vector3.one * r;

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        Vector3[] axes =
        {
            Vector3.right, Vector3.left,
            Vector3.up, Vector3.down,
            Vector3.forward, Vector3.back
        };

        foreach (Vector3 faceNormal in axes)
        {
            Vector3 up = Mathf.Abs(faceNormal.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, faceNormal).normalized;
            up = Vector3.Cross(faceNormal, right).normalized;

            int baseIndex = verts.Count;
            for (int y = 0; y <= seg; y++)
            {
                for (int x = 0; x <= seg; x++)
                {
                    float u = (float)x / seg;
                    float v = (float)y / seg;
                    Vector3 p = faceNormal + right * (u * 2f - 1f) + up * (v * 2f - 1f);
                    // Scale to outer box before rounding
                    Vector3 scaled = new Vector3(p.x * half.x, p.y * half.y, p.z * half.z);
                    Vector3 clamped = new Vector3(
                        Mathf.Clamp(scaled.x, -inner.x, inner.x),
                        Mathf.Clamp(scaled.y, -inner.y, inner.y),
                        Mathf.Clamp(scaled.z, -inner.z, inner.z)
                    );
                    Vector3 delta = scaled - clamped;
                    Vector3 n = delta.sqrMagnitude > 1e-6f ? delta.normalized : faceNormal;
                    Vector3 finalPos = clamped + n * r;

                    verts.Add(finalPos);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int row = seg + 1;
            for (int y = 0; y < seg; y++)
            {
                for (int x = 0; x < seg; x++)
                {
                    int i0 = baseIndex + y * row + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + row;
                    int i3 = i2 + 1;
                    tris.Add(i0);
                    tris.Add(i1);
                    tris.Add(i2);
                    tris.Add(i1);
                    tris.Add(i3);
                    tris.Add(i2);
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = verts.ToArray();
        mesh.normals = norms.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        AverageCoincidentNormals(mesh);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AverageCoincidentNormals(Mesh mesh)
    {
        Vector3[] verts = mesh.vertices;
        Vector3[] norms = mesh.normals;
        Dictionary<Vector3Int, Vector3> sumMap = new Dictionary<Vector3Int, Vector3>();

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3Int key = new Vector3Int(
                Mathf.RoundToInt(verts[i].x * 10000f),
                Mathf.RoundToInt(verts[i].y * 10000f),
                Mathf.RoundToInt(verts[i].z * 10000f)
            );
            if (sumMap.TryGetValue(key, out Vector3 acc))
                sumMap[key] = acc + norms[i];
            else
                sumMap[key] = norms[i];
        }

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3Int key = new Vector3Int(
                Mathf.RoundToInt(verts[i].x * 10000f),
                Mathf.RoundToInt(verts[i].y * 10000f),
                Mathf.RoundToInt(verts[i].z * 10000f)
            );
            Vector3 avg = sumMap[key];
            if (avg.sqrMagnitude > 1e-6f) norms[i] = avg.normalized;
        }
        mesh.normals = norms;
    }

    private static Mesh CreateUVSphereMesh(float radius, int lonSegments, int latSegments)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int lat = 0; lat <= latSegments; lat++)
        {
            float v = (float)lat / latSegments;
            float phi = v * Mathf.PI;
            float y = Mathf.Cos(phi);
            float sinPhi = Mathf.Sin(phi);

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float u = (float)lon / lonSegments;
                float theta = u * Mathf.PI * 2f;
                float x = Mathf.Cos(theta) * sinPhi;
                float z = Mathf.Sin(theta) * sinPhi;
                Vector3 n = new Vector3(x, y, z).normalized;
                verts.Add(n * radius);
                norms.Add(n);
                uvs.Add(new Vector2(u, v));
            }
        }

        int row = lonSegments + 1;
        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int i0 = lat * row + lon;
                int i1 = i0 + 1;
                int i2 = i0 + row;
                int i3 = i2 + 1;
                tris.Add(i0);
                tris.Add(i1);
                tris.Add(i2);
                tris.Add(i1);
                tris.Add(i3);
                tris.Add(i2);
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = verts.ToArray();
        mesh.normals = norms.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        AverageCoincidentNormals(mesh);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateCapsuleMesh(float radius, float height, int lonSegments, int hemiRings)
    {
        float cylinderHalf = Mathf.Max(0f, height * 0.5f - radius);
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        int totalRings = hemiRings * 2 + 1;
        for (int r = 0; r <= totalRings; r++)
        {
            float yOffset;
            float ringY;
            float ringRadius;
            float ny;

            if (r <= hemiRings)
            {
                float t = (float)r / hemiRings;
                float angle = t * Mathf.PI * 0.5f;
                yOffset = cylinderHalf;
                ringY = Mathf.Cos(angle) * radius;
                ringRadius = Mathf.Sin(angle) * radius;
                ny = Mathf.Cos(angle);
            }
            else
            {
                float t = (float)(r - hemiRings - 1) / hemiRings;
                float angle = Mathf.PI * 0.5f + t * Mathf.PI * 0.5f;
                yOffset = -cylinderHalf;
                ringY = Mathf.Cos(angle) * radius;
                ringRadius = Mathf.Sin(angle) * radius;
                ny = Mathf.Cos(angle);
            }

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float u = (float)lon / lonSegments;
                float theta = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(theta);
                float sz = Mathf.Sin(theta);
                Vector3 pos = new Vector3(cx * ringRadius, yOffset + ringY, sz * ringRadius);
                Vector3 n = new Vector3(cx * Mathf.Sin(Mathf.Acos(Mathf.Clamp(ny, -1f, 1f))), ny, sz * Mathf.Sin(Mathf.Acos(Mathf.Clamp(ny, -1f, 1f)))).normalized;
                verts.Add(pos);
                norms.Add(n);
                uvs.Add(new Vector2(u, (float)r / totalRings));
            }
        }

        int row = lonSegments + 1;
        for (int r = 0; r < totalRings; r++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int i0 = r * row + lon;
                int i1 = i0 + 1;
                int i2 = i0 + row;
                int i3 = i2 + 1;
                tris.Add(i0);
                tris.Add(i1);
                tris.Add(i2);
                tris.Add(i1);
                tris.Add(i3);
                tris.Add(i2);
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = verts.ToArray();
        mesh.normals = norms.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        AverageCoincidentNormals(mesh);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateTaperedCylinderMesh(float bottomRadius, float topRadius, float height, int segments)
    {
        float halfH = height * 0.5f;
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        // Side
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float angle = u * Mathf.PI * 2f;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            verts.Add(new Vector3(x * topRadius, halfH, z * topRadius));
            uvs.Add(new Vector2(u, 1f));
            verts.Add(new Vector3(x * bottomRadius, -halfH, z * bottomRadius));
            uvs.Add(new Vector2(u, 0f));
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = i * 2;
            int i1 = i0 + 1;
            int i2 = i0 + 2;
            int i3 = i0 + 3;
            tris.Add(i0);
            tris.Add(i2);
            tris.Add(i1);
            tris.Add(i2);
            tris.Add(i3);
            tris.Add(i1);
        }

        // Top cap
        int topCenter = verts.Count;
        verts.Add(new Vector3(0f, halfH, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < segments; i++)
        {
            int a = i * 2;
            int b = (i + 1) * 2;
            tris.Add(topCenter);
            tris.Add(b);
            tris.Add(a);
        }

        // Bottom cap
        int botCenter = verts.Count;
        verts.Add(new Vector3(0f, -halfH, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < segments; i++)
        {
            int a = i * 2 + 1;
            int b = (i + 1) * 2 + 1;
            tris.Add(botCenter);
            tris.Add(a);
            tris.Add(b);
        }

        Mesh mesh = new Mesh();
        mesh.vertices = verts.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateHoodDomeMesh(float radius, int lonSegments, int latSegments)
    {
        // Slightly squished helmet/hood shape with a recessed front opening framing the face cleanly
        Mesh mesh = CreateUVSphereMesh(radius, lonSegments, latSegments);
        Vector3[] v = mesh.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i];
            if (p.y < -radius * 0.6f)
            {
                p.y = Mathf.Lerp(p.y, -radius * 0.72f, 0.5f);
            }
            if (p.z < 0f)
            {
                p.z *= 0.94f;
            }
            else if (p.z > 0.04f)
            {
                float normX = p.x / 0.165f;
                float normY = p.y / 0.145f;
                float radialSq = normX * normX + normY * normY;
                if (radialSq < 1.15f)
                {
                    float recess = Mathf.SmoothStep(1f, 0f, radialSq / 1.15f);
                    p.z = Mathf.Lerp(p.z, 0.055f, recess);
                }
            }
            p.x *= 1.03f;
            v[i] = p;
        }
        mesh.vertices = v;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateHoodEarMesh(float radius, float height, int segments)
    {
        // Smooth rounded bear/hero ear tip for the signature white hood
        Mesh m = CreateCapsuleMesh(radius, height, segments, 4);
        Vector3[] v = m.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            float t = Mathf.Clamp01((v[i].y + height * 0.5f) / height);
            float taper = Mathf.Lerp(1.12f, 0.80f, t);
            v[i].x *= taper;
            v[i].z *= taper * 0.88f;
        }
        m.vertices = v;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh CreateBootMesh()
    {
        // Rounded boot slightly elongated forward along +Z
        Mesh m = CreateRoundedBoxMesh(0.132f, 0.088f, 0.20f, 0.036f, 2);
        Vector3[] v = m.vertices;
        for (int i = 0; i < v.Length; i++)
        {
            if (v[i].z > 0.02f && v[i].y > 0f)
            {
                v[i].y *= 0.82f;
            }
        }
        m.vertices = v;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh CreateSmileArcMesh(float radius, float tubeRadius, int arcSegments)
    {
        int tubeSegments = 6;
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        for (int i = 0; i <= arcSegments; i++)
        {
            float t = (float)i / arcSegments;
            float angle = Mathf.Lerp(0.18f * Mathf.PI, 0.82f * Mathf.PI, t);
            Vector3 center = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.68f, 0f);
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle) * 0.68f, 0f).normalized;
            Vector3 normal = Vector3.forward;
            Vector3 binormal = Vector3.Cross(tangent, normal).normalized;

            for (int j = 0; j <= tubeSegments; j++)
            {
                float phi = (float)j / tubeSegments * Mathf.PI * 2f;
                Vector3 offset = (normal * Mathf.Cos(phi) + binormal * Mathf.Sin(phi)) * tubeRadius;
                verts.Add(center + offset);
            }
        }

        int row = tubeSegments + 1;
        for (int i = 0; i < arcSegments; i++)
        {
            for (int j = 0; j < tubeSegments; j++)
            {
                int i0 = i * row + j;
                int i1 = i0 + 1;
                int i2 = i0 + row;
                int i3 = i2 + 1;
                tris.Add(i0);
                tris.Add(i1);
                tris.Add(i2);
                tris.Add(i1);
                tris.Add(i3);
                tris.Add(i2);
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = verts.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    #endregion
}
