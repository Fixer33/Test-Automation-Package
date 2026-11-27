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
    /// </summary>
    public sealed class InputSystemDeviceDriver : IInputDriver, IDisposable
    {
        private readonly Dictionary<string, string> _paths;
        private readonly Dictionary<string, InputControl> _controls = new();
        private readonly List<InputDevice> _devices = new();

        public InputSystemDeviceDriver(Dictionary<string, string> actionToControlPath)
        {
            _paths = actionToControlPath ?? throw new ArgumentNullException(nameof(actionToControlPath));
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
            if (_controls.TryGetValue(action, out var control)) return control;
            if (!_paths.TryGetValue(action, out var path))
                throw new TestAutomationException($"No control path mapped for action '{action}'.");

            int close = path.IndexOf('>');
            if (!path.StartsWith("<") || close < 0)
                throw new TestAutomationException($"Control path '{path}' must start with a device layout, e.g. <Gamepad>/buttonSouth.");

            string layout = path.Substring(1, close - 1);
            var device = _devices.Find(d => d.layout == layout);
            if (device == null)
            {
                device = InputSystem.AddDevice(layout, "TestAutomation" + layout);
                _devices.Add(device);
            }

            control = InputControlPath.TryFindControl(device, path)
                      ?? throw new TestAutomationException($"Control '{path}' not found on {layout}.");
            _controls[action] = control;
            return control;
        }

        private static void Write<T>(InputControl<T> control, T value) where T : struct
        {
            using (StateEvent.From(control.device, out var eventPtr))
            {
                control.WriteValueIntoEvent(value, eventPtr);
                InputSystem.QueueEvent(eventPtr);
            }
        }
    }
}
