---
name: coding-conventions
description: ShikigamiStatusCalculator固有のコーディング規約を適用する際に使用する。C#、ネイティブC++、C++/CLI、PowerShellの新規実装、既存コード変更、リファクタリング、コードレビュー、テストコード追加が対象。
---

# コーディング規約

## 目的

本リポジトリ固有の命名規則、記述形式、コード構成を維持し、実装者や使用するAIによってコードスタイルが不用意に変化することを防ぐ。

一般的なMicrosoftやGoogleなどのコーディング規約を無条件に適用せず、本リポジトリの規約を優先する。

## 適用方針

- 新規コードおよび変更対象のコードに本規約を適用する。
- `.editorconfig`に定義された設定も確認する。
- 既存コードには、本規約と一致しない記述が存在する場合がある。
- 既存の不統一箇所を新たな規約の根拠として無条件に採用しない。
- 規約違反の発見だけを理由に、依頼範囲外のコードを変更しない。
- リポジトリ全体の命名統一や一括整形は独立した作業として扱う。
- 自動生成コード、Designer.cs、外部ライブラリには、手書きコードと同じ規約を強制しない。
- C#、ネイティブC++、C++/CLI、PowerShellの言語境界を考慮し、異なる言語の規約を混同しない。

## 共通書式

| 項目 | 規約 |
|---|---|
| 文字コード | UTF-8（BOMなし） |
| 改行コード | CRLF |
| C#のインデント | タブ |
| C++のインデント | タブ |
| C++/CLIのインデント | タブ |
| PowerShellのインデント | スペース4個 |
| タブ幅 | 4 |
| ファイル末尾 | 改行あり |
| 行末空白 | 残さない |

既存ファイルを編集するときは、必要のない文字コード変換や改行コード変換による差分を発生させない。

## C#の命名規則

| 対象 | 規約 | 例 |
|---|---|---|
| クラス | PascalCase | MitamaInputOperator |
| 構造体 | PascalCase | WindowBounds |
| インターフェース | I + PascalCase | IFileAccess |
| enum型 | PascalCase | StatType |
| publicメソッド | PascalCase | ResolveSetEffect |
| internalメソッド | PascalCase | TryGetValue |
| protectedメソッド | PascalCase | OnInitialize |
| privateメソッド | camelCase | createInputModel |
| privateフィールド | m + PascalCase | mControls |
| private staticフィールド | m + PascalCase | mSessionId |
| private readonlyフィールド | m + PascalCase | mValues |
| private static readonlyフィールド | m + PascalCase | mSetEffect |
| 公開フィールド | PascalCase | BuildFilter |
| プロパティ | PascalCase | LastCalculationResult |
| const定数 | UPPER_SNAKE_CASE | BUILD_EXTENSION |
| メソッド引数 | camelCase | inputModel |
| ローカル変数 | camelCase | effectValue |
| イベント | PascalCase | FileCreated |

### フィールドの接頭辞

privateフィールドには、staticやreadonlyの有無にかかわらず、m接頭辞を付ける。

```csharp
private int mCount;
private readonly int mValue;
private static int mInstanceCount;
private static readonly int mDefaultValue = 10;
private const int MAX_COUNT = 100;
```

以下の接頭辞を新規コードに持ち込まない。

- s
- s_
- _
- m_

staticやreadonlyはフィールドの性質を示す修飾子であり、命名規則を変更する理由にはしない。

const定数は通常のフィールドと区別する。

根拠となる既存実装の例：

- Gui/Logging/Logger.cs
- Gui/Logging/PerformanceTracker.cs
- Gui/Function/CalculationResultFunction.cs
- Gui/Definition/SaveDataFileDefinition.cs

### メソッドのアクセス修飾子と命名

外部に公開するメソッドと、クラス内部の実装詳細を区別する。

```csharp
public void Initialize()
{
	initializeControls();
}

private void initializeControls()
{
	// 初期化処理
}
```

private staticメソッドにもcamelCaseを適用する。

ただし、インターフェース実装、override、フレームワークが要求する名前、既存イベントハンドラなどは、必要な契約を優先する。

### enumメンバー

enumメンバーは用途に応じて命名する。

