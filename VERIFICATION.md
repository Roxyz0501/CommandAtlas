# Command Atlas 1.2.0.0 検証記録（2027-01-01 JST）

## コマンドとタブ

- 登録と解除は `/commandatlas` の1件。引数を解釈する分岐はなく、ウィンドウを開く。登録時のヘルプと専用タブの行は同じ7言語の説明を使う。
- Windows x64、.NET 10、Dalamud API 15 の隔離 ImGui で、7言語すべてのタブ名と順番、安定 ID、選択状態、グリフ、説明文を確認した。日本語では「プラグイン一覧 → 設定 → コマンド → 言語設定 → 支援」。外部プラグイン依存は0件で「情報」は非表示。言語設定の選択欄から日本語に切り替え、コマンド登録のヘルプとタブの説明が両方変わることを確認した。
- 専用タブはコマンド・説明・コピーの3列で1行。他のプラグインは含まれない。7言語で記号をクリックし、ImGui のクリップボード出力が `/commandatlas` と一致し、実行要求が0件であることを確認した。既存の検索、引数入力、実行、コピー、非表示制御、タブ往復後の検索状態も検証した。
- 共通描画処理の分離試験ではテスト用に2階層のサブコマンドと引用符・連続空白を含む引数を渡し、5列表示とコピーの完全一致を確認。定義0件では共通の空表示を確認。これらの入力は製品には登録していない。

## ビルドと配布

- クリーン Release は警告・エラー0件。オフライン559件（一覧・言語409、アイコン7、サブコマンド・和訳など113、保存・復旧30）、隔離 UI 5,748件に合格。UI 試験プロジェクトに既存の MSB3246 警告1件。NuGet の直接・間接依存には既知の脆弱性の報告なし。
- タブ移動・コピー・検索で追加の設定書き込み0回、追加の一覧・コマンド登録取得0回。合成データ600編集で保存1回90バイト、無変更480周期は0回0バイト。実ゲーム、OS のクリップボード、Google へのライブ通信は未検証。
- StandardPluginCommands.cs、StandardPluginTabs.cs、StandardPluginInfo.cs は共通正本と SHA-256 が一致。ZIP は許可した8ファイルのみ。DLL とマニフェストは 1.2.0.0 で一致。ソース、release-metadata.json、ビルド成果物、ZIP の Punchline と Description を JSON として読み、同一の文字列であることを確認した。
- ZIP は 225,365 バイト、SHA-256 は `4C021433E52CCA4ECCB213A739EE338405857F1B6D15085ECFFBE297E01CD5E3`。公開後の配布確認は [PUBLICATION_STATE.md](PUBLICATION_STATE.md) に記録する。

# Command Atlas 1.1.0.3 検証記録（2026-12-12 JST）

## 一覧の負荷

公開済み 1.1.0.2 の配布 DLL と 1.1.0.3 の Release DLL を同じ Windows x64 環境で比較した。.NET 10 と Dalamud API 15 の分離した ImGui を使い、階層型コンパイルを無効にした。画面は 1440 × 900、ウィンドウは 800 × 650。通常のテスト用コマンドに加えて、1 プラグインに 128 コマンド、各 2 サブコマンドを登録した。検索語 /demo で 384 行を展開し、描画時は和訳をオフにした。検索は空文字、部分一致、該当なし、日本語を含む 8 語の繰り返し。和訳オンの検索では外部サービスへ送信せず、空のキャッシュと合成訳 128 件を別々に検証した。

各処理を 16 回予熱して 7 バッチ実行し、1 操作あたりの中央値を求めた。1 バッチは再収集 24 回、入力検索 400 回、和訳検索 80 回、描画 60 フレーム。各条件で旧版と新版の実行順を入れ替えながら 3 回ずつ別プロセスで測り、3 回の中央値を示す。時間は Stopwatch、割り当ては GC.GetAllocatedBytesForCurrentThread の増分。ゲーム本体の FPS、GPU 時間、プロセス全体のメモリ使用量は測っていない。

