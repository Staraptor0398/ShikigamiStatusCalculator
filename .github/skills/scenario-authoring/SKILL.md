---
name: scenario-authoring
description: ShikigamiStatusCalculatorのScenarioRunnerを利用したE2E試験の設計、Scenarioファイルの作成・レビュー、Scenario用TestDataの選定に関する指針を提供する。
---

# ScenarioによるE2E試験設計・作成

## 目的と責務

Scenarioファイルを、ShikigamiAppの利用者視点で読める
E2E試験仕様書として設計・作成・レビューする。

本Skillは、試験目的、粒度、コマンドの選択と組み合わせ、
TestData、期待結果の検証方法を扱う。
ScenarioRunnerの実装・アーキテクチャは
`scenario-runner-domain`、試験対象アプリの設計・仕様は
`shikigami-app-domain`を参照する。

コマンドの正式な構文、引数、実行条件、制約は
常に次の仕様書を正とする。

`Document/ScenarioRunner/Specification/ScenarioFormat.md`

仕様書にないコマンドや引数を作らない。
仕様と現行Scenarioまたは実装の食い違いを見つけた場合は、
推測で補わず、確認できた差異を報告する。

## 基本設計

- 1つのScenarioには、1つの明確な試験目的を記述する。
- 試験目的、事前条件、操作、期待結果をコメントと手順から追えるようにする。
- 操作コマンドの完了と、対象機能の期待結果を確認することを区別する。
- 原則としてGui.exeの通常の操作経路で対象機能を実行する。
- Scenario Runner固有の内部状態やUI自動化の実装詳細を、試験対象の動作と混同しない。
- 構文検証、個別クラス、内部状態の詳細な網羅は単体テストの責務とし、E2Eでは利用者に見える一連の動作を確認する。

## 配置・分類・命名

Scenarioはリポジトリルートの`Scenario/`に分類して配置する。
現行構成では、画面初期状態、計算、Validation、SaveData、
Snapshot比較、式神データ、ScenarioRunner動作、入力操作を
機能別ディレクトリに分けている。
新しいScenarioは、最も近い既存の分類を確認して配置する。

- 拡張子は`.scenario`とする。
- 既存分類では、ディレクトリ名とファイル名に番号を付け、
  ファイル名は`PascalCase`で試験対象や結果を表す例が多い。
- 同一機能の異なる経路は、必要に応じてサブディレクトリで分類する。
- ファイル名とScenario先頭コメントは一致させ、操作名だけでなく試験目的が分かる名称にする。
- 新しい大分類や番号は、既存の並びと近接するテスト群を確認してから決める。

配置や番号は既存資産を整理するための慣例であり、
分類名を機械的に増やすこと自体を目的にしない。

## Scenarioの記述

### 構造、コメント、空行

Scenarioは必須の`START`から`END`までを1試験として記述する。
この2つはScenarioの範囲を示し、Gui.exeの起動・終了ではない。
Gui.exeの起動・終了は対応するコマンドで明示する。

- 先頭コメントに試験目的と主な期待結果を記す。
- 必要に応じて事前条件、各操作、確認内容の直前に独立したコメントを置く。
- コメントは`#`で始まる独立行とし、行末コメントにしない。
- 空行は目的や手順のまとまりを分け、仕様書として読みやすくするために使う。
- コマンドは仕様書どおり原則1行に1つ記述する。
- コメントや空行を増やし過ぎず、コマンドを逐語的に言い換えるだけの説明は避ける。

Scenarioの解析ではコメント行・空行も元ファイルの行番号に含まれる。
編集後の失敗箇所をログから特定できるよう、手順の区切りを保つ。

### 試験粒度と分割

1つのScenarioに、試験目的を満たすための前提構築、操作、
結果確認、必要な後始末をまとめる。
同じ入力状態・画面・目的の中で連続して確認する関連条件は、
1つのScenario内で確認してよい。

次の場合は、別Scenarioに分けることを検討する。

