using Normal.Realtime;

namespace SocialLeading.AllInOne
{
    /// <summary>State of the room. It belongs to one unowned scene view, so any client may write; SharedSession checks rights.</summary>
    [RealtimeModel]
    [UnityEngine.Scripting.Preserve]
    public partial class SessionModel
    {
        [RealtimeProperty(1, true, true)] private int _experience;
        [RealtimeProperty(2, true, true)] private int _director;
        [RealtimeProperty(3, true, true)] private int _pace;
        [RealtimeProperty(4, true, true)] private int _step;
        [RealtimeProperty(5, true, true)] private double _stepStartTime;
        [RealtimeProperty(6, true, true)] private bool _paused;
        [RealtimeProperty(7, true, true)] private double _pauseStartTime;
        [RealtimeProperty(8, true, true)] private int _variantSeed = -1;
        [RealtimeProperty(9, true, true)] private bool _linkOn = true;
        [RealtimeProperty(10, true, true)] private int _topology;
        [RealtimeProperty(11, true, true)] private int _handMode = 1;
        [RealtimeProperty(12, true, true)] private float _handRatio = 0.3f;
        [RealtimeProperty(13, true, true)] private float _smoothing = 0.2f;
        [RealtimeProperty(14, true, true)] private int _positionMode;
        [RealtimeProperty(15, true, true)] private float _positionRatio = 0.3f;
        [RealtimeProperty(16, true, true)] private bool _fillSeats;
        [RealtimeProperty(17, true, true)] private int _whichHands;
        [RealtimeProperty(18, true, true)] private float _axisX = 1f;
        [RealtimeProperty(19, true, true)] private float _axisY = 1f;
        [RealtimeProperty(20, true, true)] private float _axisZ = 1f;
        [RealtimeProperty(21, true, true)] private bool _mirrorLink;
        [RealtimeProperty(22, true, true)] private int _stepRun;
        [RealtimeProperty(23, true, true)] private bool _recording;
    }
}
