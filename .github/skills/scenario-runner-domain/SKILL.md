---
name: scenario-runner-domain
description: ShikigamiStatusCalculatorのScenarioRunnerに関するドメイン知識、Scenario形式、アーキテクチャ、UI自動化の設計上の制約および関連資料の参照方法を提供する。Scenarioコマンド追加、Operator・Waiterの実装、E2E試験作成、実行処理の調査、性能改善時に使用する。
---

# ScenarioRunnerのドメイン知識と開発指針

## 目的

ScenarioRunner固有の設計思想、Scenario形式、
実行処理およびUI自動化の責務を把握する。

新規コマンドの追加、既存コマンドの変更、
E2E試験の作成、UI自動化処理の改善を、
既存の設計と整合する形で実施する。

本SkillはScenario形式の仕様書や現行実装を
置き換えるものではない。

## ScenarioRunnerの概要

ScenarioRunnerは、ShikigamiAppのGui.exeを操作し、
Scenarioファイルに記載された試験手順に従って
E2E試験を実行するためのアプリケーションである。

ScenarioRunnerのGUI版とCLI版は、
共通のScenarioRunner.Engineを利用する。

主な構成は以下のとおり。

| プロジェクト | 主な責務 |
|---|---|
| ScenarioRunner | GUI版の実行インターフェース |
| ScenarioRunnerCli | CLI版の実行・検証インターフェース |
| ScenarioRunner.Engine | Scenario解析、実行、UI自動化 |
| ScenarioRunnerTest | Scenario解析、検証などのテスト |

E2E試験用のScenarioファイルは `Scenario/` に配置される。

## Scenarioファイルの設計思想

Scenarioファイルは、単なるUI自動操作スクリプトではなく、
人間がそのまま試験仕様書として読めることを重視する。

拡張子は `.scenario` とする。

例：

    # 基本計算試験
    START
    OPEN GUI
    SEL SHIKIGAMI "願紡縁結神"
    CALC
    CHECK CALC
    CLOSE GUI
    END

Scenarioの具体的な構文、コマンド、引数、制約は
以下の仕様書を参照する。

`Document/ScenarioRunner/Specification/ScenarioFormat.md`

### 基本構造

- 1つのScenarioファイルには1つの試験を記述する。
- STARTとENDは試験自体の開始と終了を表す。
- STARTとENDはGui.exeの起動と終了を意味しない。
- コメントと空行を利用して試験の意図を明確にする。
- 実行コマンドは原則として1行に記述する。
- コマンド名と引数は既存仕様に従う。

### 実装詳細の隠蔽

Scenarioファイルには以下のような
UI自動化上の実装詳細を持ち込まない。

- AutomationId
- FlaUIの型やAPI
- Win32 API
- UIコントロールの内部構造
- 操作対象の画面座標
- ComboBoxの内部Item index
- キー入力などの具体的な操作手段

Scenarioでは何を操作するか、何を確認するかを指定する。

対象のUIをどのように探索し、操作するかは
ScenarioRunner側の責務とする。

例えば、式神を選択するコマンドでは式神名を指定し、
ComboBoxのAutomationIdやItem indexは指定しない。

新規コマンドを設計する場合も、
UIコントロールの種類ではなく試験上の意味を優先する。

### 操作と確認

UIを操作するコマンドと、
期待する状態を確認するコマンドは区別する。

ただし、操作を成立させるために必要な待機や
操作自体の成功確認まで排除するものではない。

操作コマンドの完了条件と、
独立した確認コマンドの検証対象を明確にする。

### Version

Scenario形式のVersionと、
各コマンドの世代を示すVersion表記は区別する。

仕様書の改訂に伴って、既存コマンドのVersion表記を
機械的に変更しない。

既存Scenarioとの互換性、追加するコマンドの位置付け、
実装対象一覧との整合性を確認する。

## アーキテクチャ

主な処理の流れは以下のとおり。

    ScenarioRunner / ScenarioRunnerCli
      |
    ScenarioFormat
      |
    Execution
      |
    Automation

Scenarioの解析、実行、UI自動化は
それぞれ異なる責務を持つ。

### ScenarioFormat

配置先：

`ScenarioRunner.Engine/ScenarioFormat/`

主な責務は以下のとおり。

- Scenarioファイルの解析
- コマンド種別の識別
- 引数の解析
- Scenario構造の検証
- コマンドや引数の妥当性検証
- 行番号を含むエラー情報の管理

主な調査対象は以下のとおり。

- Scenario
- ScenarioStep
- ScenarioCommandType
- ScenarioParser
- ScenarioValidator
- ScenarioLoader
- ScenarioCompiler