- 独立した期待結果や異なる機能経路を検証する。
- 片方の確認が失敗しても、もう一方の結果を独立して得たい。
- 前提データ、異常状態、後始末が大きく異なる。
- 1つのScenarioが多数の目的や無関係な操作を抱えて読みづらくなる。

性能だけを理由に異なる目的を巨大なScenarioへ統合しない。
一方、確認のためだけのGUI再起動、同じ前提操作、既に十分な
同一条件の検証を重ねない。既存の同種Scenarioとの重複は、
操作列ではなく、検証する振る舞いと期待結果を比較して判断する。

### 既存Scenarioとの重複確認

作成前に同じ分類のScenarioと関連するTestDataを確認する。
ファイル名が異なるだけで、同じ前提・操作・確認を実施していないか、
逆に似た手順でも異なる経路や状態保証を確認しているかを見分ける。

例えば、御魂セットとBuildの保存・再読込は操作が似ていても、
保存対象が異なるため別々の目的になり得る。
読み込み失敗の御魂セットとBuildも、異なる妥当性経路を通すなら
単純な重複とは扱わない。
既存のScenarioを統合・削除・変更する必要がある場合は、
依頼範囲と既存の利用関係を確認する。

## TestData

### 配置とパス

Scenario用TestDataは、原則として利用するScenario群の近くに
`TestData/`を置く。複数の分類で共有されるデータは、
既存の共有場所にある再利用可能なデータを優先する。

Scenario内の相対パスは、実行時の作業ディレクトリではなく、
そのScenarioファイルの配置ディレクトリを基準に解決する。
同じ分類内のデータには`TestData/...`、他分類の共有データには
`../.../TestData/...`のように、配置関係が読める相対パスを使う。
絶対パスや個人環境依存のパスは、試験資産に持ち込まない。

現行の共有例には`Scenario/02_Calculation/TestData/Valid.mitama.json`
および`Valid.build.json`がある。新しい正常Fixtureを作る前に、
これらや比較用Snapshot、分類固有のTestDataで目的を満たせるか確認する。

### 再利用と異常データ

- 適切な正常データが既存なら、目的が一致することを確認して再利用する。
- 既存データの内容を別の試験目的に合わせて変更しない。変更が必要なら影響するScenarioを確認する。
- 異常系データは、狙った異常条件だけを持つようにする。他の欠落・不正値が先に検出され、別のエラーを起こさないことを確認する。
- 不正データ名やコメントに意図した不正条件を示し、Scenarioの期待エラーと対応させる。
- 既存SaveDataに旧Versionが含まれる場合、Migrationや後方互換性試験の入力でないか調べる。現行の保存形式と異なるという理由だけで更新しない。
- ScenarioやTestDataは実行間の暗黙の残存ファイルに依存させず、試験に必要な状態をScenario内で準備する。

旧Versionのファイルは有効な試験資産である場合がある。
用途を確かめずに「古い」「不正」と判断しない。

## 操作と期待結果の確認

Scenario Formatのコマンド仕様を確認し、操作系と確認系を
試験目的に応じて組み合わせる。
操作コマンドが正常終了したことだけを、対象機能が正しく動いた
証拠として扱わない。

### 計算結果

- `CALC`は計算操作、`CHECK CALC`は計算が完了し結果が表示されたことの確認に使う。
- `CHECK CALC`だけでは、全ステータスが期待値どおりであることや計算式の正しさまでは保証しない。
- 詳細表示が利用可能かを見る場合は`CHECK CALC DETAIL`、既存の詳細表示が変わっていないことを見る場合は`CAPTURE CALC DETAIL`と`CHECK CALC DETAIL UNCHANGED`を使い分ける。
- 詳細の完全一致は表示保持・再現性の確認であり、計算結果が独立した期待値と正しいことの証明ではない。

### Snapshotによる定量比較

期待する数値を検証する場合は、既知の期待値を持つFixture、
または仕様上根拠のある比較元・比較先を用意し、
`CHECK SNAPSHOT COMPARISON`で必要なステータスと期待差分を確認する。
正差分・負差分・ゼロ差分の向きと意味を明確にする。
検証目的に応じて必要なステータスを漏れなく確認する。