| 用途 | 規約 |
|---|---|
| ドメイン上の種類・分類 | PascalCase |
| Outcome・処理結果 | UPPER_SNAKE_CASE |
| 操作状態・制御状態 | UPPER_SNAKE_CASE |
| Scenarioコマンド種別 | UPPER_SNAKE_CASE |

ドメイン上の分類：

```csharp
public enum SaveDataType
{
	MitamaSet,
	Build,
	CalculationSnapshot
}
```

操作状態：

```csharp
internal enum OperationState
{
	IDLE,
	LOADING,
	SAVING
}
```

既存enumのメンバーを追加する場合は、そのenumの既存規約を維持する。

命名規約のためだけに、保存データ、外部インターフェース、シナリオ仕様などに影響する識別子を変更しない。

### イベントハンドラ

WinFormsのイベントハンドラは既存のコントロール名とイベント名を用いる形式を維持する。

```csharp
private void btnCalc_Click(object sender, EventArgs e)
{
	calculate();
}
```

Designerとの接続やイベント登録を考慮し、命名変更によってイベントが解除されないようにする。

## C#の記述形式

### 波括弧

Allmanスタイルを使用する。

クラス、namespace、メソッド、制御文の開き波括弧は原則として次の行に置く。

```csharp
if (inputModel == null)
{
	throw new ArgumentNullException(nameof(inputModel));
}
```

単一文のif、else、for、foreach、whileでも波括弧を省略しない。

以下のような記述は新規コードでは避ける。

```csharp
if (inputModel == null) return;
```

### namespace

既存のブロック形式のnamespaceを維持する。

```csharp
namespace Gui.Resolver
{
	public static class ExampleResolver
	{
	}
}
```

依頼なしにfile-scoped namespaceへ移行しない。

### メソッド宣言と引数

メソッド宣言は原則として1行で記述する。

```csharp
public void ApplyInputModel(MitamaSetInputModel inputModel)
```

引数が長く、1行では可読性が低下する場合は、引数単位で改行してよい。

```csharp
public void ApplyInputModel(
	MitamaSetInputModel inputModel,
	MitamaInputControlSet controls,
	PerformanceTracker performanceTracker)
```

引数の個数や固定の文字数だけで、機械的に改行の有無を決めない。

### メソッド呼び出しと引数

通常の短いメソッド呼び出しは1行で記述する。

```csharp
mComboBoxOperator.SetItems(comboBox, "SetEffect", candidates);
```

引数が長い場合や複雑な場合は、引数単位で改行してよい。

```csharp
applyInputModel(
	inputModel,
	controls,
	performanceTracker);
```

固定引数と可変長引数など、意味の異なる引数を区別するための改行も許容する。

```csharp
mComboBoxOperator.SetItems(comboBox, "SetEffect",
	DisplayText.NONE,
	DisplayText.CRITICAL_RATE,
	DisplayText.CRITICAL_DAMAGE);
```

引数ごとの改行をすべてのメソッド呼び出しに強制しない。

既存の呼び出しを変更する場合は、必要のない改行変更を避ける。

### コンストラクタ呼び出し

メソッド呼び出しと同様の基準を適用する。

```csharp
var tracker = new PerformanceTracker();
```

```csharp
var inputOperator = new MitamaInputOperator(
	controls,
	comboBoxOperator,
	performanceTracker);
```

### LINQとメソッドチェーン

短いチェーンは1行で記述してよい。

```csharp
string[] candidates = definitions.Select(x => x.Key).ToArray();
```

長いチェーンは各処理段階を区別できるように改行する。

```csharp
var snapshot = statistics.Values
	.OrderBy(x => x.Target)
	.Select(x => new PerformanceStatistics
	{
		Target = x.Target,
		Count = x.Count
	})
	.ToArray();
```

単純なチェーンまで無条件に複数行にしない。

### 複数条件の制御文

短い条件式は1行で記述する。

```csharp
if (inputModel == null || controls == null)
{
	return;
}
```

長い条件式は意味上のまとまりを考慮して改行する。

```csharp
if (inputModel == null ||
	controls == null ||
	performanceTracker == null)
{
	return;
}
```

複雑な条件は、必要に応じて適切な名前を持つローカル変数やメソッドへ分離する。

