# Scenario Runner Batch 実行・分析仕様

確認基準：2026-12-06 / master `401f3148998fa95f2f03b21dbf0c2c0eef7fa062`

## 1. 目的と適用範囲

ScenarioRunnerCliによるBatch実行について、実行前に確定したScenario一覧と、実行後に取得したScenarioログをRun単位で照合する。シナリオ件数を分析スクリプトに固定値として持たせず、実行対象の追加・削除や実行コミットの違いに対応する。

- 実行対象の正本は、ScenarioRunnerCliが実際に列挙したScenario一覧とする。
- Scenarioの実行結果は`ScenarioLogger`が記録する`Scenario Result:`を使用する。件数の一致だけでは全件の実行成功を保証しない。
- Workflowの実行結果、計画・実績照合の結果、性能・ログ構造の検証結果、診断分析の結果は区別する。
- 本仕様はCLI、Batch Workflow、ログArtifact、ローカル分析スクリプト間の入出力契約を対象とする。個々のDSLコマンドの仕様は[Scenario Format](ScenarioFormat.md)、診断イベントの相関・判定は[DiagnosticLogAnalyzer](../../DiagnosticLogAnalyzer/Specification/DiagnosticLogAnalyzer.md)を参照する。

## 2. 処理フローと責務

```text
GitHub Actions（Batch / Batch Reroll）
  ├─ 対象refをcheckout・ビルド
  ├─ Workflow側の補助ツール取得・FFmpegインストール
  ├─ CLIの能力照会、実行情報の確定
  ├─ ScenarioBatchMetadata.json
  └─ ScenarioRunnerCli.exe --run-directory ...
       ├─ Scenarioの列挙・順序確定
       ├─ ScenarioBatchPlan.json
       └─ ScenarioCliRunner → ScenarioLogger
            └─ ScenarioRunner_*.log
                    │
                    ▼
        scenario-runner-batch-logs Artifact
                    │
                    ▼
        Script/AnalyzeScenarioBatch.ps1
          ├─ ScenarioBatchValidator.ps1（計画・実績照合）
          ├─ Scenario / Command / GuiWindow / Performance解析
          └─ PerformanceReport.md、CSV、分析ZIP
```

| 構成要素 | 責務 |
|---|---|
| `ScenarioBatchRunner` | 実行対象の列挙、順序確定、Batch実行、結果集計 |
| `ScenarioBatchPlanWriter` | 実行計画の構築・保存 |
| `ScenarioCliRunner` | 個々のScenarioの検証・実行、Batch識別情報の伝達 |
| `ScenarioLogger` | Scenarioおよびコマンドの実行ログ記録 |
| Batch Workflow | 能力照会、実行コミット等の記録、ログArtifactの収集 |
| `ScenarioBatchValidator.ps1` | JSON構造、ログ識別情報、計画と実績の照合 |
| `AnalyzeScenarioBatch.ps1` | Runごとの照合と既存性能分析、レポート・CSV・ZIP生成 |
| `RunScenarioBatch.ps1` / `RunAndAnalyzeScenarioBatch.ps1` | Workflow起動、Run ID記録、完了待機・分析の実行補助 |
| `InstallFFmpeg.ps1` | 固定バージョンのFFmpegの取得、整合性検証、部分展開、配置 |

## 3. CLIの実行計画

### 3.1 コマンドライン

```text
ScenarioRunnerCli.exe --run <scenario path> [--gui-path <Gui.exe path>]
ScenarioRunnerCli.exe --run-directory <directory path> [--gui-path <Gui.exe path>]
ScenarioRunnerCli.exe --validate <scenario path>
ScenarioRunnerCli.exe --validate-directory <directory path>
ScenarioRunnerCli.exe --capabilities
ScenarioRunnerCli.exe --help
ScenarioRunnerCli.exe -h
```

`--run-directory`がBatch実行モードである。`--run`による単一Scenario実行では、Batch実行計画を生成せず、Batch用の相対パス・Sequence見出しも追加しない。`--capabilities`は単独指定に限り、実行・ログ生成を行わず、現行の計画スキーマに対応する次の1行を標準出力に返す。

`--validate`および`--validate-directory`は検証専用モードである。
Scenarioの実行は行わず、構文チェックの結果を返す。
詳細は3.4節を参照する。

検証専用モードの追加によって、`--capabilities`の応答形式および
既存のBatch計画プロトコルを変更しない。

```text
ScenarioBatchPlan=1
```

能力照会成功時の終了コードは`0`、標準エラー出力は空とする。CLIの終了コードは`0`（成功）、`1`（Scenario失敗または一般例外）、`2`（ArgumentExceptionに該当する引数不正等）である。

### 3.2 計画の確定と実行順序

1. Batchのログディレクトリ（CLI実行ファイル基準の`Log/`）を準備し、既存の`ScenarioBatchPlan.json`とその`.tmp`を削除する。
2. 指定ディレクトリを絶対パスに解決し、配下の`*.scenario`を再帰的に列挙する。存在しないディレクトリや対象0件は実行エラーとする。
3. 列挙したパスを`StringComparer.OrdinalIgnoreCase`でソートする。
4. 同じ配列から計画を構築し、各要素に1から始まるSequenceを割り当てる。計画をファイルへ保存してからScenarioの実行を開始する。
5. 計画構築に使用した配列を順に実行し、対応する相対パスとSequenceを`ScenarioCliRunner`へ渡す。計画のために別途Scenarioを再列挙しない。