同じ誤った計算結果から比較元・比較先を作り、
差分が0だったことだけで計算の正しさを主張しない。
同一計算結果の差分0は保存・復元後の一致などを確認する根拠であり、
計算の正しさには独立した期待値が必要である。

### Dialogと確定・キャンセル

- 期待するValidationダイアログが表示されたことは`CHECK DIALOG`で確認する。
- 確認コマンドとダイアログを閉じる操作は別である。必要に応じて`CLOSE DIALOG`を続ける。
- 確認ダイアログでは、表示確認の後に意図に合う確定・取消コマンドを使う。
- キャンセルで変更されないことを検証する場合は、操作前に比較基準を取得し、キャンセル後に該当する状態を比較する。
- ダイアログを閉じたことだけを、背後の入力・一覧・計算状態が期待どおりである証拠にしない。

### 入力状態の取得・完全一致

`CAPTURE INPUT`と`CHECK INPUT UNCHANGED`は、
現行仕様ではMainFormの入力71項目を文字列として取得し、
大文字・小文字、空白、全角・半角、数値書式などを正規化せず
完全一致で比較する。取得項目と対象範囲の詳細は必ず
ScenarioFormat.mdで再確認する。仕様変更で対象項目数が変わり得るため、
Skill内の数値をコマンド仕様の代用にしない。

- 比較する全項目が変わらないことを期待する状態の直前に`CAPTURE INPUT`を置く。
- 一部の入力変更が試験の期待結果なら、変更前の全項目基準に対する`CHECK INPUT UNCHANGED`は使わない。操作後の期待状態を基準に取り直すか、目的に合う個別の確認コマンドを選ぶ。
- 基準値は同一Scenario内で直近に正常終了したキャプチャ結果。再キャプチャは全項目を一括更新し、取得失敗時は以前の基準値を保持する。
- 基準値は入力変更、CLEAR、Gui.exe終了・再起動では破棄されず、Scenario終了時に破棄される。別Scenario実行とは共有されない。
- 計算結果表示欄は入力比較の対象ではない。計算結果詳細を確認する場合は、専用の詳細キャプチャ／比較を使う。

完全一致が試験目的に対して強すぎないか、期待する変化を
誤って異常扱いしないかを確認する。

### SaveData、保存レベル、読込失敗

- 既存Fixtureを読み込む試験と、Gui.exeの保存機能で作成したデータを同一Scenario内で再読込する試験を区別する。後者では対応する保存・再読込コマンドを使い、操作成功後に復元状態を確認する。
- 保存・再読込の同等性には、入力比較や独立したSnapshot差分など、目的に見合う確認を選ぶ。Snapshotの一致だけでは、入力項目すべての復元を保証しない。
- `CHECK SAVEDATA LEVEL`は保存可能な状態を確認するもので、SaveDataを実際に保存するコマンドではない。必要に応じて入力、計算、編集後の状態遷移ごとに確認する。
- 読込失敗時の状態保持やロールバックを主張する場合は、読込前の入力、計算結果、保存レベルなど、主張する状態ごとに基準取得・比較を用意する。エラーダイアログが出たことだけから、部分更新がなかったことや全状態が復元されたことを推定しない。
- 御魂セットとBuildなど別形式の失敗経路は、それぞれの意図した異常条件を確認する。

読み込みコマンドごとに、ScenarioFormat.mdで処理完了の待機条件を確認する。
例えば`LOAD BUILD`は読み込み処理完了まで待つと定義されている。
待機の有無にかかわらず、読み込み後の正しさは後続の確認コマンドで検証する。
`TRY LOAD MITAMA`と`TRY LOAD BUILD`は読み込み処理の成功・失敗を
判定せず、完了も待たない。期待するGui.exe側のエラーを確認する
目的と、Scenario Runner自身の操作・確認コマンド失敗を区別する。
後続コマンドとの競合可能性を考慮し、試験の成功を
「TRY LOADが正常終了した」ことだけで判定しない。