演算子の配置だけを理由とする既存コードの一括整形は行わない。

### 三項演算子

単純な二択に使用してよい。

```csharp
string text = isSelected ? selectedText : "";
```

複雑な条件や多重にネストした三項演算子によって可読性が低下する場合は、if文などへの分離を検討する。

### オブジェクト初期化子

複数のプロパティを設定する場合は、原則としてプロパティごとに改行する。

```csharp
return new StatValueInputModel
{
	Type = type,
	ValueText = valueText
};
```

短い単一項目の初期化まで無条件に複数行にする必要はない。

### コレクション初期化子

意味のある複数の定義を並べる場合は、要素ごとに改行する。

```csharp
var values = new Dictionary<string, double>
{
	{ DisplayText.NONE, 0.0 },
	{ DisplayText.CRITICAL_RATE, 15.0 },
	{ DisplayText.CRITICAL_DAMAGE, 20.0 }
};
```

短い配列などは1行で記述してよい。

```csharp
string[] undefinedTexts = { null, "", "UnknownEffect" };
```

### ラムダ式

単純な式ラムダは1行で記述する。

```csharp
var candidates = definitions.Select(x => x.Key);
```

複数の条件や処理を持つ場合は、可読性を考慮して改行またはメソッド分離を行う。

### varと明示型

型が右辺から明確な場合や匿名型ではvarを使用してよい。

```csharp
var tracker = new PerformanceTracker();
var values = new Dictionary<string, double>();
```

戻り値の型やドメイン上の意味を明示した方が読みやすい場合は、明示型を使用する。

```csharp
MitamaSetInputModel inputModel = CreateInputModel();
```

varまたは明示型への一括変換は行わない。

### ガード節と早期return

不正な引数や処理不要な条件は、メソッド冒頭で確認してよい。

```csharp
if (inputModel == null)
{
	throw new ArgumentNullException(nameof(inputModel));
}

if (!hasInput(inputModel))
{
	return;
}
```

ガード節によって不要なネストを避ける。

ただし、既存仕様で例外、戻り値、Outcomeなどの扱いが定められている場合は、その契約を維持する。

### 空行

空行は論理的な処理単位を区別するために使用する。

- フィールドの宣言グループ
- 引数の検証
- 状態の取得
- 処理の実行
- 結果の返却
- メソッド間

すべての文の間に空行を入れる必要はない。

### コメント

処理の意図、制約、設計上の理由、非自明な判断を中心に記述する。

コードを読めば分かる内容を逐語的に説明するコメントは避ける。

日本語・英語の選択は対象モジュールの既存記述に合わせる。

## C#のファイル構成とメンバー配置

- 原則として主要な型とファイル名を一致させる。
- 独立した責務を持つ型は、適切なファイルへ分離する。
- 親クラスに強く依存する実装詳細は、privateな内部クラスとして保持してよい。
- フィールド、プロパティ、コンストラクタ、公開API、private実装を論理的に配置する。
- 既存クラスへの追加時は、そのクラスの構成に合わせる。
- namespaceは既存プロジェクトとフォルダ構成を確認して決める。
- usingの追加時は既存のグループと並びを尊重する。
- 無関係なusingの並べ替えや、メンバーの並べ替えを行わない。

内部クラスの既存例：

- Gui/Logging/PerformanceTracker.csのMeasurementScope

## ネイティブC++の規約

対象は主にCoreおよびCoreTestとする。

### 命名

| 対象 | 規約 |
|---|---|
| クラス・構造体 | PascalCase |
| メソッド | camelCase |
| privateフィールド | m + PascalCase |
| staticなprivateフィールド | m + PascalCase |
| 引数 | camelCase |
| ローカル変数 | camelCase |
| 定数 | 既存の定数命名に合わせる |
| enum型 | PascalCase |
| enumメンバー | 用途および既存enumに合わせる |

C#のpublicメソッド命名規則をCoreへ適用しない。

```cpp
class MitamaCalculator
{
public:
	static Status calculate(const MitamaSet& mitamaSet);
};
```

### 記述形式

