# ShikigamiApp Scenario Format Specification

## 1. 概要
Scenarioファイルは、ShikigamiApp Scenario Runnerで実行する試験手順を記述するためのテキストファイルである。
Scenarioファイルは、単なる自動操作スクリプトではなく、人間がそのまま試験仕様書として読めることを重視する。
そのため、FlaUI、Win32 API、AutomationId、キー入力などのUI Automation上の実装詳細はScenarioファイルに記述しない。
Scenario RunnerはScenarioファイルを上から順番に解釈し、記述された試験手順に従ってShikigamiAppおよび関連ファイルを操作する。

Scenarioファイルの拡張子は以下とする。

`.scenario`

## 2. 基本構造
1つのScenarioファイルには、1つの試験を記述する。
試験範囲は必ず `START` から `END` までとする。

例：

    # 基本計算試験
    START
    OPEN GUI
    SEL SHIKIGAMI "願紡縁結神"
    CALC
    CHECK CALC
    CLOSE GUI
    END

`START` および `END` はGui.exeの起動・終了を意味しない。
`START` は試験そのものの開始、`END` は試験そのものの終了を表す予約語とする。

そのため、Gui.exe起動前に必要となる事前条件の作成も `START` から `END` の範囲内に記述する。

例：

    START
    BREAK SHIKIGAMI HEADER
    OPEN GUI
    CHECK SHIKIGAMI
    CLOSE GUI
    END

## 3. START / END
`START` および `END` はScenarioファイルに必須とする。

以下の規則に従う。

- `START` は1回のみ記述できる。
- `END` は1回のみ記述できる。
- `START` は `END` より前に存在しなければならない。
- 実行コマンドは `START` から `END` の間にのみ記述できる。
- `START` より前に実行コマンドを記述してはならない。
- `END` より後に実行コマンドを記述してはならない。
- `START` / `END` のネストは認めない。
- コメント行および空行は `START` / `END` の外側にも記述できる。

## 4. コメント
先頭の空白を除いた最初の文字が `#` である行はコメント行として扱う。
コメント行はScenario Runnerによる実行対象にはならない。

例：

    # 基本計算試験
        # この行もコメントとして扱う

コメントは試験目的、事前条件、操作内容、期待結果などを人間向けに記述するために使用する。

Version 1では行末コメントをサポートしない。

以下の記述は認めない。

    CALC # 計算を実行する

コメントを記述する場合は独立した行とする。

    # 計算を実行する
    CALC

## 5. 空行
空行および空白文字のみで構成された行は無視する。
Scenarioファイルを試験仕様書として読みやすくするため、空行は自由に使用できる。

## 6. キーワード
Scenarioで使用するキーワードは英大文字を基本とする。
キーワードは可能な限り短くしつつ、記述内容から意味を推測できる名称とする。
長い複合キーワードは原則として使用しない。

例：

    SELECT_SHIKIGAMI

ではなく、

    SEL SHIKIGAMI

とする。

また、

    ASSERT_CALCULATION_SUCCEEDED

ではなく、

    CHECK CALC

とする。

キーワードは大文字小文字を区別する。

以下は有効とする。

    CALC

以下は構文エラーとする。

    calc
    Calc

## 7. コマンドの基本形式
コマンドは原則として以下の形式で記述する。

    COMMAND

または、

    COMMAND TARGET

または、

    COMMAND TARGET ARGUMENT

または、

    COMMAND TARGET ARGUMENT ...

コマンドによっては、複数のTARGETまたはARGUMENTを持つ。

例：

    CALC
    OPEN GUI
    SEL SHIKIGAMI "願紡縁結神"
    EQUIP MITAMA MAIN 2 "追加攻撃力"
    EQUIP MITAMA SUB 2 1 "追加攻撃力" "5"

1つのコマンドは1行に記述する。

## 8. 文字列
文字列引数はダブルクォーテーション `"` で囲む。

例：

    SEL SHIKIGAMI "願紡縁結神"

ファイルパスについても同様とする。

例：

    LOAD MITAMA "TestData/Valid.mitama.json"

特に空白を含む可能性がある値は必ずダブルクォーテーションで囲む。

## 9. Version 1 コマンド
Version 1で使用する予約語およびコマンドを以下に定義する。

### Scenario制御

#### START
試験開始位置を表す。

形式：

    START

Gui.exeの起動を意味しない。

#### END
試験終了位置を表す。

形式：

    END

Gui.exeの終了を意味しない。

### Gui操作

#### LAUNCH GUI
Gui.exeのプロセスを起動する。

形式：

    LAUNCH GUI

Gui.exeのプロセスが起動した時点でコマンドを完了する。
Gui.exeのメインウィンドウがScenario Runnerから操作可能な状態になるまでの待機は行わない。

Gui.exeの起動処理中にモーダルダイアログが表示され、
メインウィンドウが操作可能になる前にユーザー操作を必要とする試験で使用する。

起動後に表示されたダイアログを確認する場合は `CHECK DIALOG` を使用し、
ダイアログを閉じる場合は `CLOSE DIALOG` を使用する。

#### OPEN GUI
Gui.exeを起動する。

形式：

    OPEN GUI

Gui.exeが正常に起動し、Scenario Runnerから操作可能な状態になるまで待機する。

Gui.exeの起動途中に表示されるモーダルダイアログを
メインウィンドウ表示前に操作する必要がある場合は、
`OPEN GUI` ではなく `LAUNCH GUI` を使用する。

#### CLOSE GUI
起動中のGui.exeを終了する。

形式：

    CLOSE GUI

#### CLOSE DIALOG
現在表示されているモーダルダイアログを閉じる。

形式：

    CLOSE DIALOG

`CHECK DIALOG` などでダイアログの表示内容を確認した後、
同一のGui.exe上で後続の試験手順を継続する場合に使用する。

表示中のモーダルダイアログが存在しない場合は、
コマンドの実行失敗として扱う。

本コマンドはダイアログの内容を確認しない。
ダイアログの内容を確認する場合は `CHECK DIALOG` を使用する。

### 入力・データ操作

#### SEL SHIKIGAMI
指定した式神を選択する。

形式：

    SEL SHIKIGAMI "<式神名>"

例：

    SEL SHIKIGAMI "願紡縁結神"

Scenarioファイルでは、ComboBoxのAutomationId、Item index、キー操作などの実装詳細を指定しない。
指定された式神を実際に選択する方法はScenario Runner側で決定する。

#### EQUIP MITAMA
Gui.exe上で御魂のステータスまたは効果を入力する。
御魂の入力対象として `MAIN`、`SUB`、`SET`、`UNIQUE` を指定する。

Scenarioファイルでは、ComboBoxやTextBoxのAutomationId、Item index、キー操作などの実装詳細を指定しない。
指定された内容をGui.exeへ入力する方法はScenario Runner側で決定する。

##### MAIN
指定した御魂スロットのメインステータスを選択する。

形式：

    EQUIP MITAMA MAIN <御魂スロット番号> "<ステータス種類>"

例：

    EQUIP MITAMA MAIN 2 "追加攻撃力"

御魂スロット番号には1から6を指定する。

メインステータスの値はGui.exe上でステータス種類の選択に応じて設定されるため、
Scenarioファイルでは指定しない。

1番、3番、5番の御魂についてもステータス種類を省略せず指定する。

指定した御魂スロットで選択できないステータス種類が指定された場合は、
コマンドの実行失敗として扱う。

##### SUB
指定した御魂スロットのサブステータスを入力する。

形式：

    EQUIP MITAMA SUB <御魂スロット番号> <サブスロット番号> ["<ステータス種類>"] ["<値>"]

例：

    EQUIP MITAMA SUB 2 1 "追加攻撃力" "5"

御魂スロット番号には1から6、
サブスロット番号には1から4を指定する。

ステータス種類と値はそれぞれ独立して省略できる。

例：

    EQUIP MITAMA SUB 2 1 "追加攻撃力"
    EQUIP MITAMA SUB 2 1 "" "5"

値はGui.exeの入力欄へ入力する文字列として扱う。

そのため、数値として解釈できない文字列や負数など、
Gui.exe側のValidation対象となる値についてもScenario Runnerでは入力を許可する。

Scenario Runnerは入力内容の妥当性を判定せず、
指定された内容をGui.exeへ入力する。

入力内容に対するValidation結果の確認は、
`CALC` および `CHECK DIALOG` などの後続コマンドによって行う。

##### SET
現在のセット効果モードで操作可能なセット効果の入力枠に、
指定したステータス種類を選択する。

形式：

    EQUIP MITAMA SET <番号> "<ステータス種類>"

例：

    EQUIP MITAMA SET 1 "追加攻撃力"

番号には構文上1から3を指定する。範囲外の番号は構文エラーとする。
2セット効果モードでは1から3の入力枠を操作できる。
6セット効果モードでは先頭の入力枠のみ操作できる。

現在のセット効果モードで指定した入力枠が操作できない場合、
または指定したステータス種類を選択できない場合は、
コマンドの実行失敗として扱う。
モードによる操作可否は実行時の状態として扱い、構文エラーとはしない。

本コマンドはセット効果モードを変更せず、
入力不可の状態を解除しない。
セット効果の数値および成立に必要な御魂装備数などの計算Validationは、
Gui.exe側の責務とする。

6セット効果モードで先頭の入力枠を操作する例：

    SEL SET EFFECT MODE 6
    EQUIP MITAMA SET 1 "素早さ"

##### UNIQUE
指定した固有効果を選択する。

形式：

    EQUIP MITAMA UNIQUE <番号> "<ステータス種類>"

例：

    EQUIP MITAMA UNIQUE 1 "追加攻撃力"

番号には構文上1から6を指定する。範囲外の番号は構文エラーとする。

2セット効果モードでは固有効果の選択操作を行う。
6セット効果モードでは固有効果の入力欄が操作できないため、
本コマンドは実行失敗として扱う。
モードによる操作可否は実行時の状態として扱い、構文エラーとはしない。
指定されたステータス種類を選択できない場合も、コマンドの実行失敗として扱う。

Scenario Runnerはセット効果モードを自動変更せず、
入力不可の状態を解除しない。

#### LOAD MITAMA
指定された御魂セットファイルをGui.exeへ読み込む。

形式：

    LOAD MITAMA "<ファイルパス>"

例：

    LOAD MITAMA "TestData/Valid.mitama.json"

ファイルパスには相対パスまたは絶対パスを指定できる。

相対パスを指定した場合、Scenarioファイル自身が存在するディレクトリを基準として解決する。

Scenarioファイルおよび関連するテストデータを一式として移動可能にするため、
原則として相対パスの使用を推奨する。

