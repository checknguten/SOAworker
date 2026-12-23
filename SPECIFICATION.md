PROJECT: SOAworker
TYPE: Windows desktop application
TARGET: Windows Server 2012 x64, Windows Server 2012 R2
and Windows 11 x64.

You are responsible for designing and implementing a complete,
functional, production-quality desktop media processing application
named SOAworker.

This is a new application combining media organization, authorized
download management, JDownloader 2 integration, archive extraction,
media identification, intelligent audio and subtitle track selection,
MKV remuxing, episode scheduling and persistent automation.

The application must be usable by a non-programmer through a polished,
compact graphical interface.

============================================================
0. DEVELOPMENT EFFICIENCY — VERY IMPORTANT
============================================================

My Codex usage is limited. Work efficiently.

- Begin implementation immediately after a brief repository inspection.
- Do not spend a separate turn writing a development plan.
- Do not ask for confirmation between development stages.
- Make reasonable technical decisions independently.
- Avoid repeatedly reading unchanged files.
- Avoid repeated directory listings and repository-wide searches.
- Avoid unnecessary external research.
- Research only dependencies, APIs and compatibility details that
  materially affect implementation.
- Do not repeatedly summarize requirements.
- Do not generate excessive documentation.
- Do not extensively explain your implementation in chat.
- Avoid unnecessary dependencies and overengineering.
- Do not spawn additional agents.
- Reuse existing libraries and established tools whenever practical.
- Implement related features together.
- Run targeted tests for important functionality.
- Avoid repeatedly running identical successful tests.
- Perform one final consolidated build and validation.
- Fix actual errors without repeatedly rewriting working code.
- Do not stop after creating a prototype, design document or UI mockup.
- Do not implement fake functionality, simulated progress, dummy
  buttons or hardcoded demonstration data in the production interface.
- Do not claim that untested integrations are working.
- Never require real account credentials during development.
- Use isolated fixtures for integration tests when credentials or
  external services are unavailable.
- Keep the repository buildable throughout development.

If the entire application cannot be completed within the available
execution budget, prioritize a working end-to-end application over
partially implemented secondary features.

Maintain a concise PROJECT_STATUS.md containing implemented features,
remaining work, known limitations and the next implementation step.
Update it at meaningful milestones, not after every minor change.

The application specification should persist in the repository so
future Codex tasks can continue without requiring this entire prompt
again.

Do not waste usage on cosmetic refactoring of already working code.

============================================================
1. PLATFORM AND TECHNOLOGY
============================================================

Preferred stack:

- C#
- .NET Framework 4.8
- WPF with custom modern styling
- SQLite for persistent data
- JDownloader 2 as the preferred background download engine
- MKVToolNix / mkvmerge for remuxing
- FFprobe for media analysis
- FFmpeg where actually necessary
- Compatible archive extraction utilities
- Optional local language identification
- Optional external AI provider integration

Windows Server 2012 NON-R2 compatibility is a primary requirement.

Do not assume that modern versions of developer tools, native
executables or NuGet packages support Windows Server 2012.

Verify compatibility before selecting dependencies.

Avoid requiring Windows 10/11-specific APIs, modern WebView2
installations, Electron, Docker or development tools on the target
machine.

Prefer external executable integrations for media processing.

External tools should have configurable executable paths.

Provide dependency discovery and a diagnostic screen displaying:

- Installed version
- Detected executable path
- Availability
- Compatibility issues
- Missing components
- Browse and test actions

Missing optional dependencies must not prevent the entire application
from launching.

If the development environment cannot execute Windows applications,
configure a Windows GitHub Actions build workflow and provide local
Windows build scripts.

The user must be able to obtain a compiled application without
installing Visual Studio.

Deliver a portable x64 release ZIP through GitHub Actions artifacts
where possible.

Do not distribute third-party binaries without checking redistribution
requirements.

============================================================
2. CORE ARCHITECTURE
============================================================

Create independent but interconnected modules:

1. Dashboard
2. Media Tracker
3. Release Calendar
4. Link Grabber
5. Download Manager
6. Archive Extraction
7. Media Identification
8. File Pairing
9. Audio and Subtitle Selection
10. MKV Merger
11. Manual Review
12. Media Library
13. Processing History
14. Settings
15. Account Manager
16. Rules and Presets

Do not implement uploading.
Do not implement remote management.
Do not implement a public web interface.

Use a persistent job queue and background workers.

The UI must remain responsive during downloads, extraction, analysis,
database operations and merging.

Every task must have persistent state and survive application restarts.

Design jobs so individual processing stages can be retried without
repeating previously completed stages unnecessarily.

