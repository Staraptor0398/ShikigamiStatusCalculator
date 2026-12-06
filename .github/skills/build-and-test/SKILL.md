---
name: build-and-test
description: ShikigamiStatusCalculatorのビルド、テスト実行、ビルドエラー調査、回帰確認を行う際に使用する。Visual Studio MSBuild、VSTest、ネイティブC++、C++/CLI、.NET Framework、各ソリューション、既存Workflowおよびカバレッジ計測Scriptが対象。
---

# ビルド・テスト

## 目的

本リポジトリに適したビルドツールとテスト実行方法を使用し、再現性のある検証を行う。

Visual Studioの探索、誤ったビルドツールによる再試行、環境不足時の無制限な調査を避ける。

## 基本方針

- リポジトリルートを作業ディレクトリとして実行する。
- ビルド対象とテスト対象を明確にする。
- ソリューション、プロジェクト設定、Workflow、既存Scriptを確認する。
- 原則としてVisual Studio付属のMSBuild.exeを使用する。
- 通常のテストではDebug、x64を基本とする。
- Releaseや独自Configurationが必要な作業では、その構成を明示する。
- ビルドが失敗した場合は、既存の古いバイナリを使用してテストを実行しない。
- ユーザーの承認なしにツールをインストールしない。
- ユーザーの承認なしに永続的な環境変数やVisual Studioの設定を変更しない。
- 実行していないビルドやテストを成功として報告しない。

## ビルド環境

本リポジトリには以下の技術が混在している。

| プロジェクト | 技術 |
|---|---|
| Core | ネイティブC++ |
| Gateway | C++/CLI |
| Gui | WinForms / .NET Framework |
| SaveData | C# / .NET Framework |
| ScenarioRunner.Engine | C# / .NET Framework |
| ScenarioRunner | WinForms / .NET Framework |
| ScenarioRunnerCli | C# / .NET Framework |
| DiagnosticLogAnalyzer | C# |
| ShikigamiDataAuditor | C# |

CoreおよびGatewayはVisual C++のビルドターゲットを使用する。

必要な前提条件は対象プロジェクトの設定から確認する。

- Visual StudioのMSBuild
- 対応するVisual C++ツールセット
- Gatewayに必要なC++/CLIサポート
- 対応するWindows SDK
- 対象.NET Frameworkのターゲティングパック
- 必要な.NET SDK
- NuGetパッケージ
- Visual Studioのテスト実行環境

ツールセットやSDKの具体的なバージョンは、現行のvcxproj、csproj、Workflowを根拠として確認する。

## dotnet buildおよびdotnet testの注意点

GuiTestはGuiだけでなくGatewayなどのVisual C++プロジェクトを参照している。

.NET SDK付属のMSBuildでは、Visual C++のビルドターゲットを解決できない場合がある。

代表的なエラー：

```text
Microsoft.Cpp.Default.props was not found.
```

GuiTestやC++プロジェクトを含むソリューションのビルドには、Visual Studio付属のMSBuild.exeを使用する。

このエラーに対して、以下のコマンドを根拠なく繰り返し試さない。

- dotnet test
- dotnet build
- Platformだけを変更したdotnet test
- BuildProjectReferences=falseを指定したdotnet build

C++プロジェクトを参照しないツールについて、既存Scriptがdotnet buildを使用している場合は、その手順を維持してよい。

## MSBuildとVSTestの解決

### 探索方針

1. ユーザーが明示的に指定した実行ファイルがある場合は、その指定を優先する。
2. Get-CommandでPATH上のツールを確認する。
3. 適切なツールがPATH上に存在しない場合は、vswhere.exeを使用する。
4. Visual Studio Insidersなどのプレビュー版を探索対象に含める。
5. 必要なツールを解決できない場合は、環境不足として報告する。

PATH上のMSBuildを採用する場合も、対象プロジェクトに適合するVisual Studio付属のMSBuildであることを確認する。

MSBuildとVSTestを両方使用する場合は、可能な限り同一のVisual Studioインストールに属するものを使用する。

### vswhere.exeの場所

