using UnityEngine;
using UnityEngine.InputSystem;

namespace SocialLeading.AllInOne
{
    /// <summary>Keys of a participant without a headset. Looking, walking, and gestures belong to the desktop rig of the kit.</summary>
    public sealed class DesktopKeys : MonoBehaviour
    {
        [SerializeField] private AllInOneApp app;
        [SerializeField] private LocalRig rig;
        [SerializeField] private SharedSession session;
        [SerializeField] private SessionDirector director;
        [SerializeField] private BoardSet boards;
        [SerializeField] private RoomMenu menu;

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null || !rig.IsReady || rig.HeadsetActive || app.Current != AllInOneApp.State.InRoom || app.IsOperator) return;
            if (k.vKey.wasPressedThisFrame) rig.Desktop.ThirdPerson = !rig.Desktop.ThirdPerson;
            if (k.lKey.wasPressedThisFrame) menu.ToggleLink();
            if (k.escapeKey.wasPressedThisFrame) menu.AskToLeave();
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Confirm();
            if (session.Experience == Experience.FreePlay) ReadTopology(k);
        }

        private void Confirm()
        {
            if (boards.HasOpenSurveys) boards.SubmitOpen();
            else director.PressReady();
        }

        private void ReadTopology(Keyboard k)
        {
            int key = k.f1Key.wasPressedThisFrame ? 0 : k.f2Key.wasPressedThisFrame ? 1 : k.f3Key.wasPressedThisFrame ? 2
                : k.f4Key.wasPressedThisFrame ? 3 : k.f5Key.wasPressedThisFrame ? 4 : -1;
            if (key < 0) return;
            LinkSettings s = session.FreePlayLink;
            s.topology = (LinkTopology)key;
            session.SetLink(s);
        }
    }
}