例：

    Scenario/
    ├─ BasicCalculation.scenario
    └─ TestData/
       └─ Valid.mitama.json

上記構成の場合、Scenarioファイルからは以下のように指定する。

    LOAD MITAMA "TestData/Valid.mitama.json"

絶対パスの指定も許可する。

#### COMPARE SNAPSHOT
Gui.exeのスナップショット比較機能を使用して、
指定した2つのスナップショットファイルを比較する。

形式：

    COMPARE SNAPSHOT "<比較元ファイルパス>" "<比較先ファイルパス>"

例：

    COMPARE SNAPSHOT "TestData/Snapshot/Base.snapshot.json" "TestData/Snapshot/Changed.snapshot.json"

Scenario RunnerはGui.exe上でスナップショット比較機能を開き、
指定された2つのスナップショットファイルを選択して比較を実行する。

本コマンドは比較結果の確認を行わない。

#### CLEAR
Gui.exeの入力内容をクリアする。

形式：

    CLEAR

Gui.exeの入力クリア処理によって、セット効果モードは起動直後と同じ
2セット効果へ戻る。
Scenario Runnerはモードを戻すための個別の選択操作を追加実行しない。

#### RELOAD SHIKIGAMI
Gui.exeで式神データの再読み込みを実行する。

形式：

    RELOAD SHIKIGAMI

式神データの破損および復旧に関する試験で使用する。

#### CREATE SHIKIGAMI BACKUP
Gui.exeの式神データ編集機能を使用してBackupデータを生成する。

形式：

    CREATE SHIKIGAMI BACKUP

Scenario Runnerは、Gui.exe上で利用可能な式神を選択し、
式神データを変更せずに保存する。

これにより、Gui.exeの通常の式神データ更新処理を経由して
ShikigamiData.csvのBackupデータを生成する。

本コマンドはBackupファイルを直接作成またはコピーするものではない。

生成されたBackupデータは、同一Scenario内で
`RECOVER SHIKIGAMI BACKUP` の復旧元として使用できる。

Backupデータの生成に失敗した場合は、
コマンドの実行失敗として扱う。

#### RECOVER SHIKIGAMI
Gui.exeの式神データ復旧機能を使用して、
欠損した式神データを復旧する。

復旧元の種別として `BROKEN` または `BACKUP` を指定する。

形式：

    RECOVER SHIKIGAMI BROKEN

または、

    RECOVER SHIKIGAMI BACKUP

`BROKEN` を指定した場合、
同一Scenario内で式神データの破損および自動修復によって生成された
Brokenデータを復旧元として使用する。

`BACKUP` を指定した場合、
同一Scenario内で `CREATE SHIKIGAMI BACKUP` によって生成された
Backupデータを復旧元として使用する。

Scenarioファイルには、復旧元ファイルの具体的なファイル名または
ファイルパスを記述しない。

復旧元として使用するファイルは、
指定された復旧元種別とScenario実行中に生成された状態を基に
Scenario Runnerが決定する。

本コマンドは復旧結果の確認を行わない。
復旧成功時に表示されるダイアログを確認する場合は
`CHECK DIALOG` を使用する。

#### WAIT SHIKIGAMI AUTO REPAIR
Gui.exeによる式神データの自動修復が完了するまで待機する。

形式：

    WAIT SHIKIGAMI AUTO REPAIR

ShikigamiData.csvの破損を検出した際に実行される自動修復処理について、
Brokenデータへの退避およびShikigamiData.csvの再生成が完了するまで待機する。

本コマンドは固定時間の待機を行うものではなく、
自動修復の完了条件が満たされるまでScenario Runnerが待機する。

式神データ自動修復後の状態を利用する後続コマンドを、
自動修復処理と競合させずに実行するために使用する。

例：

    BREAK SHIKIGAMI HEADER
    LAUNCH GUI
    CHECK DIALOG "式神データファイルの形式が正しくありません。"
    CLOSE DIALOG
    WAIT SHIKIGAMI AUTO REPAIR
    REMOVE SHIKIGAMI "願紡縁結神"

### 実行操作

#### CALC
Gui.exeで計算を実行する。

形式：

    CALC

### テストデータ操作

#### BREAK SHIKIGAMI HEADER
ShikigamiData.csvのヘッダーを意図的に破損させる。

形式：

    BREAK SHIKIGAMI HEADER

Gui.exe起動前、または実行中の式神データ破損状態を作成するために使用する。

`BREAK` は試験用の事前条件または異常状態を作成するためのコマンドとして扱う。

将来的に破損方法が追加された場合は、以下のように対象を追加できる形式とする。

    BREAK SHIKIGAMI HEADER
    BREAK SHIKIGAMI ROW

Version 1では `HEADER` のみを実装対象とする。

#### REMOVE SHIKIGAMI
`ShikigamiData.csv` から指定した式神のデータを削除する。

式神データ復旧機能の試験などで、
意図的に式神データが欠損した状態を作成するために使用する。

形式：

    REMOVE SHIKIGAMI "<式神名>"

例：

    REMOVE SHIKIGAMI "願紡縁結神"

指定した式神名に一致するデータを `ShikigamiData.csv` から削除する。

本コマンドはGui.exe上の操作を再現するものではなく、
Scenario Runnerが試験用の状態を作成するためにテスト対象データを直接変更するコマンドである。

指定した式神が `ShikigamiData.csv` に存在しない場合は、
コマンドの実行失敗として扱う。

### 確認
試験結果の確認には原則として `CHECK` コマンドを使用する。

形式：

    CHECK TARGET

確認内容ごとに巨大な専用キーワードを作成せず、
`CHECK` と確認対象の組み合わせで表現する。

#### CHECK CALC
計算が正常に完了し、計算結果がGui.exe上に表示されていることを確認する。

形式：

    CHECK CALC

#### CHECK SHIKIGAMI
式神データが正常な状態であることを確認する。

形式：

    CHECK SHIKIGAMI

式神データ破損・復旧Scenarioなどで使用する。

少なくとも以下の状態を確認する。

- Gui.exe上にモーダルダイアログが表示されていない。
- 式神選択で利用可能な式神データが存在する。

式神データの再読み込みや復旧処理の後に本コマンドを使用することで、
エラー等によってモーダルダイアログが表示された状態になっておらず、
式神データがGui.exe上で正常に利用可能であることを確認する。

本コマンドは式神データの内容そのものが期待値と一致することまでは確認しない。
特定の式神が存在することを確認する場合は、
後続の `SEL SHIKIGAMI` などによって確認する。

#### CHECK DIALOG
指定したメッセージを持つダイアログが表示されていることを確認する。

形式：

    CHECK DIALOG "<メッセージ>"

例：

    CHECK DIALOG "御魂が1つも装備されていません。"

Validationエラーなど、
Gui.exeが期待したダイアログを表示すること自体を試験結果として確認する場合に使用する。

`CHECK DIALOG` はダイアログを閉じる操作を行わない。
ダイアログを閉じる場合は `CLOSE DIALOG` を使用する。

#### CHECK SNAPSHOT COMPARISON
指定したステータスの比較結果が期待差分と一致することを確認する。

形式：

    CHECK SNAPSHOT COMPARISON "<ステータス名>" "<期待差分>"

例：

    CHECK SNAPSHOT COMPARISON "会心DMG" "+10"

比較結果画面に表示されている指定ステータスの差分を確認する。

以下の場合は失敗として扱う。

- スナップショット比較結果画面が表示されていない。
- 指定したステータスが比較結果に存在しない。
- 実際の差分が期待差分と一致しない。

## 10. Version 2 コマンド
Version 2で追加するコマンドを以下に定義する。

### Gui操作

#### OPEN CLEAR DIALOG
Gui.exeの入力クリア確認ダイアログを表示する操作を開始する。

形式：

    OPEN CLEAR DIALOG

Gui.exeの通常の入力クリア操作を使用し、確認ダイアログの表示操作を開始する。
本コマンドは確認ダイアログの表示完了を待機せず、ダイアログ内のボタンも押下しない。
本コマンド単体では、Gui.exeの入力内容および計算結果をクリアしない。

表示されたダイアログの内容を確認する場合は `CHECK DIALOG` を使用する。
クリアを確定する場合は `CONFIRM DIALOG`、取り消す場合は `CANCEL DIALOG` を使用する。
後続のダイアログ操作コマンドは、必要に応じて対象ダイアログの表示を待機する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 入力クリア操作を開始できない。

既存の `CLEAR` は、確認ダイアログの表示から確定まで行う一括操作として維持する。

#### CONFIRM DIALOG
現在操作対象となるモーダルダイアログの主目的を確定・実行する。

形式：

    CONFIRM DIALOG

対象ダイアログの表示を待機し、その主目的を実行する操作を選択する。
「はい」「OK」「保存」「読込」「登録」「更新」「復旧」「比較」などが候補になるが、
ボタン名や列挙順だけで選択せず、対象ダイアログの役割に応じて操作を特定する。

確定操作を実行した後、対象ダイアログが閉じるまで待機する。
本コマンドは、確定後の処理結果の正しさまで確認しない。
必要な場合は後続の `CHECK` コマンドで確認する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 所定の待機時間内に対象ダイアログを取得できない。
- 対象に確定操作が存在しない、または一意に特定できない。
- 確定操作を実行できない。
- 所定の時間内に対象ダイアログが閉じない。

#### CANCEL DIALOG
現在操作対象となるモーダルダイアログの主目的を中止する。

形式：

    CANCEL DIALOG

対象ダイアログの表示を待機し、その主目的を中止する操作を選択する。
明示的な「キャンセル」が存在する場合は、その操作を優先する。
「キャンセル」が存在せず、「いいえ」が主目的の実行を中止する場合に限り、
「いいえ」を中止操作として使用する。
「いいえ」を押すと別の処理が継続する場合は、キャンセル操作として扱わない。
「戻る」などの画面遷移操作も、自動的にはキャンセル操作として扱わない。

中止操作を実行した後、対象ダイアログが閉じるまで待機する。
本コマンドは、取り消し後にGui.exeの入力内容や計算結果が保持されたことまでは確認しない。
必要な場合は後続の `CHECK` コマンドで確認する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 所定の待機時間内に対象ダイアログを取得できない。
- 対象に中止操作が存在しない、または一意に特定できない。
- 中止操作を実行できない。
- 所定の時間内に対象ダイアログが閉じない。

#### CONFIRM DIALOG / CANCEL DIALOG 共通規則
両コマンドは、直前に `OPEN` または `CHECK DIALOG` を実行していなくても使用できる。
操作対象が存在しない場合は、所定の待機時間の経過後に実行失敗とする。

操作対象は以下の規則で決定する。