PATHに存在する場合は、その実行ファイルを使用してよい。

一般的なインストール先：

```powershell
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
```

実行前に存在を確認する。

```powershell
if (-not (Test-Path -LiteralPath $vswhere -PathType Leaf)) {
    throw "vswhere.exe was not found."
}
```

### Visual Studioのインストール情報

必要に応じて、インストールされているVisual Studioを確認する。

```powershell
& $vswhere -all -prerelease -products '*' -requires Microsoft.Component.MSBuild -format json
```

プレビュー版やInsidersを探索対象に含めるため、-prereleaseを省略しない。

### MSBuild.exeの解決

ローカル環境で検証済みの探索方法：

```powershell
$msbuild = & $vswhere -latest -prerelease -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\amd64\MSBuild.exe' |
    Select-Object -First 1

if ([string]::IsNullOrWhiteSpace($msbuild) -or
    -not (Test-Path -LiteralPath $msbuild -PathType Leaf)) {
    throw "Visual Studio x64 MSBuild.exe was not found."
}
```

Visual Studioのインストールが複数存在する場合、選択したインスタンスに対象プロジェクトが必要とするツールセットが含まれているか確認する。

最新版のVisual Studioが、すべての必要なコンポーネントを備えているとは限らない。

### vstest.console.exeの解決

ローカル環境で検証済みの探索方法：

```powershell
$vsTest = & $vswhere -latest -prerelease -products '*' -requires Microsoft.Component.MSBuild -find 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe' |
    Select-Object -First 1

if ([string]::IsNullOrWhiteSpace($vsTest) -or
    -not (Test-Path -LiteralPath $vsTest -PathType Leaf)) {
    throw "vstest.console.exe was not found."
}
```

上記のパスで見つからない場合に限り、既存Workflowと同様の探索を行ってよい。

```powershell
& $vswhere -latest -prerelease -products '*' -find '**\vstest.console.exe'
```

複数の候補が存在する場合は、使用するVisual Studioインストールとの対応を確認する。

### 環境の確認

必要に応じて、解決した実行ファイルのバージョンを確認する。

```powershell
& $msbuild /version
& $vsTest /?
```

実行ファイルの場所が判明したことと、ビルドやテストが成功したことを区別する。

## ソリューションとテスト対象

| ソリューション | 主な対象 | 実行方式 |
|---|---|---|
| ShikigamiApp.slnx | アプリ本体 | MSBuild |
| Core_Test.slnx | CoreTest | exe直接実行 |
| Gui_Test.slnx | GuiTest | VSTest |
| SaveData_Test.slnx | SaveDataTest | VSTest |
| ScenarioRunner_Test.slnx | ScenarioRunnerTest | VSTest |
| DiagnosticLogAnalyzer_Test.slnx | DiagnosticLogAnalyzerTest | VSTest |
| ScenarioRunner.slnx | ScenarioRunner、ScenarioRunnerCli | MSBuild |

実際に含まれるプロジェクトと有効なConfiguration、Platformは、現在のslnxおよびプロジェクトファイルを確認する。

ScenarioRunnerにはReleaseCliなどの独自Configurationが存在するため、E2E実行時には既存Workflowを確認する。

## GuiTest

### ローカルで検証済みのビルド手順

Visual Studio Insidersをvswhere.exeで解決し、Visual Studio付属のx64 MSBuild.exeによって、Core、Gateway、Gui、SaveData、GuiTestを含むビルドが成功することを確認済み。

```powershell
& $msbuild Gui_Test.slnx /restore /m /p:Configuration=Debug /p:Platform=x64 /v:minimal

if ($LASTEXITCODE -ne 0) {
    throw "GuiTest build failed with exit code $LASTEXITCODE."
}
```

ビルド成果物：

```text
GuiTest\bin\x64\Debug\net48\GuiTest.dll
```

ビルド成功後、対象DLLの存在を確認する。

```powershell
$testAssembly = "GuiTest\bin\x64\Debug\net48\GuiTest.dll"

if (-not (Test-Path -LiteralPath $testAssembly -PathType Leaf)) {
    throw "GuiTest.dll was not built."
}
```

