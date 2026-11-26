using System;
using System.Linq;
using Normal.Realtime;
using SocialLeading.AllInOne;
using SocialLeading.AllInOne.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using Object = UnityEngine.Object;

/// <summary>Builds the networked player, the operator, the simulated partner, and the preview figure from the cleaned network avatar.</summary>
public static class AllInOnePrefabBuilder
{
    private const string RigName = "RPM_New_Rig_JHL";

    [MenuItem("Social Leading/All-in-One/2 Rebuild Prefabs")]
    public static void Build()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GUIDToAssetPath(AllInOneAssets.NetworkAvatarGuid));
        try
        {
            BuildPlayer(root);
            AllInOneAssets.SavePrefab(root, AllInOneAssets.PlayerPath);
            BuildPartner(root);
            AllInOneAssets.SavePrefab(root, AllInOneAssets.PartnerPath);
            BuildPreview(root);
            AllInOneAssets.SavePrefab(root, AllInOneAssets.PreviewPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        BuildOperator();
        AssetDatabase.SaveAssets();
        Debug.Log("AIO prefabs rebuilt.");
    }

    private static void BuildPlayer(GameObject root)
    {
        root.name = "AllInOne Player";
        root.tag = "Untagged";
        GameObject rig = Unpack(root, RigName);
        GameObject loader = Unpack(root, "AvatarLoader");

        AllInOneAssets.Remove<SetCameraParent>(root);
        AllInOneAssets.Remove<LocalFollowSystem>(root);
        AllInOneAssets.Remove<NormcoreMouthDriverNew>(root);
        AllInOneAssets.Remove<HandBoneUpdater>(root);
        AllInOneAssets.Remove<IKTargetFollowVRRig>(root);
        AllInOneAssets.Remove<BoneRenderer>(root);
        AllInOneAssets.Remove<EyeAnimationHandlerNew>(root);
        foreach (SlowFollowSystem slow in root.GetComponentsInChildren<SlowFollowSystem>(true))
            if (slow.name.EndsWith("Modulated", StringComparison.Ordinal)) Object.DestroyImmediate(slow);
        Object.DestroyImmediate(loader);
        Object.DestroyImmediate(root.transform.Find("Head Modulated/Camera Object").gameObject);
        foreach (Transform t in rig.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Renderer_", StringComparison.Ordinal) || t.name == "Collider").ToArray())
            Object.DestroyImmediate(t.gameObject);
        AllInOneAssets.Remove<Collider>(rig);

        Transform head = root.transform.Find("Head"), left = root.transform.Find("Left Hand"), right = root.transform.Find("Right Hand");
        Transform headShown = root.transform.Find("Head Modulated"), leftShown = root.transform.Find("Left Hand Modulated"), rightShown = root.transform.Find("Right Hand Modulated");

        var link = root.GetComponent<GetPartnerTransform>();
        link.useExplicitSource = true;
        link.linkEnabled = false;
        SetUpModulators(root);

        AvatarDresser dresser = AddDresser(rig);
        AddBody(rig, headShown, leftShown, rightShown);
        var fingers = rig.AddComponent<FingerRig>();
        AllInOneAssets.Set(fingers, "leftHandBone", AllInOneAssets.FindDeep(rig.transform, "LeftHand"));
        AllInOneAssets.Set(fingers, "rightHandBone", AllInOneAssets.FindDeep(rig.transform, "RightHand"));

        var player = root.AddComponent<TriadPlayer>();
        player.head = head;
        player.leftHand = left;
        player.rightHand = right;
        player.headModulated = headShown;
        player.leftModulated = leftShown;
        player.rightModulated = rightShown;
        player.link = link;
        player.applier = root.AddComponent<LinkApplier>();
        player.dresser = dresser;
        player.fingers = fingers;

        // PlayerStateSync enables the voice in online rooms. Enabled from the start it would open the microphone offline.
        var voice = head.GetComponent<RealtimeAvatarVoice>();
        voice.enabled = false;
        var mouth = head.gameObject.AddComponent<MouthDriver>();
        AllInOneAssets.Set(mouth, "dresser", dresser);
        AllInOneAssets.Set(mouth, "voice", voice);
        var audio = head.GetComponent<AudioSource>();
        audio.spatialBlend = 1f;
        audio.minDistance = 1f;
        audio.maxDistance = 12f;
        audio.rolloffMode = AudioRolloffMode.Logarithmic;
        audio.spread = 0f;
        audio.dopplerLevel = 0f;

        var state = root.AddComponent<PlayerStateSync>();
        AllInOneAssets.Set(state, "voice", voice);
        AllInOneAssets.Set(root.AddComponent<FingerSync>(), "rig", fingers);

        var view = root.GetComponent<RealtimeView>();
        AllInOneAssets.RebuildView(view);
        Expect(view, "_components", "1 RealtimeAvatar, 2 RealtimeTransform, 3 PlayerStateSync, 4 FingerSync");
        Expect(view, "_childViews", "1 Left Hand, 2 Right Hand, 3 Head");
        string[] order = { "Head", "Left Hand", "Right Hand", "Head Partner", "Left Hand Partner", "Right Hand Partner" };
        for (int i = 0; i < order.Length; i++)
            if (root.transform.GetChild(i).name != order[i]) throw new InvalidOperationException("The child order of the player has changed.");
    }

    /// <summary>Links that change live need fading offsets, limits, and the opposite hand for mirroring.</summary>
    private static void SetUpModulators(GameObject root)
    {
        foreach (HeadAddedFollowSystem m in root.GetComponentsInChildren<HeadAddedFollowSystem>(true))
        {
            m.releaseTime = 0.4f;
            m.ignoreAboveSpeed = 6f;
            m.maxOffset = 0.6f;
        }
        foreach (HandAddedFollowSystem m in root.GetComponentsInChildren<HandAddedFollowSystem>(true)) m.maxOffset = 0.5f;
        foreach (HandMixedFollowSystem m in root.GetComponentsInChildren<HandMixedFollowSystem>(true))
            m.mirrorPartnerHand = root.transform.Find(m.name.StartsWith("Left", StringComparison.Ordinal) ? "Right Hand Partner Slow" : "Left Hand Partner Slow");
    }

    private static AvatarDresser AddDresser(GameObject rig)
    {
        var dresser = rig.AddComponent<AvatarDresser>();
        var animator = rig.GetComponent<Animator>();
        // The meshes are created at run time, so the Animator does not know when it is visible. Mirrors show everybody anyway.
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        AllInOneAssets.Set(dresser, "animator", animator);
        AllInOneAssets.Set(dresser, "rigBuilder", rig.GetComponent<RigBuilder>());
        AllInOneAssets.Set(dresser, "armature", rig.transform.Find("Armature"));
        AllInOneAssets.Set(dresser, "masculineRig", AllInOneAssets.LoadHumanoid(AllInOneAssets.MasculineRigGuid));
        AllInOneAssets.Set(dresser, "feminineRig", AllInOneAssets.LoadHumanoid(AllInOneAssets.FeminineRigGuid));
        return dresser;
    }

    private static void AddBody(GameObject rig, Transform head, Transform left, Transform right)
    {
        var body = rig.AddComponent<BodyDriver>();
        body.head = head;
        body.leftHand = left;
        body.rightHand = right;
        body.headTarget = AllInOneAssets.FindDeep(rig.transform, "Head Target");
        body.leftTarget = AllInOneAssets.FindDeep(rig.transform, "Left Arm IK_target");
        body.rightTarget = AllInOneAssets.FindDeep(rig.transform, "Right Arm IK_target");
        body.feet = rig.GetComponentsInChildren<IKFootSolver>(true);
    }

    /// <summary>The player without anything that needs a network.</summary>
    private static void BuildPartner(GameObject root)
    {
        root.name = "AllInOne Partner";
        AllInOneAssets.Remove<FingerSync>(root);
        AllInOneAssets.Remove<PlayerStateSync>(root);
        AllInOneAssets.Remove<RealtimeAvatarVoice>(root);
        AllInOneAssets.Remove<RealtimeAvatar>(root);
        AllInOneAssets.Remove<RealtimeTransform>(root);
        AllInOneAssets.Remove<RealtimeView>(root);
        AllInOneAssets.Remove<AudioSource>(root);
        var partner = root.AddComponent<SimulatedPartner>();
        AllInOneAssets.Set(partner, "player", root.GetComponent<TriadPlayer>());
        AllInOneAssets.Set(partner, "mouth", root.GetComponentInChildren<MouthDriver>(true));
    }

    /// <summary>The partner without links: raw pose and body only.</summary>
    private static void BuildPreview(GameObject root)
    {
        root.name = "AllInOne Preview Figure";
        AllInOneAssets.Remove<SimulatedPartner>(root);
        AllInOneAssets.Remove<TriadPlayer>(root);
        AllInOneAssets.Remove<LinkApplier>(root);
        AllInOneAssets.Remove<MouthDriver>(root);
        AllInOneAssets.Remove<FingerRig>(root);
        AllInOneAssets.Remove<GetPartnerTransform>(root);
        foreach (Transform child in root.transform.Cast<Transform>().ToArray())
            if (child.name.Contains("Partner") || child.name.Contains("Modulated")) Object.DestroyImmediate(child.gameObject);

        Transform rig = root.transform.Find(RigName);
        var body = rig.GetComponent<BodyDriver>();
        body.head = root.transform.Find("Head");
        body.leftHand = root.transform.Find("Left Hand");
        body.rightHand = root.transform.Find("Right Hand");

        var preview = root.AddComponent<PreviewFigure>();
        AllInOneAssets.Set(preview, "head", body.head);
        AllInOneAssets.Set(preview, "leftHand", body.leftHand);
        AllInOneAssets.Set(preview, "rightHand", body.rightHand);
        AllInOneAssets.Set(preview, "dresser", rig.GetComponent<AvatarDresser>());
        AddDisc(root.transform);
    }

    private static void AddDisc(Transform parent)
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(disc.GetComponent<Collider>());
        disc.name = "Disc";
        disc.transform.SetParent(parent, false);
        disc.transform.localPosition = new Vector3(0f, SeatMap.FloorHeight + 0.006f, 0f);
        disc.transform.localScale = new Vector3(0.75f, 0.006f, 0.75f);
        Material material = AllInOneAssets.LoadOrCreateMaterial(AllInOneAssets.DiscPath, "Standard", new Color(0.96f, 0.93f, 0.89f));
        material.SetFloat("_Glossiness", 0.1f);
        disc.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void BuildOperator()
    {
        var root = new GameObject("AllInOne Operator");
        try
        {
            var view = root.AddComponent<RealtimeView>();
            root.AddComponent<TriadPlayer>();
            var state = root.AddComponent<PlayerStateSync>();

            var mouth = new GameObject("Voice");
            mouth.transform.SetParent(root.transform, false);
            var voiceView = mouth.AddComponent<RealtimeView>();
            var voice = mouth.AddComponent<RealtimeAvatarVoice>();
            voice.enabled = false;
            var audio = mouth.AddComponent<AudioSource>();
            audio.spatialBlend = 0f;
            AllInOneAssets.Set(state, "voice", voice);
            AllInOneAssets.Set(state, "pushToTalk", true);

            AllInOneAssets.RebuildView(voiceView);
            AllInOneAssets.RebuildView(view);
            Expect(view, "_components", "1 PlayerStateSync");
            Expect(view, "_childViews", "1 Voice");
            Expect(voiceView, "_components", "1 RealtimeAvatarVoice");
            AllInOneAssets.SavePrefab(root, AllInOneAssets.OperatorPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject Unpack(GameObject root, string child)
    {
        GameObject go = root.transform.Find(child).gameObject;
        if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        return go;
    }

    private static void Expect(RealtimeView view, string property, string expected)
    {
        string found = AllInOneAssets.DescribeView(view, property);
        if (found != expected) throw new InvalidOperationException($"{view.name} {property}: '{found}', expected '{expected}'.");
    }
}
