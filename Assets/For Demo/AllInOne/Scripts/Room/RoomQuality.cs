using UnityEngine;
using UnityEngine.XR;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Rendering settings of the room. They are set at run time, so the project settings stay as they are; the Editor gets
    /// its values back. The default level of a Windows player has no pixel lights and one bone per vertex.
    /// </summary>
    public sealed class RoomQuality : MonoBehaviour
    {
        [SerializeField] private int playerLevel = 5;
        [SerializeField] private int antiAliasing = 4;
        [Tooltip("Two: the directional light takes one place, the lamp of the room the other.")]
        [SerializeField] private int pixelLights = 2;
        [SerializeField] private float resolutionScale = 1f;

        private int antiAliasingBefore, pixelLightsBefore;
        private ShadowQuality shadowsBefore;
        private SkinWeights weightsBefore;

        private void Awake()
        {
            if (!Application.isMobilePlatform && !Application.isEditor && playerLevel < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(playerLevel, true);
            antiAliasingBefore = QualitySettings.antiAliasing;
            pixelLightsBefore = QualitySettings.pixelLightCount;
            shadowsBefore = QualitySettings.shadows;
            weightsBefore = QualitySettings.skinWeights;

            QualitySettings.antiAliasing = antiAliasing;
            QualitySettings.pixelLightCount = pixelLights;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.skinWeights = SkinWeights.FourBones;
            if (Application.isMobilePlatform) XRSettings.eyeTextureResolutionScale = resolutionScale;
        }

        private void OnDestroy()
        {
            if (!Application.isEditor) return;
            QualitySettings.antiAliasing = antiAliasingBefore;
            QualitySettings.pixelLightCount = pixelLightsBefore;
            QualitySettings.shadows = shadowsBefore;
            QualitySettings.skinWeights = weightsBefore;
        }
    }
}