- クラス、関数、制御文はAllmanスタイルを基本とする。
- 新規の制御文では波括弧を省略しないことを基本とする。
- ヘッダーには既存形式の#pragma onceを使用する。
- 宣言と実装は既存の.h、.cppの分割に合わせる。
- PCHを使用する場合はpch.hを先頭に置く。
- 自身のヘッダーと関連するincludeの構成を維持する。
- C#のnamespace構成や型推論規則を無条件に持ち込まない。
- autoは型が明白な場合など、可読性を損なわない範囲で使用する。
- 引数の改行は長さと意味上のまとまりに応じて判断する。

根拠となる既存実装の例：

- Core/Mitama/MitamaCalculator.h
- Core/Mitama/MitamaCalculator.cpp
- Core/Shikigami/ShikigamiRepository.h
- Core/Model/StatType.h
- Core/Outcome/FileAccessOutcome.h

## C++/CLIの規約

対象はGatewayとする。

C#から利用するmanaged型と、ネイティブC++との変換を行う実装を区別する。

- public ref classなどのmanaged型はPascalCaseとする。
- DTOの公開プロパティやC#向けAPIは既存のPascalCaseを維持する。
- ConverterやMapperの関数は既存のcamelCaseを維持する。
- フィールド、引数、ローカル変数は関連クラスの命名に合わせる。
- クラスおよび関数の波括弧はAllmanスタイルを基本とする。
- 制御文は新規コードでは波括弧を使用することを基本とする。
- 既存のmanaged/native変換、nullptrの扱い、例外契約を維持する。

Converterの例：

```cpp
class MitamaSetConverter
{
public:
	static MitamaSet toNative(MitamaSetDto^ dto);
	static MitamaSetDto^ toDto(const MitamaSet& native);
};
```

C#向けAPIとネイティブ変換処理の命名を無理に統一しない。

## PowerShellの規約

対象は主にScript配下のPowerShellスクリプトとする。

- インデントはスペース4個とする。
- 関数名は原則としてVerb-Noun形式とする。
- パラメーター名はPascalCaseを基本とする。
- ローカル変数はcamelCaseを基本とする。
- paramブロックの複数パラメーターは読みやすく改行する。
- if、foreach、try、catchなどは既存のPowerShell形式に合わせる。
- 短い処理を過度に複数行へ展開しない。
- 長いコマンドは引数やパイプラインの意味上の区切りで改行する。
- 外部コマンドの終了コードは必要に応じて$LASTEXITCODEで確認する。
- 空白を含むパスを適切に扱う。
- PC固有の絶対パスを不用意に追加しない。
- 既存スクリプトやWorkflowの命名・呼び出し契約を維持する。

### 実行環境の互換性

- Windows PowerShell 5.1とPowerShell 7では、利用可能な機能や既定動作が異なる。対象環境を確認し、PowerShell 7専用機能を対応確認なしに使用しない。
- 子PowerShellプロセスで親と同じ実行環境が必要な場合、`$PSHOME\powershell.exe`を決め打ちしない。親の`$PSVersionTable.PSEdition`や利用可能な実行ファイルから対応する実行環境を解決し、必要に応じて子プロセスのエディションとバージョンも確認する。
- 実行・検証していないPowerShellバージョンまで動作保証する記述をしない。
- .NET APIの文字列型引数に真のnullを渡す必要がある場合、`$null`が空文字列に変換される可能性を考慮する。必要に応じて`[NullString]::Value`を使用する。
- 代表例は`System.IO.File.Replace`のバックアップファイルパスである。バックアップを作成せずに既存ファイルを置換する場合は、第3引数に`[NullString]::Value`を指定する。
- ファイルの新規作成と既存ファイルの置換は異なる処理経路であるため、それぞれを検証する。異常終了を期待するテストでは、意図した原因によって失敗していることも確認する。

### JSON処理

