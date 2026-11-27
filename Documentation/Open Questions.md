# Test Automation - Open Questions

## Package setup
1. Git repository and URL for this package (no repo exists yet). Suggested: `https://github.com/Fixer33/TestAutomationPackage.git`.
2. Should `com.fixer33.package-installer` know about this package and install `com.fixer33.input-manager` with it?

## Scope
3. Latency simulation for co-op smoke runs: set Unity Transport's simulator from a command-line argument (e.g. `-smokeLatency 120`) inside the Netcode assembly, or leave it to each game?
4. Screenshot capture on failure (Game View to a file next to the smoke result): worth adding?
5. Builds for platforms other than Windows (macOS for WebDesktop/Mac targets)?

## Answered
- Networking stack for co-op: Netcode for GameObjects, optional.
- Must work for single-player games: yes; nothing multiplayer is required.
- Input: through `com.fixer33.input-manager`, with an Input System device fallback for games that don't use it.
