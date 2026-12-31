# Command Atlas publication state

## 2027-01-01 — Command Atlas 1.2.0.0

- [Release](https://github.com/Roxyz0501/CommandAtlas/releases/tag/v1.2.0.0) and [ZIP](https://github.com/Roxyz0501/CommandAtlas/releases/download/v1.2.0.0/CommandAtlas-1.2.0.0.zip) published from [133d6d6d450c43c4e74fc456b83a260bd4b5fb7a](https://github.com/Roxyz0501/CommandAtlas/commit/133d6d6d450c43c4e74fc456b83a260bd4b5fb7a). The public repository, PNG and ZIP returned HTTP 200. The downloaded ZIP matched the local build, 225,365 bytes, eight approved files, SHA-256 `4C021433E52CCA4ECCB213A739EE338405857F1B6D15085ECFFBE297E01CD5E3`. DLL and manifest version 1.2.0.0, Dalamud API 15.
- [Shared index update](https://github.com/Roxyz0501/DalamudPluginRepo/commit/3570737cc07a7dd3dd3f1357deb1a456a027441c) changed only the CommandAtlas entry and preserved 24 other entries. The tagged source, release metadata, published ZIP and repo.json agree on InternalName, version, bilingual Punchline and Description. Verified all three download links. Connector main and the public commit-pinned URL were verified. The normal raw main URL initially returned the previous cached version and then served 1.2.0.0 at 04:53 JST.
- The Plugins tab retains the command browser. The Commands tab immediately after Settings lists only `/commandatlas`. No external plugin dependencies, so Information stays hidden. All three common sources in the tag match the canonical files byte for byte.
- Clean Release passed with zero warnings and errors. 559 offline checks and 5,748 isolated UI checks passed, including seven languages, actual language selection, tab order, copy without execution and retained search. UI test project only had the existing MSB3246 warning. No live game, OS clipboard or live Google checks. No changes to installed plugins or production settings.

## 2026-12-12 — Command Atlas 1.1.0.3

- [Release](https://github.com/Roxyz0501/CommandAtlas/releases/tag/v1.1.0.3) and [ZIP](https://github.com/Roxyz0501/CommandAtlas/releases/download/v1.1.0.3/CommandAtlas-1.1.0.3.zip) published from [88ce22e390fcead6b7e8f77014fb51443fa9a3e0](https://github.com/Roxyz0501/CommandAtlas/commit/88ce22e390fcead6b7e8f77014fb51443fa9a3e0). Tag verified. Public repository, PNG and ZIP returned HTTP 200. Downloaded ZIP matches the build, 221,449 bytes, 8 approved entries, SHA-256 `145CC1FAA7BE924EA1E133DEA67ACE89A3A827384171FA5DB517A3821D9E1069`. DLL and manifest agree on 1.1.0.3. Dalamud API 15, RepoUrl and IconUrl verified.
- Shared [repo.json update](https://github.com/Roxyz0501/DalamudPluginRepo/commit/d666deaefd7ec03972c161eaae3adb6d89865d63) preserved all 18 other entries after refetching a concurrent edit. Pinned and refs/heads/main public URLs and connector main confirmed the version and download links. The short raw main URL initially served cached 1.1.0.2, then returned 1.1.0.3 with all three ZIP links, LastUpdate and API 15 verified at 11:53 JST.
- Reused sorted plugin and command views, indexed registered roots and avoided repeated work during search and row drawing. On 384 synthetic expanded rows with an empty translation cache, reload took 1,496.45 → 337.04 μs and managed allocation per frame fell from 201,688 to 13,248 bytes. Searches with 128 saved translations enabled took 130.34 → 30.64 μs. No measurable gain with those translations switched off.
- Clean Release passed with no warnings or errors. 552 offline checks and 5,588 UI checks passed. Nine previous UI images matched byte for byte. Existing UI harness warning MSB3246. Shared templates, local shared files and embedded common blocks matched starting hashes. No installed DLL or production settings changed. No live game or live Google test in this update.

## 2026-11-23 — Command Atlas 1.1.0.2

- Release: https://github.com/Roxyz0501/CommandAtlas/releases/tag/v1.1.0.2
- ZIP: https://github.com/Roxyz0501/CommandAtlas/releases/download/v1.1.0.2/CommandAtlas-1.1.0.2.zip
- Source/tag: `c30496e9b5cf034e62ab787be4569cdae664387b`; ZIP SHA-256: `FB4AC62804240A88E79FB9E3DC17F6DCE205F5F707A67086CD5A4D4ACBC6AB75`.
- Adopted canonical StandardPluginInfo.cs and StandardPluginTabs.cs byte-for-byte. External plugin dependency definitions are empty; drawInfo is null so no Information tab is rendered. GTranslate is a bundled library, not a plugin dependency.
- Release build zero warnings/errors; 5,583 isolated UI checks passed. UI harness emitted one MSB3246 reference warning. Native game acceptance remains unverified.
- Anonymous repository and icon returned HTTP 200 (image/png); public ZIP hash and packaged version/RepoUrl/IconUrl verified.
- Shared registration: `a1a596c7a0dbdda6568e315dba0e5f70908f1fa5`. Commit-pinned index verified 1.1.0.2 and other entries unchanged by this commit; concurrent unrelated index updates are preserved. Normal main URL initially served CDN-cached 1.1.0.1.
- Source/index/records use GitHub connector; CLI used for unsupported Release/asset publishing. Installed DLL and production settings untouched.

## 2026-10-23 — Command Atlas 1.1.0.1 public preview

- Published at the user's explicit request. Release: https://github.com/Roxyz0501/CommandAtlas/releases/tag/v1.1.0.1
- ZIP: https://github.com/Roxyz0501/CommandAtlas/releases/download/v1.1.0.1/CommandAtlas-1.1.0.1.zip
- Source/tag commit: `7f14b9d1ff86361039691299facacba1436a1071`.
- ZIP SHA-256: `B6638FD8EAF8C9F6BCA45CF71883042D79357D0074BA736BFB39C928C56A6CF6`.
- Changed-only configuration autosave every 60 seconds, lifecycle flush, three valid backup generations and corrupt-primary recovery. Translation/icon tasks are cancelled and drained before disposal; three consecutive failures stop automatic work until explicit retry.
- Clean Release zero warnings/errors. 402 localization/catalog, 7 icon-cache, 19 feature, 30 persistence/fault/shutdown, and 5,583 isolated UI/glyph/lifecycle checks passed. Synthetic 600 edits coalesced to one 90-byte settings payload; 480 unchanged periods produced zero settings writes. Native game operation and OS/physical SSD I/O remain unverified.
- Public repository/icon/ZIP returned HTTP 200 during release publication; downloaded ZIP matched the hash and eight allowlisted package files retained the author, version, RepoUrl, IconUrl and third-party license.
- Shared index commit: `2f22928d100ccba0589336b56b1c61fb147275fd`. Connector verified 13 entries and Command Atlas 1.1.0.1; twelve other entries unchanged. Normal main URL initially returned stale 1.1.0.0 through CDN.
- Source was published via GitHub connector; Release via CLI. Shared-index connector write failed twice before execution due to changing tool catalog, so CLI performed the guarded update. Earlier automatic approval review was unavailable due to usage limits; no index write occurred then. No installed DLL or production settings were replaced.

## 2026-10-14 — Command Atlas 1.1.0.0 public preview

- Release: https://github.com/Roxyz0501/CommandAtlas/releases/tag/v1.1.0.0
- ZIP: https://github.com/Roxyz0501/CommandAtlas/releases/download/v1.1.0.0/CommandAtlas-1.1.0.0.zip
- Source/tag commit: `fc79ea7c0899425db8fa21a5b15e5a5d2dba32fb`.
- ZIP SHA-256: `7D2E4012EAA079CB886C7CD3AF42E1F45A23FC4D401BB0BA5890A592A523B1A6`.
- Added per-command execution/copy, editable arguments, help-derived and saved manual subcommands, disabled-plugin exclusion, and optional cached Japanese descriptions through GTranslate 2.4.0 / GoogleTranslator2. User explicitly approved sending descriptions only with translation enabled. Default is off.
- Clean Release: zero warnings/errors; 353 catalog/localization, 7 icon-cache, 19 offline feature/cache and 4,820 isolated ImGui/glyph/lifecycle/access checks passed. Live Google batch translation succeeded (20 feature checks including live); NuGet query reported no known vulnerable dependencies.
- Anonymous repository, PNG icon and ZIP returned HTTP 200. Downloaded ZIP matched the verified hash; eight allowlisted entries include GTranslate DLL and full MIT license. Packaged RepoUrl/IconUrl/version checked; canonical tabs unchanged.
- Shared index commit: `8d5111005795e587f8aee7433dcfc6d071d0ea23`. Eight entries verified at anonymous commit-pinned URL; seven other entries unchanged. Normal main URL initially served cached 1.0.0.0.
- Native game integration remains unverified and disclosed as a public preview. No installed plugin DLL was replaced. Source/index writes used the GitHub connector; CLI was used for unsupported Release publishing and Git synchronization.

## 2026-10-14 — 1.0.0.0 public preview

- Explicitly published at the user's request; author Roxyz0501.
- Repository: https://github.com/Roxyz0501/CommandAtlas
- Release: https://github.com/Roxyz0501/CommandAtlas/releases/tag/v1.0.0.0
- ZIP: https://github.com/Roxyz0501/CommandAtlas/releases/download/v1.0.0.0/CommandAtlas-1.0.0.0.zip
- Source/tag commit: `404b4dd0daa575f7b9b5fa1fe46d0d91244caa0f`.
- ZIP SHA-256: `85BA8AA6560BB7146A92EA5825083046721CEA2B3ABA5134169C68A372E919AC`.
- Anonymous repository, PNG icon and Release ZIP returned HTTP 200. Downloaded ZIP hash, six package entries, author, version, RepoUrl and IconUrl verified.
- Shared registration commit: `12ed63f569529ab2b6f5ffa964c7434fc410a73f`. Eight entries verified through the connector and anonymous commit-pinned index; the seven existing entries are unchanged. The anonymous normal main URL also returned HTTP 200 with all eight entries and Command Atlas 1.0.0.0 after the initial stale CDN response refreshed.
- Clean Release zero warnings/errors; 213 catalog/localization checks, 7 cache checks and 3,573 isolated ImGui/glyph/copy/lifecycle/access checks passed. UI-test NuGet vulnerability feed remained unreachable (NU1900); not represented as a successful vulnerability audit.
- Native game operation and actual installed-plugin icon/grouping integration remain unverified and are disclosed in README/Release notes. No installed plugin DLL was replaced.
- GitHub connector used for source/icon/index writes and verification. CLI used only for unsupported repository creation/Release asset publishing and local Git synchronization.

