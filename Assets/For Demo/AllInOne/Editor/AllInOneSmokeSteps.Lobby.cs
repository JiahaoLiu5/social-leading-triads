using System.Collections;
using System.Linq;
using DemoKit;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>Start panel, avatars, and the choice of a seat.</summary>
    internal static partial class AllInOneSmokeSteps
    {
        private const int CardsPerPage = 12;

        private static PreviewFigure Preview => Object.FindObjectOfType<PreviewFigure>(true);

        private static AvatarCatalog Catalog => AvatarCache.Instance.Catalog;

        private static IEnumerator StartPanelPages()
        {
            DemoPanel panel = app.StartPanel.Panel;
            Check(LocalChoice.AvatarId == 19 && LocalChoice.WantedRole == TriadRole.None && LocalChoice.Experience == Experience.FreePlay
                && LocalChoice.Director == Director.Automatic && LocalChoice.Pace == Pace.StudyTiming && LocalChoice.RoomNumber == 1, "defaults");
            UseTestKey("not a key");
            app.StartPanel.ShowLobby();
            yield return Until(() => Preview.Dresser.CurrentId == Catalog.items[19].id, 10f, "the preview figure is dressed");
            foreach (int index in new[] { 0, 36, 19 })
            {
                yield return ClickAvatar(index);
                yield return Until(() => Preview.Dresser.CurrentId == Catalog.items[index].id, 5f, "preview of avatar " + index);
            }
            yield return Seconds(0.6f);
            yield return Shot("start_1_avatar");
            Sound(panel);
            Has("start", "avatar.0", "avatar.41", "avatar.prev", "avatar.next", "role.leader", "role.follower", "role.observer", "role.random", "exp.free-play",
                "exp.full-session", "director.automatic", "director.operator", "pace.study-timing", "pace.quick-preview", "fill", "room.minus", "room.plus",
                "join.online", "join.solo", "join.operator", "join.operator-solo", "back", "next");

            Click("start/next", "Next");
            yield return Seconds(0.5f);
            Check(ShowsText(panel, StartPanel.StudyNote), "the note about the study is visible");
            foreach (string role in new[] { "leader", "observer", "random", "follower" }) Click("start/role." + role, "role");
            Check(LocalChoice.WantedRole == TriadRole.Follower, "Follower can be chosen");
            yield return Seconds(0.4f);
            yield return Shot("start_2_role");
            Sound(panel);

            Click("start/next", "Next");
            yield return Seconds(0.4f);
            Check(!DemoUi.Find("start/pace.quick-preview").Interactable, "pace is locked in free play");
            Click("start/exp.full-session", "full session");
            yield return Seconds(0.4f);
            Click("start/director.operator", "operator");
            Click("start/pace.quick-preview", "quick preview");
            Check(LocalChoice.Pace == Pace.QuickPreview && LocalChoice.Director == Director.Operator, "director and pace can be chosen");
            Sound(panel);
            Click("start/director.automatic", "automatic");
            Click("start/pace.study-timing", "study timing");
            yield return Seconds(0.4f);
            yield return Shot("start_3_experience");
            Sound(panel);
            Click("start/exp.free-play", "free play");

            Click("start/next", "Next");
            yield return Seconds(0.5f);
            Click("start/room.plus", "room number");
            Check(LocalChoice.RoomNumber == 2, "room 2");
            yield return Seconds(0.3f);
            yield return Shot("start_4_join");
            Sound(panel);
            Check(DemoUi.Find("start/join.online").Interactable && DemoUi.Find("start/join.operator").Interactable, "online rooms are open with a key");
            Click("start/room.minus", "room number");
            UseTestKey(string.Empty);
            for (int i = 0; i < 3; i++) Click("start/back", "Back");
            yield return Seconds(0.3f);
            Check(DemoUi.Get<DemoPages>("start/pages").Index == 0, "Back works");
        }

        /// <summary>Turns the pages and presses the card of an avatar.</summary>
        private static IEnumerator ClickAvatar(int index)
        {
            var grid = DemoUi.Get<DemoScrollGrid>("start/avatar");
            while (grid.Page != index / CardsPerPage)
            {
                if (!DemoUi.Click(grid.Page < index / CardsPerPage ? "start/avatar.next" : "start/avatar.prev")) break;
                yield return Seconds(0.1f);
            }
            if (!DemoUi.Click("start/avatar." + index)) Fail("avatar " + index + " cannot be chosen");
        }

        /// <summary>Every avatar can be reached by clicks.</summary>
        private static IEnumerator Reachability()
        {
            for (int i = 0; i < Catalog.Count; i++)
            {
                yield return ClickAvatar(i);
                if (LocalChoice.AvatarId != i) Fail("avatar " + i + " was not chosen");
            }
            checks++;
            yield return ClickAvatar(19);
            yield return Until(() => Preview.Dresser.CurrentId == Catalog.items[19].id, 5f, "only the last choice is worn");
        }

        private static IEnumerator Dressing()
        {
            PreviewFigure preview = Preview;
            BodyDriver body = preview.GetComponentInChildren<BodyDriver>();
            foreach (int index in new[] { 19, 36, 12, 24, 19 })
            {
                preview.Wear(index);
                string id = Catalog.items[index].id;
                yield return Until(() => preview.Dresser.CurrentId == id, 5f, "avatar " + id + " loads");
                yield return Seconds(0.5f);
                GameObject prefab = Resources.Load<AvatarEntry>(Catalog.items[index].resourcePath).prefab;
                string[] wanted = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(m => ActiveBelow(m.transform, prefab.transform)).Select(m => m.name).OrderBy(n => n).ToArray();
                string[] shown = preview.Dresser.Slots.Where(s => s.Value.enabled).Select(s => s.Key).OrderBy(n => n).ToArray();
                Check(wanted.SequenceEqual(shown), $"{id} shows exactly its {wanted.Length} meshes");
                Check(preview.Dresser.Slots.Values.All(s => s.enabled || s.sharedMesh == null), id + " leaves no meshes behind");
                Check(preview.Dresser.Slots.Values.All(s => s.sharedMesh == null || Enumerable.Range(0, s.sharedMesh.blendShapeCount).All(b => s.GetBlendShapeWeight(b) == 0f)), id + " has a closed mouth");
                Near(Vector3.Distance(preview.Dresser.Bone("Head").position, body.head.position), 0f, 0.005f, id + " head follows");
                Near(Vector3.Distance(preview.Dresser.Bone("LeftHand").position, body.leftHand.position), 0f, 0.04f, id + " hand follows");
            }
            for (int i = 0; i < 10; i++)
            {
                int index = i * 4;
                preview.Wear(index);
                yield return Until(() => preview.Dresser.CurrentId == Catalog.items[index].id, 5f, "avatar " + index + " loads");
            }
            Check(AvatarCache.Instance.LoadedCount == 1, "only the worn avatar is held (" + AvatarCache.Instance.LoadedCount + ")");
            yield return Resources.UnloadUnusedAssets();
            int textures = Resources.FindObjectsOfTypeAll<Texture2D>().Count(t => AssetDatabase.GetAssetPath(t).EndsWith(".glb"));
            int worn = preview.Dresser.Slots.Values.Where(s => s.enabled).SelectMany(s => s.sharedMaterials)
                .SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t => t != null).Distinct().Count();
            Check(textures <= 4 * worn, $"textures of unused avatars are unloaded ({textures} loaded, {worn} worn)");
            preview.Wear(LocalChoice.AvatarId);
            yield return Seconds(0.5f);
        }

        private static bool ActiveBelow(Transform node, Transform root)
        {
            for (Transform t = node; t != root; t = t.parent) if (!t.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>A room with other people in it asks for a seat. The others are made up here.</summary>
        private static IEnumerator SeatChoice()
        {
            Fake(3, TriadRole.Leader);
            LocalChoice.WantedRole = TriadRole.Leader;
            app.Join(JoinMode.Solo);
            yield return Until(() => seatPanel.IsShown, 4f, "the seat panel appears");
            yield return Seconds(0.4f);
            Check(app.Current == AllInOneApp.State.ChoosingSeat && Roster.Local == null, "nobody has a body before Enter");
            Check(TriadRoles.Seats.All(s => Vector3.Distance(SeatMap.Seat(s).position, rig.SeatRoot.position) > 1.5f), "a visitor stands on nobody's seat");
            Check(!DemoUi.Find("seat/seat.leader").Interactable && DemoUi.Find("seat/seat.follower").Interactable, "taken seats are locked");
            Check(seatPanel.StatusText.Contains("Leader seat is taken"), "the panel says that the wish is taken");
            Check(ShowsText(seatPanel.Panel, StartPanel.StudyNote), "the note is on the seat panel");
            Sound(seatPanel.Panel);
            yield return Shot("seat_choice");
            Fake(4, TriadRole.Follower);
            yield return Seconds(0.5f);
            Check(!DemoUi.Find("seat/seat.follower").Interactable, "the list is live");
            TriadPlayer observer = Fake(5, TriadRole.Observer);
            yield return Seconds(0.5f);
            Check(!DemoUi.IsVisible("seat/enter") && DemoUi.IsVisible("seat/seat-operator"), "a full room offers the operator");
            Sound(seatPanel.Panel);
            Object.DestroyImmediate(observer.gameObject);
            yield return Seconds(0.5f);
            Click("seat/seat.observer", "a seat that became free");
            Click("seat/enter", "Enter");
            yield return Until(() => Roster.Local != null && Roster.Local.Role == TriadRole.Observer, 3f, "the seat is taken");
            yield return Seconds(1f);
            Check(partners.Partners.Count == 0, "people keep their seats");

            // Somebody with a lower client id claims the same seat.
            RemoveFakes();
            yield return Until(() => partners.Partners.Count == 2, 3f, "partners take the seats that became free");
            PlayerStateSync.Local.Player.SetIdentity(9, true, false);
            Fake(2, TriadRole.Observer);
            yield return Until(() => Roster.Local.Role != TriadRole.Observer, 3f, "the higher client id gives way");
            Near(Vector3.Distance(rig.SeatRoot.position, SeatMap.Seat(Roster.Local.Role).position), 0f, 0.01f, "and stands on the new seat");
            RemoveFakes();
            yield return Leave();
        }
    }
}
