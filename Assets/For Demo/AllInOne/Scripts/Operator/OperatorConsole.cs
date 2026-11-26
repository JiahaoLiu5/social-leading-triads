using System;
using DemoKit;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// What an experimenter can do: the control panel, and keys on a desktop (Space = next step, as in the original
    /// monitor scene).
    /// </summary>
    public sealed class OperatorConsole : MonoBehaviour
    {
        private static readonly Pose HeadsetPlace = new Pose(new Vector3(0f, 0f, -3.4f), Quaternion.identity);

        [SerializeField] private LocalRig rig;
        [SerializeField] private SharedSession session;
        [SerializeField] private OperatorPanel panel;
        [SerializeField] private OperatorCamera view;
        [SerializeField] private MovementLog log;

        private bool active;

        public event Action LeavePressed;

        public OperatorCamera View => view;

        private void Awake() => panel.LeavePressed += () => LeavePressed?.Invoke();

        public void Enter()
        {
            active = true;
            rig.PlaceAt(HeadsetPlace);
            view.Enter();
            // Messages belong in front of the camera of the operator.
            DemoUi.Head = rig.ViewCamera.transform;
            panel.Show(rig);
        }

        public void Exit()
        {
            if (!active) return;
            active = false;
            log.Record(false);
            view.Exit();
            DemoUi.Head = rig.Eyes;
            panel.Hide();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (!active || rig.HeadsetActive || k == null) return;
            if (k.spaceKey.wasPressedThisFrame) panel.Advance();
            if (k.backspaceKey.wasPressedThisFrame) session.Previous();
            if (k.rKey.wasPressedThisFrame) session.Repeat();
            if (k.pKey.wasPressedThisFrame) session.SetPaused(!session.Paused);
            if (k.cKey.wasPressedThisFrame) view.Cycle();
        }
    }
}