- `ConvertFrom-Json`では、日時文字列の自動変換、配列のパイプライン展開、整数値の`Int32` / `Int64`の違いを考慮する。
- 日時を文字列のまま保持する必要がある場合は、`ConvertFrom-Json`の`DateKind`パラメーターの対応状況を確認する。`-DateKind String`はPowerShell 7.5以降の機能であり、未対応環境で無条件に指定しない。
- JSONオブジェクトが必要な入力は、単一要素配列などがデシリアライズ時の展開によってオブジェクトとして誤認されないよう、必要に応じて変換前のルート構造と変換後の型の両方を検証する。
- JSON構文、ルート構造、必須プロパティ、プロパティのデータ型、値域をそれぞれ検証する。欠落、不正、重複、相互に矛盾する値を区別して扱う。
- 整数の検証では、許容する整数型と値域を明示し、文字列、浮動小数点数、Booleanなどを暗黙の変換で受理しない。
- 外部データを厳密に検証するときは、PowerShellの暗黙的な型変換や比較に依存しない。

### ログ解析

- 構造化ログの見出し・状態行と通常のログ本文を区別し、行全体とフィールド境界を確認して認識する。部分文字列一致だけで見出しや終端結果を判定しない。
- 見出し候補を識別する処理と、抽出した値の構文・値域・整合性を検証する処理を分ける。
- 必要な記録の欠落、不正な記録、重複、他の記録との矛盾を、分析上区別できるように扱う。
- 識別子、コマンド名、相対パスなどの比較は、対象仕様に合った`StringComparison`を明示する。大文字小文字の扱いを一律に決めない。

### 文字コードと改行

- 既存ファイルを編集するときは、BOMの有無を含む文字コードと改行形式を確認して維持する。
- Windows PowerShell 5.1でBOMなしUTF-8の非ASCII文字を扱う場合、既定のエンコーディングによる誤読・誤書き込みに注意し、必要に応じて読み書き時のエンコーディングを明示する。
- CRLFのファイルがGitの末尾空白検査に影響する場合は、次のコマンドで確認する。

  ```powershell
  git -c core.whitespace=cr-at-eol diff --check
  ```

- 警告解消だけを目的に既存ファイルをLFへ変換しない。確認のためにユーザーのGit設定を変更しない。

根拠となる既存実装の例：

- Script/Analysis/ScenarioCommandParser.ps1
- Script/Analysis/TestScenarioCommandParser.ps1

## テストコードの規約

テストコードにも対象言語の命名・記述規則を適用する。

### C#

- テストクラス名とファイル名は原則として対象名_Testとする。
- テストメソッドはPascalCaseを基本とする。
- 既存テストに追加する場合は、そのテストクラスの命名傾向に合わせる。
- private static readonlyフィールドにもm接頭辞を使用する。
- 準備、実行、検証を必要に応じて空行で区別する。
- 期待値をテスト対象の実装からそのまま生成しない。
- テストのためだけに本番コードの公開範囲を不用意に拡大しない。
- 既存のテスト補助クラスを確認し、必要に応じて再利用する。
- WinFormsコントロールを扱う場合は、既存のSTA実行方法を確認する。
- テストライブラリの警告を理由とした無関係なテストの一括修正は行わない。

```csharp
[TestMethod]
public void UndefinedValuesReturnZero()
{
	double actual = MitamaEffectValueResolver.ResolveSetEffect("UnknownEffect");

	Assert.AreEqual(0.0, actual);
}
```

### ネイティブC++

CoreTestの既存構成を維持する。

- *_Test.cpp
- *_TestEntry.cpp
- 対応するテストデータ
- テスト登録名
- 既存のAssertionヘルパー

新規テスト追加前に、対象機能の既存テストと登録方法を確認する。

### PowerShell

既存のTest...ps1形式、テスト関数、Assertionヘルパーを確認して合わせる。

## 作業時の確認事項

実装またはレビュー時に以下を確認する。

1. 対象言語の命名規則を適用しているか。
2. privateフィールドに不要な接頭辞を導入していないか。
3. staticとreadonlyを理由に命名規則を変更していないか。
4. const定数と通常フィールドを区別しているか。
5. アクセス修飾子とメソッド名が整合しているか。
6. 引数や式の改行が意味上のまとまりを損なっていないか。
7. 波括弧、インデント、文字コード、改行コードが適切か。
8. 既存の責務分割や公開インターフェースを維持しているか。
9. テストコードの命名や期待値が適切か。
10. 依頼範囲外のリネームや整形が発生していないか。

ビルド・テストを実行する場合はbuild-and-test Skillも参照する。

規約を適用したことと、ビルド・テストによる動作検証が完了したことを混同しない。
