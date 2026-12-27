# Build and test

On Windows x64 with .NET 8 SDK and Framework 4.8 run `./build.ps1`. The script builds both projects, runs the test executable, checks native SQLite and starts an isolated WPF profile. Local packages advance from the highest build for this version still in dist. Supply `-Build 42` to reserve a specific number. Existing packages are protected. SkipSmoke is for troubleshooting only.

On Linux run `node Tests/Snapshot.test.js`, then `dotnet run --project Tests -c Release -- --media` with FFmpeg, FFprobe, MKVToolNix and 7-Zip installed. Set SEVENZIP to the 7z or 7zz executable. Omit --media for the portable subset.

CI uses VERSION and the workflow run number. A rerun adds the attempt suffix. Download matching Windows-x64 and source artifacts only from a green run. The separate seven-day UI artifact renders Overview and Merger from the isolated profile. Inspect it for clipped text, contrast and controls. Images are checked for size and nonblank pixels. No operator desktop capture is needed.

For a new product version update VERSION first. Only an authorized push of the matching v-prefixed version tag after review publishes a release. That existing path requires both CI jobs, downloads their exact ZIPs and generates SHA-256 checksums. Ordinary pushes do not publish.