1. 直前に確認したダイアログのキャッシュが存在し、現在も有効かつ操作可能なら、そのダイアログを優先する。
2. 有効なキャッシュがなければ、Gui.exeに属する現在操作可能なモーダルダイアログの出現を待つ。
3. 複数のウィンドウが存在する場合は、現在操作可能な最前面のモーダルダイアログを対象とする。表示されているだけで操作できない親ダイアログは対象としない。
4. 以上の規則でも対象を一意に特定できなければ実行失敗とする。

確定・中止に対応するボタンは対象ダイアログの意味に基づいて選択する。
ボタンの列挙順や画面上の位置に依存してはならない。
対応操作を特定できない場合に、任意の押下可能なボタンを代用してはならない。

正常終了時には対象ダイアログが閉じており、そのダイアログに関する内部キャッシュを破棄する。
既存の `CLOSE DIALOG` の動作は変更しない。
`CONFIRM DIALOG` と `CANCEL DIALOG` は `CLOSE DIALOG` の別名ではない。


#### OPEN SHIKIGAMI REGISTER
Gui.exeの式神登録画面を開く操作を実行する。

形式：

    OPEN SHIKIGAMI REGISTER

Gui.exeの通常の式神追加操作を使用する。

本コマンドは式神登録画面が表示されるまでの待機を行わない。
また、式神登録画面が正常に表示されたことを確認しない。

式神登録画面へデータを入力し、登録操作を実行する場合は
`REGISTER SHIKIGAMI` を使用する。

#### OPEN SHIKIGAMI EDIT
Gui.exeの式神編集画面を開く操作を実行する。

形式：

    OPEN SHIKIGAMI EDIT

Gui.exeの通常の式神編集操作を使用する。

本コマンドは式神編集画面が表示されるまでの待機を行わない。
また、式神編集画面が正常に表示されたことを確認しない。

編集対象となる式神の選択は本コマンドでは行わない。
編集対象は事前に `SEL SHIKIGAMI` によって選択する。

式神が選択されていない状態で実行した場合など、
Gui.exe側でダイアログが表示された場合は、
そのGui.exeの動作をそのままScenarioの実行状態として扱う。

表示されたダイアログを確認する場合は `CHECK DIALOG` を使用する。

式神編集画面へデータを入力し、更新操作を実行する場合は
`EDIT SHIKIGAMI` を使用する。

#### OPEN CALC DETAIL
Gui.exeの計算結果詳細画面を開く操作を実行する。

形式：

    OPEN CALC DETAIL

Gui.exeの通常の「結果表示」操作を使用する。

本コマンドは計算結果詳細画面の表示内容を確認しない。
詳細画面が正常に表示されたことおよび表示内容を確認する場合は、
`CHECK CALC DETAIL` を使用する。

計算結果が存在しない状態で実行した場合など、
Gui.exe側でダイアログが表示された場合は、
そのGui.exeの動作をそのままScenarioの実行状態として扱う。

表示されたダイアログを確認する場合は `CHECK DIALOG` を使用する。

#### CAPTURE INPUT
現在のMainFormの入力状態を取得し、後続の比較に使用する基準値として保持する。

形式：

    CAPTURE INPUT

引数は指定しない。
本コマンドはGui.exeの入力内容を変更せず、ファイルへの保存も行わない。
MainFormが操作可能な状態で実行し、入力状態の読み取りに既存のUI取得機構を利用する。

取得対象は次の71項目とする。

- 式神選択：1項目
- 御魂6スロットのメインステータス種類と値：12項目
- 御魂6スロットそれぞれのサブステータス4枠の種類と値：48項目
- セット効果3枠：3項目
- 固有効果6枠：6項目
- セット効果モード：1項目

セット効果モードは現在選択されているモードを表す1つの論理的な入力項目とし、
2セット効果は文字列 `"2"`、6セット効果は文字列 `"6"` として保持する。
セット効果モードを一意に特定できない場合は、取得失敗とする。

6セット効果モードが選択されている場合も、セット効果3枠および
固有効果6枠をすべて取得する。操作できない入力欄についても、
ほかの入力状態と同様に現在値を取得する。
モードによって取得項目数を変化させない。

すべての項目について、現在値を文字列として取得する。
未選択または未入力を表す空文字列は有効な入力状態として保持し、空であることのみを理由に失敗とはしない。
UI上の文字列を数値として解釈したり、空白除去や書式変換を行ったりしない。

71項目すべての取得に成功した場合に限り、基準値を一括して更新する。
同一Scenarioで複数回実行した場合は、直近の正常な取得結果で全項目を上書きする。
途中で取得に失敗した場合は、以前に正常取得した基準値を一切変更しない。

基準値は同一Scenarioの実行状態として保持する。
入力変更、CLEAR、Gui.exeの終了・再起動によっては破棄せず、Scenario終了時に破棄する。
異なるScenario間では共有しない。
本コマンドは計算結果表示欄を取得対象に含めず、計算結果詳細の比較には `CAPTURE CALC DETAIL` と `CHECK CALC DETAIL UNCHANGED` を使用する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない、またはMainFormを操作可能な状態で取得できない。
- 対象のComboBoxまたはTextBoxを取得できない。
- いずれかの対象項目の値を読み取れない。
- 現在のセット効果モードを一意に特定できない。

#### CAPTURE CALC DETAIL
現在表示されている計算結果詳細画面から、御魂のみのステータス詳細と最終ステータス詳細の文字列を取得し、後続の比較に使用する基準値として保持する。

形式：

    CAPTURE CALC DETAIL

引数は指定しない。
計算結果詳細画面は事前に `OPEN CALC DETAIL` などで表示されている必要がある。
本コマンドは詳細画面を自動的に開閉せず、表示されるまでの待機には既存の詳細画面取得処理を使用する。

以下の2項目を一組として取得する。

- 御魂のみのステータス詳細
- 最終ステータス詳細

両項目の取得と非空検証が正常に完了した場合に限り、保持中の基準値を更新する。
同一Scenario内で複数回実行した場合は、直近の正常な取得結果によって2項目とも上書きする。
取得が失敗した場合、以前に保持した基準値は変更しない。

保持した基準値は同一Scenario内の後続コマンドから使用でき、計算結果詳細画面を閉じたり、入力を変更したり、CLEARを実行したり、Gui.exeを終了・再起動したりしても破棄しない。
Scenario終了時に破棄し、異なるScenario間では共有しない。
本コマンドはGui.exeの計算結果そのものを変更せず、ファイルへの保存も行わない。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 所定の待機時間内に計算結果詳細画面を取得できない。
- 御魂のみのステータス詳細または最終ステータス詳細を取得できない。
- 取得したいずれかの詳細文字列が空、または空白文字のみである。

#### CLOSE CALC DETAIL
現在表示されている計算結果詳細画面を閉じる。

形式：

    CLOSE CALC DETAIL

Gui.exeの計算結果詳細画面上にある通常の終了操作を使用して画面を閉じる。

計算結果詳細画面が表示されていない場合は、
コマンドの実行失敗として扱う。

本コマンドは計算結果の内容を確認しない。
表示内容を確認する場合は `CHECK CALC DETAIL` を使用する。

### 入力・データ操作

#### SEL RARITY
Gui.exeの式神レアリティフィルタを指定した値へ変更する。

形式：

    SEL RARITY "<レアリティ>"

例：

    SEL RARITY "SSR"

レアリティには `すべて`、`UR`、`SP`、`SSR`、`SR` のいずれかを指定する。
指定値は大文字小文字を区別する。定義外の値は構文エラーとして扱う。

Scenario Runnerは、Gui.exeのレアリティフィルタに対して選択操作を実行する。
フィルタの現在値や式神候補一覧、式神の選択状態については検証しない。
それぞれ `CHECK RARITY`、`CHECK SHIKIGAMI LIST`、
`CHECK SHIKIGAMI SELECTION` を使用して確認する。

Gui.exeが起動していない、操作対象を取得できない、
または指定した選択操作を実行できない場合は、コマンドの実行失敗として扱う。

#### SEL SET EFFECT MODE
Gui.exeのセット効果モードに対して、指定された選択操作を実行する。

形式：

    SEL SET EFFECT MODE <セット効果モード>

例：

    SEL SET EFFECT MODE 2
    SEL SET EFFECT MODE 6

セット効果モードには `2` または `6` を指定する。
それ以外の値、引数不足、不要な引数は構文エラーとして扱う。

現在選択されているモードと同じモードを指定することもできる。
同一モードを選択するために、別のモードへの切替を経由する操作は行わない。

本コマンドはGui.exeのセット効果モードに対して選択操作を実行する。
選択操作に伴う効果入力のクリア、候補一覧の切替、
入力欄の有効／無効状態の更新などはGui.exe側の処理に委ねる。
本コマンドは、選択後の入力内容、効果候補一覧、
入力欄の有効／無効状態を検証しない。
選択結果は `CHECK SET EFFECT MODE` で確認する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- MainFormを操作可能な状態で取得できない。
- 操作対象を取得できない。
- 指定された選択操作を実行できない。

#### LOAD BUILD
指定されたビルド保存データファイルをGui.exeへ読み込む。

形式：

    LOAD BUILD "<ファイルパス>"

例：

    LOAD BUILD "TestData/Valid.build.json"

ファイルパスには相対パスまたは絶対パスを指定できる。
相対パスを指定した場合は、Scenarioファイル自身が存在するディレクトリを基準として解決する。

Scenario Runnerは、Gui.exeの通常のビルド保存データ読み込み機能を使用し、
指定されたファイルを選択して読み込み操作を実行する。

読み込み操作の実行後、SaveData読み込みダイアログが閉じ、
Gui.exeの読み込み処理が完了するまで待機する。

指定されたファイルが存在しない場合、読み込み操作を実行できない場合、
または所定の待機時間内に読み込み処理の完了を確認できない場合は、
コマンドの実行失敗として扱う。

本コマンドは読み込み後の入力値や計算結果の正しさを比較・検証しない。
必要な確認は後続の `CHECK` コマンドによって行う。

#### TRY LOAD MITAMA
指定された御魂セットファイルをGui.exeへ読み込む操作を試行する。

形式：

    TRY LOAD MITAMA "<ファイルパス>"

例：

    TRY LOAD MITAMA "TestData/Invalid.mitama.json"

ファイルパスには相対パスまたは絶対パスを指定できる。
相対パスを指定した場合は、Scenarioファイル自身が存在するディレクトリを基準として解決する。

Scenario Runnerは、Gui.exeの通常の御魂セット読み込み機能を使用し、
指定されたファイルを選択して読み込み操作を実行する。

