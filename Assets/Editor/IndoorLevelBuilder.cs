using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// CSC495 Lab 09 - one-click level builder.
/// Menu: CSC495 > Build Indoor AI Level (Hospital Wing)
///
/// Builds an ORIGINAL 4-room "Abandoned Hospital Wing" ring layout (Reception, Ward,
/// Pharmacy, Operating Theatre) with corridors, doorways, 17 props, 9 materials, lights,
/// player, follow camera, 4 patrol waypoints, enemy NavMeshAgent and a baked NavMesh.
/// If Mixamo FBX files exist in Assets/Models/Player and Assets/Models/Enemy it also
/// sets up Humanoid rigs, loop clips and Idle/Walk/Run Animator Controllers.
/// </summary>
public static class IndoorLevelBuilder
{
    private const string ScenePath = "Assets/Scenes/HospitalAIDemo.unity";
    private const float DoorWidth = 3f;
    private const float WallHeight = 3f;
    private const float WallThick = 0.3f;

    // ---------------------------------------------------------------- entry point
    [MenuItem("CSC495/Build Indoor AI Level (Hospital Wing)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolders();
        EnsureLegacyInput();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ---- materials (9 treatments)
        Material mFloorA = MakeMat("M_Floor_Reception", new Color(0.55f, 0.66f, 0.72f));
        Material mFloorB = MakeMat("M_Floor_Ward", new Color(0.70f, 0.82f, 0.70f));
        Material mFloorC = MakeMat("M_Floor_Pharmacy", new Color(0.85f, 0.78f, 0.55f));
        Material mFloorD = MakeMat("M_Floor_Theatre", new Color(0.45f, 0.48f, 0.52f));
        Material mWall = MakeMat("M_Walls", new Color(0.88f, 0.90f, 0.92f));
        Material mWood = MakeMat("M_Props_Wood", new Color(0.50f, 0.32f, 0.18f));
        Material mMetal = MakeMat("M_Props_Metal", new Color(0.62f, 0.65f, 0.70f));
        Material mBed = MakeMat("M_Props_Bed", new Color(0.95f, 0.95f, 1.00f));
        Material mGreen = MakeMat("M_Props_Plant", new Color(0.15f, 0.55f, 0.25f));

        // ---- top-level hierarchy
        GameObject env = new GameObject("Environment");
        Transform floors = Child(env.transform, "Floors");
        Transform walls = Child(env.transform, "Walls");
        Transform props = Child(env.transform, "Props");
        GameObject patrolRoot = new GameObject("PatrolPoints");
        GameObject lighting = new GameObject("Lighting");

        // ---- rooms (10 x 10, floor top at y = 0). Door args: world coordinate of the door centre, NaN = no door.
        //            name         cx  cz   floor   wall   doorN  doorS  doorE  doorW
        Room(floors, walls, "RoomA_Reception", 0, 0, mFloorA, mWall, 0, float.NaN, 0, float.NaN);
        Room(floors, walls, "RoomB_Ward", 16, 0, mFloorB, mWall, 16, float.NaN, float.NaN, 0);
        Room(floors, walls, "RoomC_Pharmacy", 16, 16, mFloorC, mWall, float.NaN, 16, float.NaN, 16);
        Room(floors, walls, "RoomD_Theatre", 0, 16, mFloorD, mWall, float.NaN, 0, 16, float.NaN);

        // ---- corridors (floors + side walls) forming a ring A-B-C-D-A
        Box("Floor_Corridor_AB", floors, new Vector3(8, -0.25f, 0), new Vector3(6.4f, 0.5f, 3), mFloorD);
        Box("Floor_Corridor_BC", floors, new Vector3(16, -0.25f, 8), new Vector3(3, 0.5f, 6.4f), mFloorD);
        Box("Floor_Corridor_CD", floors, new Vector3(8, -0.25f, 16), new Vector3(6.4f, 0.5f, 3), mFloorD);
        Box("Floor_Corridor_DA", floors, new Vector3(0, -0.25f, 8), new Vector3(3, 0.5f, 6.4f), mFloorD);

        WallX(walls, "Corr_AB_S", -1.5f, 5f, 11f, float.NaN, mWall);
        WallX(walls, "Corr_AB_N", 1.5f, 5f, 11f, float.NaN, mWall);
        WallX(walls, "Corr_CD_S", 14.5f, 5f, 11f, float.NaN, mWall);
        WallX(walls, "Corr_CD_N", 17.5f, 5f, 11f, float.NaN, mWall);
        WallZ(walls, "Corr_BC_W", 14.5f, 5f, 11f, float.NaN, mWall);
        WallZ(walls, "Corr_BC_E", 17.5f, 5f, 11f, float.NaN, mWall);
        WallZ(walls, "Corr_DA_W", -1.5f, 5f, 11f, float.NaN, mWall);
        WallZ(walls, "Corr_DA_E", 1.5f, 5f, 11f, float.NaN, mWall);

        // ---- props (17 total)
        // Room A - Reception
        Box("Reception_Desk", props, new Vector3(-2.5f, 0.5f, -2f), new Vector3(4, 1, 1), mWood);
        Box("Waiting_Chair_1", props, new Vector3(3.5f, 0.25f, 3.5f), new Vector3(1, 0.5f, 1), mMetal);
        Box("Waiting_Chair_2", props, new Vector3(3.5f, 0.25f, -3.5f), new Vector3(1, 0.5f, 1), mMetal);
        Box("Potted_Plant", props, new Vector3(-4f, 0.75f, 4f), new Vector3(0.8f, 0.75f, 0.8f), mGreen, PrimitiveType.Cylinder);
        // Room B - Ward
        Box("Hospital_Bed_1", props, new Vector3(13.5f, 0.3f, -3f), new Vector3(3, 0.6f, 1.5f), mBed);
        Box("Hospital_Bed_2", props, new Vector3(13.5f, 0.3f, 3.5f), new Vector3(3, 0.6f, 1.5f), mBed);
        Box("Hospital_Bed_3", props, new Vector3(18.5f, 0.3f, -3.2f), new Vector3(3, 0.6f, 1.5f), mBed);
        Box("Medicine_Cabinet", props, new Vector3(20.5f, 1f, 0.5f), new Vector3(0.8f, 2, 2), mMetal);
        // Room C - Pharmacy
        Box("Pharmacy_Shelf_1", props, new Vector3(13.5f, 1f, 19.5f), new Vector3(3, 2, 0.6f), mWood);
        Box("Pharmacy_Shelf_2", props, new Vector3(18.5f, 1f, 19.5f), new Vector3(3, 2, 0.6f), mWood);
        Box("Pharmacy_Counter", props, new Vector3(19f, 0.5f, 14.5f), new Vector3(3, 1, 1), mWood);
        Box("Supply_Crate_1", props, new Vector3(13.5f, 0.5f, 13.5f), new Vector3(1, 1, 1), mWood);
        Box("Supply_Crate_2", props, new Vector3(13.5f, 1.5f, 13.5f), new Vector3(1, 1, 1), mWood);
        // Room D - Operating theatre
        Box("Operating_Table", props, new Vector3(0f, 0.5f, 16f), new Vector3(1.2f, 1, 2.6f), mMetal);
        Box("Pillar_1", props, new Vector3(-3.5f, 1.5f, 19.5f), new Vector3(0.8f, 1.5f, 0.8f), mMetal, PrimitiveType.Cylinder);
        Box("Pillar_2", props, new Vector3(3.5f, 1.5f, 19.5f), new Vector3(0.8f, 1.5f, 0.8f), mMetal, PrimitiveType.Cylinder);
        Box("Equipment_Trolley", props, new Vector3(-3.5f, 0.6f, 13f), new Vector3(1, 1.2f, 1), mMetal);

        // ---- lighting
        GameObject sun = GameObject.Find("Directional Light");
        if (sun != null)
        {
            sun.transform.SetParent(lighting.transform, true);
            Light sl = sun.GetComponent<Light>();
            if (sl != null) sl.intensity = 0.7f;
        }
        PointLight(lighting.transform, "Light_Reception", new Vector3(0, 2.8f, 0), new Color(0.85f, 0.92f, 1f));
        PointLight(lighting.transform, "Light_Ward", new Vector3(16, 2.8f, 0), new Color(0.8f, 1f, 0.85f));
        PointLight(lighting.transform, "Light_Pharmacy", new Vector3(16, 2.8f, 16), new Color(1f, 0.9f, 0.65f));
        PointLight(lighting.transform, "Light_Theatre", new Vector3(0, 2.8f, 16), new Color(0.75f, 0.85f, 1f));

        // ---- patrol waypoints (span all four rooms, ordered around the ring)
        Transform[] wps = new Transform[4];
        Vector3[] wpPos =
        {
            new Vector3(3f, 0f, -3f),      // Room A
            new Vector3(14f, 0f, 0f),      // Room B
            new Vector3(16f, 0f, 17.5f),   // Room C
            new Vector3(3f, 0f, 17.5f)     // Room D
        };
        for (int i = 0; i < 4; i++)
        {
            GameObject wp = new GameObject("WP_0" + (i + 1));
            wp.transform.SetParent(patrolRoot.transform, false);
            wp.transform.position = wpPos[i];
            wps[i] = wp.transform;
        }

        // ---- player
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0f, -3.5f);
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.35f; cc.center = new Vector3(0f, 1f, 0f);
        player.AddComponent<IndoorPlayerController>();
        AttachModel(player.transform, "Assets/Models/Player", "PlayerAnimator", "Player", new Color(0.2f, 0.45f, 0.95f));

        // ---- camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            IndoorFollowCamera follow = cam.gameObject.AddComponent<IndoorFollowCamera>();
            follow.target = player.transform;
            cam.transform.position = player.transform.position + follow.offset;
            cam.transform.LookAt(player.transform.position + Vector3.up);
        }