構文解析処理からGui.exeの直接操作を行わない。

Scenarioの構文としての妥当性と、
実行時のUI状態に依存する妥当性を区別する。

### CLI検証専用モード

ScenarioRunnerCliはScenario実行に加えて、
Scenarioを実行せずに構文チェックを行う機能を提供する。

- `--validate`：単一Scenarioファイルの検証
- `--validate-directory`：ディレクトリ配下のScenarioの一括検証

主な調査対象は以下のとおり。

- `ScenarioRunnerCli/CommandLineOptions.cs`
- `ScenarioRunnerCli/Program.cs`
- `ScenarioRunnerCli/ScenarioValidationRunner.cs`
- `ScenarioRunnerCli/ScenarioFileFinder.cs`

GUI版のScenario読み込み、CLI版の実行前検証、
CLI検証専用モードでは共通のScenarioLoader、
ScenarioCompiler、ScenarioParser、ScenarioValidatorを利用する。

検証専用モード独自の構文解析規則を実装しない。

ScenarioFileFinderはBatch実行とディレクトリ検証で共用し、
対象ファイルの列挙規則および順序を一致させる。

検証専用モードからGui.exeのパス解決・起動、
ScenarioExecutorによる実行、ScenarioLoggerによるログ生成、
Batch実行計画の生成・更新・削除、
式神データ復旧等の処理を行わない。

CLIを変更する場合は、既存実行モード、終了コード、
標準出力・標準エラー出力および能力照会との互換性を維持する。

CLIの正式な仕様は以下を参照する。

`Document/ScenarioRunner/Specification/ScenarioBatchExecution.md`

### Execution

配置先：

`ScenarioRunner.Engine/Execution/`

主な責務は以下のとおり。

- Scenarioの実行制御
- コマンドの振り分け
- Scenario実行中の状態管理
- 実行結果の管理
- 失敗、キャンセル、終了処理
- ログおよび失敗時の証跡との連携

主な調査対象は以下のとおり。

- ScenarioExecutor
- ScenarioCommandExecutor
- ScenarioExecutionContext
- ScenarioExecutionResult
- ScenarioExecutionOptions

ScenarioExecutorはScenario全体の実行を制御する。

ScenarioCommandExecutorは個別コマンドを
適切な処理へ振り分ける。

コマンドの具体的なUI探索・操作処理を
Executorに集中させない。

Scenario間で実行状態が不用意に共有されないようにする。

正常終了、実行失敗、キャンセルを区別する。

### Automation

配置先：

`ScenarioRunner.Engine/Automation/`

UI自動化に必要な実装詳細を扱う。

主な配置と責務は以下のとおり。

| ディレクトリ | 主な責務 |
|---|---|
| Operator/ | UI操作、機能単位の操作 |
| Waiter/ | 操作可能状態や完了条件の待機 |
| Definition/ | UI自動化に関する定義 |
| Model/ | UI自動化に関する状態やモデル |
| Interop/ | Win32 APIなどとの連携 |
| Layout/ | ウィンドウ配置など |
| Capture/ | スクリーンショットなどの取得 |
| Watcher/ | ファイル生成などの監視 |

具体的な責務や配置は現行実装を確認する。

### Operator

Operatorでは、汎用的なUI操作と
ShikigamiApp固有の機能操作を区別する。

汎用的なOperatorは、Button、ComboBox、TextBoxなどの
操作手段を提供する。

機能単位のOperatorは、式神選択、御魂入力、
SaveData操作、計算などの試験上の操作を提供する。

機能単位のOperatorは、必要に応じて
既存の汎用Operatorや関連Operatorを利用する。

新しいUIコントロールを操作する場合は、
既存の汎用Operatorで対応可能か確認する。

汎用OperatorにShikigamiApp固有のコマンド仕様を
不用意に持ち込まない。

逆に、機能単位のOperatorから直接FlaUIやWin32 APIを
使用する前に、既存の抽象化を利用できるか確認する。

### Waiter

待機処理は原則として、対象の操作可能状態や
処理の完了条件を確認する方式とする。

固定時間の待機を追加する前に、
実際に待つべき条件を特定する。

待機条件、タイムアウト、キャンセル、
対象の消失や再生成を考慮する。

操作が発行されたことと、
その操作の結果としてUIが利用可能になったことを区別する。

### Waiting

配置先：

`ScenarioRunner.Engine/Waiting/`

共通待機基盤では、単調増加する時刻に基づく
待機期限の管理と再試行間隔の制御を行う。

主な型と責務は以下のとおり。

