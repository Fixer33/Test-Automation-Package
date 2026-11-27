# Test Automation

Bot testing for Unity games. Tests drive the game the way a player does, through input, then check the result:

```csharp
[UnityTest]
public IEnumerator PlayerOpensDoorWithKey()
{
    yield return TestApi.LoadScene("Level1");
    TestApi.Setup("HasKey");
    yield return TestApi.MoveTo(new Vector3(4, 0, 10));
    yield return TestApi.Press("Interact");
    yield return TestApi.WaitUntil(() => door.IsOpen, 3f, "door opens");
}
```

Also: live driving from the Editor (`TestApi.Run`, `TestApi.GetState()` as JSON) and smoke runs of development builds (one instance, or host + client with Netcode for GameObjects).

The package exists only in the Editor and development builds; release builds don't contain it.

## Authors

- [@Fixer33](https://github.com/Fixer33)

## Installation

Requires `com.fixer33.input-manager`. Install both with UPM: Package Manager → **+** → **Install package from git URL...**
1. `https://github.com/Fixer33/InputManagerPackage.git`
2. `https://github.com/Fixer33/Test-Automation-Package.git`

Optional parts compile automatically: the Input System device driver with `com.unity.inputsystem` 1.4+, host/client smoke roles with `com.unity.netcode.gameobjects`.

## Documentation

- [Package Description](Documentation/Package%20Description.md)
- [Usage Guide](Documentation/Usage%20Guide.md)
- [Open Questions](Documentation/Open%20Questions.md)