Scenarioが失敗した場合は`ShikigamiDataRestorer`による式神データの復旧を試みる。復旧に失敗した場合は残りのScenarioの実行を中断する。計画は中断後も変更せず、未実行のScenarioを含む当初の一覧を保持する。

Batch終了時のコンソール集計では計画件数を`Total`とし、`Executed`、`Passed`、`Failed`、必要に応じて`Skipped`を出力する。失敗または中断があれば`Batch Result: FAIL`となる。

### 3.3 ScenarioBatchPlan.json（SchemaVersion=1）

出力先：`ScenarioRunnerCli.exe`のあるディレクトリの`Log/ScenarioBatchPlan.json`。

```json
{
  "SchemaVersion": 1,
  "ExpectedScenarioCount": 2,
  "Scenarios": [
    {
      "Sequence": 1,
      "RelativePath": "01_Gui/01_InitialGuiState.scenario"
    },
    {
      "Sequence": 2,
      "RelativePath": "01_Gui/02_ReopenGui.scenario"
    }
  ]
}
```

| 項目 | JSON型 | 内容・制約 |
|---|---|---|
| `SchemaVersion` | 整数 | 現行値は1 |
| `ExpectedScenarioCount` | 整数 | 正のInt32範囲。`Scenarios`の要素数と一致する |
| `Scenarios` | 配列 | 実行順に並んだScenarioオブジェクトの配列 |
| `Scenarios[].Sequence` | 整数 | 1から始まる連番。配列内の位置と一致し、重複しない |
| `Scenarios[].RelativePath` | 文字列 | Batch指定ディレクトリからの相対パス。重複しない |

相対パスは区切り文字を`/`に統一し、元の大文字・小文字を保持する。絶対パス、バックスラッシュ、コロン、空または空白のみのパス・セグメント、`.`および`..`セグメントは認めない。相対パスの同一性判定には`Ordinal`を使用する。実行順のソート規則とは異なる。

計画にはローカルの絶対パスやGitHub Actionsの実行情報を含めない。JSONはUTF-8 BOMなしで一時ファイル`ScenarioBatchPlan.json.tmp`に書き出し、書き込み完了後に最終ファイルへ移動する。計画の保存に失敗した場合はBatch実行を開始しない。

### 3.4 検証専用モード

#### 目的

GUI版のScenario読み込み時と同等の構文チェックを、
CLI版でもScenarioの実行を伴わずに利用できるようにする。

Scenario作成・編集時の事前確認、
複数Scenarioの一括確認および外部ツールからの利用を目的とする。

#### コマンドライン

| オプション | 内容 |
|---|---|
| `--validate <scenario path>` | 指定した単一Scenarioファイルを検証する |
| `--validate-directory <directory path>` | 指定ディレクトリ配下のScenarioファイルを一括検証する |

指定パスには絶対パスおよび相対パスを使用できる。
相対パスはCLIのカレントディレクトリを基準として解決する。

検証専用モードでは以下の指定を認めない。

- `--validate`と`--validate-directory`の併用。
- `--run`または`--run-directory`との併用。
- `--gui-path`との併用。
- `--capabilities`、`--help`または`-h`との併用。
- 同一検証オプションの重複指定。
- 必須パスの欠落または空白のみの指定。
- 他のオプションを必須パスの代わりに指定すること。

既存の実行モードおよびヘルプ表示の引数解釈は、
検証専用モードの追加に伴って不用意に変更しない。

#### 検証処理

ScenarioLoaderを使用して対象ファイルを読み込み、
ScenarioCompilerによる構文解析と妥当性検証を行う。

検証専用モード独自の構文解析規則および妥当性検証規則は定義しない。

ディレクトリ検証では以下の規則に従う。

1. 指定ディレクトリを絶対パスに解決する。
2. 配下の`*.scenario`を再帰的に列挙する。
3. `StringComparer.OrdinalIgnoreCase`でソートする。
4. 列挙したScenarioを順番に検証する。
5. 各Scenarioの検証結果を出力する。
6. 全Scenarioの検証結果を集計する。

Scenarioの列挙およびソート処理はBatch実行と共通化する。

対象ディレクトリが存在しない場合、
または検証対象のScenarioが0件の場合は失敗とする。

個々のScenarioに構文エラー、妥当性エラーまたは読み込みエラーが
発生した場合は、そのScenarioを失敗として記録し、
残りのScenarioの検証を継続する。

対象ファイルの列挙自体に失敗した場合や、
検証処理の継続が不可能な場合は、エラーを報告して終了する。

#### 副作用の禁止

検証専用モードでは以下の処理を行わない。

- Gui.exeのパス解決。
- Gui.exeの起動および終了。
- UI AutomationによるGUI操作。
- ScenarioExecutorによるコマンド実行。
- ScenarioLoggerによる通常の実行ログ生成。
- ScenarioBatchPlan.jsonの生成、更新および削除。
- ScenarioBatchMetadata.jsonの生成、更新および削除。
- 式神データの復旧処理。
- Scenarioファイルおよび外部テストデータの変更。
- 保存データの生成および変更。

既存の実行ログやBatch実行計画が存在する場合も、
検証専用モードによって変更または削除してはならない。

#### 終了コード

| 終了コード | 意味 |
|---|---|
| 0 | 全検証対象の検証に成功した |
| 1 | 構文エラー、妥当性エラー、読み込みエラー、対象不存在、対象0件またはその他の検証処理の失敗 |
| 2 | コマンドライン引数が不正である |

