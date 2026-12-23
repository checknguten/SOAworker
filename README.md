# SOAworker

Windows x64 desktop queue for assembling MKVs from authorized, already synchronized sources. See [current coverage](PROJECT_STATUS.md) and [full specification](SPECIFICATION.md).

## Start

1. Download [SOAworker-Windows-x64.zip](https://github.com/checknguten/SOAworker/releases/download/v0.1.0/SOAworker-Windows-x64.zip) from [GitHub Releases](https://github.com/checknguten/SOAworker/releases). Extract the entire ZIP into a private, writable user folder. Keep the runtimes directory. Install .NET Framework 4.8 and enable Desktop Experience on Windows Server. Run **SOAworker.exe**.
2. Open Settings. Set Movies, Shows, Extraction and Downloads to writable directories. The defaults use D drive. Browse to **mkvmerge.exe** and click Test. Its JSON identification and track switches are required for media processing. FFprobe adds per-track timing and bitrate. 7-Zip handles local archives. Install these separately from trusted publishers.
3. Choose a preset or duplicate the current one. Use three-letter languages such as ger,eng. Highest priority comes first. The default keeps German audio and German subtitles. Changes affect new jobs. Right-click a job to apply the current preset.
4. Drop files or folders onto the window. Matching names are grouped in each import. Use Attach to add a dub or subtitles to an existing job. Pair combines selected packages. Check the source indices and cut before approving. For a season, correct language cells, remember the mapping, then use Auto select.
5. Double-click a package to expand it. In Tracks, edit Use, Order, Language, Name, Default, Forced and Delay in milliseconds. Use Edit for the title and template. Dry run shows the proposed command. Approve merge starts processing. Review and Log explain failures. Pause stops the external process. Retry restarts that stage. Partial files stay beside the destination for inspection.

**Compatibility.** This is an unsigned .NET Framework 4.8 x64 build. Server 2012, 2012 R2 and Windows 11 require native validation. [Current MKVToolNix](https://mkvtoolnix.download/downloads.html) requires Windows 10 or Server 2016 or newer. On older servers use separately vetted compatible builds of all external tools. No particular legacy binary has been certified. Use only trusted inputs on unsupported systems.

## Optional integrations

- In JDownloader enable Folder Watch and select its private watched folder in SOAworker Settings. Set JDownloader2.exe. Stage one package per paste or text file in Link Grabber and select Submit to JD. Allow JD to handle accounts, limits, authentication, browser verification and extraction. Keep the generated SOA package name. Folder Watch receives the original links in plaintext and can archive crawl files. Protect that directory.
- For read-only status, install JD EventScripter, paste Snapshot.js into a synchronous Interval event, set 15000 ms, replace the target with the actual path to jd.json in the Accounts → Data folder, and review the permissions. The [JD API](https://my.jdownloader.org/developers/) script queries SOA packages and account health without exporting usernames. No network listener. If status is missing, inspect JD before resubmitting. Once extraction finishes, choose Import package for a single title or import a season folder via Overview. Use Attach if JD changed the path.
- Feeds polls authorized HTTPS RSS/Atom feeds while open and stages links for approval. Tracker accepts numeric [TVmaze](https://www.tvmaze.com/) show IDs. Schedule data © TVmaze contributors under [CC BY-SA](https://creativecommons.org/licenses/by-sa/4.0/). Refresh series to update. Movie lookup is a right-click action using a one-time [TMDB](https://www.themoviedb.org/) read token. This product uses the TMDB API but is not endorsed or certified by TMDB.
- Data is stored in %LOCALAPPDATA%\SOAworker\worker.sqlite. Settings can back up the database. Backups contain private paths and Windows user-protected secrets. To restore, close the app, move the database and associated -wal and -shm files aside together, and copy the backup as worker.sqlite. Preset exports contain processing preferences only.

## Build

On a Windows build machine with .NET 8 SDK run build.cmd or ./build.ps1. Visual Studio is unnecessary. The script runs core tests and an isolated WPF startup check before creating dist\SOAworker-Windows-x64.zip. On Linux run dotnet build -c Release and dotnet run --project Tests -c Release -- --media with ffmpeg, ffprobe, mkvmerge and 7z on PATH. Set SEVENZIP for a different executable. Run node Tests/Snapshot.test.js for the isolated JD fixture.
