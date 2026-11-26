using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Says whether the local user holds a hand above the head. It reads the raw tracked hands, never the displayed ones,
    /// so a movement link cannot trigger it.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class HandRaiseDetector : MonoBehaviour
    {
        [SerializeField] private LocalRig rig;
        [Tooltip("Metres above the head target. 0.15 is about 7 cm above the eyes.")]
        [SerializeField] private float height = 0.15f;
        [SerializeField] private float holdSeconds = 0.6f;

        private float left, right;

        public bool LeftRaised => left >= holdSeconds;

        public bool RightRaised => right >= holdSeconds;

        private void LateUpdate()
        {
            if (!rig.IsReady) return;
            float limit = rig.FeedHead.position.y + height;
            left = rig.LeftTracked && rig.FeedLeft.position.y > limit ? left + Time.deltaTime : 0f;
            right = rig.RightTracked && rig.FeedRight.position.y > limit ? right + Time.deltaTime : 0f;
        }

        /// <summary>Asks for a new gesture.</summary>
        public void Restart() => left = right = 0f;
    }
}
