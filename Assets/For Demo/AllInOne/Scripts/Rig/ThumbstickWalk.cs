using UnityEngine;
using UnityEngine.XR;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Thumb stick movement for people with little space: the left stick walks, the right stick turns in steps. It moves
    /// the tracking space, so to everybody else it looks like walking.
    /// </summary>
    public sealed class ThumbstickWalk : MonoBehaviour
    {
        [SerializeField] private LocalRig rig;
        [SerializeField] private float speed = 1.2f;
        [SerializeField] private float turnStep = 30f;
        [SerializeField, Range(0.05f, 0.9f)] private float deadZone = 0.2f;

        private InputDevice left;
        private InputDevice right;
        private bool turned;

        private void Update()
        {
            if (!rig.HeadsetActive) return;
            Vector2 walk = Read(ref left, true);
            if (walk.magnitude > deadZone)
            {
                Vector3 forward = Vector3.ProjectOnPlane(rig.ViewCamera.transform.forward, Vector3.up).normalized;
                Vector3 direction = forward * walk.y + Vector3.Cross(Vector3.up, forward) * walk.x;
                rig.Walk(direction * (speed * Time.deltaTime));
            }

            float turn = Read(ref right, false).x;
            if (Mathf.Abs(turn) < 0.4f) turned = false;
            else if (!turned && Mathf.Abs(turn) > 0.7f)
            {
                turned = true;
                rig.Turn(Mathf.Sign(turn) * turnStep);
            }
        }

        private static Vector2 Read(ref InputDevice device, bool leftSide) =>
            HeldController.Find(leftSide, ref device) && device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis) ? axis : Vector2.zero;
    }
}