### ローカルで検証済みのテスト実行手順

```powershell
& $vsTest $testAssembly /Platform:x64

if ($LASTEXITCODE -ne 0) {
    throw "GuiTest failed with exit code $LASTEXITCODE."
}
```

テスト実行結果の件数、成功件数、失敗件数を確認する。

終了コードが0でも、テストが0件の場合は成功と判断しない。

### 特定テストのみを実行する場合

VSTestのTestCaseFilterを使用する。

```powershell
& $vsTest $testAssembly /Platform:x64 "/TestCaseFilter:FullyQualifiedName~MitamaEffectValueResolver_Test"
```

対象テスト名は実際のテストクラスから特定する。

局所的な検証ではフィルターを利用してよいが、既存動作の維持を目的とするリファクタリングでは、必要に応じてGuiTest全件を実行する。

### CIとの違い

既存のGuiTest Workflowでは、パッケージ復元とビルドを個別に実行し、Windows SDKの指定を上書きしている。

参照先：

```text
.github/workflows/gui_test.yml
```

CI相当の手順が必要な場合は、現在のWorkflowを確認する。

## CoreTest

CoreTestはネイティブC++のテスト実行ファイルである。

VSTestやdotnet testではなく、ビルド済みCoreTest.exeを直接実行する。

参照先：

```text
.github/workflows/core_test.yml
CoreTest/packages.config
CoreTest/CoreTest.vcxproj
Core_Test.slnx
```

### 依存関係

既存Workflowでは以下を準備している。

- NuGetによるGoogle Test関連パッケージの復元
- nlohmann/jsonヘッダー
- ThirdPartyディレクトリのインクルードパス

NuGetパッケージ復元：

```powershell
nuget restore CoreTest\packages.config -PackagesDirectory packages

if ($LASTEXITCODE -ne 0) {
    throw "CoreTest package restore failed."
}
```

nlohmann/jsonのバージョンと取得方法は、現行のcore_test.ymlを確認する。

既存の依存関係が利用可能な場合は再取得しない。

不足している依存関係のインストールやダウンロードが必要な場合は、作業範囲とユーザーの承認を確認する。

### ビルド

既存Workflowに基づく手順：

```powershell
$includeDirectory = (Resolve-Path "ThirdParty").Path
$env:CL = "/I`"$includeDirectory`""

& $msbuild Core_Test.slnx /m /p:Configuration=Debug /p:Platform=x64 /p:WindowsTargetPlatformVersion=10.0

if ($LASTEXITCODE -ne 0) {
    throw "CoreTest build failed."
}
```

CL環境変数の変更は対象ビルドのための一時的な設定に限定する。

既存のCL設定がある場合は不用意に破棄せず、必要な設定を確認してから実行し、終了後に元の状態へ戻す。

### テスト実行

```powershell
& ".\x64\Debug\CoreTest.exe" ".\CoreTest"

if ($LASTEXITCODE -ne 0) {
    throw "CoreTest failed."
}
```

結果ログ：

```text
TestLog\CoreTestResult.txt
```

結果ログの存在とTest countを確認する。

終了コードだけでなく、テスト件数が0でないことを確認する。

上記は既存Workflowに基づく手順であり、現在のローカル環境での成功を保証するものではない。

## SaveDataTest

参照先：

```text
.github/workflows/save_data_test.yml
SaveData_Test.slnx
SaveDataTest/SaveDataTest.csproj
```

既存Workflowに基づく手順：

```powershell
& $msbuild SaveDataTest\SaveDataTest.csproj /t:Restore /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "SaveDataTest package restore failed."
}

& $msbuild SaveData_Test.slnx /m /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "SaveDataTest build failed."
}
```

対象ConfigurationとPlatformに対応するSaveDataTest.dllを特定し、VSTestで実行する。

```powershell
& $vsTest $testAssembly /Platform:x64

