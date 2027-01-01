# 失敗の返し方

メソッドが失敗したときの返し方と、例外を使ってよい場面の規約。この方針を選んだ理由は [ADR-0007](adr/0007-result-type-for-expected-failures.md) を参照。

## 失敗の分け方

| 失敗 | 例 | 返し方 |
| --- | --- | --- |
| 想定内の失敗 | セーブデータがない、壊れている。アイテムが足りない。キーで引いて見つからない | `Result` で返す |
| プログラムやデータの誤り | 使い道のないアイテム（大事なものなど）で `Use` を呼んだ。定義データに必要なキーがない。参照が設定されていない | 例外を投げて止める |
| キャンセル | `CancellationToken` で止められた | `OperationCanceledException` のまま流す |

- 想定内の失敗とは、ゲームの中で普通に起こり、呼び出し側が分岐して扱う結果を指す
- 迷ったら「呼び出し側がこの失敗を受けて、別の処理に進むか」で分ける。進むなら想定内の失敗、バグを直すしかないなら誤り

## 想定内の失敗は Result で返す

- 自分たちで書くメソッドが想定内の失敗を返すときは、同期でも非同期でも `Result` で返す。`bool TryXxx(out T)` や null で返すメソッドは作らない
- 非同期のメソッドは `UniTask<Result<TValue, TError>>` を返す

  ```csharp
  public async UniTask<Result<SaveData, LoadSaveError>> LoadAsync(CancellationToken cancellationToken = default)
  ```

- 「使えるか」を答えるだけの問い合わせ（`CanUse` など）は失敗ではないので、`bool` で返してよい。ボタンを押せるかどうかの表示などに使う
- .NET や Unity の API（`Dictionary.TryGetValue`、例外を投げる `File.ReadAllTextAsync` など）は、メソッドの中で使ってよい。外に返すときに `Result` に包む

### 失敗の理由は処理ごとの enum にする

- `TError` には、その処理で起こる失敗だけを並べた enum を使う。理由が1つしかなくても enum を作る

  ```csharp
  public enum LoadSaveError
  {
      NotFound,
      Corrupted,
  }
  ```

- 名前は `〇〇Error` にし、使うメソッドと同じフォルダに置く
- いくつもの処理で共有するエラー型は作らない。型を見れば、その処理で何が起こり得るかが分かるようにするため
- 失敗の詳しい説明をログに出すときは、呼び出し側か、失敗を見つけた場所で `Debug.Log` などに書く。`Result` には文字列を持たせない
- プレイヤーに見せる文章は、エラーの値から文章のキーで引く（[architecture.md](architecture.md) の「定義データ」と同じ）

### 受け取り方

- 値は `TryGetValue` で、失敗の理由は `TryGetError` で取り出す（Rust の `if let Ok(value)`、`if let Err(error)` と同じ考え方）

  ```csharp
  Result<SaveData, LoadSaveError> result = await _saveStore.LoadAsync(cancellationToken);
  if (result.TryGetValue(out SaveData? data))
  {
      _progress.Restore(data);
      await _sceneLoader.LoadAsync(SceneNames.Field, cancellationToken);
  }
  else if (result.TryGetError(out LoadSaveError error))
  {
      _view.ShowLoadError(error);
  }
  ```

- 値の型（`TValue`）がクラスなどの参照型のときは、失敗すると `data` が null になるので、`out` の型に `?` を付ける（[coding-style.md](coding-style.md) の「null 許容参照型」）。`if` の中では null でないと判定されるので、確かめ直さなくてよい。`int` や enum などの値型のときは `?` を付けない
- 失敗の側の分岐（上の `else if`）を書いたかどうかは、コンパイラでは分からないので、レビューで確かめる
- `Match` は、両方の分岐で値を作るとき（表示する文章を選ぶなど）に使ってよい。ラムダの中では `await` を書けないので、非同期の処理を続けるときは `TryGetValue` と `TryGetError` で書く
- `Unwrap` は、テストと、失敗しないことが確かな場所でだけ使う