Support cancellation, pausing where technically supported, retrying,
priority changes and independent job failures.

A failed job must never block unrelated jobs.

============================================================
3. USER INTERFACE AND VISUAL DESIGN
============================================================

The application must have a polished, compact, professional dark theme.

Use JDownloader 2's information density and expandable package
management as functional inspiration.

Create an original modern interface with:

- Dark charcoal backgrounds
- Subtle panel separation
- Restrained blue accent
- Green success indicators
- Amber warnings
- Red errors
- Clean readable typography
- Consistent vector icons
- Compact spacing
- Minimal unnecessary decoration
- Short labels and descriptions
- Hover tooltips for detailed explanations

Avoid oversized cards, excessive whitespace, large headers,
unnecessary explanatory paragraphs and redundant buttons.

The application must be practical for managing thousands of files
on a server through Remote Desktop.

Use a collapsible left navigation sidebar.

The sidebar must collapse to icons.

Main navigation:

- Overview
- Tracker
- Calendar
- Link Grabber
- Downloads
- Merger
- Review
- Library
- History
- Settings

Use a compact top toolbar with contextual actions.

Use a central high-density data table.

Use an independently collapsible right-side filtering panel.

Use a collapsible bottom details panel.

The bottom panel must support:

- Collapsed statistics bar
- Compact selected item summary
- Expanded details, tracks, progress and logs

Allow users to resize panel boundaries.

Remember window position, size, panel widths, filters, selected tabs,
column configuration and scroll positions.

TABLE FUNCTIONALITY:

- Expandable packages
- Expandable series
- Expandable seasons
- Expandable episodes
- Expandable individual files
- Expand all
- Collapse all
- Expand active jobs
- Expand problematic jobs
- Adjustable row density
- Virtualized rows
- Resizable columns
- Reorderable columns
- Hide/show columns
- Sortable columns
- Saved table layouts
- Multi-selection
- Ctrl and Shift selection
- Context menus
- Keyboard shortcuts
- Drag and drop
- Search
- Bulk editing
- Bulk approval
- Bulk retry
- Bulk priority changes

Maintain good performance with thousands of jobs.

DOWNLOAD TABLE COLUMNS:

- Name
- Package
- File count
- Size
- Host
- Account
- Connections
- Status
- Speed
- ETA
- Bytes downloaded
- Remaining bytes
- Progress
- Availability
- Priority
- Destination
- Comments

Allow unnecessary columns to be hidden.

RIGHT FILTER PANEL:

Show independently selectable filters with live item counts for:

- File types
- Hosts
- Accounts
- Download status
- Processing status
- Movies
- TV shows
- Resolution
- Language
- Uploader
- Missing sources
- Errors
- Pending review

BOTTOM STATUS BAR:

- Total packages
- Total files
- Total size
- Downloaded bytes
- Remaining bytes
- Current speed
- Active connections
- Running downloads
- Running merges
- Pending reviews
- Available storage

Show selected-item statistics when relevant.

Use concise status messages such as:

Waiting
Checking
Downloading
Extracting
Password
CAPTCHA
Missing video
Missing dub
Match needed
Track review
Ready
Merging
Verifying
Completed
Failed

Detailed explanations belong in tooltips and expanded panels.

============================================================
4. SETTINGS AND CONFIGURATION
============================================================

The application must be extremely configurable.

Almost every meaningful automatic processing decision should have
a corresponding adjustable setting.

Avoid unnecessarily hardcoded processing rules.

CONFIGURATION HIERARCHY:

1. Factory defaults
2. Global application preferences
3. Named preset
4. Source-specific preferences
5. Series-specific preferences
6. Season-specific preferences
7. Individual task overrides

More specific settings override inherited settings.

Clearly indicate inherited and manually overridden values.

Allow resetting individual settings, categories and entire profiles.

Snapshot effective job settings when a task is queued, while allowing
users to explicitly apply updated settings to existing jobs.

Provide searchable settings with categorized sections:

- General
- Appearance
- Directories
- Downloads
- Connections
- Accounts
- JDownloader
- Plugins
- Link Grabber
- Website Monitoring
- Archive Extraction
- File Pairing
- Audio
- Subtitles
- Language Detection
- AI
- Filename Rules
- Metadata
- Processing
- Validation
- Automation
- Scheduling
- Notifications
- Storage
- Presets
- Rules
- History
- Diagnostics

Provide:

- Named presets
- Duplicate presets
- Import/export configuration
- Import/export presets
- Backup and restore
- Settings search
- Tooltips
- Restore defaults