ディレクトリ検証では、1件でも検証に失敗したScenarioが存在する場合、
終了コードを1とする。

#### 単一Scenarioの検証結果

対象ファイルと検証結果を標準出力へ出力する。

成功時の例：

```text
Scenario Validation
File: W:\Scenarios\Valid.scenario
Validation Result: PASS
```

失敗時の標準出力の例：

```text
Scenario Validation
File: W:\Scenarios\Invalid.scenario
Validation Result: FAIL
```

失敗時の標準エラー出力の例：

```text
Error: W:\Scenarios\Invalid.scenario
Unknown command at line 8: CALCULATE
```

対象ファイルの識別情報とエラー理由を含める。
既存の構文解析・妥当性検証処理が生成するエラーメッセージを利用する。

#### ディレクトリ検証結果

各Scenarioの結果と全体の集計結果を標準出力へ出力する。

出力例：

```text
========================================
Scenario Directory Validation
========================================
Directory: W:\Scenarios
Scenarios: 3

[Validation] PASS: 01_Gui\01_Valid.scenario
[Validation] FAIL: 01_Gui\02_Invalid.scenario
[Validation] PASS: 02_Calculation\01_Valid.scenario

========================================
Scenario Directory Validation Result
========================================
Total: 3
Validated: 3
Passed: 2
Failed: 1

Failed Scenarios:
  01_Gui\02_Invalid.scenario

Elapsed: 0.12 sec
Validation Result: FAIL
```

| 項目 | 意味 |
|---|---|
| Total | 検証対象として列挙したScenario数 |
| Validated | 検証を試行したScenario数 |
| Passed | 検証に成功したScenario数 |
| Failed | 検証に失敗したScenario数 |
| Failed Scenarios | 検証に失敗したScenarioの相対パス一覧 |
| Elapsed | 検証処理に要した時間 |
| Validation Result | 検証全体の成功または失敗 |

Validatedには読み込みエラー等によって失敗したScenarioも含める。

全件の検証処理が終了した場合、
TotalとValidatedは一致し、
ValidatedはPassedとFailedの合計に一致する。

失敗したScenarioの詳細は標準エラー出力へ出力する。
標準エラー出力にも対象Scenarioを識別できるパスを含める。

上記の件数および処理時間は出力形式を示す例であり、
固定値ではない。

検証結果のPASSは静的検証の成功を示すものであり、
Scenario実行結果のPASSとは区別する。

#### 既存機能との互換性

検証専用モードの追加によって以下を変更しない。

- 既存のScenario実行処理。
- Batch実行計画のスキーマおよび生成条件。
- Scenario実行ログの形式。
- `--capabilities`の応答。
- ScenarioBatchMetadata.jsonの形式。
- 既存のログ分析および診断分析処理。

## 4. Workflowによるメタデータの生成

対象は以下のWorkflowである。

- `.github/workflows/scenario-runner-batch.yml`
- `.github/workflows/scenario-runner-batch-reroll.yml`

両Workflowの`Prepare Scenario Batch metadata`で、実行・録画の開始前にRelease/x64のCLIを能力照会する。Rerollでは選定されたRunnerのみがこの処理とBatch実行を行う。能力照会処理はWorkflow内に配置し、対象refのリポジトリに新しい補助スクリプトが存在することを前提としない。

### 4.1 能力照会による互換性判定

| CLIの応答 | Workflowでの扱い |
|---|---|
| 終了コード0、標準出力が`ScenarioBatchPlan=1`、標準エラー出力が空 | 計画プロトコル対応 |
| 終了コード2、標準エラー出力に`Unknown argument: --capabilities`を含む | 旧CLI（計画プロトコル非対応） |
| その他（未知のスキーマ応答、想定外の出力、起動失敗等） | メタデータ生成ステップ失敗。旧CLIとして扱わない |

対応応答の比較では末尾のCRLFまたはLFを1つ除去する。旧CLI判定では、単に終了コードが2であることだけを根拠としない。

### 4.2 ScenarioBatchMetadata.json（SchemaVersion=1）

出力先：`ScenarioRunnerCli/bin/x64/Release/Log/ScenarioBatchMetadata.json`。

```json
{
  "SchemaVersion": 1,
  "RunId": "47607369879",
  "RunAttempt": 1,
  "WorkflowCommit": "6a22ec82f96af4a066af03b1c0249a0bddaff6b0",
  "CheckoutCommit": "6a22ec82f96af4a066af03b1c0249a0bddaff6b0",
  "RequestedRef": "master",
  "PlanProtocolSupported": true,
  "PlanExpected": true
}
```

| 項目 | JSON型 | 内容 |
|---|---|---|
| `SchemaVersion` | 整数 | 現行値は1 |
| `RunId` | 文字列 | `github.run_id`。分析対象のRun IDと一致する |
| `RunAttempt` | 整数 | `github.run_attempt`。正のInt32範囲 |
| `WorkflowCommit` | 文字列 | `github.sha`。Workflow側の実行コミット情報 |
| `CheckoutCommit` | 文字列 | 対象refをcheckoutした作業ツリーでの`git rev-parse HEAD` |
| `RequestedRef` | 文字列 | `inputs.ref`。空または空白のみは不可 |
| `PlanProtocolSupported` | Boolean | 能力照会により計画プロトコル対応を確認したか |
| `PlanExpected` | Boolean | 計画ファイルの生成が期待されるか |