| 型 | 主な責務 |
|---|---|
| TimeBudget | 待機期限および残り時間の管理 |
| PollingWaiter | 試行、成立条件の評価、再試行間隔の制御 |
| `WaitResult<T>` | 待機結果の保持 |
| ITimeSource | 時刻取得処理の抽象化 |
| StopwatchTimeSource | Stopwatchによる時刻取得 |
| IWaitScheduler | SleepおよびYieldの抽象化 |
| ThreadWaitScheduler | Threadによる待機処理 |

WaitingからAutomation、Executionおよび
ログ出力処理へ依存させない。

待機処理の追加・変更時は、以下の設計原則を維持する。

- Sleepの要求時間の累積ではなく、実経過時間に基づいて期限を管理する。
- 探索および成立条件の評価に要する時間も期限管理に含める。
- 待機期限に達した後は、新たな試行を開始しない。
- 開始済みの同期処理を強制終了しない。
- 開始済みの試行で成立条件が確認された場合は、期限超過後であっても成功として扱う。
- 独立した待機処理は、それぞれ独立した待機期限を持つ。
- 子TimeBudgetの期限は親の期限を超えない。
- Sleepから復帰した後は実時刻を再確認する。

待機期限を同期UI Automation呼び出しの
強制終了を保証するハードタイムアウトとして扱わない。

既存の探索順序、成立条件、フォールバック、
キャッシュ管理およびエラー通知の契約を維持する。

すべての待機処理を機械的に同一の試行ループへ
統合することを目的としない。

固有の試行ループが必要な場合は、
TimeBudgetおよび共通の再試行間隔制御を利用する。

詳細な期限管理、適用範囲および探索制御は、
以下の正式設計資料を参照する。

`Document/ScenarioRunner/Optimization/PerformanceOptimization.md`

### UI要素の探索とキャッシュ

UI要素を探索する場合は、既存の探索処理、
セッション管理、キャッシュを確認する。

特に以下の現行実装を必要に応じて参照する。

- `ScenarioRunner.Engine/Automation/AutomationElementMap.cs`

キャッシュを追加・変更する場合は、
取得コストだけでなく有効期間と無効化条件を考慮する。

Gui.exeの終了・再起動、ウィンドウの再生成、
モーダルダイアログの表示・終了などによって、
取得済みの要素が無効になる可能性を考慮する。

不要な再探索を削減することと、
無効になった要素を再利用しないことを両立させる。

### ウィンドウと座標

ウィンドウの位置、サイズ、フレーム、
クライアント領域、画面座標を混同しない。

必要に応じて以下の実装を参照する。

- `ScenarioRunner.Engine/Automation/Interop/WindowFrameHelper.cs`

UI要素を識別して操作できる場合は、
画面上の固定座標に依存する操作を不用意に導入しない。

スクリーンショット取得やウィンドウ配置など、
座標が必要な処理では座標系と変換条件を明確にする。

## 新規コマンド追加時の確認事項

新しいScenarioコマンドを追加する場合は、
必要に応じて以下を確認する。

1. コマンドの目的と試験上の意味
2. 既存コマンドとの責務重複
3. キーワード、引数、記述形式
4. 構文解析と入力検証
5. ScenarioCommandTypeへの追加
6. ScenarioCommandExecutorでの振り分け
7. 機能単位のOperator
8. 必要な汎用OperatorやWaiter
9. 実行時の完了条件と異常系
10. ScenarioExecutionContextへの影響
11. ScenarioRunnerTestへのテスト追加
12. 実際のE2E Scenarioの追加
13. ScenarioFormat.mdの更新
14. 関連するコマンド連携図の追加・更新
15. Scenarioログ分析およびDiagnosticLogAnalyzerへの影響

すべての項目に対して新規クラスや変更を
必要とするわけではない。

既存の実装を再利用できる場合は再利用する。

変更するファイルと責務の所在を、
実装前に明確にする。

### ログ分析への影響と分類の整合性

Scenarioコマンドを追加・変更・削除するときは、
C#側の実行処理だけでなく、ログ分類と分析入力への影響も確認する。
必要な範囲で以下を照合する。

- `ScenarioRunner.Engine/ScenarioFormat/ScenarioCommandType.cs`
- `ScenarioRunner.Engine/ScenarioFormat/ScenarioParser.cs`
- `Document/ScenarioRunner/Specification/ScenarioFormat.md`
- `Script/Analysis/ScenarioCommandParser.ps1`
- `Script/Analysis/TestScenarioCommandParser.ps1`
- `Script/AnalyzeScenarioBatch.ps1`
- `Script/PrepareDiagnosticAnalysis.ps1`
- `DiagnosticLogAnalyzer`の入力Reader、モデル、コマンド相関処理など関連箇所