        // ---- enemy
        GameObject enemy = new GameObject("Enemy");
        enemy.transform.position = new Vector3(16f, 0f, -1f);
        EnemyPatrolChase ai = enemy.AddComponent<EnemyPatrolChase>(); // also adds NavMeshAgent
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
        agent.radius = 0.35f; agent.height = 2f; agent.baseOffset = 0f;
        agent.speed = 2f; agent.angularSpeed = 360f; agent.acceleration = 8f; agent.stoppingDistance = 0.15f;
        ai.player = player.transform;
        ai.patrolPoints = wps;
        ai.detectionRadius = 6f; ai.loseRadius = 9f;
        ai.patrolSpeed = 2f; ai.chaseSpeed = 3.5f;
        ai.waypointTolerance = 0.35f; ai.chaseStoppingDistance = 1.2f; ai.repathInterval = 0.2f;
        AttachModel(enemy.transform, "Assets/Models/Enemy", "EnemyAnimator", "Enemy", new Color(0.9f, 0.15f, 0.15f));

        // ---- save, then bake NavMesh on the Environment object
        EditorSceneManager.SaveScene(scene, ScenePath);
        BakeNavMesh(env);
        EditorApplication.delayCall += () => { EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets(); };

        Selection.activeGameObject = enemy;
        Debug.Log("CSC495: Hospital Wing level built and saved to " + ScenePath +
                  ". Select Environment and confirm the NavMesh is blue and connected, then press Play.");
    }

    // ---------------------------------------------------------------- geometry helpers
    private static Transform Child(Transform parent, string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
                                  PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // Wall running along the X axis at fixed z, from x0 to x1, optional door centred at world x = door.
    private static void WallX(Transform p, string n, float z, float x0, float x1, float door, Material m)
    {
        if (float.IsNaN(door)) { Segment(p, n, true, z, (x0 + x1) / 2f, x1 - x0, m); return; }
        float a = door - DoorWidth / 2f, b = door + DoorWidth / 2f;
        Segment(p, n + "_L", true, z, (x0 + a) / 2f, a - x0, m);
        Segment(p, n + "_R", true, z, (b + x1) / 2f, x1 - b, m);
    }

    // Wall running along the Z axis at fixed x, from z0 to z1, optional door centred at world z = door.
    private static void WallZ(Transform p, string n, float x, float z0, float z1, float door, Material m)
    {
        if (float.IsNaN(door)) { Segment(p, n, false, x, (z0 + z1) / 2f, z1 - z0, m); return; }
        float a = door - DoorWidth / 2f, b = door + DoorWidth / 2f;
        Segment(p, n + "_L", false, x, (z0 + a) / 2f, a - z0, m);
        Segment(p, n + "_R", false, x, (b + z1) / 2f, z1 - b, m);
    }

    private static void Segment(Transform p, string n, bool alongX, float fixedCoord, float center, float length, Material m)
    {
        if (length <= 0.01f) return;
        Vector3 pos = alongX ? new Vector3(center, WallHeight / 2f, fixedCoord) : new Vector3(fixedCoord, WallHeight / 2f, center);
        Vector3 sc = alongX ? new Vector3(length, WallHeight, WallThick) : new Vector3(WallThick, WallHeight, length);
        Box(n, p, pos, sc, m);
    }

    private static void Room(Transform floors, Transform walls, string name, float cx, float cz,
                             Material floorMat, Material wallMat,
                             float doorN, float doorS, float doorE, float doorW)
    {
        Box("Floor_" + name, floors, new Vector3(cx, -0.25f, cz), new Vector3(10, 0.5f, 10), floorMat);
        float h = 5f, e = WallThick / 2f;
        WallX(walls, name + "_N", cz + h, cx - h - e, cx + h + e, doorN, wallMat);
        WallX(walls, name + "_S", cz - h, cx - h - e, cx + h + e, doorS, wallMat);
        WallZ(walls, name + "_E", cx + h, cz - h, cz + h, doorE, wallMat);
        WallZ(walls, name + "_W", cx - h, cz - h, cz + h, doorW, wallMat);
    }

    private static void PointLight(Transform parent, string name, Vector3 pos, Color c)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = 2f; l.range = 14f;
    }

    // ---------------------------------------------------------------- materials / folders / input
    private static Material MakeMat(string name, Color c)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) { existing.color = c; return existing; }

        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null) sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        m.name = name;
        m.color = c;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static void EnsureFolders()
    {
        string[] folders =
        {
            "Assets/Scenes", "Assets/Scripts", "Assets/Models", "Assets/Models/Player", "Assets/Models/Enemy",
            "Assets/Animations", "Assets/Materials", "Assets/Prefabs", "Assets/Textures", "Assets/Evidence"
        };
        foreach (string f in folders)
        {
            if (AssetDatabase.IsValidFolder(f)) continue;
            string parent = Path.GetDirectoryName(f).Replace("\\", "/");
            AssetDatabase.CreateFolder(parent, Path.GetFileName(f));
        }
    }

    private static void EnsureLegacyInput()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        try
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                SerializedObject so = new SerializedObject(assets[0]);
                SerializedProperty p = so.FindProperty("activeInputHandler");
                if (p != null) { p.intValue = 2; so.ApplyModifiedProperties(); AssetDatabase.SaveAssets(); }
            }
        }
        catch (Exception) { }
        EditorUtility.DisplayDialog("Restart Unity",
            "The scripts use the legacy Input class. Active Input Handling was set to 'Both'.\n\n" +
            "If keys do not work in Play mode, check Edit > Project Settings > Player > Other Settings > " +
            "Active Input Handling = Both, then restart the Editor.", "OK");
