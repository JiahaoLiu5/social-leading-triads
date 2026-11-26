using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Places panels for people without a headset: parallel to the picture, at its edge. A turned panel looks skewed in a
    /// wide view.
    /// </summary>
    internal static class DesktopDock
    {
        private const float Margin = 0.04f;
        private const float NearDistance = 0.344f;

        /// <summary>Stands in the room at the left edge of what the user sees now.</summary>
        public static void Beside(DemoPanel panel, LocalRig rig, float distance, float height)
        {
            Quaternion yaw = Quaternion.Euler(0f, rig.Eyes.eulerAngles.y, 0f);
            float x = HalfWidth(rig.ViewCamera, distance) - panel.SizeMetres.x * 0.5f - Margin;
            panel.ShowAt(rig.Eyes.position + yaw * new Vector3(-x, height, distance), yaw);
        }

        /// <summary>Stays at the edge of the picture, so close to the camera that walls never cut into it.</summary>
        public static void Fix(DemoPanel panel, Camera camera, bool leftSide, float scale)
        {
            panel.Scale(scale);
            panel.transform.SetParent(camera.transform, false);
            panel.Show(true);
            float x = HalfWidth(camera, NearDistance) - panel.SizeMetres.x * 0.5f - Margin * 0.25f;
            panel.transform.localPosition = new Vector3(leftSide ? -x : x, 0f, NearDistance);
            panel.transform.localRotation = Quaternion.identity;
        }

        public static void Release(DemoPanel panel)
        {
            panel.transform.SetParent(null, true);
            panel.Hide(true);
        }

        private static float HalfWidth(Camera camera, float distance) =>
            distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * camera.aspect;
    }
}
