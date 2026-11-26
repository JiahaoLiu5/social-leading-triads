using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The clock that all clients share. Online it is the room time of Normcore. Offline it counts frames, so that session
    /// time and movement run together also at a fixed frame rate.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class SessionClock : MonoBehaviour
    {
        private const double OfflineStart = 1000.0;
        private const int SettleFrames = 2;

        [SerializeField] private Realtime realtime;

        private static SessionClock instance;

        private int connectFrame;
        private double offlineNow;

        /// <summary>
        /// False outside a room and in the first two frames of a room: until then the room time is missing or still that of
        /// the room before.
        /// </summary>
        public static bool IsValid => instance != null && instance.HasTime;

        public static double Now => instance == null ? 0.0 : instance.IsOffline ? instance.offlineNow : instance.realtime.roomTime;

        /// <summary>Speed of an offline room, for tests. Narration is muted and follows when it is above 1.</summary>
        public static float TestSpeed { get; set; } = 1f;

        private bool IsOffline => realtime.room != null && realtime.room.offlineMode;

        private bool HasTime => realtime.connected && Time.frameCount >= connectFrame + SettleFrames
            && (IsOffline ? offlineNow > 0.0 : realtime.roomTime > 1.0);

        /// <summary>Skips time in an offline room, for tests.</summary>
        public static void AdvanceForTest(double seconds)
        {
            if (instance != null && instance.IsOffline) instance.offlineNow += seconds;
        }

        private void Awake()
        {
            instance = this;
            realtime.didConnectToRoom += OnConnected;
            realtime.didDisconnectFromRoom += OnDisconnected;
        }

        private void OnDestroy()
        {
            realtime.didConnectToRoom -= OnConnected;
            realtime.didDisconnectFromRoom -= OnDisconnected;
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (realtime.connected && IsOffline) offlineNow += (double)Time.deltaTime * TestSpeed;
        }

        private void OnConnected(Realtime connected)
        {
            connectFrame = Time.frameCount;
            offlineNow = OfflineStart;
        }

        private void OnDisconnected(Realtime disconnected) => offlineNow = 0.0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            TestSpeed = 1f;
        }
    }
}