現行スキーマでは両Booleanは同値とする。対応CLIでは両方`true`、明示的に非対応と判定した旧CLIでは両方`false`となる。`WorkflowCommit`と`CheckoutCommit`は異なる場合があるため、同値であることを要求しない。分析側は両SHAを40桁の16進文字列として検証する（現行Workflowのcheckout取得処理自体は64桁も許容するが、64桁のメタデータは現行分析スキーマの受理範囲外）。

メタデータは既存の最終ファイル・一時ファイルを削除してから、UTF-8 BOMなしの一時ファイル`ScenarioBatchMetadata.json.tmp`を経由して保存する。CLIの計画生成処理とは独立しており、計画生成が失敗しても、メタデータの`PlanExpected`は変更しない。

### 4.3 ログArtifact

Artifact名は`scenario-runner-batch-logs`。両Workflowは次のログディレクトリを収集する。

```text
ScenarioRunnerCli/bin/x64/Release/Log/
  ScenarioBatchMetadata.json
  ScenarioBatchPlan.json
  ScenarioRunner_*.log
Gui/bin/x64/Release/Log/
  ShikigamiApp_*.log
  ShikigamiApp_Performance_*.log
```

上記は代表構成であり、旧CLIや途中失敗時には一部ファイルが存在しない場合がある。通常版では`always()`、Rerollでは`always()`かつ選定Runnerという条件でログをアップロードする。録画・診断分析・Runner性能情報のArtifactは別に扱う。

### 4.4 FFmpegの取得と配置

Scenario実行時のデスクトップ録画およびYouTubeライブ配信にはFFmpegを使用する。

FFmpegの取得処理は`Script/Recording/InstallFFmpeg.ps1`に集約し、以下のWorkflowで共通利用する。

- `.github/workflows/scenario-runner.yml`
- `.github/workflows/scenario-runner-batch.yml`
- `.github/workflows/scenario-runner-batch-reroll.yml`

#### 配布元とパッケージ

日次ビルドの保持期間によるダウンロード先の消失を避けるため、GyanD/codexffmpegのバージョン固定Releaseを利用する。

| 項目 | 現行設定 |
|---|---|
| 配布元 | GyanD/codexffmpeg |
| バージョン | 9.1 |
| パッケージ | ffmpeg-9.1-essentials_build.7z |
| アーカイブサイズ | 36,671,021 bytes |
| 展開ツール | Tools/7za.exe |
| 展開対象 | ffmpeg.exeのみ |
| 既定の配置先 | Tools/FFmpeg/ffmpeg.exe |
| 既定の作業ディレクトリ | Script/Result/FFmpegInstall/ |

配布元：

https://github.com/GyanD/codexffmpeg/releases/tag/9.1

アーカイブのSHA256：

`835B9A733445BA7A56A37A26CF7BDE84E2F3CE7DA2A8EC984276BB2ABB1B922C`

実行ファイルのSHA256：

`ED8F66CB877087A96F5BBB40A2944F0E764F2AD8870D5CB647360D912E62BC07`

バージョン、取得URL、期待サイズ、ハッシュ値の実装上の管理箇所は`InstallFFmpeg.ps1`とする。

バージョン固定Releaseであっても永久保持が保証されるわけではない。取得できない場合やハッシュ値が一致しない場合に、未検証の最新版へ自動的に切り替える処理は行わない。

#### インストール処理

1. 7za.exeの存在を確認する。
2. 実行ごとに固有の作業ディレクトリを作成する。
3. 固定URLからアーカイブを取得する。
4. アーカイブのサイズおよびSHA256を検証する。
5. 7za.exeを使用してffmpeg.exeのみを抽出する。
6. 配置先ディレクトリに検証用実行ファイルを作成し、SHA256、バージョン、終了コードを確認する。
7. 検証成功後に最終配置先へ移動する。既存ファイルが存在する場合はFile.Replaceによって置換する。
8. 今回の処理で使用した作業ファイルを削除する。

ダウンロード、アーカイブ検証、展開、実行ファイル検証に失敗した場合は、既存のffmpeg.exeを置き換えない。

既存ファイルの置換時は、File.Replaceのバックアップファイルパスに`[NullString]::Value`を指定する。

#### Workflowコミットと試験対象コミット

BatchおよびBatch Rerollでは、試験対象のソースコードを`inputs.ref`から取得する。一方、FFmpegの取得に使用する補助ツールは`github.workflow_sha`で指定されるWorkflow側のコミットから取得する。

補助ツールはsparse-checkoutを利用して、`Script/Result/WorkflowTools/`に以下のファイルを取得する。

- `Script/Recording/InstallFFmpeg.ps1`
- `Tools/7za.exe`

これにより、試験対象の過去コミットにInstallFFmpeg.ps1が存在することを前提としない。

FFmpegの配置先は試験対象側の`Tools/FFmpeg/`とする。追加Checkoutによって試験対象側のHEADを変更しない。

なお、補助ツールの取得に使用する`github.workflow_sha`と、ScenarioBatchMetadata.jsonのWorkflowCommitに記録する`github.sha`は異なるコンテキストである。

単一Scenario用Workflowでは追加Checkoutを行わず、通常のCheckoutで取得したInstallFFmpeg.ps1を使用する。

#### Rerollにおける実行条件

Rerollでは選定されたRunnerのみがFFmpegの取得処理を実行する。

インストール処理はバックグラウンドで実行し、ビルド済みバイナリの取得等と並行させる。録画開始前にwait-allでインストールの完了を待ち、必要な実行ファイルの存在を確認する。

インストール処理の失敗はWorkflowの失敗として扱う。

