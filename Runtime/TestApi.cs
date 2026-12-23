using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Fixer33.TestAutomation
{
    /// <summary>
    /// Drives a game the way a player does, for PlayMode bot tests, live exploration from the
    /// Editor and smoke runs of development builds. Only exists in the Editor and development builds.
    /// </summary>
    public static class TestApi
    {
        private static readonly Dictionary<string, Action> Presets = new();
        private static readonly Dictionary<string, Func<IEnumerator>> Scenarios = new();
        private static readonly Dictionary<string, Func<object>> StateProviders = new();
        private static Func<Transform> _playerResolver = DefaultPlayerResolver;
        private static IInputDriver _driver;

        /// <summary>Raised before simulated input is sent and when <see cref="Run"/> starts.</summary>
        internal static event Action SendingInput;

        /// <summary>Name of the vector action used for movement.</summary>
        public static string MoveAction { get; set; } = "Move";

        /// <summary>
        /// Turns a world-space direction into the move input the game expects.
        /// Default: camera-relative, x = right, y = forward. Override for top-down or 2D games.
        /// </summary>
        public static Func<Vector3, Vector2> WorldToMoveInput { get; set; } = DefaultWorldToMoveInput;

        /// <summary>Where simulated input goes. Default: com.fixer33.input-manager's GameInput.Virtual.</summary>
        public static IInputDriver InputDriver => _driver ??= new GameInputDriver();

        /// <summary>"idle", "running", "passed" or "failed: reason" for the last <see cref="Run"/>.</summary>
        public static string RunStatus { get; private set; } = "idle";

        /// <summary>The player, as resolved now (default: the object tagged "Player").</summary>
        public static Transform Player
        {
            get
            {
                var player = _playerResolver?.Invoke();
                return player ? player : null;
            }
        }

        // ---------- Registration (from the game's TestHooks) ----------

        public static void RegisterPlayer(Transform player) => _playerResolver = () => player;

        /// <summary>Preferred: resolves the player on every use, so it survives scene loads.</summary>
        public static void RegisterPlayer(Func<Transform> resolver) => _playerResolver = resolver ?? DefaultPlayerResolver;

        public static void RegisterPreset(string name, Action apply) => Presets[name] = apply;

        public static void RegisterScenario(string name, Func<IEnumerator> scenario) => Scenarios[name] = scenario;

        public static bool TryGetScenario(string name, out Func<IEnumerator> scenario) => Scenarios.TryGetValue(name, out scenario);

        public static void AddStateProvider(string key, Func<object> provider) => StateProviders[key] = provider;

        /// <summary>Replaces the input driver. The previous one releases its input and is disposed if it is IDisposable.</summary>
        public static void UseInputDriver(IInputDriver driver)
        {
            var previous = _driver;
            previous?.ReleaseAll();
            _driver = driver;
            if (!ReferenceEquals(previous, driver)) (previous as IDisposable)?.Dispose();
        }

        // ---------- Setup ----------

        public static void Setup(string preset)
        {
            if (!Presets.TryGetValue(preset, out var apply))
                throw new TestAutomationException($"Preset '{preset}' is not registered. Registered: {Join(Presets.Keys)}.");
            apply();
        }

        public static void SetSeed(int seed) => UnityEngine.Random.InitState(seed);

        public static void SetTimeScale(float scale) => Time.timeScale = scale;

        public static IEnumerator LoadScene(string sceneName)
        {
            var operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
                throw new TestAutomationException($"Scene '{sceneName}' can't be loaded. Is it in Build Settings?");
            while (!operation.isDone) yield return null;
            yield return null;
        }

        // ---------- Input ----------

        public static IEnumerator Press(string action, float seconds = 0.1f)
        {
            BeginInput().SetButton(action, true);
            yield return null;
            yield return null;
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
            BeginInput().SetButton(action, false);
            yield return null;
            yield return null;
        }

        public static void Hold(string action) => BeginInput().SetButton(action, true);

        public static void Release(string action) => BeginInput().SetButton(action, false);

        public static void SetMove(Vector2 input) => BeginInput().SetVector(MoveAction, input);

        public static IEnumerator Move(Vector2 input, float seconds)
        {
            SetMove(input);
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
            SetMove(Vector2.zero);
            yield return null;
        }

        /// <summary>
        /// Walks the player to a point through move input, following a NavMesh path when one exists.
        /// Fails with the reason when the player gets stuck or the timeout passes.
        /// </summary>
        public static IEnumerator MoveTo(Vector3 target, float tolerance = 0.5f, float timeout = 20f)
        {
            var player = Player;
            if (!player)
                throw new TestAutomationException("No player. Tag the player 'Player' or call TestApi.RegisterPlayer in the game's TestHooks.");

            var points = BuildPath(player.position, target);
            float start = Time.realtimeSinceStartup;
            float lastProgress = start;
            Vector3 lastPosition = player.position;
            int index = 0;

            try
            {
                while (index < points.Count)
                {
                    player = Player;
                    if (!player) throw new TestAutomationException("The player was destroyed while moving.");

                    float now = Time.realtimeSinceStartup;
                    Vector3 toPoint = points[index] - player.position;
                    toPoint.y = 0f;
                    bool isLast = index == points.Count - 1;
                    if (toPoint.magnitude <= (isLast ? tolerance : Mathf.Max(tolerance, 0.4f)))
                    {
                        index++;
                        continue;
                    }

                    SetMove(WorldToMoveInput(toPoint.normalized));

                    if ((player.position - lastPosition).sqrMagnitude > 0.01f)
                    {
                        lastPosition = player.position;
                        lastProgress = now;
                    }
                    else if (now - lastProgress > 2f)
                    {
                        throw new TestAutomationException(
                            $"Player stuck at {Format(player.position)} on the way to {Format(target)}: no movement for 2 s. Next point {Format(points[index])}.");
                    }

                    if (now - start > timeout)
                    {
                        throw new TestAutomationException(
                            $"MoveTo {Format(target)} timed out after {timeout} s; player at {Format(player.position)}, {Vector3.Distance(player.position, target):0.0} m away.");
                    }

                    yield return null;
                }
            }
            finally
            {
                SetMove(Vector2.zero);
            }
        }

        // ---------- Waiting ----------

        /// <summary>Waits until the condition is true; fails with the description after the timeout (real seconds).</summary>
        public static IEnumerator WaitUntil(Func<bool> condition, float timeout, string description)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end)
                    throw new TestAutomationException($"Timed out after {timeout} s waiting for: {description}");
                yield return null;
            }
        }

        public static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        // ---------- State ----------

        /// <summary>JSON snapshot: scene, frame, time, player position, plus every registered state provider.</summary>
        public static string GetState() => StateJson.Serialize(GetStateValues());

        /// <summary>The values behind <see cref="GetState"/>, for embedding in other results.</summary>
        public static List<KeyValuePair<string, object>> GetStateValues()
        {
            var player = Player;
            var values = new List<KeyValuePair<string, object>>
            {
                new("scene", SceneManager.GetActiveScene().name),
                new("frame", Time.frameCount),
                new("time", Time.time),
                new("timeScale", Time.timeScale),
                new("isPlaying", Application.isPlaying),
                new("player", player ? (object)player.position : null),
                new("runStatus", RunStatus),
            };

            foreach (var pair in StateProviders)
            {
                object value;
                try { value = pair.Value(); }
                catch (Exception e) { value = "error: " + e.Message; }
                values.Add(new KeyValuePair<string, object>(pair.Key, value));
            }

            return values;
        }

        // ---------- Live runs (Editor exploration) ----------

        /// <summary>Runs a routine in Play Mode; poll <see cref="RunStatus"/> for the result.</summary>
        public static void Run(IEnumerator routine)
        {
            if (!Application.isPlaying)
                throw new TestAutomationException("TestApi.Run needs Play Mode.");
            RunStatus = "running";
            SendingInput?.Invoke();
            TestRunnerHost.Instance.StartCoroutine(TestRunnerHost.Guarded(routine, error =>
            {
                RunStatus = error == null ? "passed" : "failed: " + error;
                if (error != null) InputDriver.ReleaseAll();
            }));
        }

        // ---------- Internals ----------

        private static IInputDriver BeginInput()
        {
            SendingInput?.Invoke();
            return InputDriver;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            Presets.Clear();
            Scenarios.Clear();
            StateProviders.Clear();
            _playerResolver = DefaultPlayerResolver;
            try { (_driver as IDisposable)?.Dispose(); }
            catch (Exception e) { Debug.LogException(e); }
            _driver = null;
            MoveAction = "Move";
            WorldToMoveInput = DefaultWorldToMoveInput;
            RunStatus = "idle";
        }

        private static Transform DefaultPlayerResolver()
        {
            var player = GameObject.FindWithTag("Player");
            return player ? player.transform : null;
        }

        private static Vector2 DefaultWorldToMoveInput(Vector3 worldDirection)
        {
            var camera = Camera.main;
            Vector3 forward = camera ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return Vector2.ClampMagnitude(new Vector2(Vector3.Dot(worldDirection, right), Vector3.Dot(worldDirection, forward)), 1f);
        }

        private static List<Vector3> BuildPath(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(from, out var start, 2f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(to, out var end, 2f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete
                && path.corners.Length > 1)
            {
                var points = new List<Vector3>(path.corners);
                points.RemoveAt(0);
                points[points.Count - 1] = to;
                return points;
            }
            return new List<Vector3> { to };
        }

        private static string Format(Vector3 v) => $"({v.x:0.0}, {v.y:0.0}, {v.z:0.0})";

        private static string Join(IEnumerable<string> items)
        {
            var text = string.Join(", ", items);
            return text.Length == 0 ? "none" : text;
        }
    }
}
