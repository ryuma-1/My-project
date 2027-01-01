# C# の命名と書式

C# のコードの名前の付け方と書き方の規約。コードの置き場所と部品のつなぎ方は [architecture.md](architecture.md) を参照。

- 書式と命名の多くはリポジトリ直下の `.editorconfig` に書いてあり、Rider や Visual Studio が読み込んで警告し、整形する
- `.editorconfig` で表せない決まりは、この資料にだけ書く。迷ったら Microsoft の [C# コーディング規則](https://learn.microsoft.com/ja-jp/dotnet/csharp/fundamentals/coding-style/coding-conventions) に従う

## 命名

| 対象 | 書き方 | 例 |
| --- | --- | --- |
| 名前空間 | `Scripts/Runtime/` の下は `Game.` + フォルダ名 | `Game.Field` |
| クラス、構造体、列挙型、デリゲート | PascalCase | `SceneLoader` |
| インターフェース | `I` + PascalCase | `ISaveable` |
| メソッド、ローカル関数、プロパティ、イベント | PascalCase | `LoadAsync`、`IsLoading` |
| 定数（`const`）、`static readonly` | PascalCase | `SceneNames.Title` |
| private フィールド（`[SerializeField]` 付きも含む） | `_` + camelCase | `_sceneLoader`、`_speed` |
| private static フィールド（`static readonly` を除く） | `_` + camelCase | `_instanceCount` |
| 引数、ローカル変数 | camelCase | `sceneName` |
| 型引数 | `T` または `T` + PascalCase | `T`、`TValue` |

- public と protected のフィールドは作らない。外に見せる値はプロパティにする
- `UniTask` や `Task` を返すメソッドの名前は `Async` で終える（`LoadAsync`）。`.editorconfig` が警告するのは `async` を付けたメソッドだけなので、残りはレビューで確かめる
- 役割の名前（`〇〇Flow`、`〇〇LifetimeScope`）は [architecture.md](architecture.md) の「役割」に従う
- 略語も PascalCase の規則に従う（`HpGauge`、`UiRoot`。`HPGauge` にしない）
- テストのメソッド名は「テスト」の節に従う

## 書式

- インデントは空白4つ。タブは使わない
- 文字コードは UTF-8（BOM なし）、改行は LF、ファイルの最後は改行で終える
- 波括弧は、開き括弧も次の行に置く（Allman スタイル）
- `if`、`for`、`foreach`、`while` の中身が1文で、条件と同じ行に収まるときだけ波括弧を省略してよい。次の行に分けるときは必ず波括弧を付ける（`.editorconfig` が警告するのは中身が複数行にわたるときだけなので、残りはレビューで確かめる）

  ```csharp
  if (_isLoading) return;

  if (_interact.WasPressedThisFrame())
  {
      _sceneLoader.LoadAsync(SceneNames.Field).Forget(Debug.LogException);
  }
  ```

- 名前空間はブロックで書く（Unity の C# 9 ではファイルスコープの名前空間を使えない）
- `using` は `System` 系を先に並べ、残りはアルファベット順にする。使わない `using` は消す
- 1ファイルに型を1つ置き、ファイル名を型名と同じにする（Unity は MonoBehaviour と ScriptableObject のファイル名を型名と照らし合わせる）。型引数の数だけが違う同名の型（`Result<TValue, TError>` と `Result<TError>`）のファイル名は [error-handling.md](error-handling.md) に従う

## その他の決まり

- アクセス修飾子は省略しない。既定と同じ `private` も書く
- 継承させるつもりのないクラスには `sealed` を付ける
- 変更しないフィールドには `readonly` を付ける
- `var` は、右辺で型が分かるとき（`new`、キャスト、`as`）に使う。それ以外は型を書く

  ```csharp
  var items = new List<Item>();
  InputAction interact = actions.FindAction("Player/Interact", throwIfNotFound: true);
  ```

- `int` や `string` などは、`Int32` や `String` ではなくキーワードで書く

## コメント

- コメントとドキュメントコメント（`/// <summary>`）は日本語で書く

### コード中のコメント

- コードを読んでも分からないこと（そう書いた理由、守るべき制約、不具合や仕様の回避策）だけを書く。処理を言い換えただけのコメントは書かない

  ```csharp
  // 悪い例: 処理の言い換え
  // 読み込み中なら戻る
  if (_isLoading) return;

  // 良い例: そう書いた理由
  // 破棄済みの Object を null と判定させるため、?. ではなく != null で比べる
  if (_target != null)
  {
      _target.Play();
  }
  ```

- コメントアウトしたコードは残さない。前の状態は Git の履歴で見る
- 後でする作業は `// TODO(#Issue番号): 内容` の形で書く。Issue のない TODO は書かない

### ドキュメントコメントを付ける対象

- public と protected の型とメンバー（メソッド、コンストラクター、プロパティ、イベント、定数）には、例外なく付ける。外から使う人が中身を読まずに使い方を知れるようにするため。また、付け忘れの警告（後述）が出たら必ず書き漏らしだと分かるようにするため
- 名前だけで意味が分かる定数や、VContainer だけが呼ぶコンストラクターにも付ける
- private と internal のものには付けなくてよい。名前と、必要ならコード中のコメントで伝える
- インターフェースの実装と `override` には `/// <inheritdoc/>` を付ける。元のメソッドの説明に足すことがあるときは、代わりに `<summary>` を書く
- テストメソッドは「テスト」の節の「ドキュメントコメント」に従う

### ドキュメントコメントに書く項目

| 項目 | 付ける対象 | 書くこと |
| --- | --- | --- |
| `<summary>` | すべて | 何をするか、何を表すか。呼ぶ人が知っておくべき振る舞い（何もしないで戻る条件など） |
| `<param>` | 引数を取るメソッドとコンストラクターのすべての引数（`cancellationToken` を含む） | 引数の意味。受け付ける値に条件があれば、それも書く |
| `<typeparam>` | 型引数を持つ型とメソッド | 型引数の意味 |
| `<returns>` | 値を返すメソッド（`UniTask<T>` を含む） | 返す値の意味。`Result` を返すときは、成功したときの値と、失敗したときに返すエラーの種類 |

- `void` と `UniTask`（値を持たない）を返すメソッドには `<returns>` を書かない
- 型やメンバーの名前は `<see cref="..."/>` で書く。名前を変えたときに IDE が一緒に直し、間違った名前は警告されるため

```csharp
/// <summary>指定したシーンを読み込み、今のシーンと入れ替える。読み込み中に呼ばれたときは何もしないで戻る。</summary>
/// <param name="sceneName">読み込むシーンの名前。<see cref="SceneNames"/> の定数を渡す。</param>
/// <param name="cancellationToken">読み込みを待つのをやめるためのトークン。</param>
public async UniTask LoadAsync(string sceneName, CancellationToken cancellationToken = default)
```

```csharp
/// <summary>セーブデータを読み込む。</summary>
/// <param name="cancellationToken">読み込みを待つのをやめるためのトークン。</param>
/// <returns>
/// 読み込んだセーブデータ。セーブデータがないときは <see cref="LoadSaveError.NotFound"/>、
/// 読み込めない形に壊れているときは <see cref="LoadSaveError.Corrupted"/>。
/// </returns>
public async UniTask<Result<SaveData, LoadSaveError>> LoadAsync(CancellationToken cancellationToken = default)
```

### 書き漏らしの警告

- `Scripts/Runtime/` の asmdef と同じフォルダに `csc.rsp` を置き、コンパイラーにドキュメントファイルを作らせる。これで、付け忘れ（CS1591）、引数の `<param>` の書き漏らし（CS1573）、`cref` の誤り（CS1574）が、Unity のコンソールと IDE に警告として出る
- 警告を AI のレビューのヒントにも使う。そのため、出ていて当然の警告を残さない。`#pragma warning disable` や `-nowarn` で、ドキュメントコメントの警告を抑えない
- `Scripts/Runtime/` に asmdef を足すときは、同じ形の `csc.rsp` も一緒に置く。テストの asmdef の `csc.rsp` には `-doc` を書かない（テストは「テスト」の節に従う）。`-nullable:enable` は「null 許容参照型」の節で決めたもので、どの asmdef にも書く

  ```text
  -doc:Temp/Game.Core.xml
  -nullable:enable
  ```

  `-doc` のファイル名は asmdef の名前に合わせる。作ったファイルは使わないので、`Assets/` の外の `Temp/` に出す

### Inspector に出すフィールド

- `[SerializeField]` のフィールドには、すべて日本語の `[Tooltip]` を付ける。Inspector で値を入れる人が、コードを開かずに意味を知れるようにするため。単位や入れてよい値の範囲があれば、それも書く

  ```csharp
  [SerializeField, Tooltip("1秒に進むマスの数。")]
  private float _speed;
  ```

- `[Tooltip]` の付け忘れは警告では見つからないので、レビューで確かめる

## キャンセル

- `UniTask` を返すメソッドは、`CancellationToken` を最後の引数で受け取る。名前は `cancellationToken`、既定値は `default` にする

  ```csharp
  public async UniTask LoadAsync(string sceneName, CancellationToken cancellationToken = default)
  ```

- 受け取った `CancellationToken` は、中で呼ぶ非同期の処理にそのまま渡す
- MonoBehaviour が自分の破棄と一緒に止める処理には、`destroyCancellationToken` を渡す（UniTask の `GetCancellationTokenOnDestroy()` は使わない）
- 呼んだ側が消えても続けたい処理（シーンの読み込みなど）は、渡さずに既定値のまま呼ぶ

## null 許容参照型

null が入ることのある参照には型に `?` を付け、null を入れないはずの所に null が入りそうなコードを、コンパイラーの警告で見つける。使うと決めた理由は [ADR-0013](adr/0013-nullable-reference-types.md) を参照。

- テストも含むすべての asmdef で、同じフォルダの `csc.rsp` に `-nullable:enable` を書いて有効にする。ファイルごとの `#nullable` は書かない
- 警告は残さない。`#pragma warning disable` や `-nowarn` でも抑えない
- null がありうるフィールド、引数、戻り値、ローカル変数は `Item?` のように書く。`?` のない型には null を入れない
- 想定内の失敗は、`?` を付けた戻り値ではなく `Result` で返す（[error-handling.md](error-handling.md)）
- コンストラクターの後に必ず値が入る MonoBehaviour のフィールド（`[SerializeField]` の参照、`Awake` や `[Inject]` のメソッドで入れるもの）には `= null!` を付ける。コンパイラーには後から入ることが分からず、未初期化の警告（CS8618）が出るため

  ```csharp
  [SerializeField, Tooltip("地面のタイルマップ。")]
  private Tilemap _ground = null!;

  private Camera _camera = null!;
  ```

- MonoBehaviour でも、途中で本当に null になるフィールドは `= null!` ではなく `?` を付ける
- `!` は、上の `= null!` のほかには、null にならないことが確かなのにコンパイラーには分からない所でだけ使う
- 実行時に null が入るのを止める仕組みではない。JSON、null の注釈のないライブラリ（UniTask、VContainer、Input System など）、Inspector から来る null には警告が出ない。JSON とライブラリから来る値は、null がありうるなら受け取る所で確かめる。Inspector の設定漏れは、コンポーネントでは確かめず、次の節の `SerializedReferenceTests` で見つける

## Unity の Object の null

- Unity の Object（MonoBehaviour、GameObject、ScriptableObject など）は、破棄された後も `== null` が `true` になるよう上書きされている。`?.`、`??`、`??=`、`is null` はこの上書きを通らず、破棄済みの Object を null ではないと判定する
- そのため、Unity の Object には `?.`、`??`、`??=`、`is null`、`is not null` を使わず、`== null` と `!= null` で比べる

  ```csharp
  if (_target != null)
  {
      _target.Play();
  }
  ```

- `.editorconfig` でも null 許容参照型の警告でもこの誤用を検出できないので、レビューで確かめる

### 設定されていない参照の検出

- `[SerializeField]` の参照は、すべて Inspector で設定する。空のままでもよい参照は作らない
- 設定漏れは、EditMode テストの `SerializedReferenceTests` で見つける。`Assets/_Project/` のすべてのシーンとプレハブを開き、自作のコンポーネントの参照（配列の要素と、入れ子にしたクラスの中も含む）が空なら、場所とフィールドの名前を出して失敗する
- そのため、設定漏れを調べる null の確認やログを、コンポーネントの側には書かない。テストをすり抜けた設定漏れは、使ったときに Unity が投げる例外で止まる（[error-handling.md](error-handling.md)）
- 要素が0個の配列、ScriptableObject のアセットの中、スクリプトが見つからないコンポーネントは、このテストでは見つからない
- シーンに置いて使うプレハブの参照のうち、シーンの物を指すものは、プレハブの側では空になり、このテストに失敗する。そうした参照は `[SerializeField]` にせず、DI で受け取る

## テスト

### 1つのテストで確かめること

- 1つのテストで確かめる振る舞いは1つにする。失敗したテストの名前だけで、何が壊れたかが分かるようにするため
- Assert も原則1つにする。最初に失敗した Assert でテストが止まり、後ろの Assert は結果が出ないため（このプロジェクトの NUnit は Unity 版の 3.5 系で、失敗をまとめて出す `Assert.Multiple` がない）
- 1つの振る舞いを確かめるのに Assert が複数要るときは、複数書いてよい。そのときは次のようにする
  - まとめて比べられるものは、1つの Assert にまとめる（座標は `x` と `y` を別々に比べず、`Vector2` のまま `Is.EqualTo` で比べる）。失敗したときに、全体の期待値と実際の値が表示されるため
  - まとめられないときは、各 Assert にメッセージを付け、どれで落ちたかを区別できるようにする
- 続きを実行するための前提を確かめる Assert（「ルート LifetimeScope が生成されている」など）も、増やしてよい
- 別々の理由で壊れうる確認は、テストを分ける（キーボードの割り当てとゲームパッドの割り当ては、片方だけが壊れることがあるので、別のテストにする）

### メソッド名

- `対象_条件_結果` の形式で、英語の PascalCase で書く
  - 対象: 確かめるメソッド、プロパティ、アセットや設定の名前（`LoadAsync`、`PlayerMap`）
  - 条件: 入力や前提の状態（`TitleToField`）
  - 結果: 期待する結果を、三人称単数の動詞で始めて書く（`KeepsRootScope`、`HasKeyboardBinding`）
- 条件がない（いつでも成り立つ）ときは、`対象_結果` にしてよい（`PlayerMap_HasOnlyMoveInteractCancelMenu`）

### ドキュメントコメント

- すべてのテストメソッドに、日本語の `/// <summary>` で、条件と期待する結果を書く
- 引数を取るテスト（`[TestCase]`）には、`<param>` で引数の意味を書く

```csharp
/// <summary>Player マップは Move、Interact、Cancel、Menu の4つのアクションだけを、この順に持つ。</summary>
[Test]
public void PlayerMap_HasOnlyMoveInteractCancelMenu()
```

### アサートの書き方

- 制約の書き方（`Assert.That(実際の値, Is.EqualTo(期待値))`）で書く。`Assert.AreEqual` や `Assert.IsTrue` などの従来の書き方は使わない
- 理由: 失敗したときに期待した内容と実際の値が表示される。期待値と実際の値の順番を取り違えにくい。NUnit の新しい機能は制約の書き方にだけ加わる
- 例外が投げられることを確かめるときも、`Assert.ThrowsAsync` は使わず、`try` / `catch` で書く。`Assert.ThrowsAsync` はメインスレッドを止めて待つので、エディターが固まることがあると Unity が注意しているため

### アサートのメッセージ

- 失敗したときの既定の出力で何が壊れたか分からない Assert にだけ、日本語のメッセージを付ける。null の確認（`Is.Not.Null`）、真偽値（`Is.True`）、同じインスタンスかどうか（`Is.SameAs`）など
- `Is.EqualTo` や `Has.Some` のように期待値と実際の値が出る Assert には付けない

### 準備

- 準備は各テストの中に書く。何を準備したかがテストを読むだけで分かり、テストどうしが状態を共有しないようにするため
- 複数のテストで同じ準備をするときは、private の補助メソッドにまとめ、各テストの最初で呼ぶ。準備で得たものは、フィールドではなく戻り値で受け取る
- `[SetUp]`、`[UnitySetUp]`、`[OneTimeSetUp]`、`[UnityOneTimeSetUp]` で準備を共有しない
- 後片付けは `[TearDown]` に書く。テストの最後に書くと、Assert が失敗したときに実行されないため

### 非同期のテスト

- 非同期の処理を待つテストは、`async Task` を返す `[Test]` で書き、UniTask を返す処理はそのまま `await` する
- `async void` や `UniTask` を返すテストは書かない。`async void` は実行されず、`UniTask` を返すテストは例外で失敗する
- `[UnityTest]`（`IEnumerator` を返すテスト）は、Unity の yield 命令（`EnterPlayMode`、`ExitPlayMode`、ドメインリロードなど）を待つときだけ使う。そのときは本体を `UniTask.ToCoroutine` で包む
- Unity Test Framework は、`OperationCanceledException` で終わった `async Task` のテストを成功と報告する。最後の Assert まで進んでいなくても成功になるので、キャンセルしうる処理を待つテストでは、`OperationCanceledException` を捕まえて `Assert.Fail` にする

  ```csharp
  try
  {
      await dialogue.PlayAsync();
  }
  catch (OperationCanceledException e)
  {
      Assert.Fail($"想定外のキャンセル: {e}");
  }
  ```

- タイムアウトしたテストは失敗と記録されるが、待っていた処理は止まらずに動き続ける。タイムアウトしたテストの後に続くテストの失敗は、その処理に巻き込まれたものの場合がある

```csharp
/// <summary>Title から Field へ切り替えた後も、ルート LifetimeScope が同じインスタンスのまま残る。</summary>
[Test]
public async Task LoadAsync_TitleToField_KeepsRootScope()
{
    RootLifetimeScope root = await LoadFieldFromTitleAsync();

    Assert.That(Object.FindAnyObjectByType<RootLifetimeScope>(), Is.SameAs(root), "ルート LifetimeScope が切り替えの前と別のインスタンスになっている");
}
```