Do not include credentials, cookies, passwords or API secrets in
ordinary configuration exports.

============================================================
5. JDOWNLOADER 2 INTEGRATION
============================================================

JDownloader 2 is approved as a background download engine.

Investigate its documented API and supported integration interfaces.

Prefer supported interfaces and existing plugin functionality over
reimplementing individual download hosts.

Reference:
https://my.jdownloader.org/developers/

Create a replaceable interface such as IDownloadEngine.

The application should remain usable for local media processing
without JDownloader installed.

Support as far as the documented integration permits:

- Detect existing JDownloader installation
- Configure integration
- Start the background engine
- Connect and reconnect
- Submit links
- Create packages
- Query packages
- Query individual files
- Query availability
- Query download progress
- Query account status
- Query remaining premium traffic
- Start downloads
- Pause and resume
- Stop and retry
- Manage priorities
- Account selection where supported
- Receive completion information
- Detect extraction results
- Identify CAPTCHA requests
- Detect expired account sessions
- Associate JDownloader packages with SOAworker jobs

Do not expose an unauthenticated control interface.

Document any API limitations concisely.

Where a feature cannot be controlled through the supported API,
provide a clear action to open the corresponding JDownloader interface.

Prevent duplicate downloads caused by synchronization between the
two programs.

Use stable package and link identifiers where available.

Do not modify unrelated existing JDownloader download packages or
account settings.

Do not assume exclusive ownership of the user's JDownloader instance.

============================================================
6. ACCOUNT MANAGER
============================================================

Priority hosts:

1. DDownload.com
2. Mega-Debrid.eu
3. Other existing supported JDownloader hosts
4. Direct HTTP/HTTPS downloads

Support existing DDownload premium accounts configured in JDownloader.

Reuse supported existing account functionality where possible.

Account manager columns:

- Enabled
- Hoster
- Account type
- Masked username
- Status
- Expiration date
- Remaining traffic
- Total traffic
- Last checked
- Usage priority

Support:

- Multiple accounts
- Account refresh
- Premium-only mode
- Account-specific usage rules
- Host-specific connection limits
- Preferred account order
- Optional account fallback
- Traffic-aware queuing
- Expiration notifications
- Authentication-required notifications

Differentiate between:

- Invalid credentials
- Expired subscription
- Expired session
- Changed IP verification
- Traffic exhausted
- Temporarily unavailable host
- Unsupported host
- Account disabled

Do not repeatedly attempt failed authentication.

Use existing JDownloader account management wherever practical.

Use Windows credential protection for secrets managed directly by
SOAworker.

Never log credentials, authentication tokens, archive passwords or
sensitive URL parameters.

Support future downloader and host plugins through a documented,
versioned adapter interface.

Do not automatically load arbitrary untrusted executable plugins.

============================================================
7. LINK GRABBER AND WEBSITE MONITORING
============================================================

Support user-provided sources for content the user is authorized to
access and download.

Input methods:

- Individual URLs
- Multiple pasted URLs
- Text files
- Optional clipboard monitoring
- Supported feeds
- User-configured source pages
- Existing local files
- Existing local folders

Example source types supplied by the user:

- hide.cx
- tolink.to
- filecrypt.cc
- keeplinks.org
- data-load.me

The first four are examples of intermediate link containers.
The last is an example of a hub containing release posts.

These domains are integration references.
Do not download example media during development.

Use supported JDownloader plugins and documented interfaces for
ordinary link processing when available.

Preserve manual interaction for authentication, access restrictions
and human verification.

Do not bypass authentication, CAPTCHA, paywalls, provider restrictions
or technical protection mechanisms.

For unsupported pages, allow the user to open the source in a browser
and manually add the resulting available links to the existing task.

Website monitoring must support:

- Friendly source name
- Source URL
- Enabled/disabled
- Check interval
- Last successful check
- Next scheduled check
- Content category
- Associated movie or series
- Associated season
- Preferred uploader
- Preferred languages
- Preferred quality
- Inclusion and exclusion filters
- File size limits
- Starting episode
- Processing preset
- Automatic or manual approval
- Source-specific archive password profile

Use supported feeds and APIs where available.

Respect source availability, authentication requirements and rate
limits.

Support editable source definitions and future source adapters.

Maintain a persistent record of discovered items.

Avoid repeated downloads of items already discovered, queued,
downloaded, processed, completed or intentionally ignored.

Detect changed URLs referring to previously processed media when
sufficient identifying information is available.

Distinguish duplicate releases from potential quality upgrades.

Configurable upgrade policies:

