using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Fixer33.TestAutomation.InputSystemSupport
{
    /// <summary>
    /// Fallback driver for games that read the Input System directly (not com.fixer33.input-manager):
    /// presses controls on virtual devices added for the test, so the game's own Input Actions respond.
    /// Map each action to a control path, e.g. ["Jump"] = "&lt;Gamepad&gt;/buttonSouth", ["Move"] = "&lt;Gamepad&gt;/leftStick".
    /// The devices are named "TestAutomation" + layout; leftovers of that name are removed when the driver is created.
    /// </summary>
    public sealed class InputSystemDeviceDriver : IInputDriver, IDisposable
    {
        private readonly Dictionary<string, string> _paths;
        private readonly Dictionary<string, InputControl> _controls = new();
        private readonly HashSet<InputDevice> _devices = new();

        public InputSystemDeviceDriver(Dictionary<string, string> actionToControlPath)
        {
            _paths = actionToControlPath ?? throw new ArgumentNullException(nameof(actionToControlPath));

            foreach (var path in _paths.Values)
                if (TryGetLayout(path, out var layout))
                    TestInputDevices.Remove(DeviceName(layout));
        }

        public void SetButton(string action, bool pressed)
        {
            var control = Resolve(action);
            if (control is InputControl<float> axis) Write(axis, pressed ? 1f : 0f);
            else throw new TestAutomationException($"Control for '{action}' ({control.path}) is not a button.");
        }

        public void SetVector(string action, Vector2 value)
        {
            var control = Resolve(action);
            if (control is InputControl<Vector2> vector) Write(vector, value);
            else throw new TestAutomationException($"Control for '{action}' ({control.path}) is not a stick or vector.");
        }

        public void ReleaseAll()
        {
            foreach (var control in _controls.Values)
            {
                if (control is InputControl<float> axis) Write(axis, 0f);
                else if (control is InputControl<Vector2> vector) Write(vector, Vector2.zero);
            }
        }

        public void Dispose()
        {
            foreach (var device in _devices)
                if (device.added) InputSystem.RemoveDevice(device);
            _devices.Clear();
            _controls.Clear();
        }

        private InputControl Resolve(string action)
        {
            if (_controls.TryGetValue(action, out var control) && control.device.added)
            {
                if (!control.device.enabled) InputSystem.EnableDevice(control.device);
                return control;
            }

            if (!_paths.TryGetValue(action, out var path))
                throw new TestAutomationException($"No control path mapped for action '{action}'.");
            if (!TryGetLayout(path, out var layout))
                throw new TestAutomationException($"Control path '{path}' must start with a device layout, e.g. <Gamepad>/buttonSouth.");

            var device = TestInputDevices.GetOrAdd(layout, DeviceName(layout));
            _devices.Add(device);

            control = InputControlPath.TryFindControl(device, path)
                      ?? throw new TestAutomationException($"Control '{path}' not found on {layout}.");
            _controls[action] = control;
            return control;
        }

        private static bool TryGetLayout(string path, out string layout)
        {
            int close = path?.IndexOf('>') ?? -1;
            layout = close > 0 && path[0] == '<' ? path.Substring(1, close - 1) : null;
            return layout != null;
        }

        private static string DeviceName(string layout) => "TestAutomation" + layout;

        private static void Write<T>(InputControl<T> control, T value) where T : struct
        {
            if (!control.device.added) return; // nothing is held on a removed device

            using (StateEvent.From(control.device, out var eventPtr))
            {
                control.WriteValueIntoEvent(value, eventPtr);
                InputSystem.QueueEvent(eventPtr);
            }
        }
    }
}
