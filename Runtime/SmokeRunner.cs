using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Fixer33.TestAutomation
{
    /// <summary>
    /// Runs a registered scenario in a development build started with
    /// -smoke &lt;Scenario&gt; [-smokeResult &lt;path&gt;] [-smokeRole solo|host|client] [-smokeTimeout &lt;seconds&gt;],
    /// writes a JSON result and quits with exit code 0 (passed) or 1 (failed).
    /// </summary>
    public static class SmokeRunner
    {
        /// <summary>
        /// Prepares the role before the scenario runs. Default handles "solo" only; the optional
        /// Netcode assembly replaces it to start host/client. A game whose own flow starts the
        /// network can set its own.
        /// </summary>
        public static Func<string, IEnumerator> RoleSetup { get; set; } = DefaultRoleSetup;

        public static bool IsActive { get; private set; }
        public static string Role { get; private set; } = "solo";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RoleSetup = DefaultRoleSetup;
            IsActive = false;
            Role = "solo";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            string scenario = Arg("-smoke");
            if (string.IsNullOrEmpty(scenario)) return;

            IsActive = true;
            Role = Arg("-smokeRole") ?? "solo";
            string resultPath = Arg("-smokeResult") ?? Path.Combine(Application.persistentDataPath, $"smoke-{Role}.json");
            float timeout = float.TryParse(Arg("-smokeTimeout"), NumberStyles.Float, CultureInfo.InvariantCulture, out var t) ? t : 300f;
            TestRunnerHost.Instance.StartCoroutine(RunScenario(scenario, resultPath, timeout));
        }

        private static IEnumerator RunScenario(string scenario, string resultPath, float timeout)
        {
            yield return null; // let the game's TestHooks register first

            float start = Time.realtimeSinceStartup;
            string error = null;
            bool finished = false;
            var fps = new FpsSampler();

            TestRunnerHost.Instance.StartCoroutine(TestRunnerHost.Guarded(Body(scenario), e =>
            {
                error = e;
                finished = true;
            }));

            while (!finished)
            {
                fps.Sample();
                if (Time.realtimeSinceStartup - start > timeout)
                {
                    error = $"Timed out after {timeout} s";
                    break;
                }
                yield return null;
            }

            bool passed = error == null;
            var result = new List<KeyValuePair<string, object>>
            {
                new("scenario", scenario),
                new("role", Role),
                new("passed", passed),
                new("error", error),
                new("seconds", Time.realtimeSinceStartup - start),
                new("avgFps", fps.Average),
                new("minFps", fps.Minimum),
                new("finalState", TestApi.GetStateValues()),
            };

            try
            {
                var dir = Path.GetDirectoryName(Path.GetFullPath(resultPath));
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(resultPath, StateJson.Serialize(result));
            }
            catch (Exception e)
            {
                Debug.LogError($"SmokeRunner: can't write result to {resultPath}: {e.Message}");
            }

            Debug.Log($"SmokeRunner: {scenario} ({Role}) {(passed ? "passed" : "failed: " + error)}");
            Application.Quit(passed ? 0 : 1);
        }

        private static IEnumerator Body(string scenario)
        {
            yield return RoleSetup(Role);
            if (!TestApi.TryGetScenario(scenario, out var routine))
                throw new TestAutomationException($"Scenario '{scenario}' is not registered. Register it with TestApi.RegisterScenario in the game's TestHooks.");
            yield return routine();
        }

        private static IEnumerator DefaultRoleSetup(string role)
        {
            if (role != "solo")
                throw new TestAutomationException($"Role '{role}' needs Netcode for GameObjects and the com.fixer33.test-automation.Netcode assembly.");
            yield break;
        }

        private static string Arg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        private sealed class FpsSampler
        {
            private int _frames;
            private float _totalTime;
            private int _windowFrames;
            private float _windowTime;
            private float _skip = 2f; // ignore loading hitches at the start

            public float Average => _totalTime > 0f ? _frames / _totalTime : 0f;
            public float Minimum { get; private set; } = -1f;

            public void Sample()
            {
                float dt = Time.unscaledDeltaTime;
                if (_skip > 0f)
                {
                    _skip -= dt;
                    return;
                }

                _frames++;
                _totalTime += dt;
                _windowFrames++;
                _windowTime += dt;
                if (_windowTime >= 1f)
                {
                    float windowFps = _windowFrames / _windowTime;
                    Minimum = Minimum < 0f ? windowFps : Mathf.Min(Minimum, windowFps);
                    _windowFrames = 0;
                    _windowTime = 0f;
                }
            }
        }
    }
}
