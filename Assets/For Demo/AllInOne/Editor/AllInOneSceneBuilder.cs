using System;
using System.Collections.Generic;
using System.Linq;
using Normal;
using Normal.Realtime;
using SocialLeading.AllInOne;
using SocialLeading.AllInOne.Editor;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Hands;
using Object = UnityEngine.Object;

/// <summary>Builds AllInOne.unity from the room, the rig, and the prefabs of the integrated demo.</summary>
public static class AllInOneSceneBuilder
{
    private const string SessionViewId = "5f1c2b5e-6a2d-4c0e-9a53-3d0f7a1e1001";
    private const float BoardHeight = 1.608f;

    // The survey papers hang 0.51 units above the centre of their original canvases, which are scaled by 0.15.
    private const float SurveyHeight = 1.45f + 0.51f * 0.15f;

    [MenuItem("Social Leading/All-in-One/Rebuild Everything")]
    public static void BuildAll()
    {
        AllInOneContentBuilder.Build();
        AllInOnePrefabBuilder.Build();
        Build();
        UpdateBuildSettings();
    }

    [MenuItem("Social Leading/All-in-One/3 Rebuild Scene")]
    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetUpLight();

        var catalog = AllInOneAssets.Require<AvatarCatalog>(AllInOneAssets.CatalogPath);
        var script = AllInOneAssets.Require<StudyScript>(AllInOneAssets.ScriptPath);

        GameObject room = Instance(AllInOneAssets.Load<GameObject>(AllInOneAssets.RoomGuid), null, "HexagonEnv");
        room.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (Camera c in room.GetComponentsInChildren<Camera>(true)) c.enabled = false;

        Instance(AllInOneAssets.Load<GameObject>(AllInOneAssets.InteractionManagerGuid), null, "XR Interaction Manager");
        LocalRig rig = BuildRig();
        Realtime realtime = BuildRealtime(rig, out RealtimeAvatarManager avatars, out RoomConnection connection);
        BuildSession(realtime, script, out SharedSession session, out SessionDirector director, out StepPresenter presenter);

        var boards = New("Boards").AddComponent<BoardSet>();
        FillBoards(boards);
        GameObject links = New("Links");
        links.layer = LayerMask.NameToLayer("Hide For Mirror");
        AllInOneAssets.Set(links.AddComponent<LinkDirector>(), "session", session);
        var markers = links.AddComponent<RawHandMarkers>();
        AllInOneAssets.Set(markers, "material", AllInOneAssets.LoadOrCreateMaterial(AllInOneAssets.MarkerPath, "Unlit/Color", new Color(0.886f, 0.396f, 0.231f)));

        var partners = New("Partners").AddComponent<PartnerManager>();
        AllInOneAssets.Set(partners, "session", session);
        AllInOneAssets.Set(partners, "room", connection);
        AllInOneAssets.Set(partners, "catalog", catalog);
        AllInOneAssets.Set(partners, "prefab", AllInOneAssets.Require<GameObject>(AllInOneAssets.PartnerPath).GetComponent<SimulatedPartner>());

        var narration = New("Narration").AddComponent<AudioSource>();
        narration.transform.position = new Vector3(0f, 2.2f, 0f);
        narration.playOnAwake = false;
        narration.spatialBlend = 0f;

        AllInOneAssets.Set(director, "session", session);
        AllInOneAssets.Set(director, "hands", rig.GetComponent<HandRaiseDetector>());
        AllInOneAssets.Set(director, "boards", boards);
        AllInOneAssets.Set(presenter, "session", session);
        AllInOneAssets.Set(presenter, "boards", boards);
        AllInOneAssets.Set(presenter, "narration", narration);
        AllInOneAssets.Set(presenter, "rig", rig);

        MirrorWalls mirrors = BuildMirrors(room, session, rig);

        GameObject preview = Instance(AllInOneAssets.Require<GameObject>(AllInOneAssets.PreviewPath), null, "Preview Figure");
        preview.transform.SetPositionAndRotation(new Vector3(1.7f, 0f, 0.7f), Quaternion.Euler(0f, 212f, 0f));