- Ignore
- Notify
- Prepare for approval
- Automatically process approved upgrades

Support a Link Grabber staging area before downloads enter the queue.

Group multipart archives and alternative mirrors.

Display available, unavailable, unknown and incomplete packages.

============================================================
8. MANUAL CAPTCHA HANDLING
============================================================

When an authorized source requires human verification:

- Mark the relevant job as CAPTCHA required.
- Add an item to the centralized Review queue.
- Show a compact optional notification.
- Allow the user to open the supported browser verification workflow.
- Let the user complete the CAPTCHA personally.
- Continue the existing job through the supported integration when
  verification succeeds.

Use JDownloader's built-in browser CAPTCHA handling where available.

If automatic continuation is unsupported, allow manual link import
into the same job.

Do not implement automated CAPTCHA solving or access-control bypass.

All unrelated jobs must continue normally.

============================================================
9. DOWNLOAD MANAGEMENT
============================================================

Implement persistent download queues with:

- Simultaneous download limits
- Per-host concurrency
- Per-file connection limits
- Configurable chunk behavior where supported
- Global bandwidth limit
- Individual bandwidth limits where supported
- Download priorities
- Pause/resume
- Retry failed downloads
- Retry delays
- Timeouts
- Automatic restart recovery
- Mirror selection
- Download scheduling
- Transfer integrity checks
- Estimated completion times
- Individual and total transfer speeds
- Missing archive part detection
- Disk space reservation
- Traffic-aware scheduling

Optimize for the maximum practical transfer speed available through
the user's legitimate host account and server connection.

Respect host account limits.

Prefer completing existing multipart packages when premium traffic
or disk space is limited.

Avoid duplicating download management already handled reliably by
JDownloader.

============================================================
10. ARCHIVE EXTRACTION
============================================================

Support compatible extraction of:

- ZIP
- RAR
- RAR5
- 7Z
- Multipart RAR
- Split ZIP
- Split 7Z
- Nested archives

Use JDownloader extraction or compatible standalone archive tools.

Prevent duplicate extraction by assigning one extraction owner to
each package.

Automatically:

- Detect archive groups
- Identify first volume
- Wait for required parts
- Check archive integrity
- Detect missing or corrupted volumes
- Extract into a dedicated task directory
- Find usable media files
- Identify standalone audio and subtitles
- Ignore unwanted samples and unrelated files through configurable
  filtering rules

Protect against unsafe extraction paths and unexpected writes
outside the extraction directory.

PASSWORD MANAGEMENT:

Support user-supplied archive passwords remembered by:

- Individual task
- Uploader
- Source website
- Series
- Season
- User-defined password profile

Allow multiple known passwords per profile.

The preferred password selection order must be adjustable.

Try known user-provided passwords associated with the relevant task
or source.

If no known password works, prompt the user and offer to remember
the correct password for the chosen scope.

Do not implement password cracking or password brute forcing.

Never expose passwords in logs.

Preserve downloaded archives by default.

Optional cleanup policies:

- After verified extraction
- After verified merge
- After manual confirmation
- Never

Never delete manually imported originals through automatic cleanup.

============================================================
11. MEDIA IDENTIFICATION
============================================================

Automatically identify:

- Movie
- TV series
- Season
- Episode
- Multi-episode file
- Special
- Unknown media

Use filename parsing, folder names, embedded metadata, media runtime,
saved aliases and optional online database lookups.

Integrate:

- TMDB for movie and series identification, translated titles,
  alternative titles and international metadata.

- TVmaze for series tracking, episode schedules and upcoming episodes.

- Optional IMDb identifiers and permitted datasets for matching.

References:

https://developer.themoviedb.org/
https://www.tvmaze.com/api
https://developer.imdb.com/non-commercial-datasets/

Use documented APIs and follow their license, attribution and
rate-limit requirements.

Allow user-supplied API keys where required.

External metadata services must be optional.

Cache successful lookups locally.

Provide manual identification when results are ambiguous.

EXAMPLE:

The.Shawshank.Redemption.1994.2160p.BluRay.mkv

and

Die.Verurteilten.1994.German.1080p.mkv

should be recognized as candidate releases of the same movie
through matching canonical identifiers and translated titles.

Create a persistent alias database containing:

- Original title
- Localized titles
- Alternative titles
- TMDB ID
- IMDb ID
- TVmaze ID
- Release year
- User-confirmed associations

Users must be able to edit aliases manually.

Matching the same movie ID does not guarantee identical cuts.

Compare runtime and edition information before merging.

Flag theatrical, extended, director's cut and other potentially
incompatible editions for review.

