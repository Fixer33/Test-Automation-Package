using System;
using System.Collections;
using System.Collections.Generic;
using Fixer33.InputManager;
using NUnit.Framework;
using UnityEngine;

namespace Fixer33.TestAutomation.Tests
{
    public class TestAutomationEditorTests
    {
        [SetUp]
        public void SetUp() => GameInput.Reset();

        [TearDown]
        public void TearDown()
        {
            TestApi.ResetStatics();
            GameInput.Reset();
        }

        [Test]
        public void UseInputDriver_DisposesTheReplacedDriverOnly()
        {
            var first = new DisposableDriver();
            var second = new DisposableDriver();

            TestApi.UseInputDriver(first);
            TestApi.UseInputDriver(first);
            Assert.AreEqual(0, first.Disposed);

            TestApi.UseInputDriver(second);
            Assert.AreEqual(1, first.Disposed);
            Assert.AreEqual(0, second.Disposed);
        }

        [Test]
        public void ResetStatics_DisposesTheCurrentDriver()
        {
            var driver = new DisposableDriver();
            TestApi.UseInputDriver(driver);

            TestApi.ResetStatics();
            TestApi.ResetStatics();

            Assert.AreEqual(1, driver.Disposed);
        }

        [Test]
        public void StateJson_WritesValuesInOrder()
        {
            var json = StateJson.Serialize(new List<KeyValuePair<string, object>>
            {
                new("name", "Door \"A\""),
                new("open", true),
                new("hp", 12.5f),
                new("pos", new Vector3(1, 2, 3)),
                new("items", new[] { "Key", "Map" }),
                new("none", null),
            });

            Assert.AreEqual("{\"name\":\"Door \\\"A\\\"\",\"open\":true,\"hp\":12.5,\"pos\":[1,2,3],\"items\":[\"Key\",\"Map\"],\"none\":null}", json);
        }

        [Test]
        public void GameInputDriver_PressesAndReleasesThroughGameInput()
        {
            var driver = new GameInputDriver();
            driver.SetButton("Jump", true);
            driver.SetVector("Move", Vector2.up);
            Assert.IsTrue(GameInput.IsPressed("Jump"));
            Assert.AreEqual(Vector2.up, GameInput.GetVector("Move"));

            driver.ReleaseAll();
            Assert.IsFalse(GameInput.IsPressed("Jump"));
            Assert.AreEqual(Vector2.zero, GameInput.GetVector("Move"));
        }

        [Test]
        public void Setup_UnknownPreset_FailsWithRegisteredNames()
        {
            TestApi.RegisterPreset("HasKey", () => { });
            var e = Assert.Throws<TestAutomationException>(() => TestApi.Setup("Missing"));
            StringAssert.Contains("HasKey", e.Message);
        }

        [Test]
        public void WaitUntil_TimesOutWithDescription()
        {
            IEnumerator wait = TestApi.WaitUntil(() => false, 0f, "door opens");
            var e = Assert.Throws<TestAutomationException>(() =>
            {
                // first MoveNext checks the condition, the timeout has already passed on the second
                wait.MoveNext();
                System.Threading.Thread.Sleep(5);
                wait.MoveNext();
            });
            StringAssert.Contains("door opens", e.Message);
        }

        private sealed class DisposableDriver : IInputDriver, IDisposable
        {
            public int Disposed { get; private set; }
            public void SetButton(string action, bool pressed) { }
            public void SetVector(string action, Vector2 value) { }
            public void ReleaseAll() { }
            public void Dispose() => Disposed++;
        }
    }
}