分類と互換性を確認するときは、次の点を守る。

- コマンド種別の正本は`ScenarioCommandType.cs`とする。DSL表記、引用符、コマンド判定条件は`ScenarioParser.cs`および`ScenarioFormat.md`で確認する。
- enum名をアンダースコアで分割してDSL表記へ機械的に変換しない。省略形や別名を含む実際のコマンド表記を確認する。
- コマンド名の判定順序と引数との境界を確認し、短いコマンドが長いコマンドの接頭辞として先に一致しないようにする。
- 引数の引用符など特殊な条件によってコマンド種別が変わる場合は、C#側の分類条件とログ分析側の条件を照合する。
- 既存ログに残る過去のコマンド表記との互換性を考慮する。未認識のコマンドを別の既知種別に誤分類せず、`UNKNOWN`として識別する。

## E2E試験の作成

試験設計、Scenarioファイルの作成・レビュー、TestDataの選定は
`.github/skills/scenario-authoring/SKILL.md`を参照する。

新しいScenarioを作成する場合は、
既存Scenarioの配置、命名規則、試験粒度を確認する。

試験の目的、事前条件、操作、期待結果を明確にする。

本番機能を検証する試験では、
可能な限りGui.exeの通常の操作経路を利用する。

試験対象の本番処理を迂回して結果を生成することを、
その本番処理の成功検証として扱わない。

異常状態の作成を目的とする場合は、
既存の異常系コマンドやテストデータ操作の方針を確認する。

障害注入や内部状態の詳細な検証については、
GuiTestなどの単体テストで扱う方が適切な場合もある。

単体テストとE2E試験の責務を混同しない。

## 性能改善

性能改善は既存動作と試験の信頼性を維持した上で行う。

主な調査対象は以下のとおり。

- UI Automationによる要素探索
- 同一要素や値の不要な再取得
- ウィンドウ探索
- Waiterによる待機
- ダイアログ探索
- Gui側のイベント処理や初期化
- GitHub Actions Runnerの実行環境

性能改善前にボトルネックを計測し、
変更後は同等の条件で再計測する。

Scenarioの成功件数、試験内容、計測条件を確認せずに
実行時間だけを比較しない。

GitHub Actions RunnerにはCPUなどの個体差があるため、
単発の測定値だけで性能改善効果を断定しない。

必要に応じて既存の計測・解析スクリプトを利用する。

Gui内部の処理がボトルネックである場合は、
ScenarioRunnerだけで解決しようとせず、
ShikigamiApp側の計測結果も確認する。

性能改善のために必要な検証や待機条件を削除しない。

待機処理の性能を評価する場合は、以下の点も考慮する。

- Timeoutの設定値を処理全体の厳密な最大実行時間として扱わない。
- Sleepの要求時間と実経過時間を区別する。
- 既存のTimingログの項目および計測区間の責務を維持する。
- Attempts=0を有効な待機失敗結果として扱う。
- 実行環境、対象コミット、Scenarioおよび対照群の条件を確認する。
- 未観測の条件を成功または失敗と断定しない。

実行環境の異なる測定結果から、
変更による性能改善または性能劣化の因果関係を
直接断定しない。

## Documentの構成と参照方法

ScenarioRunnerの設計資料は
`Document/ScenarioRunner/` に配置される。

    Document/ScenarioRunner/
    ├── Specification/
    │   ├── ScenarioFormat.md
    │   └── ScenarioBatchExecution.md
    ├── Diagram/
    │   ├── class_diagram.wsd
    │   ├── automation_class_diagram.wsd
    │   ├── scenario_execution_flow.wsd
    │   └── CommandInteraction/
    └── Optimization/
        ├── PerformanceOptimization.md
        └── Diagram/

以下は `Document/ScenarioRunner/` を基準とした
相対パスである。

| 調査対象 | 参照先 |
|---|---|
| Scenario構文、コマンド仕様 | `Specification/ScenarioFormat.md` |
| 全体のクラス構成 | `Diagram/class_diagram.wsd` |
| UI自動化のクラス構成 | `Diagram/automation_class_diagram.wsd` |
| Scenario実行フロー | `Diagram/scenario_execution_flow.wsd` |
| 個別コマンドの処理連携 | `Diagram/CommandInteraction/` |
| 性能改善の経緯と設計 | `Optimization/PerformanceOptimization.md` |
| UI要素のキャッシュ | `Optimization/Diagram/AutomationCacheLifecycle.wsd` |
| UI AutomationとWin32の連携 | `Optimization/Diagram/UiAutomationAndWin32.wsd` |
| ウィンドウ探索 | `Optimization/Diagram/WindowSearchStrategy.wsd` |