#### 計測ログ

InstallFFmpeg.ps1は以下の処理時間をミリ秒単位で出力する。

- FFmpegDownload
- FFmpegArchiveVerification
- FFmpegExtraction
- FFmpegExecutableVerification
- FFmpegPlacement
- FFmpegInstall

全体時間にはインストーラー内の作業ファイルの後始末を含む。Workflowによる補助ツールの追加Checkout時間は含まない。

#### 録画・配信処理との関係

FFmpegの取得方式と録画・配信方式は別の責務として扱う。

取得方式の変更によって、既存の録画フレームレート、エンコード設定、テキスト重畳、YouTubeライブ配信、録画終了処理は変更しない。

## 5. Scenarioログの識別情報と結果

`ScenarioLogger`はBatch実行時、ScenarioのValidation開始時に既存の`Scenario:`に加えて相対パスとSequenceを記録する。

```text
[04:17:07.666] ========================================
[04:17:07.666] Scenario: 01_InitialGuiState.scenario
[04:17:07.666] Scenario Relative Path: 01_Gui/01_InitialGuiState.scenario
[04:17:07.666] Scenario Sequence: 1
[04:17:07.666] ========================================
```

終端結果の例：

```text
[04:17:09.886] [Result]
[04:17:09.886] Scenario Result: PASS
[04:17:09.886] Passed: 3
[04:17:09.886] Elapsed: 2.20 sec
```

- ログファイル名は`ScenarioRunner_yyyyMMdd_HHmmss_<Scenario名>.log`。同名ファイルが存在する場合は`_2`等の接尾辞で衝突を回避する。
- `Scenario:`は表示用のファイル名であり、計画との照合キーは`Scenario Relative Path:`とする。異なるディレクトリに同名Scenarioが存在しても区別できる。
- `Scenario Sequence:`は計画中の順序を識別する番号である。ログファイルの列挙順や時刻順そのものを保証するための値ではない。
- 新形式のログには有効な相対パスとSequenceの見出しがそれぞれ1件必要である。
- Loggerが出力する時刻は`HH:mm:ss.fff`。分析側は従来の`HH:mm:ss`も受理する。
- 終端結果は`PASS`、`FAIL`、`STOPPED`、`VALIDATION FAILED`のいずれかである。
- `ERROR:`が記録される一般例外や、実行開始前の失敗等では、終端結果またはログそのものが欠落する場合がある。

分析側は実際の見出し行と、コマンド本文・エラーメッセージ中に現れる同名の文字列を区別する。見出し候補の認識と値・時刻の妥当性検証は別に行う。終端結果の欠落は`UNKNOWN`、不正な終端結果、重複・矛盾、`PASS`と`ERROR:`の混在は`INVALID`として扱う。

コマンド単位の`PASS`、コンソールの`Batch Result: PASS`は個々のScenarioの終端結果の代わりには使用しない。

## 6. 計画と実績の照合

### 6.1 入力検証と互換性

`Read-ScenarioBatchArtifact`はRunごとの展開ディレクトリからMetadata・Planを再帰探索し、それぞれの重複を拒否する。JSONはオブジェクトをルートに持つことを変換前後に確認する。これによりPowerShellの配列展開に起因する単一要素配列の誤受理を防ぐ。必須プロパティ名は大文字・小文字を区別し、整数はInt32/Int64を許容した上で正のInt32範囲を確認する。文字列、浮動小数点数、Booleanを整数として暗黙変換しない。

| Metadata | Plan | ログのBatch識別見出し | 読込・照合の扱い |
|---|---|---|---|
| なし | なし | なし | `UNVERIFIABLE` |
| なし | なし | あり | `INVALID_NEW_ARTIFACT` |
| なし | あり | 任意 | `INVALID_NEW_ARTIFACT` |
| 正常、両フラグfalse | なし | なし | `UNVERIFIABLE_OLD_CLI` |
| 正常、両フラグfalse | あり | 任意 | `INVALID_NEW_ARTIFACT` |
| 正常、両フラグfalse | なし | あり | `INVALID_NEW_ARTIFACT` |
| 正常、両フラグtrue | なし | 任意 | `INVALID_NEW_ARTIFACT` |
| 正常、両フラグtrue | 正常 | 任意 | 内部状態`PLAN_READY`から実績照合へ |
| 不正・重複・未対応スキーマ | 任意 | 任意 | `INVALID_NEW_ARTIFACT` |
| 正常、両フラグtrue | 不正・重複・未対応スキーマ | 任意 | `INVALID_NEW_ARTIFACT` |

不正な新形式Artifactを旧形式扱いに変更して件数確認へフォールバックしない。メタデータなしのローカルCLI実行ログ・計画をそのまま入力した場合も、現行のWorkflow Artifact用検証では新形式の必要情報が不足していると判断する。

### 6.2 照合条件

`Compare-ScenarioBatchRun`は、正常な計画を読み込めたRunについて、相対パスを`Ordinal`で照合する。次の条件をすべて満たした場合に限り`PASS`とする。

- 計画内の全相対パスについて対応するログが1件ずつ存在する。
- 計画に存在しない相対パスのログがない。
- 各ログのSequenceが対応する計画要素と一致する。
- 各ログのScenario終端結果が`PASS`であり、`ERROR:`が存在しない。
- ログのファイル名・識別情報・終端結果等に検出された構造異常がない。
- 上記を満たす正常照合件数が計画件数と一致する。