============================================================
12. FILE PAIRING AND MIXED INPUTS
============================================================

Support any combination of:

- Downloaded video
- Manually imported video
- Downloaded dubbed source
- Manually imported dubbed source
- Standalone audio files
- Standalone subtitles
- Additional source videos
- Multiple audio source files
- Multiple subtitle source files

Each source can independently contribute video, audio, subtitles,
chapters or attachments.

Allow users to explicitly define source roles.

Support manual file pairing and automatic folder pairing.

Support:

- Drag and drop
- File picker
- Folder picker
- Recursive folder scanning
- Add file to existing task
- Replace source
- Remove source
- Reassign source role
- Manually confirm paired files

Automatically match episodes by canonical series identity, season
and episode number.

Different filenames must not prevent matching equivalent releases.

Allow jobs to wait indefinitely for missing sources.

If the preferred video appears before the dubbed release, preserve
the video job and continue automatically when the missing source
becomes available.

============================================================
13. MEDIA TRACK ANALYSIS
============================================================

Use mkvmerge JSON identification and FFprobe where appropriate.

Determine available:

- Video tracks
- Audio tracks
- Subtitle tracks
- Chapters
- Attachments
- Language tags
- Track names
- Codec
- Channels
- Bitrate
- Duration
- Default flags
- Forced flags
- Commentary indicators
- Accessibility indicators

Display all available tracks in an editable table.

Allow manual selection, exclusion, reordering, renaming, language
correction and default flag adjustment.

The primary purpose is remuxing media with already synchronized
tracks.

Do not implement expensive automatic audio waveform synchronization
as a mandatory processing stage.

Provide optional manual audio and subtitle delay adjustment in
milliseconds.

Provide configurable duration mismatch warnings.

============================================================
14. AUDIO SELECTION
============================================================

Support ordered multiple preferred audio languages.

Default primary language: German.

Languages must be editable, searchable and reorderable.

Select the preferred matching audio track for each selected language.

Default codec priority:

1. AC3
2. AAC
3. EAC3
4. All other supported codecs

Make the complete codec priority list configurable through drag
and drop or move up/down controls.

Do not automatically prefer lossless formats over AC3.

The user's codec order has priority over subjective audio quality.

Adjustable tie-breakers:

- Main dub preference
- Commentary exclusion
- Audio description exclusion
- Channel count
- Bitrate
- Original track position
- Source file priority

Support:

- One preferred track per language
- Multiple tracks per language
- All matching tracks
- Keep original audio
- Remove original audio
- Manually selected tracks
- Missing language behavior

Default behavior:

Replace original audio with selected matching audio.

Preserve the selected audio codec without transcoding.

Order final audio tracks according to the user's ordered language
preferences.

Set the first preferred audio track as default.

Clear conflicting default flags unless configured otherwise.

============================================================
15. SUBTITLE SELECTION
============================================================

Support multiple independently selected and ordered subtitle
languages.

Default primary subtitle language: German.

By default, preserve ALL subtitle tracks matching selected languages.

This includes:

- Full subtitles
- Forced subtitles
- SDH
- Commentary
- SRT
- ASS
- SSA
- PGS
- VobSub
- Other compatible subtitle formats

Preserve original subtitle formats unless explicitly configured
otherwise.

Provide optional filtering by subtitle type or format.

Group final subtitle tracks by selected language order.

Within each language, provide configurable subtitle type ordering.

Default to full subtitles before forced subtitles where identifiable.

Set the first appropriate subtitle track of the primary language
as default.

Preserve forced flags independently.

Allow clearing or manually changing default and forced flags.

Preserve required embedded fonts and subtitle attachments.

============================================================
16. LANGUAGE DETECTION AND OPTIONAL AI
============================================================

The application must remain fully operational without AI, without an
AI account and without available tokens.

Detection priority:

1. User-confirmed assignments
2. Previously confirmed season or source rules
3. Language metadata
4. Track names
5. Filename and source information
6. Configurable first-track preference
7. Lightweight subtitle text language detection
8. Optional local audio language detection
9. Optional external AI
10. Manual review

Treat track position as supporting evidence, not absolute proof.

The first audio track in dubbed releases is frequently the desired
language, but exceptions must be handled.

Support optional local language identification through a compatible
multilingual Whisper implementation.

Avoid processing entire movies for identification.

Analyze configurable short samples from separate positions.

Optionally support OCR-based identification of image subtitles.

All optional AI components must be independently disableable.

External AI settings:

- Provider
- API endpoint
- Model
- API credentials
- Timeout
- Daily usage limit
- Maximum expenditure
- Confidence threshold
- Fallback order

