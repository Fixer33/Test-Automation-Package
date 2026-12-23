using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Fixer33.TestAutomation.InputSystemSupport
{
    /// <summary>
    /// Keeps simulated input working while the window loses and regains focus: virtual devices are not reset or
    /// disabled, and in the Editor all input goes to the Game View. The project's own input settings are put back
    /// when the last scope ends, on <see cref="Restore"/>, when Play Mode exits and when the application quits.
    /// Applied automatically in Play Mode on the first input sent through <see cref="TestApi"/> (see <see cref="Automatic"/>).
    /// </summary>
    public static class TestInputFocus
    {
        private static readonly HashSet<Scope> Scopes = new();
        private static IDisposable _automaticScope;
        private static bool _automatic = true;

        private static InputSettings _settings; // non-null while the settings are changed
        private static InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private static InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
#endif

        /// <summary>
        /// Opt-out: set to false to leave the input settings alone when TestApi sends input. Scopes taken with
        /// <see cref="Ignore"/> are not affected. Reset to true when a play session starts.
        /// </summary>
        public static bool Automatic
        {
            get => _automatic;
            set
            {
                _automatic = value;
                if (value) return;
                _automaticScope?.Dispose();
                _automaticScope = null;
            }
        }

        /// <summary>True while the input settings are changed to ignore focus.</summary>
        public static bool IsIgnored => _settings != null;

        /// <summary>Ignores window focus until the returned scope (and every other one) is disposed.</summary>
        public static IDisposable Ignore()
        {
            var scope = new Scope();
            Scopes.Add(scope);
            Apply();
            return scope;
        }

        /// <summary>Ends every scope, the automatic one included, and puts the original input settings back.</summary>
        public static void Restore()
        {
            Scopes.Clear();
            _automaticScope = null;
            RestoreSettings();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Restore();
            _automatic = true;
            TestApi.SendingInput -= OnSendingInput;
            TestApi.SendingInput += OnSendingInput;
        }

        private static void OnSendingInput()
        {
            if (!_automatic || !Application.isPlaying) return;

            if (_automaticScope == null) _automaticScope = Ignore();
            else if (_settings != InputSystem.settings) Apply(); // the settings object was replaced
        }

        private static unsafe void Apply()
        {
            var settings = InputSystem.settings;
            if (_settings != settings)
            {
                RestoreSettings(); // the previous settings object, if it was replaced
                _settings = settings;
                _background = settings.backgroundBehavior;
#if UNITY_EDITOR
                _editorBehavior = settings.editorInputBehaviorInPlayMode;
#endif
            }

            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif

            InputSystem.onDeviceCommand -= OnDeviceCommand;
            InputSystem.onDeviceCommand += OnDeviceCommand;
            Application.quitting -= Restore;
            Application.quitting += Restore;
#if UNITY_EDITOR
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            AssemblyReloadEvents.beforeAssemblyReload += Restore;
#endif

            // A focus change before this call may have switched a virtual device off
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
                if (!devices[i].native && !devices[i].enabled)
                    InputSystem.EnableDevice(devices[i]);
        }

        private static unsafe void RestoreSettings()
        {
            if (ReferenceEquals(_settings, null)) return;

            InputSystem.onDeviceCommand -= OnDeviceCommand;
            Application.quitting -= Restore;
#if UNITY_EDITOR
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Restore;
#endif

            if (_settings) // the object may have been destroyed
            {
                _settings.backgroundBehavior = _background;
#if UNITY_EDITOR
                _settings.editorInputBehaviorInPlayMode = _editorBehavior;
#endif
            }

            _settings = null;
        }

        // When the Editor is activated again, the Input System resets every device that can't sync its state, which
        // releases held keys on virtual devices whatever the settings say. Answering the sync request keeps them.
        private static unsafe long? OnDeviceCommand(InputDevice device, InputDeviceCommand* command)
        {
            if (_settings == null || device.native || command->type != RequestSyncCommand.Type) return null;
            return InputDeviceCommand.GenericSuccess;
        }

#if UNITY_EDITOR
        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) Restore();
        }
#endif

        private sealed class Scope : IDisposable
        {
            public void Dispose()
            {
                if (Scopes.Remove(this) && Scopes.Count == 0) RestoreSettings();
            }
        }
    }
}
