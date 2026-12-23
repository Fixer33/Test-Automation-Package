#if FIXER33_INPUT_SYSTEM
using System.Collections.Generic;
using System.Linq;
using Fixer33.TestAutomation.InputSystemSupport;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Fixer33.TestAutomation.Tests
{
    public class TestAutomationInputSystemTests
    {
        private const string DeviceName = "TestAutomationTestsKeyboard";
        private const string DriverDeviceName = "TestAutomationGamepad";

        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;

        [SetUp]
        public void SetUp()
        {
            TestInputFocus.Restore();
            _background = InputSystem.settings.backgroundBehavior;
            _editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        }

        [TearDown]
        public void TearDown()
        {
            TestInputFocus.Restore();
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorBehavior;
            TestInputDevices.Remove(DeviceName);
            TestInputDevices.Remove(DriverDeviceName);
        }

        [Test]
        public void TestInputFocus_NestedScopes_RestoreTheOriginalsOnce()
        {
            var settings = InputSystem.settings;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.ResetAndDisableNonBackgroundDevices;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.PointersAndKeyboardsRespectGameViewFocus;

            var outer = TestInputFocus.Ignore();
            var inner = TestInputFocus.Ignore();
            Assert.AreEqual(InputSettings.BackgroundBehavior.IgnoreFocus, settings.backgroundBehavior);
            Assert.AreEqual(InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView, settings.editorInputBehaviorInPlayMode);

            inner.Dispose();
            inner.Dispose();
            Assert.IsTrue(TestInputFocus.IsIgnored);
            Assert.AreEqual(InputSettings.BackgroundBehavior.IgnoreFocus, settings.backgroundBehavior);

            outer.Dispose();
            Assert.IsFalse(TestInputFocus.IsIgnored);
            Assert.AreEqual(InputSettings.BackgroundBehavior.ResetAndDisableNonBackgroundDevices, settings.backgroundBehavior);
            Assert.AreEqual(InputSettings.EditorInputBehaviorInPlayMode.PointersAndKeyboardsRespectGameViewFocus, settings.editorInputBehaviorInPlayMode);

            // nothing is written a second time
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.ResetAndDisableAllDevices;
            outer.Dispose();
            TestInputFocus.Restore();
            Assert.AreEqual(InputSettings.BackgroundBehavior.ResetAndDisableAllDevices, settings.backgroundBehavior);
        }

        [Test]
        public void TestInputFocus_AnswersSyncRequestsOfVirtualDevices()
        {
            var keyboard = TestInputDevices.GetOrAdd<Keyboard>(DeviceName);
            using (TestInputFocus.Ignore())
            {
                var sync = RequestSyncCommand.Create();
                Assert.GreaterOrEqual(keyboard.ExecuteCommand(ref sync), 0L);
            }
        }

        [Test]
        public void TestInputDevices_ReusesAndEnablesTheDevice()
        {
            var first = TestInputDevices.GetOrAdd<Keyboard>(DeviceName);
            InputSystem.DisableDevice(first);

            var second = TestInputDevices.GetOrAdd<Keyboard>(DeviceName);

            Assert.AreSame(first, second);
            Assert.IsTrue(second.enabled);
            Assert.AreEqual(1, Count(DeviceName));
        }

        [Test]
        public void TestInputDevices_RemovesNumberedCopiesToo()
        {
            InputSystem.AddDevice<Keyboard>(DeviceName);
            InputSystem.AddDevice<Keyboard>(DeviceName);

            TestInputDevices.Remove(DeviceName);

            Assert.AreEqual(0, Count(DeviceName));
        }

        [Test]
        public void InputSystemDeviceDriver_KeepsOneDeviceAndRemovesIt()
        {
            InputSystem.AddDevice<Gamepad>(DriverDeviceName); // left over from an earlier session
            var driver = new InputSystemDeviceDriver(new Dictionary<string, string> { ["Jump"] = "<Gamepad>/buttonSouth" });
            Assert.AreEqual(0, Count(DriverDeviceName));

            driver.SetButton("Jump", true);
            driver.SetButton("Jump", false);
            Assert.AreEqual(1, Count(DriverDeviceName));

            driver.Dispose();
            driver.Dispose();
            Assert.AreEqual(0, Count(DriverDeviceName));
        }

        private static int Count(string name) => InputSystem.devices.Count(d => d.name.StartsWith(name));
    }
}
#endif
