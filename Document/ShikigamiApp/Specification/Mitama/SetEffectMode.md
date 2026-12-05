# セット効果モード仕様

## 1. 目的・対象範囲

本書は、ShikigamiAppのGuiで選択するセット効果モードについて、モード定義、候補と効果値、入力欄の有効状態、モード切替、計算時の装備数Validation、および関連機能との責務分離を定義する。

`TwoSet`は2セット効果と固有効果を入力するモード、`SixSet`は6セット効果を入力するモードである。セット効果の選択可能数、固有効果の有効状態、効果値はモードによって異なる。

本書はGui上の入力・Validationを対象とする。Dirty / Clean状態、保持計算結果、Snapshot保存可否は[計算結果ライフサイクル仕様](../Calculation/CalculationResultLifecycle.md)、SaveDataの保存形式は[SaveData保存仕様](../SaveData/SaveDataSave.md)、読込・Migration・適用・Rollbackは[SaveData読込・UI適用・ロールバック仕様](../SaveData/SaveDataLoadAndRollback.md)を参照する。

## 2. 関連クラスと責務

| クラス / 型 | セット効果モードに関する責務 |
|---|---|
| `Gui.Model.SetEffectMode` | Gui内で使用する`TwoSet` / `SixSet`のenum |
| `Gui.Definition.MitamaEffectValueDefinition` | モードごとのセット効果候補と値、および共通の固有効果候補と値を順序付きで定義する |
| `Gui.Resolver.MitamaEffectValueResolver` | 選択文字列とモードからセット効果値を解決する。固有効果値の解決も行う |
| `Gui.ControlSet.MitamaInputControlSet` | 式神の御魂スロット、セット効果・固有効果ComboBox、2つのモードRadioButtonをまとめる |
| `Gui.Operator.MitamaInputOperator` | RadioButtonの選択状態、候補・Enabled状態、入力初期化、InputModel生成、モード適用を管理する |
| `Gui.Function.MitamaInputFunction` | RadioButtonと入力変更イベントを受け、実際のモード変更時にDirty化を通知する |
| `Gui.Model.MitamaSetInputModel` | 現在の`SetEffectMode`と御魂・セット効果・固有効果の入力を保持する。既定値は`TwoSet` |
| `Gui.Factory.MitamaSetInputModelFactory` | ComboBoxの入力からInputModelを生成し、モード別に効果値を解決する。6セットで利用できない効果枠は空の効果値にする |
| `Gui.Validation.CalculationInputValidator` | 選択された効果に必要な御魂装備数を、InputModelのモードに基づいて計算時に検証する |
| `Gui.Validation.SaveDataInputModelValidator` | SaveData読込時のInputModelを、そのInputModel自身のモードに応じた候補・入力枠と照合する |
| `Gui.Converter.MitamaSetConverter` | Gui InputModelとSaveData間のモード変換、およびSaveDataモード文字列の検証を行う |
| `Gui.Form.MainForm` | RadioButtonをControlSetへ渡し、入力変更時のDirty通知、CLEAR、SaveDataの操作境界を構成する |

モード選択・候補値解決・計算入力ValidationはGuiの責務である。Gatewayの`MitamaSetDto`およびCoreの`MitamaSet`にモードはなく、Gateway / Coreは従来どおりGuiで解決された効果値を受け取る。

## 3. モードの定義と選択状態

| Gui内のモード | 意味 |
|---|---|
| `SetEffectMode.TwoSet` | 2セット効果候補と固有効果入力を利用する |
| `SetEffectMode.SixSet` | 6セット効果候補を利用し、2・3枠目と固有効果入力を無効にする |

起動時は`TwoSet`が既定モードである。`MitamaSetInputModel.SetEffectMode`も`TwoSet`で初期化され、`MitamaInputOperator.InitializeSetEffectComboBoxes()`は2セットモードを適用する。ユーザーは2つのRadioButtonでモードを選択する。

`MitamaInputOperator.GetSelectedSetEffectMode()`は、2つのRadioButtonのうち一方だけが選択されていることを確認してモードを返す。両方が選択、または両方とも未選択の場合は`InvalidOperationException`となる。`GetSetEffectMode()`はRadioButtonから得たモードがOperator内部に適用済みのモードと一致することも確認し、一致しない場合は`InvalidOperationException`となる。未対応のenum値を適用またはInputModel生成に渡した場合は`ArgumentOutOfRangeException`となる。

以下の表現は別々の境界で使用され、相互に置き換えない。

| 境界 | 表現 |
|---|---|
| Gui | `SetEffectMode.TwoSet` / `SetEffectMode.SixSet` |
| SaveData | `"TwoSet"` / `"SixSet"` |
| ScenarioRunnerコマンド引数 | `2` / `6`。正式なScenario DSL仕様は[ScenarioFormat.md](../../../ScenarioRunner/Specification/ScenarioFormat.md)を参照 |

