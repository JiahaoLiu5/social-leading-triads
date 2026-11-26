using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Normal.Realtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>Paths, asset ids, and helpers of the builders. Assets are found by id, so folders may move.</summary>
    internal static class AllInOneAssets
    {
        public const string Root = "Assets/For Demo/AllInOne/";
        public const string ScenePath = "Assets/For Demo/Scenes/AllInOne.unity";
        public const string CatalogPath = Root + "Content/AvatarCatalog.asset";
        public const string ScriptPath = Root + "Content/StudyScript.asset";
        public const string PlayerPath = Root + "Prefabs/Resources/AllInOne Player.prefab";
        public const string OperatorPath = Root + "Prefabs/Resources/AllInOne Operator.prefab";
        public const string PartnerPath = Root + "Prefabs/AllInOne Partner.prefab";
        public const string PreviewPath = Root + "Prefabs/AllInOne Preview Figure.prefab";
        public const string BoardFolder = Root + "Prefabs/Boards/";
        public const string DiscPath = Root + "Content/Disc.mat";
        public const string MarkerPath = Root + "Content/Marker.mat";

        public const string RoomGuid = "1f2054cf5f66d2b4e825b26e88cc2b14";
        public const string NetworkAvatarGuid = "b4d2b195881e83f832e9a7b30308feab";
        public const string XrOriginGuid = "98d1f6909e88406872979bffe397f146";
        public const string InteractionManagerGuid = "b80126be44b00bd4ab2920dc7d315b24";
        public const string FeminineRigGuid = "670b799dda2e9c84d930a9788ac0f2ec";
        public const string MasculineRigGuid = "8cc7a03a536145341913ac04cbf9fcf2";
        public const string AppSettingsGuid = "9fcd008455597417daf1950bc72c9643";

        public static T Load<T>(string guid) where T : Object
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Asset {guid} ({typeof(T).Name}) is missing. Path: '{path}'.");
            return asset;
        }

        public static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("Asset is missing: " + path + ". Rebuild the content first.");
            return asset;
        }

        public static Avatar LoadHumanoid(string guid) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Avatar>().First();

        /// <summary>Loads a ScriptableObject or creates it, so that rebuilding keeps its id.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            MakeFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static Material LoadOrCreateMaterial(string path, string shader, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader)) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static void MakeFolder(string folder)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            MakeFolder(Path.GetDirectoryName(folder));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
        }

        public static void SavePrefab(GameObject root, string path)
        {
            MakeFolder(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) throw new InvalidOperationException("The prefab could not be saved: " + path);
        }

        /// <summary>Sets a serialized field, also a private one. Path as in the Inspector's debug mode.</summary>
        public static void Set(Object target, string property, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty p = serialized.FindProperty(property);
            if (p == null) throw new MissingFieldException(target.GetType().Name, property);
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case Object o: p.objectReferenceValue = o; break;
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                case Vector3 v: p.vector3Value = v; break;
                case Enum e: p.intValue = Convert.ToInt32(e); break;
                default: throw new ArgumentException("Unsupported value for " + property);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string property, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty p = serialized.FindProperty(property);
            if (p == null) throw new MissingFieldException(target.GetType().Name, property);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Remove<T>(GameObject root) where T : Component
        {
            foreach (T c in root.GetComponentsInChildren<T>(true)) Object.DestroyImmediate(c);
        }

        /// <summary>Removes components of assemblies that this one cannot reference.</summary>
        public static void RemoveByName(GameObject root, params string[] typeNames)
        {
            foreach (MonoBehaviour c in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (c != null && typeNames.Contains(c.GetType().Name)) Object.DestroyImmediate(c);
        }

        public static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            throw new InvalidOperationException($"'{name}' is missing below '{root.name}'.");
        }

        /// <summary>
        /// Registers the synced components of a view. Components that are added from code are not registered by
        /// themselves; the method that the Inspector uses is private.
        /// </summary>
        public static void RebuildView(RealtimeView view)
        {
            MethodInfo rebuild = typeof(RealtimeView).GetMethod("RebuildRealtimeGraph", BindingFlags.NonPublic | BindingFlags.Instance);
            if (rebuild == null) throw new MissingMethodException("RealtimeView.RebuildRealtimeGraph");
            rebuild.Invoke(view, null);
        }

        /// <summary>The ids and types of a view, for example "1 RealtimeAvatar, 2 RealtimeTransform".</summary>
        public static string DescribeView(RealtimeView view, string property = "_components")
        {
            SerializedProperty list = new SerializedObject(view).FindProperty(property);
            var parts = new string[list.arraySize];
            for (int i = 0; i < parts.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                Object component = item.FindPropertyRelative("component").objectReferenceValue;
                string name = component == null ? "missing" : component is RealtimeView v ? v.name : component.GetType().Name;
                parts[i] = item.FindPropertyRelative("componentID").intValue + " " + name;
            }
            return string.Join(", ", parts);
        }
    }
}
