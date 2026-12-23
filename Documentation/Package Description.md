# Test Automation (com.fixer33.test-automation) - Package Description

## Purpose
Let agents (and people) test a game the way a player plays it: simulated input, walking to points, waiting for conditions, reading game state as JSON, and running whole development builds start to goal. Built for an automated pipeline where agents do all functional testing and the developer only judges feel.

## Who uses it
The author's Unity games: their PlayMode tests, a dev-only `TestHooks` assembly in each game, and Claude Code agents driving the Editor through the `unity` CLI.

## Architecture
- `TestApi` (static): the whole test-facing API. Registration (player, presets, scenarios, state providers), setup, input, waiting, state, live runs.
- `IInputDriver`: where simulated input goes. `GameInputDriver` (default) writes to `GameInput.Virtual` of `com.fixer33.input-manager`; `InputSystemDeviceDriver` (optional assembly) presses controls on virtual Input System devices for games that don't use input-manager. A replaced `IDisposable` driver is disposed.
- `TestInputFocus` (InputSystem assembly): changes the input settings so focus changes don't reset or disable virtual devices, and puts them back. Subscribes to `TestApi`'s internal input event, so the core stays free of the Input System.
- `TestInputDevices` (InputSystem assembly): one virtual device per name.
- `TestRunnerHost` (internal): hidden object that runs routines, flattening nested IEnumerators and catching the first exception.
- `SmokeRunner` (static): starts when a build is launched with `-smoke <Scenario>`, runs the role setup and the scenario, samples FPS, writes a JSON result, quits with 0 or 1.
- `NetcodeSmokeRoles` (optional assembly): host/client role setup with NGO.
- `SmokeBuild` (Editor): Windows development build to `Builds/Smoke/`.
- `StateJson`: dependency-free JSON writer.

## Public API
| Type | Members |
|---|---|
| `TestApi` | `RegisterPlayer`, `RegisterPreset`, `RegisterScenario`, `TryGetScenario`, `AddStateProvider`, `UseInputDriver`, `Setup`, `SetSeed`, `SetTimeScale`, `LoadScene`, `Press`, `Hold`, `Release`, `SetMove`, `Move`, `MoveTo`, `WaitUntil`, `WaitSeconds`, `GetState`, `GetStateValues`, `Run`, `RunStatus`, `Player`, `MoveAction`, `WorldToMoveInput`, `InputDriver` |
| `SmokeRunner` | `RoleSetup`, `IsActive`, `Role` |
| `TestInputFocus` | `Ignore`, `Restore`, `Automatic`, `IsIgnored` |
| `TestInputDevices` | `GetOrAdd`, `Remove` |
| `NetcodeSmokeRoles` | `StartRole`, `ExpectedPlayers` |
| `SmokeBuild` | `Build` (menu Tools/Fixer33/Test Automation/Smoke Build (Windows)) |
| `IInputDriver`, `GameInputDriver`, `InputSystemDeviceDriver`, `StateJson`, `TestAutomationException` | |

## Assemblies
| Asmdef | Constraints | Notes |
|---|---|---|
| `com.fixer33.test-automation` | `UNITY_EDITOR \|\| DEVELOPMENT_BUILD` | References `com.fixer33.input-manager`. Not auto-referenced: game code can't depend on it by accident. |
| `com.fixer33.test-automation.InputSystem` | + `FIXER33_INPUT_SYSTEM` (com.unity.inputsystem ≥ 1.4.0) | Device driver, focus handling, device helpers. Allows unsafe code. |
| `com.fixer33.test-automation.Netcode` | + `FIXER33_NETCODE` (com.unity.netcode.gameobjects ≥ 1.0.0) | Host/client roles. |
| `com.fixer33.test-automation.Editor` | Editor only | Smoke build. |
| `com.fixer33.test-automation.Editor.Tests` | `UNITY_INCLUDE_TESTS` | EditMode tests. |

## Dependencies
`com.fixer33.input-manager` (required). The AI module (NavMesh) for `MoveTo` paths; without a NavMesh, `MoveTo` walks straight.

## Current state
1.2.0: complete core, optional Input System and Netcode parts, EditMode tests. Not covered by tests yet: `MoveTo`, smoke runs and the optional assemblies (they need a game scene, a build, or optional packages).
