using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Normal.Realtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>Content, prefabs, scene, and rules that need no room.</summary>
    internal static partial class AllInOneSmokeSteps
    {
        private static IEnumerator Assets()
        {
            Content();
            Prefabs();
            SceneContent();
            Conflicts();
            Ghosts();
            Variants();
            Fingers();
            Seats();
            yield return BoardVariants();
        }

        private static void Content()
        {
            var catalog = AllInOneAssets.Require<AvatarCatalog>(AllInOneAssets.CatalogPath);
            Check(catalog.Count == AvatarCatalog.ExpectedCount, "the catalog has 42 avatars");
            Check(catalog.items.Select(i => i.id).SequenceEqual(catalog.items.Select(i => i.id).OrderBy(i => i, StringComparer.Ordinal)), "the catalog is in ordinal order");
            Check(catalog.IndexOf("Female_7-2") == 19 && catalog.IndexOf("Male_6-3") == 36 && catalog.IndexOf("Female_6-2") == 15, "avatar ids match the specification");
            Check(catalog.items.All(i => i.thumbnail != null), "every avatar has a thumbnail");
            Check(catalog.items.All(i =>
            {
                var entry = Resources.Load<AvatarEntry>(i.resourcePath);
                return entry != null && entry.id == i.id && entry.prefab != null && entry.masculine == i.masculine;
            }), "every avatar entry loads");
            Check(Object.FindObjectsOfType<Renderer>().All(r => AssetDatabase.GetAssetPath(r.gameObject).Length == 0), "no avatar prefab is part of the scene");

            StudyScript script = session.Script;
            Check(script.Count == 22, "the script has 22 steps");
            Check(script.steps.All(s => s.clip != null && s.captions.Length > 0 && s.title.Length > 0), "every step has narration, captions, and a title");
            Near(script.steps.Sum(s => s.ClipLength), 319.7f, 1f, "total narration");
            Near(script.TotalDuration(Pace.StudyTiming), 2209.4f, 2f, "study timing");
            Near(script.TotalDuration(Pace.QuickPreview), 461.6f, 2f, "quick preview");
            Near(script.Duration(20, Pace.StudyTiming), 60f, 0.01f, "the last minute includes its clip");
            float[] windows = { 8, 15, 10, 60, 4, 15, 2, 60, 360, 2, 60, 360, 180, 240, 120, 10, 10, 60, 240, 60, 10, 5 };
            float[] quick = { 4, 4, 4, 6, 4, 4, 2, 6, 12, 2, 6, 12, 12, 12, 12, 4, 4, 6, 12, 5.9f, 4, 4 };
            float[] hold = { 0, 0, 0, 10, 0, 0, 0, 10, 30, 0, 10, 30, 0, 0, 0, 0, 0, 10, 30, 0, 0, 0 };
            const string rules = "TTTETTTEETEEDDDTEEEEET";
            for (int i = 1; i <= script.Count; i++)
            {
                StudyStep step = script.Get(i);
                Near(step.window, windows[i - 1], 0.01f, "window of step " + i);
                Near(script.Window(i, Pace.QuickPreview), quick[i - 1], 0.11f, "quick window of step " + i);
                Near(step.minHold, hold[i - 1], 0.01f, "shortest time of step " + i);
                char rule = step.rule == AdvanceRule.Time ? 'T' : step.rule == AdvanceRule.AllDone ? 'D' : 'E';
                Check(rule == rules[i - 1], "rule of step " + i);
                for (int c = 1; c < step.captions.Length; c++)
                    if (step.captions[c].start <= step.captions[c - 1].start) Fail("captions of step " + i + " are not in order");
            }
            Check(script.Get(19).earlyFinishTarget == 21 && script.Get(20).earlyFinishTarget == 21, "an early agreement goes to the vote");
        }

        private static void Prefabs()
        {
            GameObject player = AllInOneAssets.Require<GameObject>(AllInOneAssets.PlayerPath);
            GameObject partner = AllInOneAssets.Require<GameObject>(AllInOneAssets.PartnerPath);
            GameObject op = AllInOneAssets.Require<GameObject>(AllInOneAssets.OperatorPath);
            Check(AllInOneAssets.DescribeView(player.GetComponent<RealtimeView>()) == "1 RealtimeAvatar, 2 RealtimeTransform, 3 PlayerStateSync, 4 FingerSync", "view map of the player");
            Check(AllInOneAssets.DescribeView(player.GetComponent<RealtimeView>(), "_childViews") == "1 Left Hand, 2 Right Hand, 3 Head", "child views of the player");
            Check(AllInOneAssets.DescribeView(op.GetComponent<RealtimeView>()) == "1 PlayerStateSync"
                && AllInOneAssets.DescribeView(op.GetComponent<RealtimeView>(), "_childViews") == "1 Voice", "view map of the operator");
            Check(new[] { player, op }.SelectMany(p => p.GetComponentsInChildren<RealtimeAvatarVoice>(true)).All(v => !v.enabled), "voices are disabled in the prefabs");
            foreach (string path in new[] { AllInOneAssets.PlayerPath, AllInOneAssets.PartnerPath, AllInOneAssets.PreviewPath, AllInOneAssets.OperatorPath })
            {
                GameObject prefab = AllInOneAssets.Require<GameObject>(path);
                int missing = prefab.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Check(missing == 0, prefab.name + " has no missing scripts");
            }
            foreach (GameObject prefab in new[] { partner, AllInOneAssets.Require<GameObject>(AllInOneAssets.PreviewPath) })
                Check(prefab.GetComponentsInChildren<Component>(true).All(c => c.GetType().Namespace != "Normal.Realtime"), prefab.name + " has no network components");
            foreach (GameObject prefab in new[] { player, partner })
                foreach (HandMixedFollowSystem m in prefab.GetComponentsInChildren<HandMixedFollowSystem>(true))
                    Check(m.mirrorPartnerHand != null && m.mirrorPartnerHand != m.partnerHand, $"{prefab.name}: {m.name} knows the opposite hand");
            foreach (string path in Directory.GetFiles(AllInOneAssets.BoardFolder, "*.prefab"))
            {
                GameObject prefab = AllInOneAssets.Require<GameObject>(path.Replace('\\', '/'));
                Check(prefab.GetComponentsInChildren<Component>(true).All(IsNoStudyScript), prefab.name + " has no study scripts");
                Check(prefab.GetComponentsInChildren<Collider>(true).All(c => c.gameObject.layer == 5), prefab.name + " keeps its colliders on the UI layer");
            }
        }

        private static bool IsNoStudyScript(Component c) => c != null && c.GetType().Assembly.GetName().Name != "Assembly-CSharp";

        private static void SceneContent()
        {
            RealtimeView[] views = Object.FindObjectsOfType<RealtimeView>(true);
            Check(views.Length == 1, "one scene view");
            var view = new SerializedObject(views[0]);
            Check(view.FindProperty("_viewUUID").stringValue == "5f1c2b5e-6a2d-4c0e-9a53-3d0f7a1e1001", "the session view keeps its id");
            Check(!view.FindProperty("_sceneViewPreventOwnershipTakeover").boolValue
                && view.FindProperty("_sceneViewDestroyWhenLastClientLeaves").boolValue
                && view.FindProperty("_sceneViewDestroyWhenOwnerOrLastClientLeaves").boolValue
                && view.FindProperty("_sceneViewDestroyWhenOwnerOrLastClientLeavesMigrated").boolValue, "the session ends with the last person");
            Check(Object.FindObjectsOfType<Component>(true).All(IsNoStudyScript), "the scene has no study scripts");
            Check(Camera.allCameras.Count(c => c.CompareTag("MainCamera")) == 1 && Camera.allCamerasCount == 1, "one enabled camera");
            Check(Object.FindObjectsOfType<AudioListener>().Count(l => l.enabled) == 1, "one enabled listener");
            Check(QualitySettings.antiAliasing == 4 && QualitySettings.pixelLightCount == 2 && QualitySettings.shadows == ShadowQuality.Disable
                && QualitySettings.skinWeights == SkinWeights.FourBones, "quality of the room");
        }

        private static void Conflicts()
        {
            var table = new Dictionary<int, TriadRole>();
            RoleResolver.Resolve(new[] { Claim(0, TriadRole.Leader), Claim(1, TriadRole.Leader) }, table);
            Check(table[0] == TriadRole.Leader && table[1] == TriadRole.Follower, "the lower client id keeps the role");
            RoleResolver.Resolve(new[] { Claim(0, TriadRole.Leader), Claim(1, TriadRole.Leader), Claim(2, TriadRole.Follower) }, table);
            Check(table[0] == TriadRole.Leader && table[1] == TriadRole.Observer && table[2] == TriadRole.Follower, "the one who moves avoids the wishes of others");
            RoleResolver.Resolve(new[] { Claim(0, TriadRole.Observer), Claim(3, TriadRole.Observer), Claim(5, TriadRole.Observer) }, table);
            Check(table.Values.Distinct().Count() == 3 && table[0] == TriadRole.Observer, "three equal wishes give three seats");
            RoleResolver.Resolve(new[] { Claim(0, TriadRole.Leader), Claim(1, TriadRole.Follower), Claim(2, TriadRole.Observer), Claim(4, TriadRole.Leader) }, table);
            Check(table[4] == TriadRole.None, "a fourth person gets no seat");
            foreach (TriadRole a in TriadRoles.Seats)
                foreach (TriadRole b in TriadRoles.Seats)
                    foreach (TriadRole c in TriadRoles.Seats)
                    {
                        RoleResolver.Resolve(new[] { Claim(0, a), Claim(1, b), Claim(2, c) }, table);
                        if (table[0] != a || table.Values.Distinct().Count() != 3) Fail($"wishes {a}, {b}, {c} are not resolved");
                    }
        }

        private static RoleResolver.Claim Claim(int id, TriadRole role) => new RoleResolver.Claim(id, role);

        private static void Ghosts()
        {
            TriadPlayer old = Fake(0, TriadRole.Leader, "same", 1), back = Fake(4, TriadRole.Leader, "same", 2), other = Fake(1, TriadRole.Follower, "other", 1);
            Check(old.IsGhost && !back.IsGhost && !other.IsGhost, "the older connection of a person is a ghost");
            Check(Roster.ByRole(TriadRole.Leader) == back && Roster.FirstParticipant == other && Roster.ParticipantCount == 2, "a ghost has no seat and no authority");
            TriadPlayer mine = Fake(7, TriadRole.Observer, LocalChoice.UserKey, LocalChoice.Connection - 1);
            Check(mine.IsGhost && !Roster.IsTaken(TriadRole.Observer), "what an own lost connection left behind does not hold the seat");
            RemoveFakes();
            Check(Roster.All.Count == 0, "nobody is left");
        }

        private static void Variants()
        {
            string[] perspectives = { "PSI", "PIS", "SPI", "SIP", "IPS", "ISP" };
            for (int seed = 0; seed < SharedSession.VariantCount; seed++)
            {
                string p = $"{VariantRoles.Perspective(seed, TriadRole.Follower)}{VariantRoles.Perspective(seed, TriadRole.Leader)}{VariantRoles.Perspective(seed, TriadRole.Observer)}";
                string n = $"{VariantRoles.Negotiation(seed, TriadRole.Follower)}{VariantRoles.Negotiation(seed, TriadRole.Leader)}{VariantRoles.Negotiation(seed, TriadRole.Observer)}";
                Check(p == perspectives[seed % 6] && n == (seed < 6 ? "BSM" : "SBM"), "draw " + seed);
            }
        }

        /// <summary>What the boards show for every draw and role.</summary>
        private static IEnumerator BoardVariants()
        {
            for (int seed = 0; seed < SharedSession.VariantCount; seed++)
                foreach (TriadRole role in TriadRoles.Seats)
                {
                    boards.Show(role, BoardId.Task2 | BoardId.Task3, seed, false);
                    string view = Visible(boards.Shown[0], "P-1", "P-2", "S-1", "S-2", "I-1", "I-2"), part = Visible(boards.Shown[1], "S", "B", "M");
                    if (view != VariantRoles.Perspective(seed, role) + "-1" || part != VariantRoles.Negotiation(seed, role).ToString())
                        Fail($"boards of draw {seed} for the {role}: {view}, {part}");
                    boards.HideAll();
                    yield return null;
                }
            checks++;
        }

        private static string Visible(GameObject board, params string[] names) =>
            string.Join(" ", names.Where(n => board.transform.Find(n) != null && board.transform.Find(n).gameObject.activeSelf));

        private static void Fingers()
        {
            var random = new System.Random(5);
            float worst = 0f;
            for (int i = 0; i < 500; i++)
            {
                var q = Quaternion.Euler((float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f);
                worst = Mathf.Max(worst, Quaternion.Angle(q, FingerCodec.Unpack(FingerCodec.Pack(q))));
            }
            Check(worst < 0.35f, $"finger rotations survive packing (worst {worst:0.000} degrees)");
            Check(FingerCodec.Size == 77, "a hand takes 77 bytes");
        }

        private static void Seats()
        {
            CommandLineOptions o = CommandLineOptions.Parse(new[] { "x", "-slt-room", "9", "-slt-role", "leader", "-slt-avatar", "19", "-slt-experience", "full", "-slt-pace", "quick", "-slt-autoready" });
            Check(o.Join && o.Room == 9 && o.Role == "leader" && o.Avatar == 19 && o.Experience == Experience.FullSession && o.AutoReady, "command line");
            Check(RoomConnection.RoomName(9).StartsWith("slt-aio-", StringComparison.Ordinal), "the rooms have a prefix of their own");
            Near(Vector3.Distance(SeatMap.Seat(TriadRole.Follower).position, new Vector3(-1.732f, 0f, 1f)), 0f, 0.01f, "Follower seat");
            Near(Vector3.Distance(SeatMap.Seat(TriadRole.Observer).position, new Vector3(1.732f, 0f, 1f)), 0f, 0.01f, "Observer seat");
            foreach (TriadRole r in TriadRoles.Seats)
            {
                Vector3 left = Quaternion.Inverse(SeatMap.Rotation(r)) * (SeatMap.Seat(SeatMap.LeftNeighbour(r)).position - SeatMap.Seat(r).position);
                Vector3 right = Quaternion.Inverse(SeatMap.Rotation(r)) * (SeatMap.Seat(SeatMap.RightNeighbour(r)).position - SeatMap.Seat(r).position);
                Check(left.x < -1f && right.x > 1f, "neighbours of the " + r);
            }
        }
    }
}