if ($LASTEXITCODE -ne 0) {
    throw "SaveDataTest failed."
}
```

$testAssemblyには、今回のビルドで生成されたSaveDataTest.dllのパスを設定する。

## ScenarioRunnerTest

参照先：

```text
.github/workflows/scenario_runner_test.yml
ScenarioRunner_Test.slnx
ScenarioRunnerTest/ScenarioRunnerTest.csproj
```

既存Workflowに基づく手順：

```powershell
& $msbuild ScenarioRunner_Test.slnx /t:Restore /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "ScenarioRunnerTest package restore failed."
}

& $msbuild ScenarioRunner_Test.slnx /m /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "ScenarioRunnerTest build failed."
}
```

対象ConfigurationとPlatformに対応するScenarioRunnerTest.dllを特定し、VSTestで実行する。

```powershell
& $vsTest $testAssembly /Platform:x64

if ($LASTEXITCODE -ne 0) {
    throw "ScenarioRunnerTest failed."
}
```

$testAssemblyには、今回のビルドで生成されたScenarioRunnerTest.dllのパスを設定する。

ScenarioRunnerTestによるEngineのテストと、ScenarioRunnerによるGuiのE2Eテストを混同しない。

## ScenarioRunnerCliによる静的検証

ScenarioRunnerCliの検証専用モードでは、
Gui.exeを起動せずにScenarioファイルの構文チェックを実行できる。

### ビルド

リポジトリルートから実行する。

```powershell
& $msbuild ScenarioRunner_Test.slnx /t:Restore /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "ScenarioRunnerTest package restore failed."
}

& $msbuild ScenarioRunner_Test.slnx /m /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "ScenarioRunnerTest build failed."
}
```

今回のビルドで生成されたCLI実行ファイルを使用する。

```powershell
$cli = (Resolve-Path ".\ScenarioRunnerCli\bin\x64\Debug\ScenarioRunnerCli.exe").Path
```

### 単一Scenarioの検証

```powershell
& $cli --validate ".\Scenario\01_Gui\01_InitialGuiState.scenario"

if ($LASTEXITCODE -ne 0) {
    throw "Scenario validation failed."
}
```

### 既存Scenario全体の検証

```powershell
& $cli --validate-directory ".\Scenario"

if ($LASTEXITCODE -ne 0) {
    throw "Scenario directory validation failed."
}
```

ディレクトリ検証の結果では以下を確認する。

- TotalとValidatedが一致する。
- ValidatedとPassedが一致する。
- Failedが0である。
- Validation ResultがPASSである。
- 終了コードが0である。

Scenario数は現行の対象ディレクトリに基づいて確認し、
過去のScenario数を固定値として扱わない。

終了コード、対象件数、成功件数、失敗件数、
検証処理時間を実測結果として報告する。

静的検証、ScenarioRunnerTest、Gui.exeを使用したE2E試験は
それぞれ異なる検証である。

静的検証の成功をE2E試験の成功として扱わない。

## DiagnosticLogAnalyzerTest

参照先：

```text
DiagnosticLogAnalyzer_Test.slnx
DiagnosticLogAnalyzerTest/DiagnosticLogAnalyzerTest.csproj
```

専用テストWorkflowが存在しない場合は、現在のプロジェクト構成を確認する。

他のMSTestプロジェクトに準じた推奨手順：

```powershell
& $msbuild DiagnosticLogAnalyzer_Test.slnx /restore /m /p:Configuration=Debug /p:Platform=x64

if ($LASTEXITCODE -ne 0) {
    throw "DiagnosticLogAnalyzerTest build failed."
}
```

今回のビルドで生成されたDiagnosticLogAnalyzerTest.dllを特定し、VSTestで実行する。

この手順は既存プロジェクト構成から導いた推奨であり、ローカルで検証済みのGuiTest手順とは区別する。

## テスト成果物の特定

テストDLLを探索する場合は、今回のConfiguration、Platform、TargetFrameworkに対応する成果物を使用する。

複数のDLLが存在する場合、検索結果の先頭を無条件に採用しない。

以下を確認する。

- 対象プロジェクト名
- Configuration
- Platform
- TargetFramework
- 今回のビルド結果
- 必要に応じてファイル更新日時

ビルド失敗後に以前のDLLを実行して、現在のコードが検証済みであると判断しない。

## TRXによるテスト結果の確認

必要に応じて、VSTestのTRXロガーを使用する。

```powershell
& $vsTest $testAssembly `
    "/Platform:x64" `
    "/Logger:trx;LogFileName=GuiTest.trx" `
    "/ResultsDirectory:TestResults"
```

