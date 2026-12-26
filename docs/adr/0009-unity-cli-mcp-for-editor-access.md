# Claude Code からの Unity エディタの操作には、公式 Unity CLI の MCP を使う

Claude Code がエディタのコンソールのログを読み、EditMode テストを走らせ、コンパイルエラーを確かめるために、Unity 公式の Unity CLI に含まれる MCP サーバー（`unity mcp`）を使う。設定はリポジトリ直下の `.mcp.json` に書いてコミットし、`--exclude-annotations destructive` を付けて、削除や C# の任意実行などの destructive なツールを外す。

公式 CLI を選んだのは、この環境で引っかかる点がないためである。CLI は無料で、Unity AI の契約は要らない。Unity 側に要る `com.unity.pipeline` はすでに `Packages/manifest.json` に入っていた。設定にマシンごとのパスや秘密情報が入らないため、`.mcp.json` をそのままコミットできる。Unity の AI Assistant パッケージに内蔵されていた MCP サーバーは非推奨になり、Unity はこの CLI への移行を案内している。候補の比較と出典は [unity-mcp-survey.md](../research/unity-mcp-survey.md) にある。

公開するツールの範囲は、destructive の注釈が付いたものを外す形にした。外れるのは、アセットやオブジェクトの削除、C# の任意実行（`script_eval`、`script_run`）、設定の書き換え、ビルド、画面の撮影（`capture_*`）などである。目的の 3 つ（ログ、テスト、コンパイル）のほか、シーンの階層や選択中のオブジェクトを読む操作と、GameObject の作成、コンポーネントのプロパティの変更、シーンの保存など、シーンやアセットの一部を書き換える操作は残る。

## Considered Options

- CoplayDev/unity-mcp: 利用者が最も多い第三者製。Unity 6.3 以降で AI Assistant パッケージと DLL が衝突するという報告がある。また、Unity 側の設定ボタンがプロジェクト単位の Claude Code の設定を消すため、`.mcp.json` をコミットする運用と合わないので不採用。
- IvanMurzak/Unity-MCP: プロジェクトのパスに空白を含められない（このリポジトリは `My project`）。既定ではクラウドを中継するため不採用。
- CoderGamester/mcp-unity: C# の任意実行がなく、目的の 3 機能もそろっているが、Node.js が要る。また、生成される設定に絶対パスとパッケージ更新で変わるパスが入り、手で直さないとコミットできないため不採用。
- MCP を使わず、バッチモードの Unity でテストを走らせる: エディタが開いている間は、同じプロジェクトをバッチモードで開けないため不採用。
- 公開範囲を目的の 3 機能だけに絞る（`--tools`）: より安全だが、シーンの状態を読むなどの用途にも使えるよう、destructive だけを外す形を選んだ。
- `unity mcp configure claude-code` で登録する: ユーザー単位の設定に入り、リポジトリで共有できない。また、`--tool-groups` 形式で登録されるため、C# の任意実行（`script_eval`、`script_run`）が残るので不採用。

## Consequences

- 各マシンで Unity CLI をインストールし、`unity` が PATH にある必要がある。
- ツールはエディタが開いているときだけ使える。
- 画面を PNG で撮るツール（`capture_*`）も destructive 扱いのため、MCP からは使えない。画面の状態は、シーンの階層などのデータで確かめる。
- C# の任意実行は MCP からは外れるが、Unity CLI 自身は無効にできない。Bash から `unity eval` などを呼べば実行できる。Claude Code の deny ルールでの封じ込めは今回入れておらず、Claude Code が Bash の実行前に求める許可で止める。
- ツールの数（約 130）は CLI と Pipeline の版で変わる。版を上げたら、外したいツールが外れているかを確かめる。