照合の対象はArtifactに記録された計画とログである。リポジトリのScenarioを分析時に再列挙する処理、実行時刻の厳密な順序検証、`Scenario:`表示名と相対パス末尾の同一性検証、GitHub APIによるメタデータの真正性確認は現行照合の範囲に含まれない。

### 6.3 レポートのステータス

| Status | 意味 |
|---|---|
| `PASS` | 正常な計画と全実績ログが照合条件を満たす |
| `FAIL` | 正常な計画が存在するが、実績に欠落・重複・不一致・非PASS等がある |
| `INVALID_NEW_ARTIFACT` | 新形式の必要情報が不足・不正・矛盾しており、計画による照合が成立しない |
| `UNVERIFIABLE` | 計画・メタデータ・Batch識別見出しのない旧形式。完全性は未確認 |
| `UNVERIFIABLE_OLD_CLI` | メタデータにより明示的に旧CLIと判定された形式。完全性は未確認 |
| `COUNT_ONLY` | 旧形式について明示的に指定された件数のみを確認した状態 |

`PLAN_READY`はValidator内部の中間状態であり、最終的なレポートステータスではない。

### 6.4 ExpectedScenarioCountの扱い

`AnalyzeScenarioBatch.ps1`および`RunAndAnalyzeScenarioBatch.ps1`の`ExpectedScenarioCount`は省略可能とし、固定の既定件数を持たない。指定可能な範囲は1～Int32.MaxValueである。

- 正常な新形式：Artifactの計画件数が正本であり、引数による上書きは行わない。明示指定された場合も無視した旨をDetailsへ記録する。
- 旧形式（`UNVERIFIABLE`または`UNVERIFIABLE_OLD_CLI`）：明示指定時だけ`COUNT_ONLY`とし、発見したScenarioログファイル数との比較結果を`MATCH`または`MISMATCH`で示す。
- `INVALID_NEW_ARTIFACT`：引数が指定されていても旧形式へフォールバックしない。

`COUNT_ONLY / MATCH`は件数の一致を示すだけであり、Scenarioの一意性、各結果のPASS、完全性を保証しない。複数Runに対する明示指定は同じ件数を旧形式の各Runへ適用する。

## 7. 分析結果の出力と読み方

### 7.1 Runごとの照合結果

`PerformanceReport.md`の`Scenario plan reconciliation`にRun単位の結果を出力し、必要に応じて`Run <Run ID> reconciliation details`に具体的な異常内容や補足を記載する。

| 列 | 意味 |
|---|---|
| Run ID / Checkout commit / Attempt | 分析対象Runとメタデータに記録された実行情報 |
| Status | 6.3の照合ステータス |
| Expected | 計画件数、または旧形式で明示された期待件数 |
| Logs | 発見したScenarioログファイル総数（ファイル名不正のものも含む） |
| Matched PASS | 計画内の相対パスについて、ログが1件でSequence・PASS・構造条件を満たす件数 |
| Missing | 対応する相対パスのログがない計画要素数 |
| Duplicates | 同じ計画内相対パスに対する余分なログ数（該当ログ数－1） |
| Unexpected | 計画外の有効な相対パスを持つログ数 |
| Sequence mismatch | 計画内相対パスに対してSequenceが一致しないログ数 |
| Non-PASS | Scenario終端結果がPASS以外と判定されたログ数 |
| Other structural issues | ファイル名・ログ・Artifactの構造異常として集計されたIssue数 |
| Count check | 旧形式の明示件数確認時の`MATCH` / `MISMATCH`。それ以外は`N/A` |

照合できない項目は`N/A`とする。各異常件数は排他的ではないため、単純に加算して失敗したScenario件数を求めない。例えば同じ相対パスのログが1件あってもSequenceが不正なら`Missing`ではなく正常照合の対象外となる。

### 7.2 既存分析との関係

`Scenario results`は従来のScenario結果・GuiWindow・Performanceセッションの集計を示す。`Validation`は既存の性能・ログ構造検証に計画照合の`FAIL`、`INVALID_NEW_ARTIFACT`、件数確認の`MISMATCH`を加味した結果である。

- `Validation: PASS`のみでは、旧形式の計画完全性を証明できない。
- 計画照合が`PASS`でも、性能ログの欠落等によって`Validation`が`FAIL`となる場合がある。
- GuiWindow数とPerformanceセッション数は必ずしも一致しない。
- ログのダウンロード失敗や展開ディレクトリ欠落、Performanceログの複数検出等は分析スクリプトの実行エラーとなる。取得済みArtifact内のScenarioログ0件やPerformanceログ欠落は、照合・構造検証の結果をレポートに残す対象である。
- 計画照合や構造検証の異常はレポート・警告に出力する。これだけを理由に分析スクリプトを非0終了させるQuality Gateにはなっていない。
- `FileDialogWaiter.WaitForFileDialog`のTimingログにおいて、
  `Result=FAIL`、`Attempts=0`、`Route=None`、
  `NativeCandidateAttempts=0`となる場合がある。
  この場合は探索が開始されていないため、対応するNativeOwnerおよび
  InspectCandidateの詳細ログが存在しないこと自体を構造異常として
  扱わない。その他のログ構造検証は従来どおり行う。

CSVの既存列構成を維持し、計画照合の詳細はMarkdownに出力する。代表的なCSVは`ScenarioResults.csv`、`ScenarioCommandDetails.csv`、`ScenarioCommandSummary.csv`、`ScenarioCommandByScenario.csv`、`GuiWindows.csv`、`SessionMapping.csv`、`PerformanceSummary.csv`、`RunnerPerformanceComparison.csv`等である。