本コマンドは、Gui.exeによる読み込み処理の成功・失敗を判定せず、
読み込み処理の完了も待機しない。
読み込み操作によってエラーダイアログが表示された場合も、
ダイアログの確認およびクローズは行わない。

読み込み結果を確認する場合は、`CHECK DIALOG`、`CHECK INPUT UNCHANGED` などの
後続コマンドを使用する。
本コマンドは不正なSaveData専用ではなく、正常な御魂セットファイルにも使用できる。

本コマンドは、以下の操作が完了した時点で正常終了とする。

1. Gui.exeのSaveData読み込みダイアログを開く。
2. 読み込み種別として御魂セットを選択する。
3. 指定されたファイルを選択する。
4. 読み込み操作を実行する。
5. SaveData読み込みダイアログが閉じたことを確認する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 指定されたファイルが存在しない、または選択できない。
- SaveData読み込みダイアログを操作できない。
- 読み込み操作を開始できない。
- 所定の待機時間内にSaveData読み込みダイアログが閉じない。

Gui.exeによるSaveData読み込み処理でエラーが発生したこと、または
エラーダイアログが表示されたこと自体は、本コマンドの失敗とは扱わない。

読み込み処理の完了を待機しないため、後続コマンドが読み込み処理と競合する可能性がある。
必要な同期および結果の確認は、後続コマンドによって行う。

#### TRY LOAD BUILD
指定されたビルド保存データファイルをGui.exeへ読み込む操作を試行する。

形式：

    TRY LOAD BUILD "<ファイルパス>"

例：

    TRY LOAD BUILD "TestData/Invalid.build.json"

ファイルパスには相対パスまたは絶対パスを指定できる。
相対パスを指定した場合は、Scenarioファイル自身が存在するディレクトリを基準として解決する。

Scenario Runnerは、Gui.exeの通常のビルド保存データ読み込み機能を使用し、
指定されたファイルを選択して読み込み操作を実行する。

本コマンドは、Gui.exeによる読み込み処理の成功・失敗を判定せず、
読み込み処理の完了も待機しない。
読み込み操作によってエラーダイアログが表示された場合も、
ダイアログの確認およびクローズは行わない。

読み込み結果を確認する場合は、`CHECK DIALOG`、`CHECK INPUT UNCHANGED` などの
後続コマンドを使用する。
本コマンドは不正なSaveData専用ではなく、正常なビルド保存データファイルにも使用できる。

本コマンドは、以下の操作が完了した時点で正常終了とする。

1. Gui.exeのSaveData読み込みダイアログを開く。
2. 読み込み種別としてビルド保存データを選択する。
3. 指定されたファイルを選択する。
4. 読み込み操作を実行する。
5. SaveData読み込みダイアログが閉じたことを確認する。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 指定されたファイルが存在しない、または選択できない。
- SaveData読み込みダイアログを操作できない。
- 読み込み操作を開始できない。
- 所定の待機時間内にSaveData読み込みダイアログが閉じない。

Gui.exeによるSaveData読み込み処理でエラーが発生したこと、または
エラーダイアログが表示されたこと自体は、本コマンドの失敗とは扱わない。

読み込み処理の完了を待機しないため、後続コマンドが読み込み処理と競合する可能性がある。
必要な同期および結果の確認は、後続コマンドによって行う。

#### REGISTER SHIKIGAMI
指定された式神入力データをGui.exeの式神登録画面へ入力し、
登録操作を実行する。

形式：

    REGISTER SHIKIGAMI "<ファイルパス>"

例：

    REGISTER SHIKIGAMI "TestData/Register.json"

本コマンドを実行する前に、
`OPEN SHIKIGAMI REGISTER` によって式神登録操作を開始している必要がある。

Scenario Runnerは式神登録画面が操作可能になるまで待機した後、
指定されたファイルに記述された式神データを画面へ入力し、
Gui.exeの通常の登録操作を実行する。

入力データにはJSON形式のファイルを使用する。

1つの入力データファイルには1体分の式神データのみを記述する。

入力データは以下の形式とする。

    {
      "Rarity": "SP",
      "Name": "テスト式神",
      "Attack": "2224",
      "HP": "13557",
      "Defense": "432",
      "Speed": "108",
      "CritRate": "10",
      "CritDamage": "150",
      "EffectHit": "0",
      "EffectResist": "0"
    }

`Rarity`、`Name` および各ステータス値は、
Gui.exe上の入力欄へ入力する文字列として扱う。

そのため、ステータス値についてScenario Runnerでは
数値としての妥当性を判定しない。

例えば、空文字、数値として解釈できない文字列、負数など、
Gui.exe側のValidation対象となる値についても入力を許可する。

    {
      "Rarity": "SP",
      "Name": "",
      "Attack": "abc",
      "HP": "-1",
      "Defense": "432",
      "Speed": "108",
      "CritRate": "10",
      "CritDamage": "150",
      "EffectHit": "0",
      "EffectResist": "0"
    }

入力データには以下の項目をすべて記述する。

- `Rarity`
- `Name`
- `Attack`
- `HP`
- `Defense`
- `Speed`
- `CritRate`
- `CritDamage`
- `EffectHit`
- `EffectResist`

指定されたファイルが存在しない場合、
JSONとして読み込めない場合、
または必要な項目が不足している場合は、
コマンドの実行失敗として扱う。

ファイルパスには相対パスまたは絶対パスを指定できる。

相対パスを指定した場合、
Scenarioファイル自身が存在するディレクトリを基準として解決する。

本コマンドは登録操作後に式神登録画面が閉じることや、
式神データの登録が成功したことを確認しない。

Gui.exe側のValidationによってダイアログが表示された場合は、
そのGui.exeの動作をそのままScenarioの実行状態として扱う。

Validation結果を確認する場合は `CHECK DIALOG` を使用する。

#### EDIT SHIKIGAMI
指定された式神入力データをGui.exeの式神編集画面へ入力し、
更新操作を実行する。

形式：

    EDIT SHIKIGAMI "<ファイルパス>"

例：

    EDIT SHIKIGAMI "TestData/Edit.json"

編集対象となる式神は、
本コマンドを実行する前に `SEL SHIKIGAMI` によって選択する。

本コマンド自身は編集対象となる式神の検索または選択を行わない。

また、本コマンドを実行する前に、
`OPEN SHIKIGAMI EDIT` によって式神編集操作を開始している必要がある。

Scenario Runnerは式神編集画面が操作可能になるまで待機した後、
指定されたファイルに記述された式神データを画面へ入力し、
Gui.exeの通常の更新操作を実行する。

入力データの形式、必須項目、値の扱いおよび
ファイルパスの解決規則は `REGISTER SHIKIGAMI` と同一とする。

入力データには編集後の式神データを1体分記述する。

本コマンドは入力データに記述された式神名を使用して
編集対象を検索または選択するものではない。

本コマンドは更新操作後に式神編集画面が閉じることや、
式神データの更新が成功したことを確認しない。

Gui.exe側のValidationによってダイアログが表示された場合は、
そのGui.exeの動作をそのままScenarioの実行状態として扱う。

Validation結果を確認する場合は `CHECK DIALOG` を使用する。

#### CLEAR SHIKIGAMI
Gui.exe上で現在選択されている式神の選択を解除する。

形式：

    CLEAR SHIKIGAMI

本コマンドは式神の選択のみを解除する。

御魂のメインステータス、サブステータス、
セット効果、固有効果などの御魂入力内容は変更しない。

Gui.exe上のすべての入力内容および計算結果を初期状態へ戻す場合は、
`CLEAR` を使用する。

本コマンドは、
御魂入力を保持したまま式神のみを未選択状態へ戻し、
御魂のみのステータス計算へ切り替える試験などで使用する。

式神が選択されていない状態で実行した場合も、
未選択状態を維持するものとし、コマンドの実行失敗とは扱わない。

#### SAVE MITAMA
Gui.exe上の現在の御魂入力内容を、御魂セット保存データとして保存する。

形式：

    SAVE MITAMA

Scenarioファイルでは保存先ファイルパスを指定しない。
保存先ファイルパスはScenario Runnerが生成する。

Scenario Runnerは、既存ファイルと衝突しない一意な保存先ファイルパスを生成し、
Gui.exeの通常の保存機能を使用して御魂セット保存データを保存する。

保存されるファイルの拡張子は `.mitama.json` とする。

本コマンドでは既存ファイルへの上書きを前提としない。
Scenario Runnerが一意な保存先を生成することにより、
通常のScenario実行ではGui.exeの上書き確認ダイアログが表示されない状態とする。

保存が正常に完了した場合、
Scenario Runnerは実際に保存したファイルパスを
現在のScenario実行状態として保持する。

保存したファイルパスは、
同一Scenario実行中の `LOAD SAVED MITAMA` から参照できる。

同一Scenario内で `SAVE MITAMA` が複数回正常に実行された場合、
`LOAD SAVED MITAMA` は最後に正常保存された御魂セットファイルを対象とする。

本コマンドはScenario Runner自身が御魂セットファイルを直接生成するものではない。
Gui.exeの通常の保存処理を経由して保存する。

保存先ファイルの具体的な命名規則、
保存ディレクトリ、
Scenario終了後の保存ファイル管理についてはScenario Runner側の責務とし、
Scenario Formatでは規定しない。

#### SAVE BUILD
Gui.exe上の現在の式神および御魂入力内容を、ビルド保存データとして保存する。

形式：

    SAVE BUILD

Scenarioファイルでは保存先ファイルパスを指定しない。
保存先ファイルパスはScenario Runnerが生成する。

Scenario Runnerは、既存ファイルと衝突しない一意な保存先ファイルパスを生成し、
Gui.exeの通常の保存機能を使用してビルド保存データを保存する。

保存されるファイルの拡張子は `.build.json` とする。

保存が正常に完了した場合、
Scenario Runnerは実際に保存したファイルパスを
現在のScenario実行状態として保持する。

保存したファイルパスは、
同一Scenario実行中の `LOAD SAVED BUILD` から参照できる。

同一Scenario内で `SAVE BUILD` が複数回正常に実行された場合、
`LOAD SAVED BUILD` は最後に正常保存されたビルド保存データを対象とする。

本コマンドはScenario Runner自身がビルド保存データを直接生成するものではない。
Gui.exeの通常の保存処理を経由して保存する。

#### SAVE SNAPSHOT
Gui.exe上の現在の計算結果を、計算結果スナップショットとして保存する。

比較上の役割として `BASE` または `TARGET` を指定する。

形式：

    SAVE SNAPSHOT BASE

または、

    SAVE SNAPSHOT TARGET

`BASE` はスナップショット比較における比較元、
`TARGET` は比較先を表す。

