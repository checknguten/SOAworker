# SOAworker status

**Implemented.** WPF shell, searchable and expandable queues, SQLite recovery and backup, preset snapshots, import rules, local pairing, archive integrity checks and streamed extraction, DPAPI password profiles, mkvmerge/FFprobe analysis, editable tracks, season language mappings, automatic or approved remux, naming templates, verification, library and history. Folder Watch submission, read-only JD EventScripter bridge, HTTPS feeds, TVmaze schedule and TMDB-assisted aliases are included.

**Verified here.** Linux cross-build for .NET Framework 4.8 x64 with no warnings. 21 .NET 8 core checks and one Node bridge fixture passed. Generated video, archived AC3 and SRT were combined and inspected with MKVToolNix 92. Tested SQLite reload, collision refusal, archive traversal rejection and verification failure. GitHub Actions also built the portable package on Windows Server 2022 and passed the isolated WPF startup check and 16 core checks. Live JD, online metadata, encrypted and multipart archive workflows have not been tested end to end.

**Limits and remaining work.**
- Compatibility on the requested Windows versions is unconfirmed. Current MKVToolNix releases exclude Server 2012. A tested external tool matrix is required.
- One local worker. Interrupted processes restart their stage. Partial outputs and extraction folders need manual cleanup. A crash between publishing and recording success can require manual reconciliation. No cross-drive capacity scheduling.
- JD owns transfer controls, CAPTCHA and download extraction. Its optional snapshot depends on package naming. Confirm completion and import manually. No direct account controls or automatic transfer-to-merge reconciliation. Local archives support one known password per attempt and one job per archive, without nested recursion.
- Matching uses filenames, aliases and manual approval. Verify cuts and sync. No automated delayed-source reconciliation, AI, complete tag/chapter editor, multi-level policy inheritance, full hierarchy or large-queue performance validation.
- Tracker uses manual schedule refresh and episode decisions. No continuous episode matching, upgrade policies or general website adapters. Rules cover local path matching. See SPECIFICATION.md for full backlog.

**Next.** Test startup, track editing, legacy mkvmerge, restart and JD handoff on Server 2012 non-R2 first. Then implement stable JD completion reconciliation and automatic attachment to waiting episodes.

**Build workflow.** VERSION controls the package version. See BUILD.md for the numbered packages, isolated rendering checks and release conditions. Check the latest successful run for evidence tied to the exact revision.