## 4. 候補一覧と効果値

次の候補順は`MitamaEffectValueDefinition`の定義順である。表内の割合値は内部値として15.0のように保持され、率の割合加算値を表す。`該当なし`は候補の一つで値は0だが、未選択状態の空文字列とは異なる。

| 順序 | 2セット効果候補 | 効果値 | 6セット効果候補 | 効果値 |
|---:|---|---:|---|---:|
| 1 | 該当なし | 0 | 該当なし | 0 |
| 2 | 会心率 | 15% | 会心率 | 75% |
| 3 | 会心DMG | 20% | 会心DMG | 60% |
| 4 | 効果命中 | 15% | 効果命中 | 90% |
| 5 | 効果抵抗 | 15% | 効果抵抗 | 90% |
| 6 | 追加攻撃力 | 15% | 追加攻撃力 | 75% |
| 7 | 追加HP | 15% | 追加HP | 75% |
| 8 | 追加防御力 | 30% | 追加防御力 | 120% |
| 9 | — | — | 素早さ | 固定値50 |

6セットの素早さは固定加算値50であり、50%ではない。

固有効果は`TwoSet`で利用可能で、候補・値の定義は今回のモード対応で変更されていない。

| 順序 | 固有効果候補 | 効果値 |
|---:|---|---:|
| 1 | 該当なし | 0 |
| 2 | 会心率 | 8% |
| 3 | 効果命中 | 8% |
| 4 | 効果抵抗 | 8% |
| 5 | 追加攻撃力 | 8% |
| 6 | 追加HP | 8% |
| 7 | 追加防御力 | 16% |

## 5. 入力欄の有効状態

| 入力欄 | `TwoSet` | `SixSet` |
|---|---|---|
| セット効果1枠目 | 有効 | 有効 |
| セット効果2枠目 | 有効 | 無効 |
| セット効果3枠目 | 有効 | 無効 |
| 固有効果1～6枠 | 有効 | 無効 |
| 御魂メイン／サブステータス入力 | 有効 | 有効 |
| 式神選択 | 有効 | 有効 |

`MitamaInputOperator`はモードに応じてセット効果と固有効果ComboBoxの候補・Enabled状態を更新する。御魂メイン／サブステータスの入力や式神選択・レアリティ条件はモード切替の対象外であり、切替時に変更しない。

## 6. モード切替

### 6.1 実際にモードが変わる場合

2セットから6セット、6セットから2セットのいずれの切替でも、次を行う。

1. 選択モードに対応するRadioButtonを選択する。
2. すべてのセット効果・固有効果ComboBoxをリセットする。リセット後の値は「該当なし」ではなく、`SelectedIndex = -1`かつ`Text = ""`の未選択状態である。
3. 3つのセット効果ComboBoxへ新しいモードの候補を設定する。候補の再設定後も選択は`-1`、テキストは空文字列となる。
4. セット効果2・3枠目と固有効果1～6枠のEnabled状態をモードに合わせて更新する。
5. Operator内部の現在モードを更新する。

切替前のセット効果・固有効果は保存されず、元のモードへ戻しても復元しない。一方、御魂メイン／サブ入力、式神選択およびレアリティ条件は保持される。

RadioButtonの`CheckedChanged`イベントは選択解除時と選択時に発生し得るが、`MitamaInputFunction`は`Checked == true`のRadioButtonだけをモード変更要求として処理する。モード適用中に発生するComboBox等の入力変更イベントは`MitamaInputOperator`が抑止し、個々の効果変更としてDirty通知しない。実際にモードが変わった場合は`MitamaInputFunction`が`Input.SetEffectMode`としてDirty化を一度通知する。Dirty/Cleanと保持結果への影響は[計算結果ライフサイクル仕様](../Calculation/CalculationResultLifecycle.md)を参照する。

### 6.2 同一モードを指定した場合

現在と同じモードを指定した場合、OperatorはRadioButtonの選択状態を整えるだけで、候補一覧の再生成、効果入力のクリア、Enabled状態の再構成を行わず、モード変更成立を返さない。そのため、モード変更を理由とする不要なDirty化は発生しない。

このGui側の同一モード適用と、ScenarioRunnerがRadioButtonを選択する操作は別の責務である。ScenarioRunnerのコマンド表現・選択規則は[ScenarioFormat.md](../../../ScenarioRunner/Specification/ScenarioFormat.md)を参照する。

## 7. 計算時の装備数Validation

`CalculationInputValidator.validateEffectSlotCount`は、装備中の御魂数に対し次の使用スロット数を比較する。

