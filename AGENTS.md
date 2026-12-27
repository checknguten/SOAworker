# SOAworker development

Read README.md, SPECIFICATION.md, PROJECT_STATUS.md and BUILD.md. Keep the desktop app on .NET Framework 4.8 x64 and the shared tests on .NET 8 unless a target change is requested. Preserve job state, presets, database compatibility and manual approval boundaries. Use synthetic data for smoke, recovery and media checks. Never commit user data, account details, feeds or download links.

Keep file and process work off the UI thread. Bound retries, handle cancellation and avoid extra idle polling. Preserve inputs on failure. Add a regression test for each fix. Record changes and remaining coverage in CHANGELOG.md and PROJECT_STATUS.md. Report builds, tests, Windows versions and untested integrations separately. Use the same build number on each related artifact.