Scenarioファイルでは保存先ファイルパスを指定しない。
保存先ファイルパスはScenario Runnerが生成する。

Scenario Runnerは、既存ファイルと衝突しない一意な保存先ファイルパスを生成し、
Gui.exeの通常の保存機能を使用して計算結果スナップショットを保存する。

保存されるファイルの拡張子は `.snapshot.json` とする。

保存が正常に完了した場合、
Scenario Runnerは実際に保存したファイルパスを
指定された役割と対応付けて現在のScenario実行状態として保持する。

`SAVE SNAPSHOT BASE` で保存したファイルは比較元として保持し、
`SAVE SNAPSHOT TARGET` で保存したファイルは比較先として保持する。

同一Scenario内で同じ役割に対する `SAVE SNAPSHOT` が複数回正常に実行された場合、
その役割には最後に正常保存されたスナップショットファイルを使用する。

本コマンドはScenario Runner自身がスナップショットファイルを直接生成するものではない。
Gui.exeの通常の保存処理を経由して保存する。

スナップショット保存に必要な計算結果が存在しないなど、
Gui.exe側の保存条件を満たしていない場合は、
Gui.exeによるValidationまたは保存失敗をScenarioの実行結果として扱う。

#### LOAD SAVED MITAMA
同一Scenario実行中に `SAVE MITAMA` によって最後に正常保存された
御魂セットファイルをGui.exeへ読み込む。

形式：

    LOAD SAVED MITAMA

Scenarioファイルではファイルパスを指定しない。

読み込み対象のファイルパスは、
同一Scenario実行中に `SAVE MITAMA` が正常完了した際に
Scenario Runnerが保持した保存先ファイルパスを使用する。

本コマンドは、既存のテストデータを明示的なファイルパスから読み込む
`LOAD MITAMA "<ファイルパス>"` とは用途を分ける。

`LOAD MITAMA "<ファイルパス>"` は、
Scenarioファイルとともに配置された既存のテストデータなどを読み込む場合に使用する。

`LOAD SAVED MITAMA` は、
同一Scenario実行中にGui.exe自身の保存機能で生成したデータを
再読み込みする場合に使用する。

同一Scenario実行中に正常な `SAVE MITAMA` が一度も実行されていない場合は、
コマンドの実行失敗として扱う。

Scenario Runnerが保持している保存先ファイルが存在しない場合、
またはGui.exeで読み込むことができない場合も、
コマンドの実行失敗として扱う。

保存したファイルパスはScenario実行間で共有しない。
別のScenario実行で保存されたファイルを
`LOAD SAVED MITAMA` の読み込み対象として暗黙的に使用してはならない。

#### LOAD SAVED BUILD
同一Scenario実行中に `SAVE BUILD` によって最後に正常保存された
ビルド保存データをGui.exeへ読み込む。

形式：

    LOAD SAVED BUILD

Scenarioファイルではファイルパスを指定しない。

読み込み対象のファイルパスは、
同一Scenario実行中に `SAVE BUILD` が正常完了した際に
Scenario Runnerが保持した保存先ファイルパスを使用する。

本コマンドは、
同一Scenario実行中にGui.exe自身の保存機能で生成したビルド保存データを
再読み込みする場合に使用する。

同一Scenario実行中に正常な `SAVE BUILD` が一度も実行されていない場合は、
コマンドの実行失敗として扱う。

Scenario Runnerが保持している保存先ファイルが存在しない場合、
またはGui.exeで読み込むことができない場合も、
コマンドの実行失敗として扱う。

保存したファイルパスはScenario実行間で共有しない。

#### COMPARE SAVED SNAPSHOT
同一Scenario実行中に保存した比較元および比較先のスナップショットを、
Gui.exeのスナップショット比較機能を使用して比較する。

形式：

    COMPARE SAVED SNAPSHOT

比較元には `SAVE SNAPSHOT BASE` で最後に正常保存されたファイルを使用する。
比較先には `SAVE SNAPSHOT TARGET` で最後に正常保存されたファイルを使用する。

Scenarioファイルでは比較対象のファイルパスを指定しない。

本コマンドは、
同一Scenario実行中にGui.exe自身の保存機能で生成した
2つのスナップショットを比較する場合に使用する。

`SAVE SNAPSHOT BASE` または `SAVE SNAPSHOT TARGET` の
いずれかが正常に実行されていない場合は、
コマンドの実行失敗として扱う。

Scenario Runnerが保持している比較元または比較先のファイルが存在しない場合、
またはGui.exeで比較を実行できない場合も、
コマンドの実行失敗として扱う。

本コマンドは比較結果の確認を行わない。
比較結果を確認する場合は `CHECK SNAPSHOT COMPARISON` を使用する。

保存したスナップショットファイルパスはScenario実行間で共有しない。

### 確認

#### CHECK RARITY
Gui.exeのレアリティフィルタの現在の選択値が、指定した値と一致することを確認する。

形式：

    CHECK RARITY "<レアリティ>"

例：

    CHECK RARITY "SSR"

レアリティには `すべて`、`UR`、`SP`、`SSR`、`SR` のいずれかを指定する。
指定値は大文字小文字を区別する。定義外の値は構文エラーとして扱う。

Scenario Runnerはフィルタの現在の選択値を取得し、指定した値と文字列の完全一致で比較する。
本コマンドはフィルタを変更せず、式神候補一覧の内容も検証しない。

Gui.exeが起動していない、操作対象または選択値を取得できない、
あるいは現在値が期待値と一致しない場合は、コマンドの実行失敗として扱う。

#### CHECK SET EFFECT MODE
Gui.exeの現在のセット効果モードが、指定した値と一致することを確認する。

形式：

    CHECK SET EFFECT MODE <セット効果モード>

例：

    CHECK SET EFFECT MODE 2
    CHECK SET EFFECT MODE 6

セット効果モードには `2` または `6` を指定する。
それ以外の値、引数不足、不要な引数は構文エラーとして扱う。
引数の構文規則は `SEL SET EFFECT MODE` と同一とする。

Gui.exeの現在のセット効果モードを取得し、
指定された期待値と文字列の完全一致で比較する。
本コマンドはGui.exeのモードおよび入力内容を変更しない。
セット効果候補一覧や各入力欄の有効／無効状態は確認対象に含めない。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- MainFormを操作可能な状態で取得できない。
- 現在のセット効果モードを取得できない。
- 現在のセット効果モードを一意に特定できない。
- 現在のモードと期待値が一致しない。

#### CHECK SHIKIGAMI LIST
Gui.exeの式神選択候補一覧が、指定したレアリティに対応する式神データと過不足なく一致することを確認する。

形式：

    CHECK SHIKIGAMI LIST "<レアリティ>"

例：

    CHECK SHIKIGAMI LIST "SSR"

レアリティには `すべて`、`UR`、`SP`、`SSR`、`SR` のいずれかを指定する。
指定値は大文字小文字を区別する。定義外の値は構文エラーとして扱う。

Scenario Runnerは、Gui.exeが読み込み対象とする `ShikigamiData.csv` をGui.exeとは独立して読み込み、
指定したレアリティに該当する式神名を期待候補一覧として取得する。
`すべて` の場合は全レアリティを対象とする。

Gui.exeの式神選択ComboBoxから表示候補をすべて取得し、期待候補一覧と照合する。
比較では候補の順序を問わないが、式神名ごとの出現回数も含めて一致する必要がある。
式神名は文字列の完全一致で比較し、空白除去や正規化は行わない。

以下の場合はコマンドの実行失敗として扱う。

- Gui.exeが起動していない。
- 対象の `ShikigamiData.csv` を取得できない、または正常に読み込めない。
- 式神選択ComboBoxの候補一覧を取得できない。
- 期待候補一覧に対して、候補の不足、余分な候補、または重複数の不一致がある。

不一致の場合は期待件数、実際件数、不足候補、余分な候補を診断情報に出力する。
本コマンドはGui.exeのフィルタや式神の選択状態を変更しない。
フィルタ自体の現在値は `CHECK RARITY` で確認する。

本コマンドは、照合時点のCSVを期待値として使用する。
CSVの内容自体の正当性や、Gui.exeが以前に読み込んだデータとの一致は保証しない。
CSVを変更するScenarioでは、Gui.exe側のデータ再読み込みが完了してから使用する。

#### CHECK SHIKIGAMI SELECTION
Gui.exeの式神選択ComboBoxの現在の選択状態が、指定した期待値と一致することを確認する。

形式：

    CHECK SHIKIGAMI SELECTION "<式神名>"

または、

    CHECK SHIKIGAMI SELECTION NONE

例：

    CHECK SHIKIGAMI SELECTION "願紡縁結神"
    CHECK SHIKIGAMI SELECTION NONE

式神名を指定した場合は、現在選択されている式神の表示名と文字列の完全一致で比較する。
`NONE` を指定した場合は、式神が選択されていないことを確認する。
引用符なしの `NONE` は未選択状態を表す予約語とし、`"NONE"` は式神名として扱う。

Gui.exeが起動していない、式神選択ComboBoxの状態を取得できない、
または選択状態が期待値と一致しない場合は、コマンドの実行失敗として扱う。

本コマンドは式神の選択・選択解除を行わず、御魂入力や計算結果も変更しない。
既存の `CHECK CLEARED` と異なり、式神選択以外の入力状態は確認しない。

#### CHECK CALC DETAIL
計算結果詳細画面が表示され、
計算結果の詳細が正常に表示されていることを確認する。

形式：

    CHECK CALC DETAIL

少なくとも以下の項目を確認する。

- 計算結果詳細画面が表示されている。
- 御魂のみのステータス詳細が表示されている。
- 最終ステータス詳細が表示されている。

計算結果詳細画面が表示されていない場合、
または確認対象のステータス詳細が空の場合は、
コマンドの実行失敗として扱う。

本コマンドは計算結果詳細画面を閉じない。
確認後に画面を閉じる場合は `CLOSE CALC DETAIL` を使用する。

#### CHECK INPUT UNCHANGED
現在のMainFormの入力状態が、同一Scenario内で直近に正常終了した `CAPTURE INPUT` の基準値と一致することを確認する。

形式：

    CHECK INPUT UNCHANGED

引数は指定しない。
`CAPTURE INPUT` と同じ71項目を同じ順序・対応関係で読み取り、すべての項目を一対一で比較する。
セット効果モードも取得した論理値を文字列の完全一致で比較する。
他の70項目がすべて一致していても、セット効果モードが異なる場合は実行失敗とする。
いずれか一項目でも一致しない場合は、コマンドの実行失敗として扱う。