Do not transmit media to an external provider without explicit
user configuration.

If AI fails, is unavailable or has exhausted its quota, continue
using remaining detection methods.

Never block core functionality because AI is unavailable.

If identification remains uncertain, place the task in Manual
Review.

============================================================
17. SEASON-BASED LEARNING
============================================================

When the user manually identifies an unknown track, offer:

- Apply to this episode
- Remember for this season
- Remember for this series
- Remember for this uploader
- Save as a reusable rule

Default suggestion: Remember for this season.

Persist learned mappings locally without requiring AI.

Remember a structural signature including:

- Track position
- Codec
- Channels
- Language metadata
- Track names
- Track count
- Subtitle formats
- Uploader
- Source characteristics

Apply remembered assignments to compatible subsequent episodes.

If a later episode has a materially different track layout, request
manual review.

Do not blindly apply track numbers to incompatible files.

Allow users to view, edit, disable and remove learned rules.

============================================================
18. MKV MERGING
============================================================

Use MKVToolNix / mkvmerge as the primary remuxing engine.

Preserve the selected preferred video stream without re-encoding.

Preserve original audio and subtitle encoding.

Support:

- Explicit track inclusion
- Explicit track exclusion
- Ordered output tracks
- Track names
- Correct language metadata
- Default and forced flags
- Chapters
- Attachments
- Manual delays
- Multiple source files
- External subtitles
- External audio

Preserve video quality, HDR and compatible Dolby Vision information
where supported by the selected container and tools.

Provide:

- Analyze only
- Dry run
- Preview final tracks
- Manual track editor
- Metadata-only processing
- Merge selected
- Merge queue
- Automatic merging
- Approval-required merging

Default automation mode: prepare and wait for approval.

Write unfinished output to a temporary path.

Verify output before marking completion.

Check:

- Output exists
- Output can be identified
- Expected video track
- Expected audio tracks
- Expected subtitle tracks
- Correct language order
- Default flags
- Duration tolerance
- Processing tool exit status

Only publish the completed output after successful verification.

Never overwrite or delete original input files without explicit
user-directed behavior.

============================================================
19. FILENAME AND METADATA MANAGEMENT
============================================================

Implement an adjustable filename processing engine.

Support:

- Preserve original filename
- Rename using templates
- Add audio language information
- Add subtitle language information
- Add codec and channel information
- Remove obsolete audio information
- Remove unwanted release tags
- Remove release group names
- Remove brackets and selected text
- Custom find and replace
- Regular expression rules
- Prefixes and suffixes
- User-defined separator
- Filename collision handling
- Live output preview
- Bulk rename preview

Template variables should include:

{title}
{original_title}
{localized_title}
{year}
{season}
{episode}
{episode_title}
{resolution}
{video_codec}
{audio_codec}
{audio_channels}
{audio_languages}
{subtitle_languages}
{source}
{hdr}
{custom_tag}
{date}

Support different templates for movies and TV shows.

Clean invalid Windows filename characters.

Avoid accidental empty names and invalid paths.

INTERNAL MKV METADATA:

Allow independent editing, preservation, removal or generation of:

- Container title
- Video track title
- Audio track titles
- Subtitle track titles
- Global tags
- Track tags
- Chapter names
- Language information
- Default flags
- Forced flags

The internal container title is independent of the filename.

Support removal of unwanted internal release-group titles.

Allow generating simple titles such as:

Movie Name (2026)

============================================================
20. OUTPUT DIRECTORY ORGANIZATION
============================================================

Automatically categorize movies and television shows.

All directories and folder templates must be configurable.

Default television organization:

D:\Finished\TV Shows\Series Name\S01\
D:\Finished\TV Shows\Series Name\S02\

Example:

D:\Finished\TV Shows\Breaking Bad\S01\
Breaking.Bad.S01E01.1080p.GER.mkv

Use clean series directory names without codec, resolution,
release-group or uploader information.

Default movie organization:

D:\Finished\Movies\26.12.18\

Date format: yy.MM.dd

Example:

D:\Finished\Movies\26.12.18\
Movie.Name.2026.2160p.GER.mkv

Group movies from the same processing batch together.

Default to batch creation date to avoid splitting a batch at
midnight.

Allow choosing:

- Batch creation date
- Download date
- Processing date
- Completion date
- Custom date
- No date directory

Independently configurable paths:

- Downloads
- Incomplete downloads
- Extraction
- Video input
- Audio input
- Subtitle input
- Temporary processing
- Finished movies
- Finished TV shows
- Failed tasks
- Manual review
- Logs
- Database backups

