using Normal.Realtime;

namespace SocialLeading.AllInOne
{
    /// <summary>State of one person. Written by its owner only, read by everybody. See PlayerState for the meaning.</summary>
    [RealtimeModel]
    [UnityEngine.Scripting.Preserve]
    public partial class PlayerStateModel
    {
        [RealtimeProperty(1, true, true)] private int _avatarId = -1;
        [RealtimeProperty(2, true, true)] private int _role;
        [RealtimeProperty(3, true, true)] private bool _ready;
        [RealtimeProperty(4, true, true)] private int _doneMark;
        [RealtimeProperty(5, true, true)] private int _handVote;
        [RealtimeProperty(6, true, true)] private int _device;
        [RealtimeProperty(7, true, true)] private string _userKey = "";
        [RealtimeProperty(8, true, true)] private int _connection;
        [RealtimeProperty(9, true, true)] private bool _muted;
    }
}