Gui.exeのValidationエラーを期待する場合は、現行の操作コマンドで
エラー状態を作り、`CHECK DIALOG`で期待メッセージを確認する。
コマンド解析・UI操作・CHECK自体が失敗した場合とは別の結果である。
現行Scenario Formatで表現できない期待値を検証するために、
未定義コマンドを使わない。確認手段がなければ制約を明記し、
GuiTestなど適切なテストを検討する。

## Gui.exeとScenario実行状態

- `START` / `END`をプロセス起動・終了の代用にしない。
- 通常の操作可能状態まで待つ試験では`OPEN GUI`を使う。起動時にMainForm表示前のダイアログを扱うなど、その違いが試験目的である場合にのみ`LAUNCH GUI`を選ぶ。
- Gui.exeの終了・再起動は、起動、Session破棄・再生成、再起動後の動作自体を検証する場合に限る。
- キャプチャした入力・計算結果詳細などの基準値はScenario実行状態であり、仕様に定める範囲で同一Scenario内のGui.exe再起動をまたいで利用できる。一方、別Scenario実行の基準値や保存パスに依存しない。
- 再起動後の確認では、再起動後のGui.exe上に期待対象を再表示・再生成し、保持した基準値と比較する。古いUI要素や画面の生存を前提にしない。
- 同一Scenario内で状態を保持する目的と、独立して起動できる複数Scenarioの目的を混同しない。

## 正常系・異常系・境界値

- 正常系では、前提状態を明示し、代表的な利用経路を最後まで確認する。
- 異常系では、意図する1つの異常条件を中心に据え、他の入力不備が先に検出されないようにする。
- 境界値は、仕様やValidation条件に対応する境界と、その直前・直後の代表値を選ぶ。単なる大量の数値列挙にしない。
- エラー表示の確認後に復旧も対象とする場合、同一セッションで修正・再操作できることを別の期待結果として明示する。
- テスト用状態を直接破壊するコマンドは、仕様で定義された試験準備に限定し、通常利用経路の検証と混同しない。

## 待機・性能・保守性

Scenarioに含める操作・確認は試験目的に必要なものに限る。
操作完了を確認するコマンドと、期待結果を確認するコマンドを
省略せず、次のような冗長さを避ける。

- 目的に関係しないGUIの終了・再起動や同じデータの再読込
- 同じ期待値に対する意味の変わらない重複CHECK
- 操作可能・処理完了の条件が既に提供されている箇所への固定時間待機
- 異なる目的を一つにまとめるための過剰な前提操作

固定時間待機などのRunner設定はScenarioの試験内容に混ぜない。
コマンドの待機条件、制約、タイムアウトはScenarioFormat.mdで確認する。
待機を追加・削除したり、確認を省略したりして時間を短縮する前に、
試験保証が変わらないことを確認する。

## CLIによる構文チェック

Scenarioを作成・変更した場合は、
E2E実行前にScenarioRunnerCliの検証専用モードを利用する。

単一Scenarioの検証：

```powershell
& $cli --validate $scenarioPath
```

Scenarioディレクトリ全体の検証：

```powershell
& $cli --validate-directory ".\Scenario"
```

$cliには、現在のソースコードからビルドした
ScenarioRunnerCli.exeのパスを指定する。

- 終了コード0は検証成功、1は検証失敗、2は引数不正を表す。
- 検証エラーが存在する場合は、対象ファイル、行番号およびエラー理由を確認して修正する。
- ディレクトリ検証では、対象Scenarioの件数、成功件数、失敗件数を確認する。
- Scenarioを変更した場合は、変更したファイルだけでなく既存Scenario全体の検証も行う。
- 検証専用モードではGui.exeを起動せず、Scenarioコマンドも実行しない。

構文チェックの成功は、外部テストデータの妥当性、
GUI操作の成立、計算結果およびCHECKの成功を保証しない。

構文チェックとE2E実行の結果を区別して報告する。

