using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DemoKit;
using SocialLeading.AllInOne;
using SocialLeading.AllInOne.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Builds the content of the integrated demo: avatar catalog, study script, boards, and survey panels.</summary>
public static class AllInOneContentBuilder
{
    private const float BoardScale = 0.15f;
    private const string StudyNotice = "Demo: your answers stay on this device. Nothing is uploaded.";

    [MenuItem("Social Leading/All-in-One/1 Rebuild Content")]
    public static void Build()
    {
        BuildAvatars();
        BuildScript();
        BuildBoards();
        AssetDatabase.SaveAssets();
        Debug.Log("AIO content rebuilt.");
    }

    // Avatars ---------------------------------------------------------------------------------------------

    private static void BuildAvatars()
    {
        string thumbnails = AllInOneAssets.Root + "Content/Thumbnails";
        string[] ids = Directory.GetFiles(thumbnails, "*.png").Select(Path.GetFileNameWithoutExtension).ToArray();
        Array.Sort(ids, string.CompareOrdinal);
        if (ids.Length != AvatarCatalog.ExpectedCount) throw new InvalidOperationException($"{ids.Length} thumbnails, expected {AvatarCatalog.ExpectedCount}.");

        var items = new AvatarCatalog.Item[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i];
            var entry = AllInOneAssets.LoadOrCreate<AvatarEntry>($"{AllInOneAssets.Root}Content/Resources/AllInOne/Avatars/{id}.asset");
            entry.id = id;
            entry.masculine = !id.StartsWith("Female", StringComparison.Ordinal);
            entry.prefab = FindAvatarPrefab(id);
            EditorUtility.SetDirty(entry);
            items[i] = new AvatarCatalog.Item
            {
                id = id,
                resourcePath = "AllInOne/Avatars/" + id,
                masculine = entry.masculine,
                thumbnail = ImportThumbnail($"{thumbnails}/{id}.png"),
            };
        }
        var catalog = AllInOneAssets.LoadOrCreate<AvatarCatalog>(AllInOneAssets.CatalogPath);
        catalog.items = items;
        EditorUtility.SetDirty(catalog);
    }

    private static GameObject FindAvatarPrefab(string id)
    {
        foreach (string guid in AssetDatabase.FindAssets(id + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == id) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        throw new FileNotFoundException("Avatar prefab not found: " + id);
    }

    private static Texture2D ImportThumbnail(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.maxTextureSize != 256 || importer.textureType != TextureImporterType.Default || importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 256;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = 256, format = TextureImporterFormat.ASTC_6x6,
            });
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Script ----------------------------------------------------------------------------------------------

    private static void BuildScript()
    {
        var script = AllInOneAssets.LoadOrCreate<StudyScript>(AllInOneAssets.ScriptPath);
        script.steps = StudyScriptText.Rows.Select((row, i) => new StudyStep
        {
            id = "step" + (i + 1).ToString("00"),
            title = row.title,
            clip = AllInOneAssets.Load<AudioClip>(row.clipGuid),
            captions = StudyScriptText.Captions(row.narration, AllInOneAssets.Load<AudioClip>(row.clipGuid).length),
            userHint = row.hint,
            readyHint = row.ready.Length > 0 ? row.hint + " " + row.ready : string.Empty,
            boards = row.boards,
            window = row.window,
            windowIncludesClip = row.windowIncludesClip,
            rule = row.rule,
            minHold = row.minHold,
            done = row.done,
            earlyFinishTarget = row.earlyTarget,
            countdownLabel = row.countdown,
            countdownGroup = row.group,
            partnerDoneDelay = row.partnerDelay,
            mirrorsForced = row.mirrors,
        }).ToArray();
        EditorUtility.SetDirty(script);
    }

    // Boards ----------------------------------------------------------------------------------------------

    private static void BuildBoards()
    {
        Task("23087b6dd92a9b244a550b6f6587ed44", "AIO Task 1", "task1", null);
        Task("c1c628118b89f2e43b0fcbd0b5141270", "AIO Task 2", "task2", root => AddVariants(root, VariantBoard.Kind.Perspective, ("P", "P-1"), ("S", "S-1"), ("I", "I-1")));
        Task("3ab37d4fce3fb5140ae6c8ed32f6d327", "AIO Task 3", "task3", root => AddVariants(root, VariantBoard.Kind.Negotiation, ("S", "S"), ("B", "B"), ("M", "M")));

        const string personality = "69ea2148b501ea54f9c30263134663a6";
        Survey(personality, "AIO Survey Self", "self", SurveyKind.Personality, null);
        Survey(personality, "AIO Survey Left", "left", SurveyKind.Personality, root => AskAbout(root, "left"));
        Survey(personality, "AIO Survey Right", "right", SurveyKind.Personality, root => AskAbout(root, "right"));
        Survey("7286226b792a3a84dba7a3e49833c2f6", "AIO Survey Part 3", "part3", SurveyKind.Relations, null);
    }

    private static void Task(string guid, string name, string id, Action<GameObject> change)
    {
        GameObject root = OpenBoard(guid, name);
        change?.Invoke(root);
        DemoPanel.Adopt(root, "board-" + id);
        CloseBoard(root, name);
    }

    /// <summary>Opens a copy of an original board without its scripts. Paper, texts, and sliders stay as they are.</summary>
    private static GameObject OpenBoard(string guid, string name)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GUIDToAssetPath(guid));
        root.name = name;
        AllInOneAssets.RemoveByName(root, "CanvasTimeReveal", "CanvasTimeRevealTask3", "LikertTouchOption", "SurveyConfirmButton",
            "SurveyConfirmButtonPart3", "SplitUI", "DebateUI");
        AllInOneAssets.Remove<GraphicRaycaster>(root);

        // The paper of the survey panels hangs above the centre of their canvas. Panels need it in the centre.
        var paper = (RectTransform)root.transform.Find("Panel");
        // The original paper is almost clear. Against mirrors and moving people it is hard to read.
        var paperImage = paper.GetComponent<Image>();
        paperImage.color = new Color(paperImage.color.r, paperImage.color.g, paperImage.color.b, 0.94f);
        float shift = paper.anchoredPosition.y;
        foreach (RectTransform child in root.transform) child.anchoredPosition3D -= new Vector3(0f, shift, 0f);

        var rect = (RectTransform)root.transform;
        rect.anchoredPosition3D = Vector3.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one * BoardScale;
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        return root;
    }

    private static void CloseBoard(GameObject root, string name)
    {
        int missing = root.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        if (missing > 0) throw new InvalidOperationException($"{name} has {missing} missing scripts.");
        AllInOneAssets.SavePrefab(root, AllInOneAssets.BoardFolder + name + ".prefab");
        PrefabUtility.UnloadPrefabContents(root);
    }

    /// <summary>The overlays with a 2 in their name are copies of those with a 1 and stay hidden.</summary>
    private static void AddVariants(GameObject root, VariantBoard.Kind kind, params (string letter, string child)[] parts)
    {
        var variant = root.AddComponent<VariantBoard>();
        var serialized = new SerializedObject(variant);
        serialized.FindProperty("kind").intValue = (int)kind;
        SerializedProperty list = serialized.FindProperty("parts");
        list.arraySize = parts.Length;
        for (int i = 0; i < parts.Length; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("letter").stringValue = parts[i].letter;
            item.FindPropertyRelative("target").objectReferenceValue = root.transform.Find(parts[i].child).gameObject;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The texts that the original scenes use for the panels about the partners.</summary>
    private static void AskAbout(GameObject root, string side)
    {
        root.transform.Find("Question").GetComponent<TMP_Text>().text =
            $"How do you perceive and describe his/her (person on your {side}) role and performance during the interaction?";
        var line = (RectTransform)root.transform.Find("Line");
        line.GetComponent<TMP_Text>().text = new string('\u2014', 6);
        line.anchoredPosition = new Vector2(1.023f, line.anchoredPosition.y);
    }

    private static void Survey(string guid, string name, string id, SurveyKind kind, Action<GameObject> change)
    {
        GameObject root = OpenBoard(guid, name);
        change?.Invoke(root);
        AllInOneAssets.Remove<Rigidbody>(root);
        AllInOneAssets.Remove<Collider>(root);
        DemoPanel.Adopt(root, "survey-" + id);

        var panel = root.AddComponent<SurveyPanel>();
        Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
        var rows = new Object[sliders.Length];
        for (int i = 0; i < sliders.Length; i++)
        {
            sliders[i].interactable = false;
            sliders[i].transition = Selectable.Transition.None;
            rows[i] = sliders[i].transform.Find("Background").GetComponent<Graphic>();
            AddOptions(panel, sliders[i], i, kind);
        }

        Transform confirm = root.transform.Find("Confirm");
        var picture = confirm.GetComponent<Image>();
        picture.sprite = ConfirmPicture(picture.sprite);
        Vector3 scale = confirm.lossyScale;
        RectTransform spot = AddSpot(confirm, new Vector2(21f, 14f), out Image light);
        // The button image is scaled unevenly. The target keeps a depth of about a centimetre.
        spot.localScale = new Vector3(1f, 1f, 0.001f / Mathf.Max(1e-5f, scale.z));
        DemoTarget confirmTarget = DemoTarget.Add(spot, "confirm", light);

        AllInOneAssets.Set(panel, "panelId", id);
        AllInOneAssets.Set(panel, "kind", kind);
        AllInOneAssets.SetArray(panel, "sliders", sliders.Cast<Object>().ToArray());
        AllInOneAssets.SetArray(panel, "rows", rows);
        AllInOneAssets.Set(panel, "confirm", confirmTarget);
        AllInOneAssets.Set(panel, "notice", AddNotice(root, (RectTransform)confirm));
        CloseBoard(root, name);
    }

    /// <summary>The original picture of the button, smaller and with mip maps: without them it flickers at reading distance.</summary>
    private static Sprite ConfirmPicture(Sprite original)
    {
        const string path = AllInOneAssets.Root + "Content/ConfirmButton.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
        {
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = 512;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.SaveAndReimport();
        }
        return AllInOneAssets.Require<Sprite>(path);
    }

    private static void AddOptions(SurveyPanel panel, Slider slider, int item, SurveyKind kind)
    {
        foreach (Transform box in slider.GetComponentsInChildren<Transform>(true))
        {
            Match match = Regex.Match(box.name, @"^Fill (-?\d+)$");
            if (!match.Success) continue;
            int value = int.Parse(match.Groups[1].Value);
            // The original boxes are small for a ray. The sensitive areas fill the space between the rows.
            bool personality = kind == SurveyKind.Personality;
            RectTransform spot = AddSpot(box, personality ? new Vector2(60f, 24f) : new Vector2(50f, 40f), out Image light);
            light.rectTransform.sizeDelta = personality ? new Vector2(24f, 13f) : new Vector2(24f, 17f);
            DemoTarget.Add(spot, $"q{item + 1}.{value}", light);
            var option = spot.gameObject.AddComponent<SurveyOption>();
            AllInOneAssets.Set(option, "panel", panel);
            AllInOneAssets.Set(option, "item", item);
            AllInOneAssets.Set(option, "value", value);
        }
    }

    /// <summary>A rectangle in the middle of a box, with a tint that shows when a pointer is on it.</summary>
    private static RectTransform AddSpot(Transform parent, Vector2 size, out Image light)
    {
        RectTransform rect = AddRect("Hit", parent, size);
        light = AddRect("Light", rect, size).gameObject.AddComponent<Image>();
        light.color = Color.clear;
        light.raycastTarget = false;
        return rect;
    }

    private static RectTransform AddRect(string name, Transform parent, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        return rect;
    }

    /// <summary>A line below Confirm. The paper grows by the space it needs, equally above and below, so it stays where it is.</summary>
    private static TMP_Text AddNotice(GameObject root, RectTransform confirm)
    {
        const float lineHeight = 0.16f, margin = 0.1f;
        TMP_Text sample = root.GetComponentsInChildren<TMP_Text>(true).First();
        var go = new GameObject("Notice", typeof(RectTransform)) { layer = root.layer };
        var rect = (RectTransform)go.transform;
        rect.SetParent(root.transform, false);
        var paper = (RectTransform)root.transform;
        rect.sizeDelta = new Vector2(paper.rect.width - 0.2f, lineHeight);
        rect.anchoredPosition = confirm.anchoredPosition + new Vector2(0f, -0.19f);
        float needed = 2f * (Mathf.Abs(rect.anchoredPosition.y) + 0.5f * lineHeight + margin);
        paper.sizeDelta = new Vector2(paper.sizeDelta.x, Mathf.Max(paper.sizeDelta.y, needed));
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = sample.font;
        text.fontSize = 0.1f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.118f, 0.137f, 0.161f, 0.85f);
        text.raycastTarget = false;
        text.text = StudyNotice;
        return text;
    }
}