既存WorkflowではTRXを読み込み、実行件数が0でないことを確認している。

対象テストに応じてログファイル名を変更する。

TRXを使用する場合は、今回生成された結果であることを確認し、過去の結果と混同しない。

## アプリ本体のビルド

既存のリリースビルド方式は以下を参照する。

```text
Tools/build_release.bat
```

このbatはMSBuildの候補パスを探索し、ShikigamiApp.slnxをRelease、x64でRebuildする。

ビルドコマンドの例：

```powershell
& $msbuild ShikigamiApp.slnx /t:Rebuild /m /p:Configuration=Release /p:Platform=x64 /v:minimal
```

build_release.batはビルド専用ではない。

以下の処理も含まれる。

- Gitタグの取得
- パッケージディレクトリの作成
- ファイルのコピー
- ZIPの生成
- 一時パッケージディレクトリの削除

通常のビルド確認だけを目的として、build_release.bat全体を実行しない。

既存batのMSBuild探索方法とビルドコマンドは参考にしてよい。

明示的な依頼なしにリリースパッケージを生成しない。

## ScenarioRunnerによるE2Eテスト

Guiの変更によって、UI入力、イベント、保存、読込、計算、状態遷移などに影響がある場合は、必要に応じてScenarioRunnerによる回帰確認を行う。

scenario-runner-domain Skillも参照する。

既存Workflowの例：

```text
.github/workflows/scenario-runner.yml
.github/workflows/scenario-runner-batch-reroll.yml
```

既存WorkflowとScriptから以下を確認する。

- 使用するConfiguration
- GuiおよびScenarioRunnerCliのビルド方法
- シナリオファイルの指定
- 作業ディレクトリ
- 必要な初期データ
- 実行ログ
- テスト結果の判定
- Batch実行と分析方法

単体テストの成功だけで、E2Eテストまで成功したと判断しない。

## カバレッジ計測

既存のカバレッジ計測Scriptを再利用する。

代表的なScript：

```text
Script/Measure-CoreTestCoverage.ps1
Script/Measure-GuiTestCoverage.ps1
Script/Measure-SaveDataTestCoverage.ps1
Script/Measure-ScenarioRunnerTestCoverage.ps1
Script/Measure-ScenarioE2ECoverage.ps1
```

各Scriptのパラメーター、対象バイナリ、PDB、runsettings、必要なカバレッジツールを確認する。

カバレッジScriptを通常のビルド手段と混同しない。

カバレッジを測定または分析する場合は、test-coverage-audit Skillも参照する。

明示的な依頼なしにカバレッジ計測を追加実行しない。

## PowerShellスクリプトの検証

- 実行前に、Windows PowerShell 5.1とPowerShell 7の利用可否、実行ファイル、エディションおよびバージョンを確認する。両方が利用できる場合は、変更に関連するPowerShellテストを両方で実行する。利用できない環境は未検証として扱う。
- `Script/Analysis/`を変更した場合は、変更箇所に対応する既存テストと、影響するデータフローに応じた回帰テストを実行する。既存の`Test*.ps1`とAssertionヘルパーを優先し、期待値やテスト本数を固定して将来の追加を妨げない。
- テストスクリプトは、対象のPowerShell実行ファイルを明示し、原則として次の起動オプションを使用する。

  ```powershell
  & $powerShellExecutable -NoProfile -ExecutionPolicy Bypass -File $testScript
  ```

  `Bypass`は起動したプロセスに限って指定し、システム全体やユーザーの実行ポリシーを変更しない。