### コマンド連携図

`Diagram/CommandInteraction/` 配下には、
機能単位でコマンド連携図が分類されている。

- Calculation/
- Dialog/
- Gui/
- Input/
- Mitama/
- SaveData/
- Shikigami/
- ShikigamiData/
- Snapshot/

コマンド連携図を追加する場合は、
対象の機能と既存の分類を確認する。

単に操作するコントロールの種類によって
図の配置を決定しない。

すべての図を参照する必要はない。
対象コマンドと直接関係する図から調査する。

資料が移動、追加、更新されている場合は
現行のワークスペースを優先する。

## テスト

`ScenarioRunnerTest/` では主にScenario解析、
構文検証などの処理を検証する。

コマンド追加時には必要に応じて以下を確認する。

- 正常なコマンドの解析
- 引数不足
- 不正な引数
- 未対応のコマンド
- Scenario構造との整合性
- エラー情報と行番号
- 既存コマンドとの互換性

実際のGui.exeに対する操作の成立や
アプリケーションの状態変化は、
対応するE2E Scenarioによって検証する。

既存ScenarioがPASSすることと、
新規機能の必要な条件が網羅されていることを区別する。

コマンド追加・変更時は、必要に応じて以下も確認する。

- 全`ScenarioCommandType`種別のログ分類テストと、enum追加時にテスト漏れを検出する網羅性検証を維持する。種別数を固定値で規定しない。
- PowerShell分類テストにC#ソースの実行時依存を追加しない。
- 新しいコマンドの`START` / `PASS`ログから期待する`CommandDetails`が生成されることを確認する。
- 性能分析のCSV集計（例：`ScenarioCommandDetails.csv`）、`DiagnosticAnalysisInput.json`のコマンド情報、および`DiagnosticLogAnalyzer`の相関処理への影響を確認する。
- 必要に応じて実Artifactの分析結果を確認し、実行されたコマンドが`UNKNOWN`に分類されていないことを調べる。

CLI検証専用モードの変更時は、以下を確認する。

- CommandLineOptionsによる引数解析および排他条件。
- ScenarioFileFinderによる再帰列挙、ソートおよびパス解決。
- 構文エラー、妥当性エラー、読み込みエラーの報告。
- 個別Scenarioの検証失敗後も後続Scenarioを検証すること。
- CLIプロセスの終了コード、標準出力および標準エラー出力。
- Gui.exeが存在しない環境でも検証可能であること。
- 既存ログ、Batch実行計画、Metadata、ScenarioおよびTestDataを変更しないこと。
- 既存の能力照会および実行モードとの互換性。

CLIプロセステストでは、テスト専用ディレクトリに
実行ファイルと必要な依存ファイルを配置し、
実際のリポジトリや既存の実行成果物に影響を与えないようにする。

PowerShellテストの実行方法と結果報告は、
build-and-test Skillを参照する。

### 待機処理の検証

共通待機基盤および関連する待機処理を変更する場合は、
必要に応じて以下を検証する。

- 待機期限前の成立。
- 待機期限到達後の新規試行の抑止。
- 開始済み試行の遅延成功。
- 成立条件を満たさない場合の待機失敗。
- 親子の待機期限および独立した待機期限。
- Sleepの実経過時間および期限直前の待機制御。
- 既存の探索順序とフォールバック。
- キャッシュの更新および無効化条件。
- 既存の例外通知と例外伝播。

期限境界の単体テストでは、ITimeSourceおよび
IWaitSchedulerの抽象化を利用し、
実時間やOSのスケジューリングに依存しない検証を行う。

単体テストによる期限管理の検証と、
実際のGui.exeを使用するE2E試験を区別する。

実行されたScenarioがPASSしたことだけを根拠として、
観測されていない探索経路や成立条件まで
検証済みとして扱わない。

## 関連Skill

必要に応じて以下のSkillを参照する。

- `.github/skills/scenario-authoring/SKILL.md`
  - ScenarioRunnerを利用したE2E試験の設計、Scenario作成・レビュー
- `.github/skills/shikigami-app-domain/SKILL.md`
  - 試験対象であるShikigamiAppのドメイン知識と設計
- `.github/skills/document-maintenance/SKILL.md`
  - Scenario形式などのMarkdown仕様書の保守
- `.github/skills/plantuml-maintenance/SKILL.md`
  - コマンド連携図などのPlantUML図とPDFの保守
- `.github/skills/test-coverage-audit/SKILL.md`
  - テストカバレッジの調査

共通の作業規則、変更範囲、禁止事項については
`.github/copilot-instructions.md` に従う。
