using Normal.Realtime;

namespace SocialLeading.AllInOne
{
    /// <summary>Packed finger rotations of both hands. See FingerCodec.</summary>
    [RealtimeModel]
    [UnityEngine.Scripting.Preserve]
    public partial class FingerModel
    {
        [RealtimeProperty(1, false, false, false)] private byte[] _left;
        [RealtimeProperty(2, false, false, false)] private byte[] _right;
    }
}