## 例外は誤りにだけ使う

- プログラムやデータの誤りを見つけたら、その場で例外を投げて止める。誤りを Result にして先へ流さない
- 例外を catch して処理を続けてよいのは、.NET や Unity の API が投げる例外を、想定内の失敗に変えるときだけ。そのときは起こり得る例外の型（`IOException` など）だけを catch し、`Exception` はまとめて catch しない

  ```csharp
  string json;
  try
  {
      json = await File.ReadAllTextAsync(path, cancellationToken);
  }
  catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
  {
      return Result<SaveData, LoadSaveError>.Err(LoadSaveError.NotFound);
  }
  ```

- `OperationCanceledException` は Result に変えず、catch したら投げ直す
- 誤りの例外は catch せず、次の受け止め先に任せる。どれも既定でログに出す

  | 例外が起きる場所 | 受け止め先 |
  | --- | --- |
  | `RegisterEntryPoint` で登録したクラスの `Start`、`Tick`、`StartAsync` など | VContainer。既定では `Debug.LogException` に渡す |
  | `.Forget()` した UniTask | `.Forget()` に渡した例外の受け取り先（`CLAUDE.md` の決まりで `Debug.LogException` などを必ず付ける） |
  | MonoBehaviour の `Update`、UI のコールバックなど | Unity。その呼び出しだけを中断してログに出す |

- VContainer の受け止め先は `builder.RegisterEntryPointExceptionHandler` で差し替えられるが、スコープごとに決まり、親のスコープの登録は子に届かない。差し替えるときは、各画面の LifetimeScope で同じものを登録する。差し替えるかどうか（例外が起きたらオートセーブを止める、ログをファイルに残す、など）は〔未定〕（#60 で決める）

## Result の型

型を2つ置く。どちらも `readonly struct` で、成功か失敗のどちらか一方だけを持つ。置くアセンブリは〔未定〕（Model からも参照できる場所が要る。型を追加する Issue で、[architecture.md](architecture.md) と一緒に決める）。

| 型 | 使う場面 | ファイル |
| --- | --- | --- |
| `Result<TValue, TError>` | 成功したときに値を返す | `Result.cs` |
| `Result<TError>` | 成功したときに返す値がない | `ResultOfTError.cs` |

型引数の数だけが違う同名の型なので、ファイル名だけ「型名と同じ」の規約（[coding-style.md](coding-style.md)）の例外にする。

公開するメンバー:

| メンバー | `Result<TValue, TError>` | `Result<TError>` | 中身 |
| --- | --- | --- | --- |
| `Ok(...)` | `Ok(TValue value)` | `Ok()` | 成功を作る |
| `Err(TError error)` | ○ | ○ | 失敗を作る |
| `IsOk`、`IsErr` | ○ | ○ | 成功か失敗か |
| `TryGetValue([MaybeNullWhen(false)] out TValue value)` | ○ | なし | 成功なら値を入れて `true` を返す |
| `TryGetError(out TError error)` | ○ | ○ | 失敗なら理由を入れて `true` を返す |
| `Match(onOk, onErr)` | ○ | ○ | 成功か失敗かで関数を選んで呼び、その戻り値を返す |
| `Map(mapper)` | ○ | なし | 成功のときだけ値を変換する |
| `MapErr(mapper)` | ○ | ○ | 失敗のときだけ理由を変換する |
| `Unwrap()` | ○ | ○ | 成功なら値を返す（`Result<TError>` は何もしない）。失敗なら `InvalidOperationException` |
| `UnwrapOr(TValue fallback)` | ○ | なし | 成功なら値、失敗なら `fallback` を返す |

- `default(Result<...>)` は失敗になり、理由には enum の先頭の値が入る。`Ok` か `Err` を使わずに作らない
