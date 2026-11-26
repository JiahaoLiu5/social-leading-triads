using System.Collections.Generic;
using UnityEngine.XR;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Finds the controller of a hand. With some runtimes a tracked hand is a device of the same node; it has no buttons
    /// and is not a controller.
    /// </summary>
    internal static class HeldController
    {
        private static readonly List<InputDevice> Found = new List<InputDevice>();

        /// <summary>Keeps a device that is still there, else looks for one. Returns false without a controller.</summary>
        public static bool Find(bool leftSide, ref InputDevice device)
        {
            if (device.isValid) return true;
            InputDeviceCharacteristics side = leftSide ? InputDeviceCharacteristics.Left : InputDeviceCharacteristics.Right;
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeldInHand | InputDeviceCharacteristics.Controller | side, Found);
            if (Found.Count > 0) device = Found[0];
            return device.isValid;
        }
    }
}