- ASTによる構文検証と、スクリプトを実行するテストは別の検証として扱う。構文解析が成功しても実行時の動作検証を代替しない。
- テストのFixtureは一意な一時ディレクトリなどに分離し、`finally`等で成功・失敗の両方の経路から後始末する。既存のユーザーデータやテスト成果物をFixtureとして上書きしない。
- 実行結果にはPowerShellのエディション・バージョン、実行ファイル、コマンド、成功数・失敗数、プロセス終了コードを含める。テスト本数や期待成功件数を固定値として規則化しない。
- ローカルの分析テスト実行を目的に、ユーザーの承認なくGitHub Actionsを起動しない。
- 実装時のPowerShellバージョン互換性、JSON・ログ処理、文字コードおよび改行の規則は、coding-conventions Skillを参照する。

## ビルド警告の扱い

ビルドエラーと警告を区別する。

既存の警告が存在しても、今回の作業範囲と関係がなければ、警告解消のために無関係なコードを変更しない。

代表的な確認対象：

- .NET SDKのプレビュー版に関する通知
- Visual C++リンカー警告
- Nullable参照型に関する警告
- MSTest AnalyzerによるAssertion改善提案

今回の変更によって新たに発生した警告と、既存の警告を可能な範囲で区別する。

警告を隠すためだけにAnalyzerの設定やプロジェクト設定を変更しない。

## 環境不足時の打ち切り条件

以下の場合は、同様の探索やビルドを無制限に繰り返さない。

### MSBuildが見つからない場合

PATHおよびvswhere.exeによる探索を実施しても見つからない場合は、探索を打ち切る。

Visual Studioのエディション名やバージョンを推測して、候補パスを繰り返し生成しない。

### Visual C++ターゲットが不足している場合

Microsoft.Cpp.Default.propsなどが見つからない場合は、使用しているMSBuildとVisual C++環境を確認する。

Visual Studio付属MSBuildを使用しても必要なターゲットが存在しない場合は、不足するコンポーネントを報告する。

dotnet testなどへの置き換えを繰り返さない。

### ツールセットやSDKが不足している場合

現在のvcxproj、csproj、Workflowから要求されるツールセットやSDKを確認する。

環境不足を理由として、ユーザーの承認なしにプロジェクトのツールセットやTargetFrameworkを変更しない。

### ビルドが失敗した場合

最初の実質的なエラーを特定する。

今回のソース変更によるエラーと、環境不足や依存関係不足を区別する。

環境不足で継続できない場合は、必要な前提条件を報告して停止する。

ビルドに失敗した状態でテストを実行しない。

### VSTestが見つからない場合

定義された探索手順で見つからない場合は、テスト未実行として報告する。

無関係なテストランナーの導入や環境設定変更は行わない。

## 実行結果の報告

以下を簡潔に報告する。

1. 使用したソリューションまたはプロジェクト
2. ConfigurationとPlatform
3. 使用したMSBuild、テストランナー
4. 実際に実行したコマンド
5. ビルドの成否
6. テストの総数、成功数、失敗数
7. 終了コード
8. 今回の変更に関連する警告やエラー
9. 未実行または未確認の検証

テストが0件の場合はPASSと報告しない。

以前の成功結果を現在の変更に対する検証結果として使用しない。

## 主な参照先

| ファイル・ディレクトリ | 用途 |
|---|---|
| Tools/build_release.bat | リリースビルドとMSBuild探索 |
| .github/workflows/core_test.yml | CoreTest |
| .github/workflows/gui_test.yml | GuiTest |
| .github/workflows/save_data_test.yml | SaveDataTest |
| .github/workflows/scenario_runner_test.yml | ScenarioRunnerTest |
| .github/workflows/release-validation.yml | リリース前検証 |
| .github/workflows/scenario-runner.yml | E2Eテスト |
| .github/workflows/scenario-runner-batch-reroll.yml | Batch実行 |
| Script/ | 分析・計測・実行補助Script |
| *.slnx | ソリューション構成 |
| *.csproj | C#プロジェクト設定 |
| *.vcxproj | Visual C++プロジェクト設定 |

既存Workflowやプロジェクト設定が更新された場合は、現在の設定を根拠として手順を確認する。

本Skillに記載された過去の前提を、現在の環境で無条件に成立するものとして扱わない。
