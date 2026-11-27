# Test Automation - Open Questions

## Package setup
1. Should `com.fixer33.package-installer` know about this package and install `com.fixer33.input-manager` with it?

## Scope
2. Latency simulation for co-op smoke runs: set Unity Transport's simulator from a command-line argument (e.g. `-smokeLatency 120`) inside the Netcode assembly, or leave it to each game?
3. Screenshot capture on failure (Game View to a file next to the smoke result): worth adding?
4. Builds for platforms other than Windows (macOS for WebDesktop/Mac targets)?

## Answered
- Repository: `https://github.com/Fixer33/Test-Automation-Package.git`.
- Networking stack for co-op: Netcode for GameObjects, optional.
- Must work for single-player games: yes; nothing multiplayer is required.
- Input: through `com.fixer33.input-manager`, with an Input System device fallback for games that don't use it.