`ScenarioCommandParser.ps1`はログのコマンド文字列をDSLのコマンド句単位で分類する。C#の`ScenarioCommandType`と`ScenarioParser`の判定条件を基準に対応させ、旧表記の互換性も考慮する。未知のコマンドは`UNKNOWN`とし、コマンドの実行結果とは区別する。`CommandType`は性能分析CSVと診断分析入力の`type`へ引き継がれる。引数値の違い（例：`SEL SET EFFECT MODE 2`と`SEL SET EFFECT MODE 6`）は同じコマンド種別として集計される。

出力ディレクトリに`ScenarioBatchAnalysis_yyyyMMdd_HHmmss.zip`を作成する。ZIPには`PerformanceReport.md`と指定された分析CSVを格納し、生ログ・Plan/Metadataを含む元Artifactや以前のZIPは格納しない。同名ZIPが存在する場合は上書きしない。

## 8. 運用手順

### 8.1 Workflowの実行と分析

リポジトリルートからの実行例（Windows PowerShell）。GitHub CLIの認証、対象コミットのリモートへの反映が必要である。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass `
    -File .\Script\RunAndAnalyzeScenarioBatch.ps1 -RunCount 1
```

`RunScenarioBatch.ps1`はローカルHEADを対象refとして、masterのReroll Workflowを`selection_mode=Fastest`、`enable_live_stream=false`で起動する。新規実行時には`Script/Result/RunIds.txt`を更新し、取得できたRun IDを記録する。

`RunAndAnalyzeScenarioBatch.ps1`はRunの完了を待ち、失敗Runが含まれていても分析を試みる。分析が終了した後、WorkflowのconclusionがsuccessでないRunがあればエラーを報告する。分析レポートの照合StatusとWorkflowのconclusionは別の判定である。

| パラメーター | 既定値 | 意味 |
|---|---|---|
| `RunCount` | 5 | Workflowの起動回数（1～20） |
| `PollIntervalSeconds` | 30 | 完了確認の間隔（5～300秒） |
| `TimeoutMinutes` | 20 | 完了待機の上限（1～1440分） |
| `ExpectedScenarioCount` | なし | 旧形式用の任意件数。明示指定時だけ分析へ渡す |

`RunCount`はWorkflowの起動回数であり、計画内のScenario数ではない。

### 8.2 既存Runの再分析

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass `
    -File .\Script\AnalyzeScenarioBatch.ps1 `
    -RunIdFile .\Script\Result\RunIds.txt `
    -OutputDirectory .\Script\Result\Analysis
```

`RunIdFile`にはRun IDを1行ずつ記載する。分析対象は有効な数値形式の固有Run IDである。ログArtifactを`OutputDirectory/Artifacts/<Run ID>/`へダウンロードして展開する。通常の再分析時は同Run IDの既存展開ディレクトリを削除して再取得するため、保管用の元Artifactとは分けて扱う。

既に展開されたArtifactを利用する場合は`-SkipDownload`を指定する。必要なログ・メタデータ・計画は上記のRun別ディレクトリに置く。Runner性能情報も取得済みのものがある場合に利用される。新形式のRunは通常`ExpectedScenarioCount`を指定せずに分析する。

## 9. 検証と保守

### 9.1 検証記録（2026-12-06）

