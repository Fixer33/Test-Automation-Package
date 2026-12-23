# Test Automation - Usage Guide

## Installation
Install `com.fixer33.input-manager` (`https://github.com/Fixer33/InputManagerPackage.git`), then this package (`https://github.com/Fixer33/Test-Automation-Package.git`), through UPM Git URLs or `com.fixer33.package-installer`.

## 1. Game test hooks
Create `Assets/TestAutomation/<Game>.TestHooks.asmdef` referencing `com.fixer33.test-automation`, with define constraint `UNITY_EDITOR || DEVELOPMENT_BUILD`, and one class:

```csharp
using System.Collections;
using Fixer33.TestAutomation;
using UnityEngine;

static class TestHooks
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        TestApi.RegisterPlayer(() => GameObject.FindWithTag("Player")?.transform);
        TestApi.RegisterPreset("HasKey", () => Object.FindAnyObjectByType<Inventory>().Add("Key"));
        TestApi.AddStateProvider("hp", () => Object.FindAnyObjectByType<Health>()?.Current);
        TestApi.RegisterScenario("StartToGoal", StartToGoal);
    }

    static IEnumerator StartToGoal()
    {
        yield return TestApi.MoveTo(GameObject.Find("Goal").transform.position, 1f, 120f);
        yield return TestApi.WaitUntil(() => Object.FindAnyObjectByType<LevelEnd>().Reached, 10f, "level end reached");
    }
}
```

Game code never references this package. Only the hooks assembly and test assemblies do.

## 2. PlayMode tests
A test assembly referencing `com.fixer33.test-automation` (and `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll`, define constraint `UNITY_INCLUDE_TESTS`):

```csharp
[UnityTest]
public IEnumerator Jump_LeavesGround()
{
    yield return TestApi.LoadScene("TestRoom");
    TestApi.SetSeed(1);
    var body = TestApi.Player.GetComponent<Rigidbody>();
    yield return TestApi.Press("Jump");
    yield return TestApi.WaitUntil(() => body.position.y > 0.5f, 2f, "player leaves the ground");
}
```

| Call | Use |
|---|---|
| `Press(action, seconds = 0.1f)` | Tap or hold-for-duration a button action |
| `Hold(action)` / `Release(action)` | Keep a button held across steps |
| `Move(input, seconds)` / `SetMove(input)` | Push the move action (`MoveAction`, default "Move"; x = right, y = forward) |
| `MoveTo(target, tolerance, timeout)` | Walk the player to a point; NavMesh path when available; fails if stuck 2 s |
| `WaitUntil(condition, timeout, description)` | Prefer over fixed waits; the description is the failure message |
| `Setup(preset)` | Game-registered setup (spawn, items, skip intro) |
| `SetTimeScale(scale)` | Speed tests up |

For top-down or 2D games set `TestApi.WorldToMoveInput` to convert world directions into your move input.

## 3. Games without input-manager
Register the device fallback in the hooks (requires `com.unity.inputsystem`):

```csharp
using Fixer33.TestAutomation.InputSystemSupport;

TestApi.UseInputDriver(new InputSystemDeviceDriver(new()
{
    ["Move"] = "<Gamepad>/leftStick",
    ["Jump"] = "<Gamepad>/buttonSouth",
    ["Interact"] = "<Gamepad>/buttonWest",
}));
```

The game's own Input Actions must have gamepad bindings for these controls.

### Input and window focus
With the Input System's default settings, a focus change resets or disables virtual devices, so held and pressed keys get lost while you work in another window.

**By default** nothing has to be done: when `com.unity.inputsystem` is installed, the first input sent through `TestApi` in Play Mode (or a `TestApi.Run`) sets `backgroundBehavior = IgnoreFocus` and, in the Editor, `editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView`, and keeps virtual devices from being reset when the Editor is activated again. The original values come back when Play Mode exits or the application quits. A test's end is not detected: call `TestInputFocus.Restore()` in teardown if the rest of the play session needs the original settings.

**Opt out**, in the hooks or a test's setup (it is on again in the next play session):

```csharp
TestInputFocus.Automatic = false;
```

**Explicit control**, e.g. for input that does not go through `TestApi`:

```csharp
using (TestInputFocus.Ignore())
{
    // scopes nest; the original settings come back when the last one ends
}
```

`TestInputFocus.Restore()` ends every scope at once.

**A game's own `IInputDriver`** on virtual devices is covered as long as its input goes through `TestApi`. Get devices by name with `TestInputDevices` and implement `IDisposable`, so replacing the driver does not leak them (reference `com.fixer33.test-automation.InputSystem` in the hooks asmdef):

```csharp
sealed class KeyboardDriver : IInputDriver, IDisposable
{
    private const string Name = "MyGameTestKeyboard";
    private Keyboard Keyboard => TestInputDevices.GetOrAdd<Keyboard>(Name);

    // SetButton, SetVector, ReleaseAll queue state events on Keyboard

    public void Dispose() => TestInputDevices.Remove(Name);
}
```

## 4. Live driving from the Editor
With the `unity` CLI (Play Mode running):

```bash
unity command script eval 'Fixer33.TestAutomation.TestApi.Run(Fixer33.TestAutomation.TestApi.MoveTo(new UnityEngine.Vector3(4,0,10)));'
unity command script eval 'Fixer33.TestAutomation.TestApi.RunStatus'
unity command script eval 'Fixer33.TestAutomation.TestApi.GetState()'
```

`GetState()` includes `frame`; if it doesn't advance between calls, Play Mode is frozen (unfocused Editor), not the game.

## 5. Smoke runs
1. Build: menu **Tools/Fixer33/Test Automation/Smoke Build (Windows)**, or `Fixer33.TestAutomation.Editor.SmokeBuild.Build()`. Output: `Builds/Smoke/<Product>.exe`.
2. Run: `<Product>.exe -smoke StartToGoal -smokeResult result.json [-smokeRole solo|host|client] [-smokeTimeout 300]`.
3. Result: JSON with `scenario, role, passed, error, seconds, avgFps, minFps, finalState`; exit code 0 or 1.

Co-op (NGO installed): start one instance with `-smokeRole host`, then one with `-smokeRole client`; the host waits for `NetcodeSmokeRoles.ExpectedPlayers` (default 2) before the scenario. The scene must contain the NetworkManager; its transport settings are used as they are (default 127.0.0.1:7777). If the game's own menu starts the network, set `SmokeRunner.RoleSetup` in the hooks instead.

## 6. Pre-flight scan
Before handing a change over, scan the prefabs and scenes it touched for missing scripts and broken references (from the live Editor):

```bash
unity command script eval 'Fixer33.TestAutomation.Editor.PreflightChecks.ScanMissingReferences("Assets/UI/Prefabs/Shop.prefab;Assets/Scenes/Lobby/Lobby.unity")'
```

Returns `{"checked":2,"problems":[{"asset","object","component","field","problem"}]}`. Scenes that aren't open are opened additively and closed again without saving.

## Pitfalls
- Don't test by setting positions or calling gameplay methods; that tests the bot, not the game. Shortcuts belong in presets for setup only.
- `WaitUntil` timeouts are real seconds; game-time waits (`Press`, `Move`, `WaitSeconds`) follow `Time.timeScale`.
- `RegisterPlayer(Transform)` goes stale after a scene load; prefer the resolver overload.
- Commit the `.meta` files Unity generates; packages installed from Git are read-only and fail without them.
