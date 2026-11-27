## [1.0.0] - 2026-11-28

### Added
- `TestApi`: input (`Press`, `Hold`, `Release`, `Move`, `SetMove`, `MoveTo` with NavMesh paths and stuck detection), waiting (`WaitUntil`, `WaitSeconds`), setup (`LoadScene`, `Setup` presets, `SetSeed`, `SetTimeScale`), state (`GetState`, `AddStateProvider`), registration (`RegisterPlayer`, `RegisterPreset`, `RegisterScenario`), live runs (`Run`, `RunStatus`).
- `GameInputDriver` (default, through com.fixer33.input-manager) and `IInputDriver`.
- `InputSystemDeviceDriver` fallback in the optional `com.fixer33.test-automation.InputSystem` assembly.
- `SmokeRunner`: command-line smoke runs of development builds with a JSON result and exit code.
- `NetcodeSmokeRoles` in the optional `com.fixer33.test-automation.Netcode` assembly (host / client roles).
- `SmokeBuild` editor build for smoke runs.
- EditMode tests, README, documentation.