各項目は文字列の完全一致で比較する。
大小文字、全角・半角、空白、数値の表記などを区別し、トリミング、数値変換、正規化は行わない。
空文字列同士は一致として扱う。

以下の場合はコマンドの実行失敗として扱う。

- 同一Scenario内で `CAPTURE INPUT` が正常終了していない。
- Gui.exeが起動していない、またはMainFormを操作可能な状態で取得できない。
- 比較対象のUI要素または値を取得できない。
- 現在のセット効果モードを取得できない、または一意に特定できない。
- 現在値が保持値と一致しない項目が存在する。

比較に失敗した場合は、対象項目を特定できる名称（例：御魂スロット番号・サブスロット番号・ステータス種類/値、セット効果モード）と、期待値・現在値を判別できる診断情報を実行ログに出力する。
本コマンドは基準値を変更せず、Gui.exeの入力内容や計算結果を変更しない。
既存の `CHECK CLEARED` は入力がクリアされていることを確認するコマンドとして維持する。

#### CHECK CALC DETAIL UNCHANGED
現在表示されている計算結果詳細の内容が、同一Scenario内で直近に正常終了した `CAPTURE CALC DETAIL` の取得結果から変化していないことを確認する。

形式：

    CHECK CALC DETAIL UNCHANGED

引数は指定しない。
計算結果詳細画面は事前に表示されている必要がある。
本コマンドは詳細画面を自動的に開閉せず、表示されるまでの待機には既存の詳細画面取得処理を使用する。

御魂のみのステータス詳細と最終ステータス詳細をそれぞれ取得し、保持した対応項目の文字列と比較する。
両方とも一致した場合のみ成功とし、どちらか一方でも不一致なら失敗とする。
比較は大文字・小文字、全角・半角、空白、改行、表示順、数値の書式を区別する文字列の完全一致とする。
前後の空白除去、改行の正規化、数値への変換などは行わない。

以下の場合はコマンドの実行失敗として扱う。

- 同一Scenario内で `CAPTURE CALC DETAIL` が正常終了していない。
- Gui.exeが起動していない。
- 所定の待機時間内に計算結果詳細画面を取得できない。
- 御魂のみのステータス詳細または最終ステータス詳細を取得できない。
- 取得したいずれかの詳細文字列が空、または空白文字のみである。
- 取得した詳細文字列のいずれかが保持値と一致しない。

本コマンドは保持した基準値を変更しない。
比較に失敗した場合は、不一致項目と差分位置など、原因の特定に必要な情報を実行ログに出力する。
本コマンドが確認するのはGuiに表示された詳細文字列の一致であり、内部の計算結果DTOやオブジェクト同一性ではない。
既存の `CHECK CALC DETAIL` は詳細画面と非空表示の確認に限定し、従来の意味を変更しない。

#### CHECK SAVEDATA LEVEL
Gui.exeの現在の入力状態および計算状態に応じて、
利用可能なSaveData保存レベルが期待値と一致することを確認する。

形式：

    CHECK SAVEDATA LEVEL <保存レベル>

保存レベルには以下のいずれかを指定する。

    NONE
    MITAMA
    BUILD
    SNAPSHOT

各保存レベルの意味は以下とする。

- `NONE`
  - SaveDataを保存できない状態である。
  - Gui.exeの保存操作が利用できないことを確認する。

- `MITAMA`
  - 御魂セット保存データのみ保存可能な状態である。
  - 御魂セット保存データを選択できることを確認する。
  - ビルド保存データおよび計算結果スナップショットは選択できないことを確認する。

- `BUILD`
  - 御魂セット保存データおよびビルド保存データを保存可能な状態である。
  - 御魂セット保存データおよびビルド保存データを選択できることを確認する。
  - 計算結果スナップショットは選択できないことを確認する。

- `SNAPSHOT`
  - 御魂セット保存データ、ビルド保存データおよび
    計算結果スナップショットを保存可能な状態である。
  - すべての保存形式を選択できることを確認する。

本コマンドはSaveDataの保存を実行しない。

保存操作が利用可能な状態を確認する場合、
Scenario RunnerはGui.exeの通常の保存機能を使用して
現在選択可能な保存形式を確認する。

確認のために保存画面を開いた場合は、
保存を実行せずに確認後の画面を閉じる。

本コマンドによって、
Gui.exeの入力内容、計算結果または保存ファイルを変更してはならない。

期待した保存レベルと実際の保存状態が一致しない場合は、
コマンドの実行失敗として扱う。

計算結果スナップショットを保存可能な状態から、
式神または御魂入力を変更して計算結果が最新の入力状態と一致しなくなった場合は、
計算結果スナップショットを保存可能な状態とは扱わない。

例えば、式神が選択され御魂が入力されている場合は、
計算後に入力内容を変更すると保存レベルは `SNAPSHOT` から `BUILD` へ戻る。

#### CHECK CLEARED
Gui.exeの入力内容および計算結果がクリアされ、
起動直後と同等の入力状態になっていることを確認する。

形式：

    CHECK CLEARED

少なくとも以下の項目がクリアされていることを確認する。

- 式神選択
- 各御魂スロットのメインステータス
- 各御魂スロットのメインステータス値
- 各御魂スロットのサブステータス種類
- 各御魂スロットのサブステータス値
- セット効果の全3枠
- 固有効果の全6枠
- セット効果モードが2セット効果であること
- 御魂のみの計算結果
- 最終ステータスの計算結果

6セット効果モードが選択されている場合は、
ほかの入力内容がすべてクリアされていても実行失敗とする。

本コマンドは `CLEAR` の実行結果を確認する試験で使用する。
`CHECK CLEARED` 自体はGui.exeの入力内容を変更しない。

## 11. 実行順序
Scenario Runnerは `START` から `END` までのコマンドを上から順番に実行する。

例：

    START
    OPEN GUI
    SEL SHIKIGAMI "願紡縁結神"
    CALC
    CHECK CALC
    CLOSE GUI
    END

各コマンドは、原則として直前のコマンドが正常に完了した後に実行する。

### 11.1 待機処理の期限

共通待機基盤を使用する待機処理では、単調増加する時刻を基準として
待機期限を管理する。

待機期限は、新たな探索・状態確認を開始できる期限であり、
開始済みの同期処理を強制終了する期限ではない。

- 待機時間には、探索、状態確認、Sleepおよびその他の処理に
  要した実経過時間を含める。
- 待機期限に達した場合、新たな試行を開始しない。
- 待機期限内に開始した試行については、その完了結果を評価する。
- 開始済みの試行によって成立条件が確認された場合は、
  試行完了時に待機期限を超過していても成功として扱う。
- 成立条件が確認されず、待機期限に達した場合は、
  各コマンドで定義された失敗処理を行う。

本待機制御は、同期UI Automation呼び出し等に対する
強制終了やキャンセルを提供するものではない。

待機処理の再試行によって、GUI操作コマンド自体を自動的に
再実行することはない。

各コマンドの成立条件、失敗条件およびDSLの構文は変更しない。

## 12. 実行失敗
コマンドの実行に失敗した場合、その時点でScenarioを失敗とする。
`CHECK` の条件を満たさなかった場合もScenarioを失敗とする。

失敗時には少なくとも以下の情報を実行ログへ出力する。

- Scenarioファイル名
- 行番号
- 実行コマンド
- エラー内容

例：

    [05] OPEN GUI                         PASS
    [08] SEL SHIKIGAMI "願紡縁結神"      PASS
    [10] CALC                             PASS
    [11] CHECK CALC                       FAIL
    Scenario failed at line 11.
    Calculation result was not displayed.

## 13. 行番号
Scenario Runnerは元のScenarioファイル上の行番号を保持する。
コメント行および空行も行番号の計算対象とする。

これにより、実行ログに表示された行番号からScenarioファイル上の該当箇所を直接確認できる。

## 14. 構文チェック
Scenario RunnerはScenarioの実行開始前にScenarioファイル全体を解析し、構文チェックを行う。
構文エラーが存在する場合、Scenarioを実行してはならない。

構文チェックはScenarioParserによる構文解析と、
ScenarioValidatorによる静的な妥当性検証によって構成する。

少なくとも以下を構文エラーとして検出する。

- `START` が存在しない。
- `END` が存在しない。
- `START` が複数存在する。
- `END` が複数存在する。
- `START` より前に実行コマンドが存在する。
- `END` より後に実行コマンドが存在する。
- `END` が `START` より前に存在する。
- 未定義のコマンドが存在する。
- 必須引数が不足している。
- 不要な引数が指定されている。
- ダブルクォーテーションが閉じられていない。
- 定義されていないTARGETが指定されている。

### 14.1 検証規則の共通化

GUI版のScenario読み込み・編集時の検証、
CLI版のScenario実行前の検証および検証専用モードでは、
共通のScenarioParserとScenarioValidatorを使用する。

利用形態ごとに独立した構文チェック規則を定義してはならない。

### 14.2 エラーの報告

構文チェックでは、Scenarioファイル単位で最初に検出されたエラーを報告する。

エラーの報告には、対象Scenarioファイルを識別できる情報と、
検出されたエラーの理由を含める。

該当行を特定できるエラーには、
元のScenarioファイル上の行番号を含める。

STARTまたはENDの欠落等、特定の行に対応しないエラーについては、
行番号を要求しない。

例：

    InvalidScenario.scenario
    Unknown command at line 8: CALCULATE

### 14.3 静的検証と実行時検証の分離

構文チェックでは、コマンドの構文、引数の個数、
引用符および定義済みの引数制約等を検証する。

以下は構文チェックの対象外とする。

- 式神名や御魂ステータス等の実行環境上での存在確認。
- Scenarioから参照する外部テストデータの存在および内容の検証。
- Gui.exeの起動および操作の成否。
- コマンド実行時の状態遷移および前提条件の成立。
- 計算結果およびCHECKコマンドの実行結果。

構文チェックの成功は、Scenarioの実行成功を保証しない。

### 14.4 検証専用モード

CLI版ではScenarioを実行せずに構文チェックのみを行う機能を提供する。

単一Scenarioファイルの検証と、
指定ディレクトリ内のScenarioファイルの一括検証に対応する。

CLIの起動オプション、終了コードおよび出力形式については、
[Scenario Runner Batch 実行・分析仕様](ScenarioBatchExecution.md)を参照する。

## 15. ScenarioとRunner設定の分離
Scenarioファイルには試験手順そのものだけを記述する。
人間が実行状況を確認するための待機時間や、デバッグ目的のRunner動作はScenarioの試験内容には含めない。

そのため、Version 1では以下のようなコマンドをScenario Formatには定義しない。

    WAIT 500
    WATCH
    KEEP_OPEN_ON_FAILURE