Support directories located on different drives.

============================================================
21. PERMANENT TV SERIES TRACKER
============================================================

A TV series is a persistent project.

Seasons belong to series.
Episodes belong to seasons.
Processing jobs belong to episodes.

Each tracked series stores:

- Series title
- Original title
- Alternative titles
- TMDB ID
- TVmaze ID
- IMDb ID
- Current season
- Episode records
- Previously processed episodes
- Upcoming episodes
- Preferred video sources
- Preferred audio sources
- Preferred subtitle sources
- Saved webpages
- Release preferences
- Associated presets
- Learned track mappings
- Output directory
- Archive password profiles
- Monitoring schedule

Use TVmaze and optionally TMDB to retrieve upcoming episode
information.

Example:

The user has completed episodes 1, 2 and 3 of season 4.

When episode 4 reaches its scheduled airdate, automatically create
or activate a Due Today item.

Available actions:

- Check saved sources
- Add new source
- Import local file
- Search later
- Skip episode
- Mark completed
- Open series

Support automatic checking of configured authorized sources and
manual checking.

Track independent availability of:

- Preferred video
- Preferred audio
- Preferred subtitles
- Completed merge

Aired does not necessarily mean available.

Continue tracking missing dubbed releases independently.

Support:

- Delayed dubbed releases
- Entire season releases
- Multiple episodes released together
- Midseason breaks
- Rescheduled episodes
- Season renewals
- Specials
- Season zero
- Missing historical episodes
- Unknown air dates
- Cancelled shows
- Concluded shows
- Different episode numbering
- Manual episode mapping

Periodically refresh upcoming schedules.

Use configurable timezones.

TRACKER TABLE:

- Series
- Season
- Completed episodes
- Total known episodes
- Next episode
- Airdate
- Time remaining
- Missing sources
- Last check
- Next check
- Status

CALENDAR:

Support daily, weekly and monthly views.

Display:

- Upcoming releases
- Due today
- Overdue episodes
- Missing audio
- Missing video
- Completed episodes

Clicking a date filters related tasks.

============================================================
22. RELEASE QUALITY PREFERENCES
============================================================

Create independent adjustable quality profiles for preferred video
and dubbed audio source releases.

Provide ordered priorities for:

- Resolution
- Video codec
- Source type
- HDR format
- Release group
- Audio codec
- File size
- Language
- Uploader

Example video priorities:

2160p
1080p
720p

Example source priorities:

BluRay
WEB-DL
WEBRip

Allow users to modify, disable or reorder all priorities.

The preferred dubbed audio source can use lower video quality
because its video may ultimately be discarded.

Allow setting minimum and maximum release sizes.

Provide an explanation of why a particular release was selected.

============================================================
23. AUTOMATION AND RULES ENGINE
============================================================

Support processing modes:

1. Manual
2. Discovery only
3. Download only
4. Download and extract
5. Assisted merge
6. Smart automatic
7. Fully automatic

Default: Assisted merge.

Fully automatic processing must still respect unresolved required
inputs and configured safety checks.

Create a Packagizer-style rules engine with:

- Conditions
- Actions
- AND/OR logic
- Priority
- Exceptions
- Enable/disable
- Import/export
- Duplicate
- Test against a sample
- Rule execution preview

Example conditions:

- Host
- Uploader
- Source
- Filename
- File extension
- File size
- Resolution
- Language
- Codec
- Series
- Season
- Content type
- Duration difference
- Processing state

Example actions:

- Assign preset
- Assign source role
- Assign output folder
- Assign password profile
- Change download priority
- Request review
- Ignore duplicate
- Rename
- Select processing behavior

Prevent conflicting or recursive rules from creating endless loops.

============================================================
24. CENTRALIZED MANUAL REVIEW
============================================================

Provide one Review section for all interruptions.

Examples:

- CAPTCHA required
- Archive password required
- Authentication required
- Missing archive part
- Missing audio
- Missing video
- Missing subtitles
- Uncertain movie identification
- Uncertain series identification
- Unknown audio language
- Unknown subtitle language
- Incompatible duration
- Conflicting track layout
- Insufficient disk space
- Output filename conflict
- Ready for merge approval

Provide direct action buttons for each issue.

Support bulk approval where appropriate.

Resolving an issue should resume the existing job without restarting
the entire processing pipeline.

Show a persistent pending review counter in navigation.

============================================================
25. STORAGE AND PERFORMANCE
============================================================

Provide adjustable concurrency controls.

Suggested initial defaults:

Website checks: 3
Downloads: 4
Connections per download: 2
Extractions: 1
Media merges: 1
AI analysis jobs: 1

All must be configurable.

Estimate additional storage required for:

- Remaining downloads
- Archive extraction
- Temporary files
- Finished outputs
- Concurrent jobs

Avoid starting operations when insufficient storage is available.

Provide configurable minimum remaining free space per drive.

Support automatic pause and resume when sufficient space returns.

Provide optional cleanup actions after successful verification.

Never automatically delete manually imported source files.

Use asynchronous operations.

Do not block the UI thread.

Avoid polling external services unnecessarily.

Cache metadata and completed analysis.

Throttle large UI updates.

Avoid excessive RAM usage for large queues.

============================================================
26. RECOVERY AND HISTORY
============================================================

Persist:

- Jobs
- Packages
- Source URLs
- Local input references
- Processing state
- Settings
- Presets
- Matching decisions
- Learned mappings
- Metadata cache
- Upcoming episode schedules
- Download history
- Completed output locations
- Errors

On restart:

- Recover interrupted jobs
- Reconnect to JDownloader
- Reconcile active downloads
- Restore pending review
- Resume supported operations
- Detect incomplete outputs
- Safely restart interrupted merges
- Avoid repeating completed tasks
- Restore scheduled monitoring

Remember completed media even if the finished file is later moved
or deleted externally.

Provide adjustable log retention.

Include concise user-facing errors and expandable technical details.

============================================================
27. IMPLEMENTATION PRIORITY
============================================================

Implement in this approximate order, adjusting when technically
necessary:

P0 — Essential working application:

- Compatible project and build system
- Main WPF interface
- SQLite persistence
- Persistent job queue
- Settings and presets
- Local file import
- Media track analysis
- Manual track selection
- Automatic language metadata selection
- Audio codec priority
- Multiple ordered subtitle languages
- MKV merging
- Filename and metadata management
- Output organization
- Verification
- JDownloader integration feasibility and basic functionality

P1 — Primary automation:

- JDownloader package synchronization
- Account status
- Download queue
- Extraction
- Password profiles
- Mixed local and downloaded inputs
- Processing recovery
- File pairing
- Manual review
- Season-based remembered selections

P2 — Tracking and intelligence:

- TMDB
- TVmaze
- Translated title matching
- Series projects
- Calendar
- Website monitoring
- Release profiles
- Rules engine
- Optional language detection
- Optional AI integrations

P3 — Refinement:

- Advanced UI customization
- Performance optimization
- Additional integrations
- Diagnostics
- Remaining secondary features

These priorities are for implementation efficiency.

Do not intentionally stop after P0 if more work can be completed.

============================================================
28. ACCEPTANCE TESTS
============================================================

Use concise, targeted tests for critical behavior.

Validate scenarios including:

1. German AC3 selected over German AAC, EAC3 and DTS.

2. German AAC selected when German AC3 is unavailable.

3. English AC3 must not incorrectly override the requested
   German language.

4. All matching German and English subtitle tracks retained in
   configured language order.

5. Primary audio and subtitle default flags correctly assigned.

6. Manual identification available when language tags are missing.

7. AI unavailable without breaking normal processing.

8. Remembered season mappings applied to compatible episodes.

9. Different track layout triggers review.

10. Local video combined with a separately downloaded audio source.

11. Translated movie titles matched using confirmed metadata.

12. Missing archive volume handled without blocking other jobs.

13. Failed output verification preserves original source files.

14. Restart restores pending jobs and completed history.

15. Movie and TV output paths follow configured templates.

16. Existing external JDownloader packages remain untouched.

17. Missing optional dependencies do not crash the application.

18. User-configured settings persist after restart.

Use generated test media, local fixtures and mocked API responses
where appropriate.

Do not use the user's personal accounts or download actual example
media for testing.

============================================================
29. FINAL DELIVERY
============================================================

Deliver:

- Complete source code
- Solution and project files
- Build scripts
- GitHub Actions Windows build workflow
- Portable release ZIP when build environment permits
- Dependency setup instructions
- Concise README
- PROJECT_STATUS.md
- Sample configuration without secrets

The Windows build workflow should generate an obvious downloadable
artifact named:

SOAworker-Windows-x64.zip

The application executable should be:

SOAworker.exe

Do not require the user to compile manually if automated Windows
build artifacts can be provided.

Keep the final response short.

Report only:

1. What was implemented.
2. Build and test results.
3. Where to obtain the executable.
4. Any actual limitations or unfinished functionality.
5. The next development step if required.

Do not include a long explanation of the architecture.

Begin implementation now.