ビルドおよび検証コマンドの詳細はbuild-and-test Skill、
CLIの仕様はScenarioBatchExecution.mdを参照する。

## 作成前・作成後のチェックリスト

### 作成前

- [ ] 試験対象と、観測可能な期待結果を1文で説明できる。
- [ ] ScenarioFormat.mdで使用コマンドの構文、完了条件、失敗条件を確認した。
- [ ] 既存Scenarioを目的・経路・確認内容で検索し、重複か補完かを判断した。
- [ ] 正常／異常／境界値と、必要な単体テスト・E2Eの責務を分けた。
- [ ] 既存TestDataを確認し、再利用・専用Fixtureのどちらが適切か判断した。

### 作成後

- [ ] START / END、コメント、空行、コマンド構文が仕様に沿っている。
- [ ] 期待する各動作に対して適切なCHECKがあり、操作成功だけに依存していない。
- [ ] 比較基準の取得時点・寿命が適切で、期待する変化を完全一致で誤検出しない。
- [ ] 異常データは意図した異常だけを含み、期待するエラーを区別できる。
- [ ] 相対パスがScenario配置を基準に解決でき、既存の共有TestDataや旧Version資産を不用意に変更していない。
- [ ] 必要な後続操作・ダイアログ終了・プロセス後始末があり、不要な操作・待機・再起動がない。
- [ ] Scenarioの構文検証と実行結果を区別し、未実施の検証を成功として報告していない。
- [ ] CLIの検証専用モードで変更対象および既存Scenario全体の構文チェックを行った。実行できない場合は理由を明記した。

## 代表的な既存Scenario

内容が近いScenarioを手本として参照し、コマンドの正式仕様は
必ずScenarioFormat.mdで確認する。

| 目的 | 参照例 |
|---|---|
| 初期状態、Gui再起動 | `Scenario/01_Gui/01_InitialGuiState.scenario`、`Scenario/01_Gui/02_ReopenGui.scenario` |
| 手動入力・計算 | `Scenario/02_Calculation/01_ManualInputCalculation.scenario` |
| 詳細表示の保持・完全一致 | `Scenario/02_Calculation/05_CalculationDetail.scenario`、`Scenario/07_ScenarioRunner/04_CalculationDetailCaptureAfterGuiRestart.scenario` |
| Validationエラー後の復旧 | `Scenario/03_Validation/10_RecoverFromValidationError.scenario` |
| SaveData保存レベルと状態遷移 | `Scenario/04_SaveData/01_SaveDataLevel.scenario` |
| 保存・再読込 | `Scenario/04_SaveData/02_SaveAndLoadMitama.scenario`、`Scenario/04_SaveData/03_SaveAndLoadBuild.scenario` |
| 読込失敗後の状態保持 | `Scenario/04_SaveData/05_LoadInvalidMitama.scenario`、`Scenario/04_SaveData/06_LoadInvalidBuild.scenario` |
| Snapshot差分 | `Scenario/05_Comparison/01_CompareSnapshotZeroDifference.scenario`、`Scenario/05_Comparison/02_CompareSnapshotPositiveDifference.scenario`、`Scenario/05_Comparison/03_CompareSnapshotNegativeDifference.scenario` |
| Gui Validationと複数入力 | `Scenario/06_ShikigamiData/01_Register/02_RegisterValidation.scenario` |
| ダイアログの確定・キャンセル | `Scenario/08_Input/01_ClearInput.scenario`、`Scenario/08_Input/02_CancelClear.scenario` |
| Scenario内のSession・Dialog状態 | `Scenario/07_ScenarioRunner/01_DialogCacheAfterGuiRestart.scenario`、`Scenario/07_ScenarioRunner/03_DialogOperationContinuation.scenario` |

ScenarioRunner自体の実装・制約の調査には
`.github/skills/scenario-runner-domain/SKILL.md`、
ShikigamiAppの仕様・責務の調査には
`.github/skills/shikigami-app-domain/SKILL.md`を併用する。