#endif
    }

    // ---------------------------------------------------------------- characters / animation
    private static void AttachModel(Transform root, string folder, string controllerName, string label, Color placeholderColor)
    {
        RuntimeAnimatorController controller;
        GameObject modelAsset = SetupMixamoFolder(folder, controllerName, out controller);

        if (modelAsset != null)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            Animator anim = inst.GetComponentInChildren<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            if (controller != null) anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            return;
        }

        // No Mixamo model found yet: use a coloured capsule so the AI can still be tested.
        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cap.name = label + "_Placeholder (replace with Mixamo)";
        Collider col = cap.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        cap.transform.SetParent(root, false);
        cap.transform.localPosition = new Vector3(0f, 1f, 0f);
        cap.transform.localScale = new Vector3(0.7f, 1f, 0.7f);
        Material m = MakeMat("M_" + label + "_Placeholder", placeholderColor);
        cap.GetComponent<Renderer>().sharedMaterial = m;
    }

    private static bool IsClipName(string lowerName)
    {
        return Regex.IsMatch(lowerName, @"(^|[^a-z])(idle|walk|run)");
    }

    private static GameObject SetupMixamoFolder(string folder, string controllerName, out RuntimeAnimatorController ctrl)
    {
        ctrl = null;
        try
        {
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            string charPath = null;
            List<string> clipPaths = new List<string>();

            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (IsClipName(Path.GetFileNameWithoutExtension(p).ToLowerInvariant())) clipPaths.Add(p);
            }
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (clipPaths.Contains(p)) continue;
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) { charPath = p; break; }
            }
            if (charPath == null) return null;

            // Character: Humanoid, avatar created from this model.
            ModelImporter mi = AssetImporter.GetAtPath(charPath) as ModelImporter;
            if (mi != null)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.SaveAndReimport();
            }
            Avatar avatar = LoadAvatar(charPath);

            // Clips: Humanoid, copy avatar from the character, loop enabled.
            foreach (string cp in clipPaths)
            {
                ModelImporter ci = AssetImporter.GetAtPath(cp) as ModelImporter;
                if (ci == null) continue;
                ci.animationType = ModelImporterAnimationType.Human;
                if (avatar != null)
                {
                    ci.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    ci.sourceAvatar = avatar;
                }
                else ci.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                ci.SaveAndReimport();

                ci = AssetImporter.GetAtPath(cp) as ModelImporter;
                ModelImporterClipAnimation[] clips = ci.defaultClipAnimations;
                for (int i = 0; i < clips.Length; i++) { clips[i].loopTime = true; clips[i].loopPose = true; }
                ci.clipAnimations = clips;
                ci.SaveAndReimport();
            }

            ctrl = BuildController("Assets/Animations", controllerName, clipPaths);
            return AssetDatabase.LoadAssetAtPath<GameObject>(charPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("CSC495: Mixamo setup for " + folder + " failed (" + ex.Message + "). Using placeholder.");
            return null;
        }
    }

    private static Avatar LoadAvatar(string path)
    {
        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            Avatar a = o as Avatar;
            if (a != null) return a;
        }
        return null;
    }

    private static AnimationClip FirstClip(string path)
    {
        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview__")) return c;
        }
        return null;
    }

    private static RuntimeAnimatorController BuildController(string folder, string controllerName, List<string> clipPaths)
    {
        AnimationClip idle = null, walk = null, run = null;
        foreach (string p in clipPaths)
        {
            string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
            AnimationClip c = FirstClip(p);
            if (c == null) continue;
            if (Regex.IsMatch(n, @"(^|[^a-z])idle")) idle = c;
            else if (Regex.IsMatch(n, @"(^|[^a-z])walk")) walk = c;
            else if (Regex.IsMatch(n, @"(^|[^a-z])run")) run = c;
        }
        if (idle == null && walk == null && run == null) return null;

        string path = folder + "/" + controllerName + ".controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);

        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        AnimatorState sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        AnimatorState sWalk = sm.AddState("Walk"); sWalk.motion = walk;
        AnimatorState sRun = sm.AddState("Run"); sRun.motion = run;
        sm.defaultState = sIdle;

        Link(sIdle, sWalk, AnimatorConditionMode.Greater, 0.1f);
        Link(sWalk, sIdle, AnimatorConditionMode.Less, 0.1f);
        Link(sWalk, sRun, AnimatorConditionMode.Greater, 0.75f);
        Link(sRun, sWalk, AnimatorConditionMode.Less, 0.75f);
        return ac;
    }

    private static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.15f;
        t.AddCondition(mode, threshold, "Speed");
    }

    // ---------------------------------------------------------------- NavMesh (AI Navigation package, via reflection)
    private static void BakeNavMesh(GameObject env)
    {
        Type surfaceType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (surfaceType == null)
        {
            EditorUtility.DisplayDialog("AI Navigation package missing",
                "Install 'AI Navigation' from Window > Package Manager > Unity Registry, then re-run\n" +
                "CSC495 > Build Indoor AI Level, or add a NavMesh Surface to Environment manually and click Bake.", "OK");
            return;
        }

        Component surface = env.AddComponent(surfaceType);
        SetEnum(surface, "collectObjects", 2);  // Children (= Current Object Hierarchy)
        SetEnum(surface, "useGeometry", 1);     // Physics Colliders

        bool started = false;
        try
        {
            Type mgr = Type.GetType("Unity.AI.Navigation.Editor.NavMeshAssetManager, Unity.AI.Navigation.Editor");
            if (mgr != null)
            {
                PropertyInfo inst = mgr.GetProperty("instance", BindingFlags.Public | BindingFlags.Static);
                MethodInfo start = mgr.GetMethod("StartBakingSurfaces");
                if (inst != null && start != null)
                {
                    start.Invoke(inst.GetValue(null), new object[] { new UnityEngine.Object[] { surface } });
                    started = true;
                }
            }
        }
        catch (Exception) { started = false; }

        if (!started)
        {
            try { surfaceType.GetMethod("BuildNavMesh").Invoke(surface, null); }
            catch (Exception ex) { Debug.LogWarning("CSC495: auto-bake failed (" + ex.Message + "). Select Environment and click Bake."); }
        }
    }

    private static void SetEnum(Component c, string prop, int value)
    {
        PropertyInfo p = c.GetType().GetProperty(prop);
        if (p != null && p.CanWrite) p.SetValue(c, Enum.ToObject(p.PropertyType, value), null);
    }
}
