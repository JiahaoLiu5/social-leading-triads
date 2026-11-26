using System;
using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Connects to a numbered online room or to the offline room of solo mode. The room name carries a protocol number,
    /// so builds with different models never meet.
    /// </summary>
    public sealed class RoomConnection : MonoBehaviour
    {
        public const int Protocol = 2;
        public const int RoomCount = 9;

        private const string SoloRoom = "slt-aio-solo";
        private const float TimeoutSeconds = 15f;

        /// <summary>The objects of a room disappear only some frames after leaving it.</summary>
        private const int FramesBetweenRooms = 2;

        private enum State { Idle, Connecting, Connected }

        [SerializeField] private Realtime realtime;

        private State state = State.Idle;
        private string pendingRoom;
        private Room.ConnectOptions pendingOptions;
        private float deadline;
        private int readyFrame;

        public event Action Joined;

        /// <summary>The room could not be joined. The text can be shown to the user.</summary>
        public event Action<string> Failed;

        /// <summary>The connection ended without the user leaving.</summary>
        public event Action Lost;

        public Realtime Realtime => realtime;

        public bool IsIdle => state == State.Idle;

        public bool IsConnected => state == State.Connected;

        public bool IsOffline => IsConnected && realtime.room != null && realtime.room.offlineMode;

        /// <summary>The online room, or 0.</summary>
        public int RoomNumber { get; private set; }

        /// <summary>Round trip to the server in milliseconds. 0 in an offline room.</summary>
        public int PingMilliseconds => IsConnected && !IsOffline ? Mathf.RoundToInt(realtime.ping) : 0;

        /// <summary>True when the project has an app key. The key itself is never read for anything else.</summary>
        public bool HasKey
        {
            get
            {
                Normal.NormcoreAppSettings settings = realtime.normcoreAppSettings;
                return settings != null && !string.IsNullOrWhiteSpace(settings.normcoreAppKey);
            }
        }

        public static string RoomName(int number) => $"slt-aio-v{Protocol}-room-{number}";

        private void OnEnable()
        {
            realtime.didConnectToRoom += OnConnected;
            realtime.didDisconnectFromRoom += OnDisconnected;
        }

        // Before anything is destroyed: the end of the scene or of the app is not a lost connection.
        private void OnDisable()
        {
            realtime.didConnectToRoom -= OnConnected;
            realtime.didDisconnectFromRoom -= OnDisconnected;
        }

        public void JoinOnline(int number)
        {
            if (state != State.Idle) return;
            RoomNumber = Mathf.Clamp(number, 1, RoomCount);
            Begin(RoomName(RoomNumber), default);
        }

        /// <summary>An offline room. Normcore asks for a key and a host also then, but uses neither.</summary>
        public void JoinSolo()
        {
            if (state != State.Idle) return;
            RoomNumber = 0;
            Begin(SoloRoom, new Room.ConnectOptions { offlineMode = true, appKey = "offline", matcherURL = "wss://offline.invalid" });
        }

        public void Leave()
        {
            if (state == State.Idle) return;
            End();
            if (!realtime.disconnected) realtime.Disconnect();
        }

        private void Begin(string roomName, Room.ConnectOptions options)
        {
            state = State.Connecting;
            deadline = Time.unscaledTime + TimeoutSeconds;
            pendingRoom = roomName;
            pendingOptions = options;
            LocalChoice.Connection++;
        }

        private void End()
        {
            state = State.Idle;
            pendingRoom = null;
            RoomNumber = 0;
            readyFrame = Time.frameCount + FramesBetweenRooms;
        }

        private void Update()
        {
            // The user has cancelled, and the connection came afterwards.
            if (state == State.Idle && realtime.connected) realtime.Disconnect();
            if (state != State.Connecting) return;
            if (pendingRoom != null && !realtime.connected && !realtime.connecting && Time.frameCount >= readyFrame)
            {
                string roomName = pendingRoom;
                pendingRoom = null;
                // An offline room connects inside this call.
                realtime.Connect(roomName, pendingOptions);
            }
            if (state != State.Connecting || Time.unscaledTime < deadline) return;
            Leave();
            Failed?.Invoke("The room could not be reached.");
        }

        // Normcore skips its own handlers after an exception in one of them.
        private void OnConnected(Realtime connected)
        {
            try
            {
                if (state != State.Connecting) return;
                state = State.Connected;
                Joined?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        private void OnDisconnected(Realtime disconnected)
        {
            try
            {
                State before = state;
                if (before == State.Idle) return;
                End();
                // A failed attempt also ends with this event.
                if (before == State.Connecting) Failed?.Invoke("The room could not be reached.");
                else Lost?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }
    }
}