| 操作 | 旧版 μs | 新版 μs | 旧版 B/回 | 新版 B/回 |
|---|---:|---:|---:|---:|
| 再収集・索引作成 | 1496.45 | 337.04 | 2,502,756 | 343,104 |
| 検索・和訳オフ | 14.54 | 10.99 | 2,585 | 2,493 |
| 検索・和訳オン、キャッシュ空 | 134.13 | 13.53 | 158,741 | 2,557 |
| 描画 1 フレーム | 637.60 | 426.42 | 201,688 | 13,248 |
| 再収集・保存訳 128 件 | 1045.12 | 361.85 | 2,541,748 | 382,096 |
| 検索・保存訳 128 件、和訳オフ | 11.54 | 11.73 | 2,585 | 2,493 |
| 検索・保存訳 128 件、和訳オン | 130.34 | 30.64 | 158,906 | 2,978 |
| 描画 1 フレーム・保存訳 128 件 | 529.64 | 429.10 | 201,688 | 13,248 |

先頭 4 行は保存訳 0 件。保存訳があって和訳をオフにした検索の所要時間は旧版 10.66～11.91 μs、新版 10.55～13.05 μs で、改善は確認できなかった。全条件で描画頂点数 2,334、描画中のコマンド再取得 0 回。追加の検索用キーは最大 4,096 件、原文合計 40 万文字までメモリ内で保持し、一覧の差し替え時に破棄する。訳文の期限や保存形式は従来どおり。

再測定するには PowerShell で次を実行する。旧版との比較では同じテストコードを対象の DLL に対してビルドする。

```powershell
$env:DOTNET_TieredCompilation='0'
dotnet run --project Tests/UI/UiTests.csproj -c Release -- artifacts/bench --benchmark
dotnet run --project Tests/UI/UiTests.csproj -c Release -- artifacts/bench --benchmark --seed-translations
```

## 回帰テスト

- 一覧と言語 402 件、アイコン 7 件、検索・サブコマンド・和訳等 113 件、保存と復旧 30 件、分離 UI 5,588 件に合格。60 条件で旧検索ロジックとの結果・順序の一致を検証した。登録変更と下書き保持、非表示切替、コピー、引数未入力時の実行禁止、実行直前の所有者確認を含む。
- 変更のない閲覧、検索、タブ移動で追加の設定保存 0 回。合成設定の 600 編集は 1 回 90 バイトの保存にまとまり、無変更 480 周期は 0 回 0 バイト。アイコンの同時参照 100 回で模擬 HTTP 1 回 24 バイト、再利用 0 回、期限切れの ETag 照会 1 回 0 バイト。説明文 2 種の重複要求は模擬翻訳 1 バッチ、再利用と検索は 0 回。
- 旧版と 7 言語の一覧、コピー後、設定の計 9 枚の BMP がバイト一致。共通正本、プラグイン内の共通ファイルと埋め込みの共通タブ・言語・依存定義は着手時からハッシュ一致。
- クリーン Release は警告・エラー 0 件。UI テストプロジェクトだけ既存の MSB3246 警告 1 件。NuGet の直接・間接依存に既知の脆弱性の報告なし。実ゲーム、実 OS のクリップボード、Google へのライブ通信は今回未検証。

# Verification — 1.1.0.0 — 2026-10-14 JST

