---
name: shikigami-app-domain
description: ShikigamiStatusCalculatorのShikigamiAppに関するドメイン知識、アーキテクチャ、設計上の制約および関連資料の参照方法を提供する。式神、御魂、ステータス計算、Gui、Gateway、Core、SaveDataに関する仕様調査、機能追加、リファクタリング、テスト設計時に使用する。
---

# ShikigamiAppのドメイン知識と開発指針

## 目的

ShikigamiApp固有のドメイン知識と設計上の前提を把握し、
機能追加や既存実装の変更を適切な責務の範囲で行う。

本Skillは仕様書やソースコードを置き換えるものではなく、
必要な知識と調査対象へ到達するための入口として使用する。

個別の機能追加計画、開発進捗、未確定の将来仕様は管理しない。

## アプリケーションの概要

ShikigamiAppは、ゲーム「陰陽師 本格幻想RPG」の
式神と御魂の情報を入力し、最終ステータスを計算する
Windows向けデスクトップアプリケーションである。

主な機能は以下のとおり。

- 式神の選択と基礎ステータスの表示
- 御魂のメインステータス、サブステータスの入力
- 御魂のセット効果、固有効果の入力
- 御魂による加算ステータスおよび最終ステータスの計算
- 計算条件の保存・読込
- 計算結果のSnapshot保存・比較
- 式神マスターデータの登録・編集・復旧

実際のゲームの戦闘シミュレーションを目的とした
アプリケーションではない。

## ドメイン知識

### 式神

式神（Shikigami）はゲーム内のキャラクターを表す。

式神ごとに名前、レアリティ、基礎ステータスを持つ。

式神のマスターデータは `Data/ShikigamiData.csv` を
起点として確認する。

式神の選択状態、レアリティによる絞り込み状態、
マスターデータの保持状態を混同しない。

### ステータス

主なステータスは以下のとおり。

| ゲーム内の名称 | 識別子 |
|---|---|
| 攻撃力 | Attack |
| HP | Hp |
| 防御力 | Defense |
| 素早さ | Speed |
| 会心率 | CriticalRate |
| 会心DMG | CriticalDamage |
| 効果命中 | EffectHit |
| 効果抵抗 | EffectResist |
| 追加攻撃力 | AdditionalAttackRate |
| 追加HP | AdditionalHpRate |
| 追加防御力 | AdditionalDefenseRate |

攻撃力、HP、防御力には、固定値による加算と
基礎ステータスに対する割合値による加算が存在する。

固定値と割合値は異なるステータス種別として扱う。

割合値は、15%を15.0として保持する形式である。
0.15として保持する形式と混同しない。

`StatType`、`StatValue`、`Status`などの具体的な定義は
各レイヤーの現行実装を確認する。

表示文字列と内部のステータス種別は区別する。

### 御魂

御魂（Mitama）は式神に装備するアイテムを表す。

御魂には1番から6番までの装備位置がある。

各御魂は以下の情報を持つ。

- メインステータス
- 最大4個のサブステータス

メインステータスの選択可能な種類は装備位置によって異なる。

- 1番：攻撃力の固定値
- 3番：防御力の固定値
- 5番：HPの固定値
- 2番、4番、6番：装備位置に応じた選択候補

具体的な選択候補、数値、入力制約はGuiの現行実装を
確認する。

ゲーム内の御魂仕様と、アプリケーションが現在対応している
入力仕様を混同しない。

### セット効果と固有効果

セット効果（SetEffect）と固有効果（UniqueEffect）は、
御魂個体のメインステータス、サブステータスとは
別に扱う追加の効果である。

セット効果は、御魂の組み合わせに応じて発生する効果を表す。

固有効果は、特定の御魂が持つ追加ステータス効果を表す。

ゲーム内で発生するすべての特殊効果や戦闘中の効果を
ステータス計算の対象として扱うわけではない。

対応する効果の種類、個数、効果値、組み合わせ制約は
現行実装と対象機能の要求仕様を確認する。