| モード | 使用スロット数 |
|---|---|
| `TwoSet` | 選択済みセット効果数 × 2 + 選択済み固有効果数 |
| `SixSet` | 選択済みセット効果数 × 6 + 選択済み固有効果数 |

装備中の御魂数はメインステータスのTypeが空白でない御魂を数える。セット効果・固有効果のTypeが空白、または`該当なし`の場合は選択済み件数に含めない。

Validation式は両方の効果件数を加算する。一方、通常の6セットUIと`MitamaSetInputModelFactory`では固有効果入力が無効となり、選択済み固有効果の件数は0となる。固有効果リスト自体は6要素を維持し、各要素は未選択の空効果としてInputModelに含まれる。直接構築されたInputModelに対する式の挙動と、通常のUI入力から成立する条件は区別する。

装備数以外の既存Validationも満たすことを前提とした代表例は次のとおり。

| モード・入力 | 使用スロット数 | 装備数Validation |
|---|---:|---|
| 6セット、御魂5個、効果未選択 | 0 | 通過する。モード選択だけでは6個を要求しない |
| 6セット、御魂5個、セット効果選択済み | 6 | 不足となる |
| 6セット、御魂6個、セット効果選択済み | 6 | 通過する |

装備数不足時の現行メッセージは次のとおりであり、6セット専用文言ではない。

```text
ステータス計算に失敗しました。

選択されている2セット効果と固有効果に対して、装備中の御魂数が足りません。
```

SaveData読込時の適用前Validationは計算時の装備数Validationとは異なる。詳細は[SaveData読込・UI適用・ロールバック仕様](../SaveData/SaveDataLoadAndRollback.md)を参照する。

## 8. 計算処理との責務分離

Guiは選択モードに応じて候補と効果値を解決し、計算入力の装備数Validationを行う。`MitamaSetInputModelFactory`はセット効果の値をモード別に解決し、固有効果値を解決してInputModelを生成する。

`MitamaSetConverter.ToDto()`は`MitamaSetDto`へ御魂・解決済み効果値を変換するが、モードはDTOへ渡さない。Gatewayの`MitamaSetDto`とCoreの`MitamaSet`はセット効果モードを保持せず、Gateway / Coreの計算はモードを参照しない。モード依存の候補・入力制御・装備数Validationを計算層へ追加しない。

## 9. CLEARとの関係

CLEARを確定すると`MitamaInputOperator.Clear()`がモードを`TwoSet`へ戻し、御魂・セット効果・固有効果の入力をクリアする。初期化に伴いセット効果候補とEnabled状態も2セットモードへ戻る。CLEARダイアログをキャンセルした場合はクリア処理を呼び出さず、モードを含む入力状態を維持する。

計算結果の破棄、Dirty化、CLEARキャンセル時の計算結果状態については[計算結果ライフサイクル仕様](../Calculation/CalculationResultLifecycle.md)を参照する。

## 10. SaveDataとの関係

現在のモードは`MitamaSetInputModel.SetEffectMode`に含まれ、MitamaSet・Build・CalculationSnapshotのSaveDataに保存される。MitamaSetとBuildの読込経路では、保存データを`MitamaSetInputModel`へ変換し、UI適用時にInputModelのモードを適用する。適用中の失敗に対するRollbackでも、退避したInputModelを通じてモードを復元する。

CalculationSnapshotは比較用に読み込まれ、比較対象は`FinalStatus`である。比較経路ではモードをInputModelへ変換してUIへ適用する処理はない。Snapshot比較時の読込と比較対象の詳細は[Snapshot比較仕様](../Comparison/SnapshotComparison.md)を参照する。

正式な保存値、JSON格納位置、Version、Migration、不正モードの拒否、および読込失敗時の状態保証は[SaveData保存仕様](../SaveData/SaveDataSave.md)と[SaveData読込・UI適用・ロールバック仕様](../SaveData/SaveDataLoadAndRollback.md)を参照する。

## 11. テスト観点

以下は現在のテストコードとScenarioが直接確認する範囲である。テストの存在を実行済み・PASSの根拠とはしない。