- Clean Release succeeded with zero warnings/errors. ZIP SHA-256: `7D2E4012EAA079CB886C7CD3AF42E1F45A23FC4D401BB0BA5890A592A523B1A6`.
- 353 catalog/localization, 7 icon-cache, 19 new feature/cache checks and 4,820 isolated ImGui/glyph/lifecycle/access checks passed.
- The actual rendered Run/Copy buttons were clicked: copy executes nothing, a valid subcommand executes exactly once, and placeholder arguments disable execution. Disabled plugins are excluded. Browsing causes zero extra registry reads/config writes; explicit execution adds one current command-registry lookup to revalidate ownership.
- GTranslate 2.4.0 GoogleTranslator2 live test translated two generic English descriptions into Japanese in one API-key-free batch (20 feature checks including live). The older GoogleTranslator endpoint returned 429 during research; production uses GoogleTranslator2 only. Availability is not guaranteed by this test.
- Translation mock measurements: 100 duplicate lookups and two distinct descriptions yield one batch request; repeated view and a new cache instance yield zero translation requests; off/hidden/cleared queue yields zero new requests; 100 retries during failure backoff yield one failed request total. No business DB exists.
- Translation limits: visible descriptions only; up to 8 descriptions / 3,500 source characters per batch, one worker, minimum 2 seconds between successful batches; 5-minute failure backoff. Individual source 2,000 characters, queue 64; response buffer 1 MiB. Markers are validated before applying any batch. Network is cancelled when inactive.
- Translation cache: schema/provider-specific hash of source, translated text and expiry; no source text persisted. TTL 90 days, 512 entries, 400,000 translated UTF-16 characters, load cap 4 MiB. One atomic cache replacement per successful batch; browsing warm data writes nothing. Changed source invalidates by hash. Storage/network failures fall back to memory/original text. No credentials/cookies sent.
- GTranslate DLL and complete MIT license are included. Manual descriptions, plugin names and executable command text are not sent for translation. UI translation defaults off and survives config migration.
- Subcommands come only from explicit matching-root help examples or user presets (maximum 256). No complete arbitrary-plugin subcommand discovery is claimed.
- Japanese/German production-render snapshots visually inspected in `artifacts/ui-v1.1`. Tests use stubs and isolated ImGui; actual game integration, clipboard/IME/scaling and host font-atlas lifecycle remain unverified.

## Historical verification for 1.0.0.0

# Verification — 2026-10-14 JST

## Build and package

- Clean Release: .NET 10.0.401, Dalamud.NET.Sdk 15.0.0, locally installed API 15 references. Zero warnings/errors.
- Package: `artifacts/CommandAtlas-1.0.0.0.zip`.
- SHA-256: `85BA8AA6560BB7146A92EA5825083046721CEA2B3ABA5134169C68A372E919AC`.
- ZIP contains DLL, dependency manifest, plugin manifest, MIT LICENSE, NOTICE and original 512×512 PNG icon. Seven-language resources are embedded in the DLL.
- Packaged author/version/RepoUrl/IconUrl checked; common tab source hash exactly matches workspace template.
- The user authorized publication on 2026-10-14. This document records pre-release verification; final public URL and shared-index verification is recorded in `PUBLICATION_STATE.md`.
- Source checked for common token/private-key signatures and developer-specific absolute paths; no matches. Compiled DLL checked for drive-letter absolute paths; no matches. Build/test outputs are excluded by `.gitignore`; the ZIP uses an explicit allowlist.

## Automated checks

- 213 catalog/localization checks: plugin/description/command search, hidden-command setting, stopped plugins, empty results, language normalization, saved choice precedence, game/UI/final fallback and all seven resource columns.
- 7 cache assertions with a simulated HTTP handler: concurrent request coalescing, warm disk cache, ETag/304 handling, failure backoff, invalidation and HTTPS requirement.
- 3,573 isolated ImGui/glyph/lifecycle/access checks: actual production drawing, seven languages, Noto CJK glyph coverage, expansion, one-click clipboard callback, no command execution, no reads/writes while viewing/searching, and own-handler cleanup.
- The clipboard test replaces the native clipboard callback in the isolated process; it does not modify the user's OS clipboard. The example command handler throws if executed, and was not executed.
- Production rendering screenshots in `artifacts/ui/`. Japanese and German screenshots visually inspected. These use test plugin metadata and texture stubs, not the game or installed user plugins.
- The UI test project emitted NU1900 because NuGet vulnerability data was unreachable. Tests completed successfully. This is not a successful dependency vulnerability audit; the production clean Release build itself had no warnings.

