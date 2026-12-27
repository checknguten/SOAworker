# Source map

App is the x64 WPF host. MainWindow coordinates navigation, the worker and persistence. Configuration, Editing and Online cover settings, track changes and service handoff. Snapshot.js supports read-only status export. Directory.Build.props links Core into both the app and the .NET 8 test executable.

Core separates Models, Planning, Archives, Downloads, Processing and Tracking. Review and approval precede processing. External tools perform inspection and remuxing. Preserve originals and verify output before recording success. Back up the SQLite database before migration testing. Never use a real profile in automated tests.
