using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DemoKit;
using Normal;
using Normal.Realtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>
    /// The checks of the smoke test. This file has the order of the parts and the helpers; the parts are in the other
    /// files of the class. Time runs in frames of 1/60 s, whatever the machine does.
    /// </summary>
    internal static partial class AllInOneSmokeSteps
    {
        private const int FrameRate = 60;

        /// <summary>Folders of the test. Nothing outside of them is ever deleted.</summary>
        private const string LogFolder = "AllInOneSmokeLog";
        private const string AnswerFolder = "AllInOneSmokeAnswers";

        /// <summary>Messages of a machine without headset and microphone.</summary>
        // "Cancelling DisplayDialog": in batch mode Unity closes dialogs of packages, such as Normcore's update notice in a fresh clone, and logs it as an error.
        private static readonly string[] Expected = { "XR", "OpenXR", "Failed to connect to default microphone device", "Cancelling DisplayDialog" };

        /// <summary>Anything that looks like a key must not appear in results or messages.</summary>
        private static readonly Regex KeyShape = new Regex("[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}|sk-[A-Za-z0-9]{16}");

        private static readonly StringBuilder log = new StringBuilder();
        private static readonly List<GameObject> fakes = new List<GameObject>();
        private static AllInOneApp app;
        private static SharedSession session;
        private static SessionDirector director;
        private static StepPresenter presenter;
        private static BoardSet boards;
        private static PartnerManager partners;
        private static MirrorWalls mirrors;
        private static MovementLog movementLog;
        private static LocalRig rig;
        private static SidePanel side;
        private static LinkPanel link;
        private static RoomPanel roomPanel;
        private static SeatPanel seatPanel;
        private static OperatorPanel steering;
        private static OperatorCamera operatorView;
        private static RoomMenu menu;
        private static SessionHud hud;
        private static string folder;
        private static string[] only = Array.Empty<string>();
        private static int checks;
        private static int drawCalls;
        private static int triangles;
        private static Action pending;
        private static MonoBehaviour runner;

        public static bool IsDone { get; private set; }

        public static List<string> Failures { get; } = new List<string>();

        public static void Begin(AllInOneApp target, string output, string[] parts)
        {
            only = parts;
            FindParts(target);
            folder = output;
            Directory.CreateDirectory(folder);
            LocalAnswerStore.Folder = Path.Combine(Path.GetTempPath(), AnswerFolder);
            LocalChoice.VoiceOff = true;
            UseTestKey(string.Empty);
            Time.captureFramerate = FrameRate;
            Application.logMessageReceived += OnLog;
            IsDone = false;
            Failures.Clear();
            log.Clear();
            checks = 0;
            // The scene is loaded again in one of the parts.
            runner = new GameObject("Smoke Runner").AddComponent<LayoutElement>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(Guarded(All()));
        }

        /// <summary>The objects of the scene that the checks use.</summary>
        private static void FindParts(AllInOneApp target)
        {
            app = target;
            session = app.Session;
            director = Object.FindObjectOfType<SessionDirector>();
            presenter = Object.FindObjectOfType<StepPresenter>();
            boards = Object.FindObjectOfType<BoardSet>();
            partners = Object.FindObjectOfType<PartnerManager>();
            mirrors = Object.FindObjectOfType<MirrorWalls>();
            movementLog = Object.FindObjectOfType<MovementLog>();
            movementLog.Folder = LogFolder;
            side = Object.FindObjectOfType<SidePanel>();
            link = Object.FindObjectOfType<LinkPanel>();
            roomPanel = Object.FindObjectOfType<RoomPanel>();
            seatPanel = Object.FindObjectOfType<SeatPanel>();
            steering = Object.FindObjectOfType<OperatorPanel>();
            operatorView = Object.FindObjectOfType<OperatorCamera>();
            menu = Object.FindObjectOfType<RoomMenu>();
            hud = Object.FindObjectOfType<SessionHud>();
            rig = LocalRig.Instance;
            rig.ViewCamera.aspect = 16f / 9f;
        }

        public static void Fail(string message)
        {
            Failures.Add(message);
            log.AppendLine("FAILED  " + message);
            Debug.Log("AIO FAILED " + message);
        }

        /// <summary>Cleans up and writes the result. Returns it as text.</summary>
        public static string End()
        {
            Application.logMessageReceived -= OnLog;
            Time.captureFramerate = 0;
            foreach (string used in new[] { Path.Combine(Path.GetTempPath(), AnswerFolder), Path.Combine(Application.persistentDataPath, LogFolder) })
                if (Directory.Exists(used)) Directory.Delete(used, true);
            if (KeyShape.IsMatch(log.ToString())) Fail("the result contains something with the shape of a key");
            string failures = string.Join(", ", Failures.Select(f => "\"" + f.Replace("\\", "/").Replace("\"", "'") + "\""));
            string text = $"{{\n  \"passed\": {(Failures.Count == 0 ? "true" : "false")},\n  \"checks\": {checks},\n  \"failures\": [{failures}]\n}}\n";
            File.WriteAllText(Path.Combine(folder, "result.json"), text);
            File.WriteAllText(Path.Combine(folder, "log.txt"), log.ToString());
            return log + text;
        }

        private static IEnumerator All()
        {
            yield return Until(() => app.Current == AllInOneApp.State.Lobby, 10f, "the lobby opens");
            rig.Desktop.Rig.UserControl = false;
            (string name, Func<IEnumerator> run)[] parts =
            {
                ("assets", Assets), ("start", StartPanelPages), ("reach", Reachability), ("dress", Dressing), ("seat", SeatChoice),
                ("solo", SoloSeats), ("links", Links), ("position", PositionChannel), ("room", InsideTheRoom), ("session", FullSession),
                ("rules", EarlyFinishAndRepeat), ("survey", Surveys), ("alone", AloneWithOperatorSteps), ("operator", OperatorMode),
                ("log", Recording), ("leave", LeaveAndReturn), ("return", ReturnAfterLoss), ("people", PeopleComeAndGo),
                ("hurry", HastyInput), ("slow", SlowFrames), ("cost", Cost), ("key", KeyHandling), ("reload", SceneReload),
            };
            foreach ((string name, Func<IEnumerator> run) part in parts)
            {
                if (only.Length > 0 && !only.Contains(part.name)) continue;
                log.AppendLine("part    " + part.name);
                yield return part.run();
            }
        }

        // Moving around ---------------------------------------------------------------------------------------

        private static IEnumerator Join(TriadRole role, Experience experience, Pace pace = Pace.StudyTiming, int avatar = 0, Director steps = Director.Automatic)
        {
            LocalChoice.WantedRole = role;
            LocalChoice.Experience = experience;
            LocalChoice.Director = steps;
            LocalChoice.Pace = pace;
            LocalChoice.AvatarId = avatar;
            app.Join(JoinMode.Solo);
            yield return Until(() => app.Current == AllInOneApp.State.InRoom && Roster.Local != null && (!role.HasSeat() || Roster.Local.Role == role), 5f, "joining as " + role);
            yield return Until(() => Roster.All.Count == 3 && Roster.All.All(p => p.dresser.CurrentId != null), 10f, "three dressed people");
        }

        private static IEnumerator Leave()
        {
            app.Leave();
            yield return Until(() => app.Current == AllInOneApp.State.Lobby && Roster.All.Count == 0, 5f, "leaving");
            yield return Seconds(0.2f);
        }

        /// <summary>The operator starts the steps through the panel, or everybody presses Ready.</summary>
        private static IEnumerator StartSession()
        {
            // A step that has just begun takes back what was pressed before.
            yield return Seconds(0.1f);
            yield return Until(() => director.CanPressReady, 3f, "Ready is offered");
            director.PressReady();
            yield return Until(() => session.Step == 1, 4f, "the session starts");
            yield return Seconds(0.2f);
        }

        private static IEnumerator GoTo(int step, float seconds = 0.4f)
        {
            Check(session.GoTo(step), "go to step " + step);
            yield return Seconds(seconds);
        }

        private static float Clip(int step) => session.Script.Get(step).ClipLength;

        private static void Motion(DemoDesktopRig.Motion motion) => rig.Desktop.Rig.CurrentMotion = motion;

        /// <summary>Somebody else in the room, as the network would show them.</summary>
        private static TriadPlayer Fake(int clientId, TriadRole role, string userKey = "", int connection = 1)
        {
            var go = new GameObject("Fake " + clientId);
            fakes.Add(go);
            var player = go.AddComponent<TriadPlayer>();
            PlayerState state = PlayerState.Nobody;
            state.role = role;
            state.avatarId = 3 * clientId;
            state.userKey = userKey;
            state.connection = connection;
            player.SetIdentity(clientId, false, false);
            player.Apply(state);
            return player;
        }

        private static void RemoveFakes()
        {
            foreach (GameObject go in fakes) Object.DestroyImmediate(go);
            fakes.Clear();
        }

        /// <summary>
        /// The smoke test never uses the key of the project. Settings without a key take its place, or settings with a
        /// meaningless text to see the panel of a project with a key.
        /// </summary>
        private static void UseTestKey(string key) => app.Room.Realtime.normcoreAppSettings = NormcoreAppSettings.CreateInstance(key);

        // Helpers ---------------------------------------------------------------------------------------------

        private static void Check(bool ok, string what)
        {
            checks++;
            if (ok) log.AppendLine("ok      " + what);
            else Fail(what);
        }

        private static void Near(float value, float expected, float tolerance, string what) =>
            Check(Mathf.Abs(value - expected) <= tolerance, $"{what} ({value:0.###}, expected {expected:0.###} +- {tolerance:0.###})");

        private static void Click(string id, string what) => Check(DemoUi.Click(id), what + " (" + id + ")");

        /// <summary>No text of the panel is cut off or leaves it.</summary>
        private static void Sound(DemoPanel panel)
        {
            List<string> bad = DemoUi.FindOverflow(panel);
            Check(bad.Count == 0, $"layout of panel '{panel.Id}'" + (bad.Count > 0 ? ": " + string.Join("; ", bad) : string.Empty));
        }

        /// <summary>All these widgets exist on the panel.</summary>
        private static void Has(string panel, params string[] ids)
        {
            foreach (string id in ids)
                if (DemoUi.Get<DemoWidget>(panel + "/" + id) == null) Fail($"{panel}/{id} is missing");
            checks++;
        }

        private static bool ShowsText(DemoPanel panel, string text) =>
            panel.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains(text));

        private static IEnumerator Seconds(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        private static IEnumerator Until(Func<bool> condition, float timeout, string what)
        {
            // Loading takes real time, movement takes frames.
            float until = Time.time + timeout, realUntil = Time.realtimeSinceStartup + timeout;
            while (!condition() && (Time.time < until || Time.realtimeSinceStartup < realUntil)) yield return null;
            Check(condition(), what);
        }

        /// <summary>A picture of what the user sees.</summary>
        private static IEnumerator Shot(string name, bool panels = true) => Take(() =>
        {
            Transform t = rig.ViewCamera.transform;
            Render(name, t.position, t.rotation, rig.ViewCamera.fieldOfView, panels);
        });

        /// <summary>A picture of the room, without the panels of the user.</summary>
        private static IEnumerator ShotFrom(string name, Vector3 position, Vector3 target, float fieldOfView) =>
            Take(() => Render(name, position, Quaternion.LookRotation(target - position), fieldOfView, false));

        /// <summary>Pictures are taken between two frames, when animation and skinning of a frame are complete.</summary>
        private static IEnumerator Take(Action picture)
        {
            pending = picture;
            while (pending != null) yield return null;
        }

        /// <summary>Called by the editor loop.</summary>
        public static void TakePendingPicture()
        {
            Action picture = pending;
            pending = null;
            picture?.Invoke();
        }

        private static void Render(string name, Vector3 position, Quaternion rotation, float fieldOfView, bool panels)
        {
            const int width = 1600, height = 900;
            var camera = new GameObject("Smoke Camera").AddComponent<Camera>();
            camera.CopyFrom(rig.ViewCamera);
            camera.enabled = false;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fieldOfView;
            if (!panels) camera.cullingMask &= ~LayerMask.GetMask("UI");
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            camera.targetTexture = target;
            camera.ResetAspect();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            drawCalls = UnityStats.drawCalls;
            triangles = UnityStats.triangles;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, "triad_aio_" + name + ".png"), image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(camera.gameObject);
            target.Release();
            Object.DestroyImmediate(target);
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (KeyShape.IsMatch(message)) Fail("a message contains something with the shape of a key");
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (message.StartsWith("AIO", StringComparison.Ordinal) || Expected.Any(message.Contains)) return;
            Fail("console: " + message.Split('\n')[0] + " " + stack.Split('\n')[0]);
        }

        /// <summary>Runs nested enumerators and turns exceptions into failures.</summary>
        private static IEnumerator Guarded(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0)
            {
                object current = null;
                bool more;
                try
                {
                    more = stack.Peek().MoveNext();
                    if (more) current = stack.Peek().Current;
                }
                catch (Exception e)
                {
                    Fail("exception: " + e.Message + " " + e.StackTrace?.Split('\n').FirstOrDefault());
                    break;
                }
                if (!more) stack.Pop();
                else if (current is IEnumerator inner) stack.Push(inner);
                else yield return current;
            }
            RemoveFakes();
            IsDone = true;
        }
    }
}
