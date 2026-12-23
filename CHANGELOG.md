## [1.2.0] - 2026-12-23

### Added
- `TestInputFocus` (InputSystem assembly): keeps simulated input working through window focus changes and restores the project's input settings afterwards. Applied automatically on the first input sent through `TestApi` in Play Mode; opt out with `TestInputFocus.Automatic = false`.
- `TestInputDevices` (InputSystem assembly): `GetOrAdd` / `Remove` for a game's own driver, one virtual device per name.

### Changed
- `TestApi.UseInputDriver` disposes the replaced driver if it is `IDisposable`; the current one is also disposed when statics reset.
- `InputSystemDeviceDriver` reuses and re-enables a device of its name, and removes leftovers of that name when created.
- The InputSystem assembly allows unsafe code (needed for the Input System's device command callback).

### Fixed
- Held keys and disabled virtual devices after the Editor lost and regained focus during a PlayMode run.

## [1.1.0] - 2026-12-02

### Added
- `PreflightChecks.ScanMissingReferences(paths)` (Editor): finds missing scripts and broken object references in prefabs and scenes, returns JSON. Used by the pre-flight check before a build is handed over.

## [1.0.0] - 2026-11-28

### Added
- `TestApi`: input (`Press`, `Hold`, `Release`, `Move`, `SetMove`, `MoveTo` with NavMesh paths and stuck detection), waiting (`WaitUntil`, `WaitSeconds`), setup (`LoadScene`, `Setup` presets, `SetSeed`, `SetTimeScale`), state (`GetState`, `AddStateProvider`), registration (`RegisterPlayer`, `RegisterPreset`, `RegisterScenario`), live runs (`Run`, `RunStatus`).
- `GameInputDriver` (default, through com.fixer33.input-manager) and `IInputDriver`.
- `InputSystemDeviceDriver` fallback in the optional `com.fixer33.test-automation.InputSystem` assembly.
- `SmokeRunner`: command-line smoke runs of development builds with a JSON result and exit code.
- `NetcodeSmokeRoles` in the optional `com.fixer33.test-automation.Netcode` assembly (host / client roles).
- `SmokeBuild` editor build for smoke runs.
- EditMode tests, README, documentation.