これらに相当する機能はScenario Runnerアプリ側の実行設定として提供する。

例：

    Execution Speed
        Fast
        Watch

    Keep Gui.exe open on failure
        On / Off

これにより、Scenarioファイルに記述された試験内容と、
Scenarioをどのように実行・観察するかを分離する。

## 16. 実行ログ
Scenario RunnerはScenario実行中の状態をアプリ上のログ表示領域へ出力する。

各実行コマンドについて、
Scenarioファイル上の行番号、コマンド、実行結果を表示する。

例：

    Scenario: BasicCalculation.scenario
    ========== START ==========
    [05] OPEN GUI                         PASS
    [08] SEL SHIKIGAMI "願紡縁結神"      PASS
    [11] LOAD MITAMA "Valid.mitama.json" PASS
    [13] CALC                             PASS
    [14] CHECK CALC                       PASS
    [16] CLOSE GUI                        PASS
    =========== END ===========
    Scenario Result : PASS
    Passed          : 6
    Failed          : 0
    Elapsed         : 4.21 sec

実行失敗時は失敗したコマンドおよび理由を表示する。

## 17. 実装対象一覧

### 17.1 Version 1 実装対象
Version 1では以下の予約語およびコマンドを実装対象とする。

    START
    END
    LAUNCH GUI
    OPEN GUI
    CLOSE GUI
    CLOSE DIALOG
    SEL SHIKIGAMI "<式神名>"
    EQUIP MITAMA MAIN <御魂スロット番号> "<ステータス種類>"
    EQUIP MITAMA SUB <御魂スロット番号> <サブスロット番号> ["<ステータス種類>"] ["<値>"]
    EQUIP MITAMA SET <番号> "<ステータス種類>"
    EQUIP MITAMA UNIQUE <番号> "<ステータス種類>"
    LOAD MITAMA "<ファイルパス>"
    COMPARE SNAPSHOT "<比較元ファイルパス>" "<比較先ファイルパス>"
    CALC
    CLEAR
    RELOAD SHIKIGAMI
    BREAK SHIKIGAMI HEADER
    REMOVE SHIKIGAMI "<式神名>"
    CREATE SHIKIGAMI BACKUP
    RECOVER SHIKIGAMI BROKEN
    RECOVER SHIKIGAMI BACKUP
    WAIT SHIKIGAMI AUTO REPAIR
    CHECK CALC
    CHECK SHIKIGAMI
    CHECK DIALOG "<メッセージ>"
    CHECK SNAPSHOT COMPARISON "<ステータス名>" "<期待差分>"

### 17.2 Version 2 実装対象
Version 2では、Version 1の実装対象に加えて以下のコマンドを実装対象とする。

    CHECK CLEARED
    CLEAR SHIKIGAMI
    OPEN CALC DETAIL
    CHECK CALC DETAIL
    CAPTURE CALC DETAIL
    CAPTURE INPUT
    CHECK CALC DETAIL UNCHANGED
    CHECK INPUT UNCHANGED
    CLOSE CALC DETAIL
    CHECK SAVEDATA LEVEL <保存レベル>
    SAVE MITAMA
    SAVE BUILD
    SAVE SNAPSHOT BASE
    SAVE SNAPSHOT TARGET
    LOAD BUILD "<ファイルパス>"
    TRY LOAD MITAMA "<ファイルパス>"
    TRY LOAD BUILD "<ファイルパス>"
    LOAD SAVED MITAMA
    LOAD SAVED BUILD
    COMPARE SAVED SNAPSHOT
    OPEN SHIKIGAMI REGISTER
    REGISTER SHIKIGAMI "<ファイルパス>"
    OPEN SHIKIGAMI EDIT
    EDIT SHIKIGAMI "<ファイルパス>"
    OPEN CLEAR DIALOG
    CONFIRM DIALOG
    CANCEL DIALOG
    SEL RARITY "<レアリティ>"
    CHECK RARITY "<レアリティ>"
    SEL SET EFFECT MODE <セット効果モード>
    CHECK SET EFFECT MODE <セット効果モード>
    CHECK SHIKIGAMI LIST "<レアリティ>"
    CHECK SHIKIGAMI SELECTION "<式神名>"
    CHECK SHIKIGAMI SELECTION NONE

新しいコマンドは、実際のScenarioを作成する上で必要になった時点で追加する。

Version 2の段階では、
条件分岐、ループ、ユーザー定義変数、関数、ジャンプなどの
汎用プログラミング機能は実装しない。

保存系コマンドによって生成されたファイルパスは
Scenario RunnerがScenario実行状態として管理する。

Scenarioファイルでは、
Scenario実行中に生成される保存ファイルの具体的なパスを
変数などとして直接参照しない。

## 18. 記述例

### 18.1 基本計算試験

    # 基本計算試験
    # 式神を選択し、御魂セットを読み込んだ状態で
    # 正常に計算できることを確認する。

    START

    OPEN GUI

    # 対象式神を選択
    SEL SHIKIGAMI "願紡縁結神"

    # 正常な御魂セットを読み込む
    LOAD MITAMA "TestData/Valid.mitama.json"

    # 計算を実行
    CALC

    # 計算結果が正常に表示されること
    CHECK CALC

    CLOSE GUI

    END

### 18.2 式神データ自動修復試験

    # 式神データ自動修復試験
    # ShikigamiData.csvのヘッダーが破損している状態から
    # 正常な式神データへ自動修復できることを確認する。

    START

    # Gui.exe起動前に式神データを破損させる
    BREAK SHIKIGAMI HEADER

    LAUNCH GUI

    # 破損検出時のダイアログを確認
    CHECK DIALOG "式神データファイルの形式が正しくありません。"
    CLOSE DIALOG

    # Brokenへの退避とShikigamiData.csvの再生成完了を待つ
    WAIT SHIKIGAMI AUTO REPAIR

    # 自動修復後の式神データが正常であること
    RELOAD SHIKIGAMI
    CHECK SHIKIGAMI

    CLOSE GUI

    END

### 18.3 御魂入力による計算試験

    # 御魂をGui.exe上で入力し、
    # 正常に計算できることを確認する。

    START

    OPEN GUI

    # 対象式神を選択
    SEL SHIKIGAMI "願紡縁結神"

    # 1番御魂を入力
    EQUIP MITAMA MAIN 1 "攻撃力"
    EQUIP MITAMA SUB 1 1 "追加攻撃力" "5"
    EQUIP MITAMA SUB 1 2 "追加HP" "3"
    EQUIP MITAMA SUB 1 3 "会心率" "3"

    # 計算を実行
    CALC

    # 計算結果が正常に表示されること
    CHECK CALC

    CLOSE GUI

    END

### 18.4 入力クリア試験

    # 式神および御魂を入力して計算した後、
    # CLEARによって入力内容および計算結果が
    # 起動直後と同等の状態へ戻ることを確認する。

    START

    OPEN GUI

    # 対象式神を選択
    SEL SHIKIGAMI "願紡縁結神"

    # 正常な御魂セットを読み込む
    LOAD MITAMA "TestData/Valid.mitama.json"

    # 計算を実行
    CALC
    CHECK CALC

    # 入力内容と計算結果をクリア
    CLEAR

    # クリア後の状態を確認
    CHECK CLEARED

    CLOSE GUI

    END

### 18.5 御魂セット保存・再読込試験

    # Gui.exe上で入力した御魂セットを保存し、
    # 入力内容をクリアした後、
    # 同一Scenario内で保存した御魂セットを再読み込みして
    # 正常に計算できることを確認する。

    START

    OPEN GUI

    # 対象式神を選択
    SEL SHIKIGAMI "願紡縁結神"

    # 御魂を入力
    EQUIP MITAMA MAIN 1 "攻撃力"
    EQUIP MITAMA SUB 1 1 "追加攻撃力" "5"
    EQUIP MITAMA SUB 1 2 "追加HP" "3"
    EQUIP MITAMA SUB 1 3 "会心率" "3"

    # Gui.exeの通常の保存機能を使用して御魂セットを保存
    SAVE MITAMA

    # 入力内容をクリア
    CLEAR
    CHECK CLEARED

    # 同一Scenario内で保存した御魂セットを再読み込み
    LOAD SAVED MITAMA

    # 再読み込み後の状態で計算を実行
    CALC
    CHECK CALC

    CLOSE GUI

    END

### 18.6 ビルド保存・再読込試験

    # 式神と御魂の組み合わせをビルド保存データとして保存し、
    # 入力内容をクリアした後、
    # 同一Scenario内で保存したビルドを再読み込みして
    # 正常に計算できることを確認する。

    START

    OPEN GUI

    SEL SHIKIGAMI "願紡縁結神"

    LOAD MITAMA "TestData/Valid.mitama.json"

    # 現在の式神と御魂をビルドとして保存
    SAVE BUILD

    CLEAR
    CHECK CLEARED

    # 同一Scenario内で保存したビルドを再読み込み
    LOAD SAVED BUILD

    CALC
    CHECK CALC

    CLOSE GUI

    END

### 18.7 スナップショット保存・比較試験

    # 計算結果を比較元Snapshotとして保存した後、
    # 御魂入力を変更して再計算し、
    # 変更後の計算結果を比較先Snapshotとして保存する。
    # 同一Scenario内で生成した2つのSnapshotを比較し、
    # 期待した差分が表示されることを確認する。

    START

    OPEN GUI

    # 対象式神を選択
    SEL SHIKIGAMI "願紡縁結神"

    # 正常な御魂セットを読み込む
    LOAD MITAMA "TestData/Valid.mitama.json"

    # 比較元となる計算結果を作成
    CALC
    CHECK CALC

    # 比較元Snapshotを保存
    SAVE SNAPSHOT BASE

    # 御魂入力を変更
    EQUIP MITAMA SUB 2 1 "効果抵抗" "5"

    # 変更後の計算結果を作成
    CALC
    CHECK CALC

    # 比較先Snapshotを保存
    SAVE SNAPSHOT TARGET

    # 同一Scenario内で保存した2つのSnapshotを比較
    COMPARE SAVED SNAPSHOT

    # 比較結果を確認
    CHECK SNAPSHOT COMPARISON "効果抵抗" "+5"

    CLOSE DIALOG
    CLOSE GUI

    END

### 18.8 計算結果詳細表示試験

    # 計算後に計算結果詳細画面を開き、
    # 詳細ステータスが正常に表示されることを確認する。

    START

    OPEN GUI

    # 対象式神を選択
    SEL SHIKIGAMI "願紡縁結神"

    # 正常な御魂セットを読み込む
    LOAD MITAMA "TestData/Valid.mitama.json"

    # 計算結果を作成
    CALC
    CHECK CALC

    # 計算結果詳細画面を開く
    OPEN CALC DETAIL

    # 詳細ステータスが正常に表示されていることを確認する
    CHECK CALC DETAIL

    # 計算結果詳細画面を閉じる
    CLOSE CALC DETAIL

    CLOSE GUI

    END

