# Unity の asmdef の分け方の調査（2026-12）

調査日: 2026-12-27 ／ 対象: Unity 6000.3.11f1、Unity Test Framework 1.6.0、VContainer 1.20.0、UniTask 2.5.11、R3（未導入）。比べる計画は [architecture.md](../architecture.md) の「置き場所 → コード」と [ADR-0003](../adr/0003-rails-style-conventions-on-vcontainer.md)、作業は #37

この調査をもとに、#37 では下の提案のうち A1、B1、C1 を選んだ。

## 結論

Unity の公式ドキュメントは、asmdef を層で分けるか、機能や画面で分けるかを推奨していない。マニュアルにあるのは、分ける理由（再コンパイルの範囲を狭める、型の参照を制限する、プラットフォームごとにコンパイルする）と、守る制約（循環参照の禁止、Editor と Runtime のコードの分離、テストは専用のアセンブリに入れる）だけで、数の目安もない。はっきりした慣習があるのは UPM パッケージの配置で、`Runtime/`、`Editor/`、`Tests/Runtime/`、`Tests/Editor/` に一つずつ置き、名前は `<組織>.<パッケージ>`、`.Editor`、`.Tests`、`.Editor.Tests` とする。これはパッケージ向けの決まりで、ゲーム本体のコードについての記述はない。Unity 公式サンプルの Boss Room は VContainer を使い、機能単位の asmdef を十数個置き、テストは一つの asmdef にまとめている。

このプロジェクトの計画（Core、Models、画面ごとの asmdef、画面どうしは参照しない）は、公式の制約に反していない。分け方の良し悪しは公式に基準がないので、このプロジェクトの目的に照らして判断する。#37 の前に決めておくことが三つ見つかった。

1. 中身のない `Game.Models` を作ると、Unity はコンパイルのたびに「will not be compiled」の警告を出す（Unity のソースで確認）。[coding-style.md](../coding-style.md) の「出ていて当然の警告を残さない」とぶつかる。参照している側はエラーにならず、参照は黙って捨てられる。
2. `RootLifetimeScope`（`Game.Core`）は、シーンをまたいで残す Model を登録する（architecture.md「DI への登録」）。そのため `Game.Core` が `Game.Models` を参照する。この向きは architecture.md に書かれていない。Models が Core の型を使いたくなると循環参照になる。
3. テストの asmdef を「モードごとに一つ」のままにするか、「Runtime の asmdef ごと」に分けるか。公式はどちらも許し、どちらも推奨していない。

## 1. 分ける単位と、マニュアルに書かれていること

Unity 6.3 のマニュアル「[Organize scripts into assemblies](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files)」によると、アセンブリに分けると依存関係を整理しやすくなり、参照を細かく制御すれば不要な再コンパイルが減る。分ける単位は書かれていない。

「[Introduction to assemblies in Unity](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-intro)」は、既定の `Assembly-CSharp.dll` に全部入れたときの欠点を挙げている。一つのスクリプトを変えると他をすべて再コンパイルする。どのスクリプトからもどの型でも使える。すべてのスクリプトが全プラットフォーム向けにコンパイルされる。例の図は Main → Stuff → Library で、Main を変えても Stuff は再コンパイルされず、依存のない Library は別のプロジェクトで使い回しやすい。手順は、アセンブリごとにフォルダーを作って asmdef を置くこと。asmdef のあるフォルダーの下のスクリプトは、子フォルダーに別の asmdef か asmref がない限り、同じアセンブリに入る。コンパイルの順番は依存関係で決まり、指定できない。

