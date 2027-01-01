# null 許容参照型をすべての asmdef で有効にする

C# の null 許容参照型を、テストも含むすべての asmdef で有効にする。null がありうるかどうかを型に書き（`Item` と `Item?`）、食い違いを、ゲームを動かす前にコンパイラーの警告で見つけるためである。

これから書く Model（進行フラグ、所持品、セーブする内容）は純粋な C# なので、この検査がよく効く。「想定内の失敗は null ではなく `Result` で返す」（[ADR-0007](0007-result-type-for-expected-failures.md)）、「`[SerializeField]` の参照は必ず設定する」という今の規約とも向きが同じで、ほとんどの型は `?` なしで書ける。後から入れるほど直す量が増えるので、コードが少ないうちに入れる。

有効にするには、asmdef ごとの `csc.rsp` に `-nullable:enable` を書く。コンストラクターの後に値が入る MonoBehaviour のフィールドには、未初期化の警告（CS8618）が出るので、`= null!` を付ける。規約の中身は [coding-style.md](../coding-style.md) の「null 許容参照型」に書く。

Unity の Object の `==` の上書きとは衝突しない。Unity 6000.3.11f1 に付属するコンパイラーで確かめたところ、`if (_target != null)` の後は null でないと正しく判定され、余計な警告は出なかった。有効にしたときに既存のコードに出た警告は9件で、8件が CS8618、1件が null の代入（CS8625）だった。

## Considered Options

- 使わない: `?` や `= null!` を書く手間はないが、null の渡し間違いや入れ忘れをレビューと実行時の例外でしか見つけられないため不採用。
- ファイルごとに `#nullable enable` を書く: 少しずつ広げられるが、書き忘れたファイルだけ検査されない。今は全体を一度に直せる量なので不採用。
- CS8618 を `-nowarn` で抑える: フィールドに `= null!` を書かずに済むが、Model の本当の入れ忘れも見つからなくなるため不採用。
- 後から値が入るフィールドを `Camera?` のように宣言する: 使うたびに null の確認か `!` が要る。設定漏れの確認をコンポーネントの側に書かない規約とも合わないため不採用。

## Consequences

- 実行時の動きは変わらず、null が入るのを止めるわけではない。JSON、Inspector、null の注釈のないライブラリ（UniTask、VContainer、Input System など）から来る null には警告が出ない。
- Unity の Object への `?.` や `??` の誤用と、破棄済みの Object の使用は、有効にしても見つからない。今までどおり、規約とレビューで防ぐ。
- `= null!` を付けたフィールドは、本当に入れ忘れても警告が出ない。`[SerializeField]` の設定漏れは `SerializedReferenceTests` で見つけ、それ以外は使ったときの例外で気づく。
- asmdef を足すときは、`-nullable:enable` を書いた `csc.rsp` も置く。
