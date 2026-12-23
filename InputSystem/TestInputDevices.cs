using UnityEngine.InputSystem;

namespace Fixer33.TestAutomation.InputSystemSupport
{
    /// <summary>
    /// Named virtual devices for test input drivers: at most one device per name, however often the driver is
    /// created. Virtual devices outlive a play session in the Editor. Real hardware is never touched.
    /// </summary>
    public static class TestInputDevices
    {
        /// <summary>The virtual device of this name, enabled; added if there is none.</summary>
        public static TDevice GetOrAdd<TDevice>(string name) where TDevice : InputDevice
        {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
                if (devices[i] is TDevice device && Matches(device, name))
                    return Enabled(device);

            return InputSystem.AddDevice<TDevice>(name);
        }

        /// <summary>Same as <see cref="GetOrAdd{TDevice}"/> for a layout known by its name, e.g. "Gamepad".</summary>
        public static InputDevice GetOrAdd(string layout, string name)
        {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
                if (devices[i].layout == layout && Matches(devices[i], name))
                    return Enabled(devices[i]);

            return InputSystem.AddDevice(layout, name);
        }

        /// <summary>
        /// Removes every virtual device of this name, including the numbered copies ("name1", "name2")
        /// the Input System creates when a name is taken.
        /// </summary>
        public static void Remove(string name)
        {
            for (int i = InputSystem.devices.Count - 1; i >= 0; i--)
                if (Matches(InputSystem.devices[i], name))
                    InputSystem.RemoveDevice(InputSystem.devices[i]);
        }

        private static bool Matches(InputDevice device, string name)
        {
            if (device.native || !device.name.StartsWith(name)) return false;

            for (int i = name.Length; i < device.name.Length; i++)
                if (!char.IsDigit(device.name[i]))
                    return false;
            return true;
        }

        private static TDevice Enabled<TDevice>(TDevice device) where TDevice : InputDevice
        {
            if (!device.enabled) InputSystem.EnableDevice(device);
            return device;
        }
    }
}
