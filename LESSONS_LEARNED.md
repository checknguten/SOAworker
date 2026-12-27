# Regression notes

- Preserve the native SQLite subdirectory during packaging. The startup fixture exercises the staged application.
- Keep JDownloader status tests read-only. Run Tests/Snapshot.test.js after changing the bridge.
- Test archive traversal, output collisions, changed track layouts and restart handling in disposable folders.
- For a new issue, record the failing fixture, fix and test name. Add relevant target OS and tool versions.

Use the same VERSION file for MSBuild and ZIP naming. Build 5 exposed the SDK default version in Windows properties. The packaging check now rejects a mismatched ProductVersion before the smoke test.
