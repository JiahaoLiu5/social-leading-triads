using Normal.Realtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Rebuilds the three-person desktop demo from the networked avatar prefab:
/// same hierarchy, modulators, and IK, with the network components replaced by simulated rigs.
/// </summary>
public static class DesktopDemoBuilder
{
    private const string Root = "Assets/For Demo/";
    private const string ScenePath = Root + "Scenes/DesktopDemo.unity";
    private static readonly string[] Tags = { "LeaderTag", "FollowerTag", "ObserverTag" };

    [MenuItem("Social Leading/Rebuild Desktop Demo")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(Root + "Scenes/User_Leader.unity", OpenSceneMode.Single);
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name != "HexagonEnv") Object.DestroyImmediate(go);

        var fill = new GameObject("Fill Light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.55f;
        fill.color = new Color(1f, 0.96f, 0.9f);
        fill.transform.rotation = Quaternion.Euler(40f, 15f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.48f, 0.46f);

        var profile = AssetDatabase.LoadAssetAtPath<ModulationProfile>(Root + "DesktopDemo/DemoProfile.asset");
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<ModulationProfile>();
            AssetDatabase.CreateAsset(profile, Root + "DesktopDemo/DemoProfile.asset");
        }
        var ghostMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "DesktopDemo/Ghost.mat");
        if (ghostMaterial == null)
        {
            ghostMaterial = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.95f, 0.42f, 0.28f) };
            AssetDatabase.CreateAsset(ghostMaterial, Root + "DesktopDemo/Ghost.mat");
        }

        string[] avatars = { "Male_6-3", "Female_7-2", "Female_6-2" };
        string[] labels = { "A", "B", "C" };
        float[] eyeHeights = { 1.8f, 1.8f, 1.62f };
        var motions = new[] { SimulatedRig.MotionKind.RaiseHands, SimulatedRig.MotionKind.Idle, SimulatedRig.MotionKind.Idle };
        var controller = new GameObject("Desktop Demo").AddComponent<TopologyDemoController>();
        controller.profile = profile;
        for (int i = 0; i < 3; i++)
        {
            float angle = i * 120f;
            Vector3 position = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, -1.15f);
            GameObject avatar = Avatar(labels[i], position, angle, Tags[i], avatars[i]);
            avatar.AddComponent<ModulationProfileApplier>().profile = profile;
            var rig = avatar.AddComponent<SimulatedRig>();
            rig.head = avatar.transform.Find("Head");
            rig.leftHand = avatar.transform.Find("Left Hand");
            rig.rightHand = avatar.transform.Find("Right Hand");
            rig.motion = motions[i];
            rig.phase = i * 1.9f;
            rig.eyeHeight = eyeHeights[i];
            CopyCalibration(rig);

            RawPoseGhost ghost = avatar.AddComponent<RawPoseGhost>();
            ghost.rawHead = avatar.transform.Find("Head");
            ghost.rawLeft = avatar.transform.Find("Left Hand");
            ghost.rawRight = avatar.transform.Find("Right Hand");
            ghost.renderedHead = avatar.transform.Find("Head Modulated");
            ghost.renderedLeft = avatar.transform.Find("Left Hand Modulated");
            ghost.renderedRight = avatar.transform.Find("Right Hand Modulated");
            ghost.ghostMaterial = ghostMaterial;

            controller.members[i] = new TopologyDemoController.Member
            {
                label = labels[i], rig = rig, link = avatar.GetComponent<GetPartnerTransform>(), ghost = ghost, tag = Tags[i],
            };
        }

        var camera = new GameObject("Demo Camera", typeof(Camera), typeof(AudioListener), typeof(OrbitCamera)) { tag = "MainCamera" };
        camera.GetComponent<Camera>().fieldOfView = 50f;
        camera.GetComponent<Camera>().nearClipPlane = 0.05f;
        var orbit = camera.GetComponent<OrbitCamera>();
        orbit.yaw = 60f;
        orbit.pitch = 12f;
        orbit.distance = 3.6f;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Desktop demo rebuilt: " + ScenePath);
    }

    private static GameObject Avatar(string name, Vector3 position, float yaw, string tag, string avatar)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Network/Avatars/Resources/Demo Complete F.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        go.name = name;
        go.tag = tag;
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        foreach (var c in go.GetComponentsInChildren<SetCameraParent>(true)) Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<HandBoneUpdater>(true)) Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<NormcoreMouthDriverNew>(true)) Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<RealtimeAvatarVoice>(true)) Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<RealtimeAvatar>(true)) Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<RealtimeTransform>(true)) Object.DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<RealtimeView>(true)) Object.DestroyImmediate(c);
        var loader = go.GetComponentInChildren<UniversalAvatarLoaderNew>(true);
        if (loader != null)
        {
            var serialized = new SerializedObject(loader);
            serialized.FindProperty("sourcePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Avatars/ReadyPlayerMe/Ultimate/" + avatar + ".prefab");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        return go;
    }

    private static void CopyCalibration(SimulatedRig rig)
    {
        var origin = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Rig/XR Origin (XR Rig) 3.prefab");
        foreach (Transform t in origin.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Left Hand VR Target") rig.leftWristOffset = t.localRotation;
            if (t.name == "Right Hand VR Target") rig.rightWristOffset = t.localRotation;
            if (t.name == "Head VR Target") rig.headOffset = t.localPosition;
        }
    }
}
