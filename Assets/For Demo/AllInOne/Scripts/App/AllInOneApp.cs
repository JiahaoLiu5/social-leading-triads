using System.Collections;
using DemoKit;
using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The application: lobby with the start panel, joining a room and a seat, and returning to the lobby. What happens
    /// in a room follows from the shared session.
    /// </summary>
    public sealed class AllInOneApp : MonoBehaviour
    {
        public enum State { Starting, Lobby, Connecting, ChoosingSeat, InRoom }

        private const float SettleSeconds = 0.3f;
        private const string RoomIsFull = "This room already has three people. Choose another room or join as operator.";

        /// <summary>A place in a room that a lost connection has ended.</summary>
        private struct Place
        {
            public JoinMode mode;
            public int room;
            public TriadRole seat;
        }

        [SerializeField] private LocalRig rig;
        [SerializeField] private RoomConnection room;
        [SerializeField] private RealtimeAvatarManager avatars;
        [SerializeField] private SharedSession session;
        [SerializeField] private PartnerManager partners;
        [SerializeField] private BoardSet boards;
        [SerializeField] private RoleKeeper roleKeeper;
        [SerializeField] private PreviewFigure preview;
        [SerializeField] private StartPanel startPanel;
        [SerializeField] private SeatPanel seatPanel;
        [SerializeField] private RoomMenu menu;
        [SerializeField] private SessionHud hud;
        [SerializeField] private OperatorConsole console;
        [SerializeField] private RoomNews news;
        [SerializeField] private GameObject operatorPrefab;

        private GameObject operatorPresence;
        private Coroutine arriving;
        private Place lost;
        private bool returning;

        public static AllInOneApp Instance { get; private set; }

        public State Current { get; private set; } = State.Starting;

        public bool IsOperator => operatorPresence != null;

        public RoomConnection Room => room;

        public SharedSession Session => session;

        public StartPanel StartPanel => startPanel;

        private void Awake()
        {
            Instance = this;
            Application.runInBackground = true;
            avatars.enabled = false;
            room.Joined += OnJoined;
            room.Failed += OnFailed;
            room.Lost += OnLost;
            roleKeeper.MustMove += OnMustMove;
            startPanel.AvatarChosen += preview.Wear;
            startPanel.JoinPressed += Join;
            startPanel.ReconnectPressed += Reconnect;
            startPanel.CancelPressed += Leave;
            seatPanel.SeatChosen += TakeSeat;
            seatPanel.OperatorChosen += ArriveAsOperator;
            seatPanel.LeavePressed += Leave;
            menu.LeavePressed += Leave;
            menu.RoleChosen += ChangeRole;
            console.LeavePressed += Leave;
            hud.LeavePressed += Leave;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private IEnumerator Start()
        {
            while (!rig.IsReady) yield return null;
            EnterLobby();
        }

        private void EnterLobby()
        {
            Current = State.Lobby;
            LocalChoice.Role = TriadRole.None;
            rig.PlaceAt(SeatMap.Lobby);
            preview.gameObject.SetActive(true);
            preview.Wear(LocalChoice.AvatarId);
            startPanel.ShowLobby();
        }

        // Joining ---------------------------------------------------------------------------------------------

        /// <summary>Connects with the choices of the start panel.</summary>
        public void Join(JoinMode mode) => Connect(mode, false);

        /// <summary>Goes back to the room and the seat after a lost connection.</summary>
        public void Reconnect()
        {
            LocalChoice.RoomNumber = lost.room;
            Connect(lost.mode, true);
        }

        private void Connect(JoinMode mode, bool back)
        {
            if (Current != State.Lobby || !room.IsIdle) return;
            returning = back;
            LocalChoice.Mode = mode;
            Current = State.Connecting;
            startPanel.ShowConnecting();
            if (mode == JoinMode.Solo || mode == JoinMode.OperatorSolo) room.JoinSolo();
            else room.JoinOnline(LocalChoice.RoomNumber);
        }

        private void OnJoined() => arriving = StartCoroutine(Arrive());

        private IEnumerator Arrive()
        {
            Current = State.ChoosingSeat;
            // The others' players exist, but their components start in the next frame.
            yield return new WaitForSecondsRealtime(SettleSeconds);
            while (!SessionClock.IsValid) yield return null;
            arriving = null;
            if (Current != State.ChoosingSeat) yield break;

            bool hadSeat = returning && lost.seat.HasSeat();
            TriadRole wanted = hadSeat ? lost.seat : LocalChoice.WantedRole;
            bool returns = hadSeat && !Roster.IsTaken(wanted);
            returning = false;
            if (LocalChoice.Mode == JoinMode.Operator || LocalChoice.Mode == JoinMode.OperatorSolo) ArriveAsOperator();
            else if (Roster.OthersCount == 0 || returns) TakeSeat(wanted.HasSeat() ? wanted : Roster.RandomFreeSeat());
            else
            {
                startPanel.Hide();
                preview.gameObject.SetActive(false);
                MoveTo(SeatMap.Visitor);
                seatPanel.Show(wanted);
            }
        }

        /// <summary>Takes a seat in the room the user is connected to.</summary>
        public void TakeSeat(TriadRole role)
        {
            if (Current != State.ChoosingSeat || !role.HasSeat() || Roster.IsTaken(role)) return;
            LocalChoice.Role = role;
            Enter();
            MoveTo(SeatMap.Seat(role));
            // Enabling the manager creates the networked player in this frame.
            avatars.enabled = true;
            OpenSession();
            hud.Show();
            menu.OnEntered();
            if (room.IsOffline) DemoUi.Toast("The others are simulated. They move but do not talk.", DemoTone.Neutral, 5f);
        }

        private void ArriveAsOperator()
        {
            if (Current != State.ChoosingSeat) return;
            LocalChoice.Role = TriadRole.Operator;
            LocalChoice.Mode = room.IsOffline ? JoinMode.OperatorSolo : JoinMode.Operator;
            Enter();
            operatorPresence = Realtime.Instantiate(operatorPrefab.name, new Realtime.InstantiateOptions
            {
                ownedByClient = true,
                preventOwnershipTakeover = true,
                destroyWhenOwnerLeaves = true,
                destroyWhenLastClientLeaves = true,
                useInstance = room.Realtime,
            });
            OpenSession();
            console.Enter();
        }

        private void Enter()
        {
            startPanel.Hide();
            seatPanel.Hide();
            preview.gameObject.SetActive(false);
            Current = State.InRoom;
            news.Begin();
        }

        /// <summary>Whoever comes into an idle room decides what it does. Everybody else adopts it.</summary>
        private void OpenSession()
        {
            bool idle = session.Experience == Experience.Unset || Roster.OthersCount == 0;
            Experience experience = IsOperator ? Experience.FullSession : LocalChoice.Experience;
            if (idle && session.SetExperience(experience, IsOperator ? Director.Operator : LocalChoice.Director, LocalChoice.Pace))
            {
                if (!room.IsOffline) session.SetFillSeats(LocalChoice.FillSeats);
                return;
            }
            DemoUi.Toast("This room runs " + RoomNews.Describe(session) + ".", DemoTone.Neutral, 5f);
        }

        // In the room -----------------------------------------------------------------------------------------

        /// <summary>Changes the seat of the local user, in free play and in the waiting room.</summary>
        private void ChangeRole(TriadRole role)
        {
            if (Current != State.InRoom || IsOperator || role == Roster.Local.Role || Roster.IsTaken(role, Roster.Local)) return;
            if (session.Experience != Experience.FreePlay && !session.IsWaiting) return;
            SetRole(role);
            DemoUi.Toast($"You are the {role} now.", DemoTone.Good);
        }

        private void OnMustMove(TriadRole role)
        {
            if (Current != State.InRoom || IsOperator) return;
            if (role == TriadRole.None)
            {
                LeaveWith(RoomIsFull, DemoTone.Warning);
                return;
            }
            TriadRole before = Roster.Local.Role;
            SetRole(role);
            DemoUi.Toast($"The {before} seat was taken by someone who joined a moment earlier. You are now the {role}.", DemoTone.Warning, 6f);
        }

        private void SetRole(TriadRole role)
        {
            LocalChoice.Role = role;
            PlayerStateSync.Local.SetRole(role);
            MoveTo(SeatMap.Seat(role));
        }

        private void MoveTo(Pose place)
        {
            DemoFade fade = DemoFade.For(rig.ViewCamera);
            if (fade != null)
            {
                fade.To(1f, 0f);
                fade.In(0.4f);
            }
            rig.PlaceAt(place);
        }

        // Leaving ---------------------------------------------------------------------------------------------

        /// <summary>Back to the lobby, from any state.</summary>
        public void Leave()
        {
            if (Current != State.InRoom && Current != State.ChoosingSeat && Current != State.Connecting) return;
            CleanUp();
            room.Leave();
            EnterLobby();
        }

        private void LeaveWith(string message, DemoTone tone)
        {
            Leave();
            startPanel.ShowMessage(message, tone);
        }

        private void OnFailed(string message)
        {
            bool again = returning;
            CleanUp(false);
            EnterLobby();
            if (again) startPanel.OfferReconnect(message);
            else startPanel.ShowMessage(message, DemoTone.Danger);
        }

        private void OnLost()
        {
            TriadRole seat = returning ? lost.seat : LocalChoice.Role;
            lost = new Place { mode = LocalChoice.Mode, room = LocalChoice.RoomNumber, seat = seat };
            CleanUp(false);
            // The room is gone and takes its bodies along at the end of the frame. Until then nothing can be destroyed.
            StartCoroutine(SwitchAvatarsOff());
            EnterLobby();
            startPanel.OfferReconnect("Connection lost.");
        }

        private IEnumerator SwitchAvatarsOff()
        {
            yield return null;
            avatars.enabled = false;
        }

        private void CleanUp(bool connected = true)
        {
            if (arriving != null) StopCoroutine(arriving);
            arriving = null;
            returning = false;
            news.End();
            console.Exit();
            if (operatorPresence != null && connected) Realtime.Destroy(operatorPresence);
            operatorPresence = null;
            if (connected) avatars.enabled = false;
            partners.RemoveAll();
            boards.HideAll();
            hud.Hide();
            menu.OnLeft();
            seatPanel.Hide();
            Roster.Clear();
            DemoToast.Clear();
        }
    }
}
