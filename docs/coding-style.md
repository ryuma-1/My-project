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
- テストのメソッド名の形式は〔未定〕（#47 で決める）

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
- コメントとドキュメントコメント（`/// <summary>`）は日本語で書く

## キャンセル

- `UniTask` を返すメソッドは、`CancellationToken` を最後の引数で受け取る。名前は `cancellationToken`、既定値は `default` にする

  ```csharp
  public async UniTask LoadAsync(string sceneName, CancellationToken cancellationToken = default)
  ```

- 受け取った `CancellationToken` は、中で呼ぶ非同期の処理にそのまま渡す
- MonoBehaviour が自分の破棄と一緒に止める処理には、`destroyCancellationToken` を渡す（UniTask の `GetCancellationTokenOnDestroy()` は使わない）
- 呼んだ側が消えても続けたい処理（シーンの読み込みなど）は、渡さずに既定値のまま呼ぶ

## Unity の Object の null

- Unity の Object（MonoBehaviour、GameObject、ScriptableObject など）は、破棄された後も `== null` が `true` になるよう上書きされている。`?.`、`??`、`??=`、`is null` はこの上書きを通らず、破棄済みの Object を null ではないと判定する
- そのため、Unity の Object には `?.`、`??`、`??=`、`is null`、`is not null` を使わず、`== null` と `!= null` で比べる

  ```csharp
  if (_target != null)
  {
      _target.Play();
  }
  ```

- `.editorconfig` ではこの誤用を検出できないので、レビューで確かめる
- `[SerializeField]` の参照が設定されていないときの検出方法は〔未定〕（#12 で決める）