        var parts = new Parts
        {
            catalog = catalog, script = script, rig = rig, connection = connection, avatars = avatars, session = session,
            director = director, presenter = presenter, boards = boards, partners = partners, mirrors = mirrors, markers = markers,
            preview = preview.GetComponent<PreviewFigure>(), room = room,
        };
        BuildPanels(parts);
        BuildOperator(parts);
        BuildApp(parts);
        Connect(parts);

        AllInOneAssets.MakeFolder("Assets/For Demo/Scenes");
        EditorSceneManager.SaveScene(scene, AllInOneAssets.ScenePath);
        string saved = new SerializedObject(session.GetComponent<RealtimeView>()).FindProperty("_viewUUID").stringValue;
        if (saved != SessionViewId) throw new InvalidOperationException("The session view has lost its id: " + saved);
        AssetDatabase.SaveAssets();
        Debug.Log("AIO scene rebuilt: " + AllInOneAssets.ScenePath);
    }

    /// <summary>The integrated scene is the first and only enabled scene of the build list. The others stay listed.</summary>
    [MenuItem("Social Leading/All-in-One/4 Update Build Settings")]
    public static void UpdateBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(AllInOneAssets.ScenePath, true) };
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.path != AllInOneAssets.ScenePath) list.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
    }

    // Parts -----------------------------------------------------------------------------------------------

    private static void SetUpLight()
    {
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        // A gradient instead of the skybox: it needs no baked data and looks the same in the Editor and in builds.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.62f, 0.63f);
        RenderSettings.ambientEquatorColor = new Color(0.53f, 0.51f, 0.49f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.32f, 0.30f);
        // For the same reason there are no reflections of the sky.
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = false;
        Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;

        var fill = New("Fill Light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.45f;
        fill.color = new Color(1f, 0.96f, 0.9f);
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(40f, 15f, 0f);
    }

    private static LocalRig BuildRig()
    {
        GameObject root = New("Local Rig");
        Transform seat = New("Seat Root", root.transform).transform;
        Transform feedHead = New("Feed Head", seat).transform, feedLeft = New("Feed Left", seat).transform, feedRight = New("Feed Right", seat).transform;

        GameObject origin = Instance(AllInOneAssets.Load<GameObject>(AllInOneAssets.XrOriginGuid), root.transform, "XR Origin");
        PrefabUtility.UnpackPrefabInstance(origin, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        AllInOneAssets.Remove<RpmHandDriver>(origin);
        AllInOneAssets.Remove<Collider>(origin);
        AllInOneAssets.RemoveByName(origin, "ActionBasedControllerManager", "XRInputModalityManager");

        Transform offset = origin.transform.Find("Camera Offset");
        var camera = offset.Find("Main Camera").GetComponent<Camera>();
        camera.enabled = true;
        camera.nearClipPlane = 0.088f;
        camera.farClipPlane = 60f;
        camera.tag = "MainCamera";

        HandPoseSource left = AddFingers(origin.transform.Find("LeftFingerMover").gameObject, "Left Hand Events", true, offset);
        HandPoseSource right = AddFingers(origin.transform.Find("RightFingerMover").gameObject, "Right Hand Events", false, offset);
        var tips = root.AddComponent<LocalFingertips>();
        AllInOneAssets.Set(tips, "left", New("Left Fingertip", root.transform).transform);
        AllInOneAssets.Set(tips, "right", New("Right Fingertip", root.transform).transform);

        var desktop = New("Desktop", root.transform).AddComponent<DesktopBody>();
        var rig = root.AddComponent<LocalRig>();
        AllInOneAssets.Set(rig, "seatRoot", seat);
        AllInOneAssets.Set(rig, "feedHead", feedHead);
        AllInOneAssets.Set(rig, "xrOrigin", origin.GetComponent<XROrigin>());
        AllInOneAssets.Set(rig, "cameraOffset", offset);
        AllInOneAssets.Set(rig, "viewCamera", camera);
        AllInOneAssets.Set(rig, "headTarget", camera.transform.Find("Head VR Target"));
        AllInOneAssets.Set(rig, "desktop", desktop);
        AllInOneAssets.Set(rig, "fingertips", tips);
        AllInOneAssets.Set(tips, "rig", rig);
        SetHand(rig, "left", offset.Find("Left Controller/Left Hand VR Target"), feedLeft, left);
        SetHand(rig, "right", offset.Find("Right Controller/Right Hand VR Target"), feedRight, right);

        AllInOneAssets.Set(root.AddComponent<HandRaiseDetector>(), "rig", rig);
        AllInOneAssets.Set(root.AddComponent<ThumbstickWalk>(), "rig", rig);
        return rig;
    }

    private static void SetHand(LocalRig rig, string field, Transform controllerWrist, Transform feed, HandPoseSource fingers)
    {
        AllInOneAssets.Set(rig, field + ".controllerWrist", controllerWrist);
        AllInOneAssets.Set(rig, field + ".feed", feed);
        AllInOneAssets.Set(rig, field + ".fingers", fingers);
    }

    private static HandPoseSource AddFingers(GameObject go, string name, bool leftSide, Transform trackingSpace)
    {
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        var source = go.AddComponent<HandPoseSource>();
        AllInOneAssets.Set(source, "events", go.GetComponent<XRHandTrackingEvents>());
        AllInOneAssets.Set(source, "leftSide", leftSide);
        AllInOneAssets.Set(source, "trackingSpace", trackingSpace);
        return source;
    }

    private static Realtime BuildRealtime(LocalRig rig, out RealtimeAvatarManager avatars, out RoomConnection connection)
    {
        GameObject go = New("Realtime");
        var realtime = go.AddComponent<Realtime>();
        AllInOneAssets.Set(realtime, "_normcoreAppSettings", AllInOneAssets.Load<NormcoreAppSettings>(AllInOneAssets.AppSettingsGuid));
        AllInOneAssets.Set(realtime, "_joinRoomOnStart", false);
        AllInOneAssets.Set(realtime, "_roomToJoinOnStart", string.Empty);

        avatars = go.AddComponent<RealtimeAvatarManager>();
        AllInOneAssets.Set(avatars, "_localAvatarPrefab", AllInOneAssets.Require<GameObject>(AllInOneAssets.PlayerPath));
        AllInOneAssets.Set(avatars, "_localPlayer.root", rig.SeatRoot);
        AllInOneAssets.Set(avatars, "_localPlayer.head", rig.FeedHead);
        AllInOneAssets.Set(avatars, "_localPlayer.leftHand", rig.FeedLeft);
        AllInOneAssets.Set(avatars, "_localPlayer.rightHand", rig.FeedRight);
        avatars.enabled = false;

        AllInOneAssets.Set(go.AddComponent<SessionClock>(), "realtime", realtime);
        connection = go.AddComponent<RoomConnection>();
        AllInOneAssets.Set(connection, "realtime", realtime);
        return realtime;
    }

    private static void BuildSession(Realtime realtime, StudyScript script, out SharedSession session, out SessionDirector director, out StepPresenter presenter)
    {
        GameObject go = New("Session");
        var view = go.AddComponent<RealtimeView>();
        session = go.AddComponent<SharedSession>();
        AllInOneAssets.Set(session, "script", script);
        director = go.AddComponent<SessionDirector>();
        presenter = go.AddComponent<StepPresenter>();
        AllInOneAssets.Set(view, "_realtime", realtime);
        AllInOneAssets.Set(view, "_viewUUID", SessionViewId);
        AllInOneAssets.Set(view, "_sceneViewPreventOwnershipTakeover", false);
        // The next group in a room starts with a fresh session.
        AllInOneAssets.Set(view, "_sceneViewDestroyWhenLastClientLeaves", true);
        AllInOneAssets.Set(view, "_sceneViewDestroyWhenOwnerOrLastClientLeaves", true);
        AllInOneAssets.Set(view, "_sceneViewDestroyWhenOwnerOrLastClientLeavesMigrated", true);
        AllInOneAssets.RebuildView(view);
        string found = AllInOneAssets.DescribeView(view);
        if (found != "1 SharedSession") throw new InvalidOperationException("Session view: " + found);
    }

    private static void FillBoards(BoardSet boards)
    {
        (BoardId id, string prefab, Vector3 position, float yaw)[] list =
        {
            (BoardId.Task1, "AIO Task 1", new Vector3(0f, BoardHeight, -0.6f), 0f),
            (BoardId.Task2, "AIO Task 2", new Vector3(0f, BoardHeight, -0.6f), 0f),
            (BoardId.Task3, "AIO Task 3", new Vector3(0f, BoardHeight, -0.6f), 0f),
            (BoardId.SurveySelf, "AIO Survey Self", new Vector3(0f, SurveyHeight, -0.6f), 0f),
            (BoardId.SurveyLeft, "AIO Survey Left", new Vector3(-0.545f, SurveyHeight, -0.745f), -30f),
            (BoardId.SurveyRight, "AIO Survey Right", new Vector3(0.546f, SurveyHeight, -0.747f), 30f),
            (BoardId.SurveyPart3, "AIO Survey Part 3", new Vector3(0f, SurveyHeight, -0.6f), 0f),
        };
        var serialized = new SerializedObject(boards);
        SerializedProperty array = serialized.FindProperty("boards");
        array.arraySize = list.Length;
        for (int i = 0; i < list.Length; i++)
        {
            SerializedProperty item = array.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("id").intValue = (int)list[i].id;
            item.FindPropertyRelative("prefab").objectReferenceValue = AllInOneAssets.Require<GameObject>(AllInOneAssets.BoardFolder + list[i].prefab + ".prefab");
            item.FindPropertyRelative("position").vector3Value = list[i].position;
            item.FindPropertyRelative("yaw").floatValue = list[i].yaw;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static MirrorWalls BuildMirrors(GameObject room, SharedSession session, LocalRig rig)
    {
        GameObject go = New("Room");
        go.AddComponent<RoomQuality>();
        var mirrors = go.AddComponent<MirrorWalls>();
        (string mesh, string camera, TriadRole role)[] list =
        {
            ("envExtensionSingle/pCube4/polySurface4", "HexCam1", TriadRole.Leader),
            ("envExtensionSingle/pCube5/polySurface6", "HexCam3", TriadRole.Follower),
            ("envExtensionSingle/pCube3/polySurface2", "HexCam2", TriadRole.Observer),
        };
        var serialized = new SerializedObject(mirrors);
        SerializedProperty array = serialized.FindProperty("walls");
        array.arraySize = list.Length;
        for (int i = 0; i < list.Length; i++)
        {
            SerializedProperty item = array.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("mirror").objectReferenceValue = room.transform.Find(list[i].mesh).GetComponent<Renderer>();
            item.FindPropertyRelative("camera").objectReferenceValue = room.transform.Find(list[i].camera).GetComponent<Camera>();
            item.FindPropertyRelative("role").intValue = (int)list[i].role;
        }
        serialized.FindProperty("session").objectReferenceValue = session;
        serialized.FindProperty("rig").objectReferenceValue = rig;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return mirrors;
    }

    /// <summary>What the panels and the app need.</summary>
    private sealed class Parts
    {
        public AvatarCatalog catalog;
        public StudyScript script;
        public LocalRig rig;
        public RoomConnection connection;
        public RealtimeAvatarManager avatars;
        public SharedSession session;
        public SessionDirector director;
        public StepPresenter presenter;
        public BoardSet boards;
        public PartnerManager partners;
        public MirrorWalls mirrors;
        public RawHandMarkers markers;
        public PreviewFigure preview;
        public GameObject room;

        public StartPanel start;
        public SeatPanel seat;
        public SidePanel side;
        public LinkPanel link;
        public RoomPanel roomPanel;
        public RoleLabels labels;
        public SessionHud hud;
        public RoomMenu menu;
        public OperatorPanel steering;
        public OperatorConsole console;
        public RoomNews news;
        public AllInOneApp app;
    }

    private static void BuildPanels(Parts p)
    {
        GameObject go = New("Panels");
        p.start = go.AddComponent<StartPanel>();
        Wire(p.start, ("catalog", p.catalog), ("script", p.script), ("room", p.connection), ("rig", p.rig));
        p.seat = go.AddComponent<SeatPanel>();
        Wire(p.seat, ("session", p.session), ("room", p.connection), ("rig", p.rig));
        p.labels = go.AddComponent<RoleLabels>();
        Wire(p.labels, ("session", p.session), ("rig", p.rig));
        p.side = go.AddComponent<SidePanel>();
        Wire(p.side, ("session", p.session), ("room", p.connection), ("partners", p.partners), ("presenter", p.presenter),
            ("mirrors", p.mirrors), ("labels", p.labels), ("rig", p.rig));
        p.link = go.AddComponent<LinkPanel>();
        Wire(p.link, ("session", p.session), ("markers", p.markers));
        p.roomPanel = go.AddComponent<RoomPanel>();
        Wire(p.roomPanel, ("session", p.session), ("director", p.director), ("room", p.connection), ("catalog", p.catalog));
        p.menu = go.AddComponent<RoomMenu>();
        p.hud = go.AddComponent<SessionHud>();
        Wire(p.hud, ("session", p.session), ("director", p.director), ("rig", p.rig), ("menu", p.menu));
    }

    private static void BuildOperator(Parts p)
    {
        GameObject go = New("Operator");
        var log = go.AddComponent<MovementLog>();
        Wire(log, ("session", p.session));
        var view = go.AddComponent<OperatorCamera>();
        Wire(view, ("rig", p.rig));
        AllInOneAssets.SetArray(view, "ceiling", p.room.transform.Find("envExtensionSingle/pCylinder2/polySurface10").GetComponent<Renderer>(),
            p.room.transform.Find("LightfromRoom").GetComponent<Renderer>());
        p.steering = go.AddComponent<OperatorPanel>();
        Wire(p.steering, ("session", p.session), ("director", p.director), ("presenter", p.presenter), ("room", p.connection),
            ("link", p.link), ("log", log), ("view", view));
        p.console = go.AddComponent<OperatorConsole>();
        Wire(p.console, ("rig", p.rig), ("session", p.session), ("panel", p.steering), ("view", view), ("log", log));
        Wire(p.menu, ("session", p.session), ("rig", p.rig), ("main", p.side), ("link", p.link), ("room", p.roomPanel), ("steering", p.steering));
    }

    private static void BuildApp(Parts p)
    {
        GameObject go = New("App");
        Wire(go.AddComponent<AvatarCache>(), ("catalog", p.catalog));
        p.news = go.AddComponent<RoomNews>();
        Wire(p.news, ("session", p.session));
        var keeper = go.AddComponent<RoleKeeper>();
        p.app = go.AddComponent<AllInOneApp>();
        Wire(p.app, ("rig", p.rig), ("room", p.connection), ("avatars", p.avatars), ("session", p.session), ("partners", p.partners),
            ("boards", p.boards), ("roleKeeper", keeper), ("preview", p.preview), ("startPanel", p.start), ("seatPanel", p.seat),
            ("menu", p.menu), ("hud", p.hud), ("console", p.console), ("news", p.news),
            ("operatorPrefab", AllInOneAssets.Require<GameObject>(AllInOneAssets.OperatorPath)));
    }

    private static void Connect(Parts p)
    {
        Wire(p.rig.GetComponentInChildren<DesktopBody>().gameObject.AddComponent<DesktopKeys>(), ("app", p.app), ("rig", p.rig),
            ("session", p.session), ("director", p.director), ("boards", p.boards), ("menu", p.menu));
        Wire(p.app.gameObject.AddComponent<AutoPilot>(), ("app", p.app), ("session", p.session), ("director", p.director),
            ("rig", p.rig), ("seatPanel", p.seat));
    }

    private static void Wire(Object target, params (string field, Object value)[] references)
    {
        foreach ((string field, Object value) reference in references) AllInOneAssets.Set(target, reference.field, reference.value);
    }

    private static GameObject New(string name, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject Instance(GameObject prefab, Transform parent, string name)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        return go;
    }
}