「[Creating assembly assets](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-creating)」にも数や粒度の推奨はない。2022.3 のマニュアル（[Assembly definitions](https://docs.unity3d.com/2022.3/Documentation/Manual/ScriptCompilationAssemblyDefinitionFiles.html)）も同じだった。

アセンブリが多すぎることへの注意は、Unity 6.3 のマニュアルになかった。コンパイル時間について書かれているのは、プリコンパイル済みの DLL を一つ更新すると、それを自動で参照するすべてのアセンブリが再コンパイルされることだけで、対策として Override References で必要な DLL だけを参照する方法がある（[Referencing assemblies](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-referencing)）。Unity の公式ブログ（[Speed up your programmer workflows](https://unity.com/blog/engine-platform/speed-up-your-programmer-workflows)、2021-09）もマニュアルと同じ説明で、単位や数には触れていない。Unity ブログの寄稿記事（[Scaling Unity workflows](https://unity.com/blog/scaling-workflows-lessons-from-medium-to-large-projects)、2026-03、Mega Cat Studios の開発者）は、asmdef の価値はモジュールの境界を強制できることだとし、「many small assemblies」を使っていると書いている。注意点は循環依存だけを挙げている。Unity 社員ではない寄稿者の経験談なので、公式の推奨としては扱わない。

実例として Unity 公式の Boss Room（[com.unity.multiplayer.samples.coop](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop)、2026-12 時点で更新中）を見た。`Assets/Scripts/` の下に `Unity.BossRoom.Gameplay`、`ConnectionManagement`、`Audio`、`Navigation`、`UnityServices` などの機能単位の asmdef と、土台の `Infrastructure`、`Utils` がある。起動と組み立ての `Unity.BossRoom.ApplicationLifecycle` は一番上の層にあり、`Gameplay` を含む多くのアセンブリを参照する。VContainer を参照しているのは `Infrastructure`、`Gameplay`、`ApplicationLifecycle` など。

## 2. Runtime、Editor、Tests の分け方の慣習

明文化されているのは UPM パッケージの配置である。Unity 6.3 の「[Package layout for UPM packages](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/cus-pkg-lp/cus-pkg-development/cus-pkg-structure/cus-layout)」は、Package Manager が作る雛形として次の配置を示す。

```text
Editor/          <organization-name>.<package-name>.Editor.asmdef
Runtime/         <organization-name>.<package-name>.asmdef
Tests/Editor/    <organization-name>.<package-name>.Editor.Tests.asmdef
Tests/Runtime/   <organization-name>.<package-name>.Tests.asmdef
```

同じページによると、パッケージ内の `Editor/` や `Runtime/` というフォルダー名は慣習で、インポートの処理には影響しない。「[Create or edit the assembly definitions](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/cus-pkg-lp/cus-pkg-development/cus-asmdef)」は、始めは四つのフォルダーに一つずつで足り、サブフォルダーを別のアセンブリにするかは任意だとしている。Editor のコードが Runtime のコードを使うときは Editor の asmdef から Runtime の asmdef を参照し、逆向きにはできない。

asmdef の名前はプロジェクト内で一意にし、複数のプロジェクトで使うなら逆 DNS 形式を検討する（[Assembly Definition Inspector window reference](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/class-assembly-definition-importer)）。同じページは、参照を名前ではなく GUID で保存する「Use GUIDs」を「good practice」と呼んでいる。名前を変えても参照側を直さずに済むためである。

Assets 側では、asmdef を置いたフォルダーの下に `Editor` フォルダーがあると、そのスクリプトは `Assembly-CSharp-Editor` ではなく、上の asmdef のアセンブリに入る。各 `Editor` フォルダーに asmdef か asmref を置いて、Editor 用のアセンブリにまとめる（[Introduction to assemblies](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-intro)）。このプロジェクトには今のところ Editor のコードはない。

ライブラリはこの慣習に近い。VContainer 1.20.0 は `Runtime/VContainer.asmdef` と `Editor/VContainer.Editor.asmdef`、UniTask 2.5.11 は `Runtime/UniTask.asmdef` と `Editor/UniTask.Editor.asmdef` を持つ（どちらもこのプロジェクトの `Library/PackageCache` で確認）。UniTask と R3 は、DOTween や TextMeshPro などの外部パッケージとの連携を別の asmdef に分け、`versionDefines` でそのパッケージがあるときだけ有効にしている（UniTask は `UniTask.DOTween.asmdef`、R3 は[リポジトリのツリー](https://github.com/Cysharp/R3/tree/main/src/R3.Unity/Assets/R3.Unity)で確認）。これは依存先ごとに分けた例で、機能単位で分けた例としては使えない。

## 3. スクリプトのない asmdef の挙動

ドキュメントに記述がないので、Unity が公開している C# ソース [UnityCsReference](https://github.com/Unity-Technologies/UnityCsReference) の、このプロジェクトと同じ `6000.3.11f1` タグを読んだ。

- 警告が出る。`EditorCompilation.cs` の `WarnIfThereAreAssembliesWithoutAnyScripts` は、今のプラットフォームと define の条件に合う asmdef のうち、スクリプトが一つもないものについて、asmdef のパスに続けて「will not be compiled, because it has no scripts associated with it」と警告する（`Debug.LogWarningFormat`）。この処理はコンパイルのたびに呼ばれる（[EditorCompilation.cs @6000.3.11f1](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.3.11f1/Editor/Mono/Scripting/ScriptCompilation/EditorCompilation.cs)）。
- コンパイルされない。`EditorBuildRules.GetAllScriptAssemblies` はソースファイルを一つずつ所属するアセンブリに割り振って `ScriptAssembly` を作るので、ファイルのないアセンブリには `ScriptAssembly` ができない（[EditorBuildRules.cs @6000.3.11f1](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.3.11f1/Editor/Mono/Scripting/ScriptCompilation/EditorBuildRules.cs)）。
- 参照している側はエラーにならない。参照を組み立てる `AddScriptAssemblyReferences` は、参照先の `ScriptAssembly` が見つからなければ何もせずに次へ進むので、空の asmdef への参照は黙って捨てられる（同ファイル）。
- `CompilationPipeline.GetAssemblies()` には含まれない。このメソッドは上の `ScriptAssembly` の一覧を返す（[CompilationPipeline.cs @6000.3.11f1](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.3.11f1/Editor/Mono/Scripting/ScriptCompilation/CompilationPipeline.cs)）。
- `CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName` はパスを返す。このメソッドは読み込んだ asmdef ファイルの一覧（`CustomScriptAssemblies`）を名前で探すので、スクリプトの有無に関係なく見つかる（同ファイルと `EditorCompilation.TryFindCustomScriptAssemblyFromAssemblyName`）。

Unity の Asset Store 向けの検証パッケージも、スクリプトのない asmdef をエラーとして扱い、スクリプトを一つ以上置くか、不要なら asmdef を消すよう求めている（[Assemblies definition validation](https://docs.unity3d.com/Packages/com.unity.asset-store-validation@0.3/manual/assemblies_definition_validation.html)）。パッケージ公開時の検証なのでプロジェクト内の asmdef には適用されないが、Unity が空の asmdef を想定していないことは分かる。

ここまではソースを読んだ結果で、この Editor で空の asmdef を作って試してはいない。

## 4. テストの asmdef の分け方

Unity Test Framework の説明は、Unity 6.2 以降はマニュアルに移った（[com.unity.test-framework 1.6 のドキュメント](https://docs.unity3d.com/Packages/com.unity.test-framework@1.6/manual/index.html)）。マニュアルが決めているのは次のことだけで、「Runtime の asmdef ごとに一つ」と「モードごとに一つ」のどちらも推奨していない。

- テストは、NUnit を参照するテスト用アセンブリに入れる。テスト用アセンブリのコードは通常のビルドに含まれない（[Creating assembly assets](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-creating)）。
- Edit mode テストの asmdef は、対象プラットフォームを Editor だけにする。Play mode テストは専用の asmdef を持ち、テスト対象のコードがあるアセンブリを参照する。`Assembly-CSharp` は参照できない（[Edit mode and Play mode tests](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/test-framework-introduction/getting-started/edit-mode-vs-play-mode-tests)）。
- テスト用アセンブリの数に制限はなく、名前が一意であればよい（[Create a test assembly](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/test-framework-introduction/getting-started/workflow-create-test-assembly)）。
- パッケージでは `Tests/Editor` と `Tests/Runtime` に一つずつが雛形で、テストのフォルダー構成を細かくするなら asmdef を足してもよい。例の Runtime テストの asmdef は、パッケージの Runtime アセンブリだけを参照している（[Add tests to your package](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/cus-pkg-lp/cus-pkg-development/cus-tests)）。

調べた実例は、どれもテストの asmdef がモードごとに一つか、それより少なかった。

| リポジトリ | テストの asmdef |
|---|---|
| Boss Room | `Assets/Tests/Runtime/Unity.BossRoom.Tests.Runtime.asmdef` 一つで、Gameplay、ConnectionManagement、Infrastructure などをまとめて参照 |
| VContainer | `VContainer/Assets/Tests/VContainer.Tests.asmdef` 一つ（[ツリー](https://github.com/hadashiA/VContainer/tree/master/VContainer/Assets/Tests)） |
| UniTask | `Assets/Tests/UniTask.Tests.asmdef` と `Assets/Tests/Editor/UniTask.Tests.Editor.asmdef` |
| Input System | `Tests/IntegrationTests/Unity.InputSystem.IntegrationTests.asmdef` 一つ（`Library/PackageCache` で確認） |

VContainer、UniTask、Input System は Runtime のアセンブリが実質一つなので、Runtime の asmdef が複数あるときの参考になるのは Boss Room だけである。

## 5. VContainer と R3 に関係すること

VContainer の公式ドキュメントに、asmdef の分け方の記述は見つからなかった。関係する事実は次のとおり。

- `VContainerSettings` の Root Lifetime Scope は、`LifetimeScope` 型のフィールドにプレハブを入れる（[Project root LifetimeScope](https://vcontainer.hadashikick.jp/scoping/project-root-lifetimescope)、`VContainerSettings.cs` で確認）。フィールドの型は VContainer の基底クラスなので、`RootLifetimeScope` がどのアセンブリにあっても参照できる。シーンやプレハブはスクリプトを `.meta` の GUID で参照するので、Unity の中でファイルを移せば、アセンブリが変わっても参照は切れない（Unity の一般的な仕組みからの推論）。
- 親スコープを型で指定する `ParentReference` は、型の `FullName`（名前空間を含み、アセンブリ名は含まない）を文字列で保存し、読み込み済みの全アセンブリから探す（1.20.0 の `ParentReference.cs` で確認）。アセンブリを分けても、名前空間とクラス名が同じなら切れない。今のシーンとプレハブは `parentReference` の `TypeName` を使っていない（ローカルで確認）。
- VContainer の Source Generator は、VContainer.asmdef を参照するアセンブリのクラスを対象にする（[Source Generator](https://vcontainer.hadashikick.jp/optimization/source-generator)）。導入するなら DLL を Assets に置き、RoslynAnalyzer ラベルを付ける。Unity は、asmdef のあるフォルダーに置いたアナライザーを、そのアセンブリと参照元にだけ適用する（Unity 6.6 のマニュアルによる。6000.3 の該当ページは読んでいない）。今のところ導入の予定はない。
- R3 は二段階で入れる。コアの `R3` は NuGetForUnity で DLL として入れ、Unity 向けの `R3.Unity` は git URL で入れる（[R3 README](https://github.com/Cysharp/R3#unity)）。コアはプリコンパイル済みの DLL なので、`overrideReferences: false` の asmdef からは自動で参照される。`overrideReferences: true` の asmdef（今のテストの asmdef）から R3 の型を使うには、`precompiledReferences` に DLL 名を足す（[Assembly Definition Inspector window reference](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/class-assembly-definition-importer) の Override References の説明からの推論。DLL のファイル名は導入時に確かめる）。

Boss Room では、VContainer の組み立て役（`ApplicationLifecycle`）が一番上の層にあり、機能のアセンブリを参照している。このプロジェクトでは `RootLifetimeScope` が一番下の `Game.Core` にある。

## 6. その他の注意点

- 循環参照: 二つのアセンブリが互いを参照することは許されない。直すにはコードを整理するか、互いに参照するクラスを同じアセンブリに入れる（[Referencing assemblies](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-referencing)）。
- Auto Referenced: 無効にすると、`Assembly-CSharp` などの既定のアセンブリから自動では参照されなくなり、そのアセンブリを変えても既定のアセンブリは再コンパイルされない。ビルドに含まれるかどうかは変わらない（同ページと [Inspector reference](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/class-assembly-definition-importer)）。このプロジェクトの `Assets/` には asmdef の外のスクリプトがない（ローカルで確認）ので、今は影響しない。
- Override References: プリコンパイル済み DLL の自動参照を止め、指定したものだけを参照する。DLL を更新したときに全アセンブリが再コンパイルされるのを避けられる（同ページ）。
- Root Namespace: そのアセンブリに新しく作るスクリプトの既定の名前空間で、Rider と Visual Studio が使う（Inspector reference）。今の `Game.Runtime` は `Game` で、スクリプトはすでに `Game.Core`、`Game.Title`、`Game.Field` の名前空間を使っている。
- Assembly Definition Reference（asmref）: 別のフォルダーのスクリプトを、新しいアセンブリを作らずに既存のアセンブリへ入れる（[Assembly Definition Reference Inspector window reference](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/class-assembly-definition-reference-importer)）。今の計画では使わない。
- csc.rsp: Unity は asmdef ごとに、そのフォルダーの `csc.rsp` を探して読む（`EditorCompilation.UpdateCustomTargetAssembliesResponseFileData` が `assembly.PathPrefix` で探す。6000.3.11f1 のソースで確認）。asmdef を分けたら、それぞれのフォルダーに置く。coding-style.md の決まりと同じである。
- IL2CPP: アセンブリの数がビルド時間や実行時に与える影響について、公式の記述は見つからなかった。

## このプロジェクトの計画との比較

### 合っている点

- 依存を一方向にして循環参照を作らない（画面 → Core、Models）点は、マニュアルにある唯一の強い制約に沿っている。
- フォルダー一つに asmdef を一つ置くのは、マニュアルの手順と同じである。
- 画面単位に分け、土台のアセンブリを下に置く形は、機能単位で分ける Boss Room と同じ方向である。
- `Game.` という接頭辞で、プロジェクト内で一意という要件を満たす。逆 DNS 形式は複数のプロジェクトで使う場合の推奨なので、このプロジェクトには当てはまらない。
- asmdef ごとに `csc.rsp` を置く決まりは、Unity の読み込み方と合っている。

### 違う点、決まっていない点

1. 空の `Game.Models`。3. のとおり、作るとコンパイルのたびに警告が出る。`AssemblyLayoutTests` の `RuntimeAssembly_HasAsmdef("Game.Models")` は、空でもパスが返るので通るはずである（推論）。画面のアセンブリから `Game.Models` への参照も、エラーにならずに捨てられる。
2. Core と Models の向き。`RootLifetimeScope` に進行フラグなどの Model を登録するには、`Game.Core` が `Game.Models` を参照する。Models が Core の型（ゲーム全体の状態など）を使えば循環になる。architecture.md はこの向きを決めていない。
3. 一つの画面でしか使わないが、シーンをまたいで残したい Model。Field はマップのシーンがいくつあっても一つの画面だが、`FieldLifetimeScope` がシーンごとに作られるなら、Field だけで使う進行状態は `RootLifetimeScope` に登録することになる。そうすると `Game.Core` が `Game.Field` を参照する必要があり、画面のアセンブリを Core から切り離す規約とぶつかるおそれがある。Field の LifetimeScope の寿命は #14 で決めるので、ここでは指摘にとどめる（推論）。
4. テストの asmdef。architecture.md の「`Tests/` の下も `Scripts/Runtime/` と同じフォルダ構成にする」からは、`Tests/EditMode/Core/` のようにモードの下で分けるのか、`Tests/Core/EditMode/` のように asmdef ごとに分けるのかが読み取れない。
5. 参照の保存形式。マニュアルは GUID での参照を good practice としているが、このプロジェクトの asmdef は名前で参照している。VContainer、UniTask、Boss Room も名前で参照している。

### 提案

どれを採るかは人が決める。

A. 空の `Game.Models` の扱い

| 案 | 内容 | 利点 | 欠点 |
|---|---|---|---|
| A1 | #37 では `Game.Models` を作らない。二つ目の画面が Model を使うとき（コンパイルエラーが出たとき）に作る | 警告が出ない。必要になってから作るという規約の考え方と合う | #37 の完了条件と `AssemblyLayoutTests` の `RuntimeAssemblyNames` を直す。architecture.md の図と実物がしばらく食い違う |
| A2 | `Game.Models` を作り、警告は残す | 図どおりになる | coding-style.md の「出ていて当然の警告を残さない」に反する。最初の Model を置くまで警告が出続ける |
| A3 | `Game.Models` を作り、スクリプトを一つ置く（例: 共有しそうな Model を前倒しで移す） | 警告が出ず、図どおりになる | 今は二つの画面で使う Model がないので、置くものがない。中身のないスクリプトを置くのは「必要な分だけ書く」に反する |

調べた範囲では A1 が一番素直だが、#37 の完了条件が変わるので人が決める。

B. Core と Models の向き（architecture.md に一文足す）

| 案 | 内容 | 利点 | 欠点 |
|---|---|---|---|
| B1 | `Game.Core` → `Game.Models` の向きにする。Models は Game のどのアセンブリも参照しない | `RootLifetimeScope` を Core に置いたまま Model を登録できる。Model は状態とルールだけなので、参照なしで書けるはず | Core にある「ゲーム全体の状態」を Model が使いたくなったときに困る |
| B2 | `Game.Models` → `Game.Core` の向きにし、`RootLifetimeScope` を一番上の新しいアセンブリ（例: `Game.App`）へ移す | Boss Room と同じく、組み立て役が全体を参照する。`Game.App` が画面のアセンブリを参照すれば、3. の Field の問題も解ける | asmdef が一つ増え、architecture.md の図とテストを直す |

C. テストの asmdef

| 案 | 内容 | 利点 | 欠点 |
|---|---|---|---|
| C1 | 今の二つ（EditMode、PlayMode）のままにし、その中に `Tests/EditMode/Core/` のように Runtime と同じフォルダーを切る | 実例（Boss Room、UniTask）と同じ。asmdef が増えず、空のテスト asmdef もできない | テストからはすべての Game のアセンブリが見えるので、画面どうしを参照しない規約はテスト側では守られない |
| C2 | Runtime の asmdef ごとにテストの asmdef を作る（例: `Game.Core.Tests.EditMode`。パッケージの慣習に寄せるなら `Game.Core.Tests`） | テストも Runtime と同じ境界になり、パッケージの「Runtime ごとに Tests」の形に近い | 4 アセンブリ × 2 モードで最大 8 個になる。テストのない組み合わせは空の asmdef になり、A と同じ警告が出る |

どちらの案でも、architecture.md の「テスト」の節に、どちらの意味でフォルダー構成をそろえるかを一文書いておく。

D. 細かい設定（#37 の実装で決めればよいもの）

- 新しい asmdef の `rootNamespace` を、それぞれ `Game.Core`、`Game.Models`、`Game.Title`、`Game.Field` にする。今の名前空間と合い、IDE が新しいファイルに正しい名前空間を付ける。
- `autoReferenced` は今は影響しない（`Assembly-CSharp` にスクリプトがない）。`false` にすると、`Assembly-CSharp` にうっかりスクリプトを置いたとき、Game のアセンブリを使えないことで気づける。どちらでもよい。
- 参照は、名前のほうが差分も Claude も読みやすいので、今のまま名前でよいと考える（推論）。`Game.Runtime` から名前を変えるときは、テストの asmdef の参照も手で直す。
- R3 を入れたら、テストの asmdef（`overrideReferences: true`）で R3 の型を使うときだけ、`precompiledReferences` に R3 の DLL を足す。

## 確認済み・推論・未検証の区別

| 区分 | 内容 | 根拠 |
|---|---|---|
| 確認済み（公式） | 分ける単位や数の推奨はない。分ける理由は再コンパイルの範囲、参照の制限、プラットフォーム | Unity 6.3 マニュアル（Organize scripts into assemblies、Introduction、Creating assembly assets） |
| 確認済み（公式） | 循環参照は許されない。Override References で DLL 更新時の再コンパイルを避けられる。Auto Referenced はビルドに含まれるかに影響しない | Referencing assemblies、Inspector reference |
| 確認済み（公式） | UPM パッケージの配置と asmdef の名前の雛形。Runtime テストの asmdef の例は Runtime アセンブリだけを参照する | Package layout、Create or edit the assembly definitions、Add tests to your package |
| 確認済み（公式） | Edit mode テストは Editor 専用の asmdef、Play mode テストは専用の asmdef。テスト asmdef の数に制限や推奨はない | Edit mode and Play mode tests、Create a test assembly |
| 確認済み（公式） | GUID での参照を good practice としている | Inspector reference |
| 確認済み（ソース） | 空の asmdef は警告が出てコンパイルされず、参照は黙って捨てられ、`GetAssemblies()` には出ず、`GetAssemblyDefinitionFilePathFromAssemblyName` はパスを返す。csc.rsp は asmdef のフォルダーごとに読まれる | UnityCsReference `6000.3.11f1` の EditorCompilation.cs、EditorBuildRules.cs、CompilationPipeline.cs |
| 確認済み（ソース） | VContainer の `ParentReference` は型の FullName を保存し、全アセンブリから探す。`VContainerSettings.RootLifetimeScope` は `LifetimeScope` 型 | `Library/PackageCache` の VContainer 1.20.0 |
| 確認済み（実例） | Boss Room は機能単位の asmdef と一つのテスト asmdef を持ち、組み立て役は上の層にある。VContainer、UniTask、Input System のテスト asmdef は一つか、モードごとに一つ | GitHub のツリーと asmdef、`Library/PackageCache` |
| 確認済み（ローカル） | `Assets/` に asmdef の外のスクリプトはない。`parentReference` の `TypeName` は使われていない。スクリプトの名前空間は `Game.Core`、`Game.Title`、`Game.Field` | 2026-12-27 にファイルを検索 |
| 推論 | `AssemblyLayoutTests` は空の `Game.Models` でも通る | ソースの読解からの推論。実行していない |
| 推論 | `RootLifetimeScope` に Model を登録すると Core → Models の参照が要る。Field だけの永続状態は Core → Field の参照を求めるおそれがある | architecture.md の「DI への登録」と今のコードからの推論 |
| 推論 | テストの asmdef から R3 を使うには `precompiledReferences` に DLL 名が要る | Override References の説明からの推論。R3 は未導入 |
| 未検証 | この Editor で空の asmdef を作ったときに実際に警告が出るか | 実機で試していない（調査ではファイルを作らない約束のため） |
| 未検証 | アナライザーの適用範囲の規則が 6000.3 でも 6.6 と同じか | 6000.3 の該当ページを読んでいない |
| 見つからない | アセンブリが多すぎる場合の公式の注意、数の目安、IL2CPP への影響 | マニュアルと公式ブログで見つからなかった。フォーラムの経験談はあるが一次資料ではない |