| 仕様項目 | 単体テストで確認する内容 | E2E Scenarioで確認する内容 |
|---|---|---|
| 候補順・効果値・固有効果 | [MitamaEffectValueResolver_Test.cs](../../../../GuiTest/TestCase/MitamaEffectValueResolver/MitamaEffectValueResolver_Test.cs)：2セット／6セット候補と値、固有効果、モード適用、切替、同一モード指定 | [SetEffectModeSwitching.scenario](../../../../Scenario/08_Input/03_SetEffectModeSwitching.scenario)：双方向切替と効果クリア |
| Enabled状態・入力初期化・保持 | [MitamaEffectValueResolver_Test.cs](../../../../GuiTest/TestCase/MitamaEffectValueResolver/MitamaEffectValueResolver_Test.cs)：RadioButton、ComboBox候補・Enabled状態、空欄化、御魂入力保持 | 上記切替Scenarioと[SelectSameSetEffectMode.scenario](../../../../Scenario/08_Input/04_SelectSameSetEffectMode.scenario)：入力不変確認 |
| 同一モード再選択 | [MitamaEffectValueResolver_Test.cs](../../../../GuiTest/TestCase/MitamaEffectValueResolver/MitamaEffectValueResolver_Test.cs)：同一モード指定で状態・Dirty通知を増やさないこと | [SelectSameSetEffectMode.scenario](../../../../Scenario/08_Input/04_SelectSameSetEffectMode.scenario)：入力状態不変 |
| 計算時の装備数 | [CalculationInputValidator_Test.cs](../../../../GuiTest/TestCase/CalculationInputValidator/CalculationInputValidator_Test.cs)：6セットで効果ありの6個／5個境界、効果未選択時の装備要件 | [SixSetEffectInsufficientSlots.scenario](../../../../Scenario/03_Validation/11_SixSetEffectInsufficientSlots.scenario)：5個で効果未選択・選択済み、6個での計算 |
| 効果値を使用した計算結果 | [MitamaEffectValueResolver_Test.cs](../../../../GuiTest/TestCase/MitamaEffectValueResolver/MitamaEffectValueResolver_Test.cs)：モード別の効果値解決 | [SixSetEffectCalculation.scenario](../../../../Scenario/02_Calculation/11_SixSetEffectCalculation.scenario)：素早さ差分が+50 |
| SaveDataモード変換・適用Validation | [MitamaSetConverter_Test.cs](../../../../GuiTest/TestCase/MitamaSetConverter/MitamaSetConverter_Test.cs)、[SaveDataInputModelValidator_Test.cs](../../../../GuiTest/TestCase/SaveDataInputModelValidator/SaveDataInputModelValidator_Test.cs)、[SaveDataApplyFunction_Test.cs](../../../../GuiTest/TestCase/SaveDataApplyFunction/SaveDataApplyFunction_Test.cs) | [SaveAndLoadSixSetMitama.scenario](../../../../Scenario/04_SaveData/07_SaveAndLoadSixSetMitama.scenario)、[SaveAndLoadSixSetBuild.scenario](../../../../Scenario/04_SaveData/08_SaveAndLoadSixSetBuild.scenario) |
| Migration・不正／欠落モード | [SaveDataMigrator_Test.cs](../../../../SaveDataTest/TestCase/SaveDataMigrator/SaveDataMigrator_Test.cs)、[SaveDataAccess_Test.cs](../../../../SaveDataTest/TestCase/SaveDataAccess/SaveDataAccess_Test.cs)、Converter /適用前ValidationのGuiTest | [LoadLegacySetEffectMode.scenario](../../../../Scenario/04_SaveData/09_LoadLegacySetEffectMode.scenario)、[LoadInvalidSetEffectMode.scenario](../../../../Scenario/04_SaveData/11_LoadInvalidSetEffectMode.scenario) |
| Dirty/Clean・CLEAR | [CalculationResultFunction_Test.cs](../../../../GuiTest/TestCase/CalculationResultFunction/CalculationResultFunction_Test.cs)：モード変更によるDirty化 | [SetEffectModeSaveDataLevel.scenario](../../../../Scenario/04_SaveData/10_SetEffectModeSaveDataLevel.scenario)：モード変更・再計算と保存レベル、[ClearSixSetEffectMode.scenario](../../../../Scenario/08_Input/05_ClearSixSetEffectMode.scenario)：CLEARキャンセル時の状態保持、確定時の2セット復帰 |
| Scenario DSLのモードコマンド | [ScenarioParser_Test.cs](../../../../ScenarioRunnerTest/TestCase/ScenarioFormat/ScenarioParser_Test.cs)、[ScenarioValidator_Test.cs](../../../../ScenarioRunnerTest/TestCase/ScenarioFormat/ScenarioValidator_Test.cs)：構文・引数検証 | 上記のモード切替、保存／読込、計算Scenario |

Scenario DSLで検証しているのは公開コマンドを介した動作であり、ComboBoxの`Enabled`値の直接確認や、無効ComboBoxへの操作拒否を直接検査するものではない。それらをE2Eで検証済みとは扱わない。

## 12. 関連資料

- [計算結果ライフサイクル仕様](../Calculation/CalculationResultLifecycle.md)
- [Snapshot比較仕様](../Comparison/SnapshotComparison.md)
- [SaveData保存仕様](../SaveData/SaveDataSave.md)
- [SaveData読込・UI適用・ロールバック仕様](../SaveData/SaveDataLoadAndRollback.md)
- [ScenarioFormat.md](../../../ScenarioRunner/Specification/ScenarioFormat.md)