## Data access and limits

The following are measured in the isolated fixture, not production game telemetry. There is no business DB, server API, chat dispatch, packet send or game configuration write.

| Scenario | Catalog reads | Config writes | HTTP / response body |
| --- | --- | --- | --- |
| First opened catalog, fixture of 3 plugins / 2 commands | InstalledPlugins once + Commands once | 0 with saved language | 0 for fixture icons |
| Repeated frames in seven languages | 0 additional | 0 | 0 |
| Search and tab navigation | 0 additional | 0 | 0 |
| 100 same-URL icon lookups before completion | n/a | 0 | 1 request / 24 simulated bytes |
| Same icon in a new cache instance within TTL | n/a | 0 | 0 requests / 0 bytes |
| Expired icon with ETag and unchanged response | n/a | 0 | 1 request / 0 body bytes |
| Missing icon and 100 further lookups in backoff | n/a | 0 | 1 failed request total |

Design targets: no periodic catalog polling; one in-memory snapshot per dirty refresh; no disk writes from browsing/search/tab changes. Plugin-change events invalidate the snapshot; refreshing resolves registered handler assemblies through public `GetPlugin(Assembly)`. Assemblies are resolved once per refresh and are not retained afterwards, allowing plugin unload. A manual refresh reads the snapshot sources again to pick up dynamic commands. Native event timing remains unverified.

Icons are requested only for visible cards, at most one request in flight, with duplicate requests merged. Maximum 128 URL entries and 128 persistent PNG files (64 MiB image-body upper bound plus small metadata); each response is limited to 512 KiB and dimensions to 1024×1024. Cache schema uses an `icon-cache-v1` directory. TTL is seven days, with conditional ETag requests when available. Missing ETags require a bounded image-body request after expiration. Failures back off for ten minutes; changed URLs use separate keys. Entries beyond capacity show a placeholder. This is an explicit capacity tradeoff, not an unlimited cache. PNG bodies and metadata are local cache writes, not business DB writes.

No secret/authenticated data is cached; requests send no cookies or credentials and redirects are disabled. Failed refreshes use a placeholder. Cache/storage errors also fall back to a placeholder. Network work is cancelled on plugin disposal. Successfully changed images invalidate the host texture cache. If the UI is closed there are no new icon requests, although an already-started request can finish.

## Remaining live acceptance

- Load the ZIP in Dalamud and verify actual installed plugin grouping, official and third-party icon endpoints, dynamic plugin load/unload, real clipboard paste, UI scaling/IME and host-managed font atlas changes.
- Commands implemented through shared-library handlers may not have a resolvable owner and are displayed in the unassigned/Dalamud group.
- Stopped plugins cannot provide runtime command registrations; no untrusted DLL is loaded to discover them.
- External names/help/descriptions retain their original language. No inferred subcommands or arguments are claimed.
- Public release would additionally require repository/icon/ZIP HTTP verification and registration in the existing shared repository.

## API references

- https://dalamud.dev/api/Dalamud.Plugin/Interfaces/IDalamudPluginInterface/
- https://dalamud.dev/api/Dalamud.Plugin.Services/Interfaces/ICommandManager/
- https://dalamud.dev/api/Dalamud.Plugin/Interfaces/IExposedPlugin/
- DIP17 icon-address behavior: goatcorp/Dalamud `PluginImageCache.cs`, source blob `dca38e3e090559a9d1c4fb60ac6a810d72d8e26c`, inspected through the GitHub connector. Only the address convention was referenced, not its implementation.

## 1.1.0.0 dependency audit

NuGet vulnerability query including transitive packages succeeded on 2026-10-14 and reported no known vulnerable packages. This supersedes the historical 1.0.0.0 feed limitation above.