| 対象 | 結果 |
|---|---|
| [Run 47607369879](https://github.com/Staraptor0398/ShikigamiStatusCalculator/actions/runs/47607369879)（Reroll、checkout `6a22ec8`） | Workflow成功、Scenario 60/60 PASS、Sequence 1～60 |
| 同Runの実Artifact分析 | 計画照合PASS、期待・ログ・正常照合各60、各異常件数0、既存Validation PASS |
| 分類修正後の同Run再分析 | 974コマンド全PASS、UNKNOWN 0、現行53種の分類を確認 |
| Analysisの回帰テスト | Windows PowerShell 5.1.19041.6456およびPowerShell 7.7.0で全6スクリプト各165件PASS（開発時の実行報告） |

件数は上記の実行時点の実測値であり、今後の実行計画やテスト数の固定条件ではない。新旧Artifactの混在、明示件数の伝搬、異常な計画・ログについてはローカルFixtureによる回帰テストで確認した。通常版Workflowの修正後の再実行、実環境での旧CLIを指定したWorkflow実行、`RunAndAnalyzeScenarioBatch.ps1`の実Workflow起動から分析までの一貫した再検証は今回省略した。

#### FFmpeg取得方式の検証

| 対象 | 結果 |
|---|---|
| Gyan FFmpeg 9.1 Essentials | 必要な入力デバイス、エンコーダー、フィルター、Muxer、RTMPSプロトコルの収録を確認 |
| ローカル録画 | MP4単独出力、teeによるMP4・FLV同時出力、標準入力へのq送信による正常終了、動画のデコードに成功 |
| 取得方式比較 | 7z全展開、7z部分展開、ZIP部分展開で得られたffmpeg.exeのSHA256が一致 |
| ローカルインストール | 7z部分展開方式による取得・検証・配置に成功。全体16,647.61ms |
| TestInstallFFmpeg.ps1 | Windows PowerShell 5.1.19041.6456およびPowerShell 7.7.0で各12件PASS |
| [Run 47620171632](https://github.com/Staraptor0398/ShikigamiStatusCalculator/actions/runs/47620171632/job/145989242595) | RerollのCandidate 2でインストール成功、Scenario 60/60 PASS、974コマンドPASS、録画・診断分析Artifactの生成成功 |

上記Runでのインストール処理時間：

| 処理 | 時間（ms） |
|---|---:|
| FFmpegDownload | 787.43 |
| FFmpegArchiveVerification | 54.96 |
| FFmpegExtraction | 1,125.25 |
| FFmpegExecutableVerification | 777.64 |
| FFmpegPlacement | 3.45 |
| FFmpegInstall | 2,785.70 |

計測値は各実行時の観測結果であり、Runner環境やネットワーク条件が異なる場合の性能を保証するものではない。

通常Batch、単一Scenario、過去コミット指定時の新インストーラーによる実Workflow検証、実際のYouTubeライブ配信、配信先障害時の録画継続、動画の目視確認および旧方式との同条件での性能比較は未実施である。

#### CLI検証専用モードの検証

確認基準コミット：`b69ffebe8200bdf094d13c19a1d0d7ce7b36e4f3`

| 対象 | 結果 |
|---|---|
| ScenarioFileFinderの回帰テスト | 追加6件PASS |
| CLI検証専用モードの回帰テスト | 追加14件PASS |
| ScenarioRunnerTest全体 | 161/161 PASS、実行時間26.6335秒 |
| 既存Scenarioの一括静的検証 | Total 60、Validated 60、Passed 60、Failed 0 |
| 一括静的検証の処理時間 | 1.60秒 |
| 一括静的検証の終了コード | 0 |

ScenarioRunnerTestでは引数解析、再帰列挙、検証エラー報告、
終了コード、出力形式、検証失敗後の継続処理、
既存実行成果物の保護および能力照会との互換性を確認した。

検証専用モードはGui.exeが存在しない隔離環境でも
利用可能であることをCLIプロセステストで確認した。

既存Scenarioの一括静的検証は、
Debug / x64でビルドしたScenarioRunnerCliを使用して
リポジトリルートから実施した。

上記は静的検証および回帰テストの結果であり、
Gui.exeを使用するE2E試験の再実行結果ではない。

検証件数および処理時間は今回の実測値であり、
今後の固定条件または性能保証ではない。

### 9.2 保守時の確認事項

- 計画スキーマや能力照会を変更する際はCLI、両Workflow、Validator、テストの契約を合わせて確認する。
- ログ見出しや終端結果の変更時は`ScenarioLogger`と分析側の解析規則・回帰テストを照合する。
- DSLコマンドを追加・変更する際はC#側の実行処理だけでなく、`ScenarioCommandParser.ps1`と全enum対応テスト、診断分析への影響も確認する。
- PowerShellの互換性・検証方法は`coding-conventions`および`build-and-test` Skillを参照する。実行計画件数や成功テスト件数を固定値として規約化しない。
- FFmpegを更新する場合は、取得URL、バージョン、アーカイブサイズ、アーカイブと実行ファイルのSHA256を確認する。既存の録画・配信処理が必要とする機能との互換性も確認する。
- InstallFFmpeg.ps1の変更時はTestInstallFFmpeg.ps1による正常系・異常系の回帰検証を行う。
- Workflow側の補助ツールと試験対象ソースコードの取得元を混同しない。Rerollの選定条件、バックグラウンド実行、完了待機を維持する。
- CLIの検証専用モードとGUI版のScenario読み込み処理では、共通のScenarioLoaderおよびScenarioCompilerによる検証規則を維持する。
- Scenarioファイルの列挙規則を変更する場合は、Batch実行とディレクトリ検証の対象および順序が一致することを確認する。
- 検証専用モードの変更時は、Gui.exeのパス解決・起動、実行ログ生成、Batch実行計画生成等の副作用が発生しないことを確認する。
- CLIのオプションを変更する場合は、既存の実行モード、終了コードおよび能力照会との互換性を確認する。

## 10. 関連実装・資料

- `ScenarioRunnerCli/CommandLineOptions.cs`、`Program.cs`、`ScenarioBatchRunner.cs`、`ScenarioBatchPlan.cs`、`ScenarioBatchPlanWriter.cs`、`ScenarioCliRunner.cs`
- `ScenarioRunner.Engine/Log/ScenarioLogger.cs`、`LogFileWriter.cs`
- `.github/workflows/scenario-runner-batch.yml`、`scenario-runner-batch-reroll.yml`
- `Script/AnalyzeScenarioBatch.ps1`、`RunScenarioBatch.ps1`、`RunAndAnalyzeScenarioBatch.ps1`
- `Script/Analysis/ScenarioBatchValidator.ps1`、`ScenarioCommandParser.ps1`
- `ScenarioRunnerTest/TestCase/ScenarioRunnerCli/`、`Script/Analysis/TestScenarioBatchValidator.ps1`、`TestScenarioCommandParser.ps1`
- [Scenario Format](ScenarioFormat.md)
- [Scenario Runner Performance Optimization](../Optimization/PerformanceOptimization.md)
- [DiagnosticLogAnalyzer](../../DiagnosticLogAnalyzer/Specification/DiagnosticLogAnalyzer.md)
- `.github/skills/scenario-runner-domain/SKILL.md`、`coding-conventions/SKILL.md`、`build-and-test/SKILL.md`
- `Script/Recording/InstallFFmpeg.ps1`、`TestInstallFFmpeg.ps1`
- `.github/workflows/scenario-runner.yml`
- [Gyan FFmpeg Builds](https://www.gyan.dev/ffmpeg/builds/)