入力可能な効果の定義、UI上の選択候補、
計算用の数値解決、入力検証の整合性に注意する。

### ステータス計算

御魂による加算ステータスの集計と、
式神の最終ステータスの計算は区別する。

主な計算処理の参照先は以下のとおり。

- `Core/Mitama/MitamaCalculator.cpp`
- `Core/Status/StatusCalculator.cpp`

攻撃力、HP、防御力の最終値は、
それぞれ以下の形式で計算する。

    最終値 = 基礎値 + 固定加算値 + 基礎値 * 割合加算値 / 100

素早さ、会心率、会心DMG、効果命中、効果抵抗は、
基礎値に御魂による加算値を加える。

具体的な計算対象や処理順序は現行実装を確認する。

表示用の丸め処理と内部計算精度を混同しない。

式神を選択しない状態で御魂のみを計算する場合も考慮する。

## アーキテクチャ

ShikigamiAppの主な構成は以下のとおり。

    Gui (C# / WinForms / .NET Framework 4.8)
      |
    Gateway (C++/CLI)
      |
    Core (Native C++)

SaveDataはGuiから利用する永続化のためのプロジェクトである。

### Gui

`Gui/` は以下の責務を持つ。

- ユーザー入力の受付
- 入力状態の管理
- 入力値の検証
- 表示文字列と入力値の解決
- 計算用DTOへの変換
- Gatewayの呼び出し
- 計算結果の表示と保持状態の管理
- SaveDataとの連携

MainFormに個別の機能の詳細処理を集中させない。

主な配置と責務は以下のとおり。

| ディレクトリ | 主な責務 |
|---|---|
| Form/ | フォームとイベント処理 |
| Form/Applicator/ | モデルのUIへの適用 |
| Function/ | 機能単位の処理と処理の組み立て |
| Operator/ | UI操作、入力状態の取得など |
| Factory/ | モデルなどの生成 |
| Converter/ | モデル間、DTO間の変換 |
| Resolver/ | 入力情報から必要な値を解決 |
| Formatter/ | 表示用の整形 |
| Validation/ | 入力やモデルの検証 |
| Definition/ | 共通定義 |
| ControlSet/ | 関連するUIコントロールの集合 |
| Model/ | Gui内で使用するモデル |
| Logging/ | ログおよび性能計測 |

新規クラスの配置は、名称だけで決定せず、
既存クラスの責務と実際の依存関係を確認する。

### Gateway

`Gateway/` はマネージドコードと
ネイティブC++コードの境界を担当する。

主な責務は以下のとおり。

- Guiから利用するサービスの提供
- DTOとCoreのモデル間の変換
- Coreの処理の呼び出し
- 処理結果やOutcomeの変換

主な調査対象は以下のとおり。

- `Gateway/Service/`
- `Gateway/Dto/`
- `Gateway/Converter/`
- `Gateway/Mapper/`

UIコントロールや表示上の都合に依存する処理を
GatewayやCoreへ不用意に持ち込まない。

### Core

`Core/` はドメインモデルと計算処理などの
ネイティブC++実装を担当する。

主な調査対象は以下のとおり。

- `Core/Model/`
- `Core/Service/`
- `Core/Mitama/`
- `Core/Status/`
- `Core/Shikigami/`
- `Core/Outcome/`

UIの表示文字列、ComboBoxの選択状態、
SaveDataのJSON形式などに計算ロジックを依存させない。

Guiの入力仕様を変更する場合でも、
Coreの計算モデルや計算処理を変更する必要があるかは
個別に判断する。

### SaveData

`SaveData/` は保存データのモデル、シリアライズ、
ファイルアクセス、Version管理、Migrationを担当する。

主な調査対象は以下のとおり。

- `SaveData/Model/`
- `SaveData/Access/`
- `SaveData/Serialization/`
- `SaveData/Definition/`
- `SaveData/Migration/`

GuiのInputModel、GatewayのDTO、Coreのモデル、
SaveDataのモデルは目的が異なる。

あるレイヤーのモデル変更が、他のすべてのモデルの変更を
必ず必要とするわけではない。

## SaveDataのドメイン知識

保存データは主に以下の種類に分かれる。

| 種別 | 拡張子 | 主な用途 |
|---|---|---|
| MitamaSet | .mitama.json | 御魂構成の保存・読込 |
| Build | .build.json | 式神と御魂構成の保存・読込 |
| CalculationSnapshot | .snapshot.json | 計算結果の保存・比較 |

BuildとMitamaSetは入力条件の再利用を目的とする。

CalculationSnapshotは計算結果の保存と比較を目的とする。

保存データの構造や共有モデルを変更する場合は、
対象となるすべての保存データ種別への影響を確認する。

Version更新が必要かどうかは保存形式の変更内容から判断する。

特定の保存データ種別だけを変更する場合は、
他の種別まで不用意にVersionを変更しない。

既存データのMigration経路、旧Versionからの連続した移行、
未対応Versionの拒否、移行後の検証を確認する。

現在のVersion番号や具体的なMigration処理は
以下の現行実装を参照する。

- `SaveData/Definition/SaveDataVersionDefinition.cs`
- `SaveData/Migration/SaveDataMigrator.cs`

保存データの読込では、以下を区別する。

1. ファイル読込
2. Version確認とMigration
3. モデル変換
4. UI適用前の検証
5. UI適用
6. 適用失敗時のロールバック

新しい入力項目を追加する場合は、
通常の保存・読込だけでなく、ロールバック時の退避と復元、
CLEAR、初期状態への影響も確認する。

## 計算結果とUI状態

次の状態は互いに関連するが、それぞれ異なるものである。

- 現在の入力状態
- 直近の計算結果
- 計算結果の表示状態
- Dirty / Clean状態
- MainFormOperationState
- 保存・読込ボタンの有効状態

入力変更が発生した場合でも、
保持中の計算結果が直ちに破棄されるとは限らない。

Dirty化、計算結果の無効化、表示クリア、
Snapshot保存可否の変更を混同しない。

操作状態によるイベント処理の抑止、
読込成功時の状態更新、ロールバック成功・失敗時の
状態保証を確認する。

詳細は計算結果ライフサイクル仕様と
SaveData保存・読込仕様を参照する。

## Documentの構成と参照方法

ShikigamiAppの設計資料は `Document/ShikigamiApp/` に配置される。

    Document/ShikigamiApp/
    ├── Specification/
    │   ├── Calculation/
    │   ├── Comparison/
    │   ├── Logger/
    │   ├── SaveData/
    │   └── ShikigamiData/
    └── Diagram/
        ├── Overview/
        ├── Calculation/
        ├── Comparison/
        ├── DataMapping/
        ├── SaveData/
        └── ShikigamiData/

以下のパスはリポジトリルートからの相対パスである。

### Markdown仕様書

| 調査対象 | 参照先 |
|---|---|
| 計算結果保持、Dirty/Clean | `Document/ShikigamiApp/Specification/Calculation/CalculationResultLifecycle.md` |
| Snapshot比較 | `Document/ShikigamiApp/Specification/Comparison/SnapshotComparison.md` |
| SaveData保存 | `Document/ShikigamiApp/Specification/SaveData/SaveDataSave.md` |
| SaveData読込、ロールバック | `Document/ShikigamiApp/Specification/SaveData/SaveDataLoadAndRollback.md` |
| 式神データ自動修復 | `Document/ShikigamiApp/Specification/ShikigamiData/ShikigamiDataAutoRepair.md` |
| 式神データ復旧 | `Document/ShikigamiApp/Specification/ShikigamiData/ShikigamiDataRecovery.md` |
| ログ仕様 | `Document/ShikigamiApp/Specification/Logger/LoggerSpecification.md` |
| ログイベント定義 | `Document/ShikigamiApp/Specification/Logger/LogEventDefinition.md` |

### 設計図

以下は `Document/ShikigamiApp/Diagram/` を基準とした
相対パスである。

| 調査対象 | 参照先 |
|---|---|
| アプリ全体のクラス構成 | `Overview/class_diagram.wsd` |
| データフロー | `Overview/data_flow.wsd` |
| ユースケース | `Overview/use_case.wsd` |
| 計算処理 | `Calculation/calculation_sequence.wsd` |
| Snapshot比較処理 | `Comparison/snapshot_comparison_sequence.wsd` |
| データ変換経路 | `DataMapping/data_conversion_flow.wsd` |
| レイヤー間の型対応 | `DataMapping/data_type_mapping.wsd` |
| ステータス型の対応 | `DataMapping/status_type_mapping.wsd` |
| 保存データの型対応 | `DataMapping/save_data_mapping.wsd` |
| 保存処理 | `SaveData/save_sequence.wsd` |
| 読込処理 | `SaveData/load_sequence.wsd` |
| 保存可否 | `SaveData/save_data_availability.wsd` |
| 式神データ自動修復 | `ShikigamiData/shikigami_auto_repair_sequence.wsd` |
| 式神データ復旧 | `ShikigamiData/shikigami_recovery_sequence.wsd` |

計算式や御魂の具体的な入力制約を確認する場合は、
仕様書だけでなく対応する計算処理、定義、検証処理を確認する。

設計図は実装のすべての詳細を表すとは限らない。
図に記載されていないことだけを根拠として、
処理が存在しないとは判断しない。

資料が移動、追加、更新されている場合は
現行のワークスペースを優先する。

## 変更時の影響範囲の確認

新しい入力項目、ステータス種別、御魂効果などを
追加・変更する場合は、必要に応じて以下を確認する。

1. ドメイン仕様と既存仕様との互換性
2. 入力候補とUI状態の制御
3. 入力モデルの生成とUIへの適用
4. 効果値の解決と入力検証
5. DTO、Coreモデルへの変換
6. 計算処理と結果表示
7. 保存モデルと読込時の検証
8. Version管理とMigration
9. ロールバック、CLEAR、初期化
10. Dirty / Cleanおよび保存可否への影響
11. 単体テストとE2Eテスト
12. 関連する仕様書、設計図

すべての項目を変更することを要求するものではない。

影響がないと判断した項目についても、
必要に応じてその根拠を確認する。

既存動作を維持するリファクタリングと、
機能仕様を変更する実装は可能な限り分離する。

## テスト

主なテストプロジェクトは以下のとおり。

| プロジェクト | 主な検証対象 |
|---|---|
| CoreTest | ネイティブC++の計算、モデル、データ処理 |
| GuiTest | GuiのFunction、Validator、Converterなど |
| SaveDataTest | 保存・読込、JSON処理、Migration |
| ScenarioRunnerTest | Scenarioの構文、検証処理など |
| Scenario/ | Gui.exeを対象としたE2E試験 |

`CoreTestDataConverter/` はCoreTest用の
テストデータ変換を担当する補助プロジェクトである。

計算仕様の変更では計算結果を検証し、
UI入力仕様の変更では入力状態や検証処理も確認する。

異常系や障害注入が必要な場合は、
単体テストとE2Eテストのどちらが適切か判断する。

## 関連Skill

必要に応じて以下のSkillを参照する。

- `.github/skills/scenario-runner-domain/SKILL.md`
  - ScenarioRunnerの仕様、設計、E2E試験の拡張
- `.github/skills/document-maintenance/SKILL.md`
  - Markdown仕様書の作成・更新
- `.github/skills/plantuml-maintenance/SKILL.md`
  - PlantUML図とPDFの保守
- `.github/skills/test-coverage-audit/SKILL.md`
  - テストカバレッジの調査

共通の作業規則、変更範囲、禁止事項については
`.github/copilot-instructions.md` に従う。