### 18.9 SaveData保存レベル確認試験

    # Gui.exeの入力状態および計算状態に応じて、
    # 利用可能なSaveData保存レベルが
    # NONE、MITAMA、BUILD、SNAPSHOTの順に変化することを確認する。

    START

    OPEN GUI

    # 起動直後は御魂が入力されていないため保存できない
    CHECK SAVEDATA LEVEL NONE

    # 御魂セットのみを入力すると、
    # 御魂セット保存データのみ保存可能になる
    LOAD MITAMA "TestData/Valid.mitama.json"
    CHECK SAVEDATA LEVEL MITAMA

    # 式神を選択すると、
    # ビルド保存データまで保存可能になる
    SEL SHIKIGAMI "願紡縁結神"
    CHECK SAVEDATA LEVEL BUILD

    # 計算を実行すると、
    # 計算結果スナップショットまで保存可能になる
    CALC
    CHECK CALC
    CHECK SAVEDATA LEVEL SNAPSHOT

    CLOSE GUI

    END

### 18.10 式神レアリティフィルタ確認試験

    # レアリティフィルタの選択状態と式神候補一覧を確認する。

    START

    OPEN GUI

    CHECK RARITY "すべて"
    CHECK SHIKIGAMI LIST "すべて"
    CHECK SHIKIGAMI SELECTION NONE

    SEL SHIKIGAMI "願紡縁結神"
    CHECK SHIKIGAMI SELECTION "願紡縁結神"

    SEL RARITY "SSR"
    CHECK RARITY "SSR"
    CHECK SHIKIGAMI LIST "SSR"

    SEL RARITY "SP"
    CHECK RARITY "SP"
    CHECK SHIKIGAMI LIST "SP"

    SEL RARITY "すべて"
    CHECK RARITY "すべて"
    CHECK SHIKIGAMI LIST "すべて"

    CLOSE GUI

    END

選択解除・選択維持の確認は、対象式神のレアリティと
フィルタの組み合わせを確定したScenarioで `CHECK SHIKIGAMI SELECTION` を使用する。

### 18.11 セット効果モード切替試験

    # セット効果モードの選択と
    # CLEAR後の初期状態への復帰を確認する。

    START

    OPEN GUI

    # 起動直後は2セット効果
    CHECK SET EFFECT MODE 2

    # 6セット効果へ切り替える
    SEL SET EFFECT MODE 6
    CHECK SET EFFECT MODE 6

    # 6セット効果の素早さを選択する
    EQUIP MITAMA SET 1 "素早さ"

    # 2セット効果へ切り替える
    SEL SET EFFECT MODE 2
    CHECK SET EFFECT MODE 2

    # 再度6セット効果を選択する
    SEL SET EFFECT MODE 6
    CHECK SET EFFECT MODE 6

    # 現在の入力状態を取得する
    CAPTURE INPUT

    # CLEARをキャンセルする
    OPEN CLEAR DIALOG
    CANCEL DIALOG
    CHECK INPUT UNCHANGED

    # 入力クリア後の状態を確認する
    CLEAR
    CHECK SET EFFECT MODE 2
    CHECK CLEARED

    CLOSE GUI

    END

## 19. 改訂履歴
| Version | Date | 内容 |
|---|---|---|
| 1.0 | 2026-08-17 | 初版作成。Scenarioファイルの基本構造、コメント、キーワード、Version 1実装コマンド、構文チェック、実行ログ等の仕様を定義。 |
| 1.1 | 2026-08-22 | Scenario内で指定する外部テストデータのパス解決規則を追加。相対パスはScenarioファイルの配置ディレクトリを基準とし、絶対パスも許可する仕様を定義。`CHECK DIALOG` コマンドを追加。 |
| 1.2 | 2026-08-22 | 式神データ復旧試験用に、`ShikigamiData.csv` から指定した式神データを削除する `REMOVE SHIKIGAMI` コマンドを追加。 |
| 1.3 | 2026-08-23 | コマンド定義をカテゴリ別に再構成し、`CHECK` コマンドをVersion 1コマンドへ統合。モーダルダイアログを閉じる `CLOSE DIALOG` コマンドを追加。 |
| 1.4 | 2026-08-23 | 式神データ復旧試験用に、Gui.exeの通常の式神データ更新処理を経由してBackupデータを生成する `CREATE SHIKIGAMI BACKUP` コマンド、およびScenario内で生成されたBrokenまたはBackupデータから式神データを復旧する `RECOVER SHIKIGAMI` コマンドを追加。 |
| 1.5 | 2026-08-28 | 式神データ自動修復処理との同期用に、Brokenデータへの退避およびShikigamiData.csvの再生成が完了するまで待機する `WAIT SHIKIGAMI AUTO REPAIR` コマンドを追加。 |
| 1.6 | 2026-08-29 | Gui.exeのメインウィンドウが操作可能になるまで待機せず、プロセス起動のみを行う `LAUNCH GUI` コマンドを追加。起動途中に表示されるモーダルダイアログを確認する試験で使用する。 |
| 1.7 | 2026-08-30 | Gui.exe上で御魂のメインステータス、サブステータス、2セット効果、固有効果を入力する `EQUIP MITAMA` コマンドを追加。サブステータスではGui.exe側のValidation試験を可能とするため、ステータス種類と値をそれぞれ独立して省略可能とした。 |
| 1.8 | 2026-09-06 | Gui.exeのスナップショット比較機能を使用して、指定した2つのスナップショットファイルを比較する `COMPARE SNAPSHOT` コマンドを追加。 |
| 1.9 | 2026-09-06 | スナップショット比較結果の指定ステータスについて、期待差分と一致することを確認する `CHECK SNAPSHOT COMPARISON` コマンドを追加。 |
| 2.0 | 2026-09-20 | `CHECK CLEARED` コマンドを追加。実装対象一覧をVersion別に整理し、Version 2実装対象として定義。入力クリア試験の記述例を追加。 |
| 2.1 | 2026-09-20 | Gui.exeの通常の保存処理を使用する `SAVE MITAMA`、`SAVE BUILD`、`SAVE SNAPSHOT BASE`、`SAVE SNAPSHOT TARGET` と、同一Scenario内で保存したデータを利用する `LOAD SAVED MITAMA`、`LOAD SAVED BUILD`、`COMPARE SAVED SNAPSHOT` をVersion 2実装対象として追加。保存ファイルパスをScenario Runnerが管理する仕様を定義。 |
| 2.2 | 2026-09-22 | 式神選択のみを解除し、御魂入力を保持する `CLEAR SHIKIGAMI` コマンドをVersion 2実装対象として追加。 |
| 2.3 | 2026-09-22 | 計算結果詳細画面を操作・確認する `OPEN CALC DETAIL`、`CHECK CALC DETAIL`、`CLOSE CALC DETAIL` コマンドをVersion 2実装対象として追加。計算結果詳細表示試験の記述例を追加。 |
| 2.4 | 2026-09-22 | Gui.exeの現在のSaveData保存可能状態を `NONE`、`MITAMA`、`BUILD`、`SNAPSHOT` の4段階で確認する `CHECK SAVEDATA LEVEL` コマンドをVersion 2実装対象として追加。SaveData保存レベル確認試験の記述例を追加。 |
| 2.5 | 2026-09-27 | `CHECK SHIKIGAMI` について、モーダルダイアログが表示されておらず、式神選択で利用可能な式神データが存在することを確認する仕様を明確化。 |
| 2.6 | 2026-10-02 | Gui.exeの式神登録・編集機能を操作する `OPEN SHIKIGAMI REGISTER`、`REGISTER SHIKIGAMI`、`OPEN SHIKIGAMI EDIT`、`EDIT SHIKIGAMI` コマンドをVersion 2実装対象として追加。登録・編集に使用する1体分の式神入力データをJSON形式で定義。 |
| 2.7 | 2026-10-14 | `OPEN CLEAR DIALOG`、`CONFIRM DIALOG`、`CANCEL DIALOG` をVersion 2実装対象として追加。ダイアログの確定・取消の意味、操作対象の選択、単独実行時の失敗条件、終了待機、既存 `CLEAR` / `CLOSE DIALOG` との互換性を定義。 |
| 2.8 | 2026-10-15 | `CAPTURE CALC DETAIL`、`CHECK CALC DETAIL UNCHANGED` をVersion 2実装対象として追加。表示文字列の取得・完全一致比較、取得値のScenario単位の寿命、再取得時の上書き、失敗条件、既存 `CHECK CALC DETAIL` との責務分離を定義。 |
| 2.9 | 2026-10-17 | `CAPTURE INPUT`、`CHECK INPUT UNCHANGED` をVersion 2実装対象として追加。MainFormの入力70項目の取得・完全一致比較、Scenario単位の保持、再取得時の一括更新、失敗条件、既存の計算結果・クリア確認コマンドとの責務分離を定義。 |
| 2.10 | 2026-10-17 | `LOAD BUILD`、`TRY LOAD MITAMA`、`TRY LOAD BUILD` をVersion 2実装対象として追加。ビルド保存データの読み込み完了を待機する操作と、御魂セット・ビルド保存データの読み込み結果を待たない試行操作を定義。 |
| 2.11 | 2026-11-01 | 式神レアリティフィルタ試験用に `SEL RARITY`、`CHECK RARITY`、`CHECK SHIKIGAMI LIST`、`CHECK SHIKIGAMI SELECTION` をVersion 2実装対象として追加。フィルタ操作と確認を分離し、CSVを基準とする候補一覧照合および式神選択状態の確認を定義。 |
| 2.12 | 2026-12-04 | `SEL SET EFFECT MODE`、`CHECK SET EFFECT MODE` を追加し、`EQUIP MITAMA SET` / `UNIQUE` をモード対応に更新。`CAPTURE INPUT` / `CHECK INPUT UNCHANGED` の取得・比較対象を71項目へ拡張。`CLEAR` / `CHECK CLEARED` のセット効果モード対応を定義し、セット効果モード切替試験の記述例を追加。 |
| 2.13 | 2026-12-06 | 構文チェックの共通化、エラー報告単位、静的検証と実行時検証の責務分離、およびCLI検証専用モードを定義。DSLコマンドの追加・変更は行わない。 |
| 2.14 | 2026-12-28 | 共通待機基盤における待機期限、開始済み試行の結果評価および期限超過時の扱いを明確化。DSLコマンドの追加・変更は行わない。 |
