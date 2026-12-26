# Claude Code からの Unity エディタの操作には、公式 Unity CLI の MCP を使い、ツールは許可リストで絞る

Claude Code がエディタのコンソールのログを読み、EditMode テストを走らせ、コンパイルエラーを確かめるために、Unity 公式の Unity CLI に含まれる MCP サーバー（`unity mcp`）を使う。設定はリポジトリ直下の `.mcp.json` に書いてコミットする。公開するツールは `--tools` に名前を並べた許可リストで決め、193 個のうち 95 個に絞る。どれを許可したかは [unity-mcp.md](../unity-mcp.md) にある。

公式 CLI を選んだのは、この環境で引っかかる点がないためである。CLI は無料で、Unity AI の契約は要らない。Unity 側に要る `com.unity.pipeline` はすでに `Packages/manifest.json` に入っていた。設定にマシンごとのパスや秘密情報が入らないため、`.mcp.json` をそのままコミットできる。Unity の AI Assistant パッケージに内蔵されていた MCP サーバーは非推奨になり、Unity はこの CLI への移行を案内している。候補の比較と出典は [unity-mcp-survey.md](../research/unity-mcp-survey.md) にある。

ツールは分野ごとに許可する範囲を決めた。考え方は次のとおりである。

- シーン上の編集（GameObject、コンポーネント）は任せる。変更はエディタの中にとどまり、人間が見てから保存する。そのため、保存のツールは許可しない
- その場でファイルに保存される編集（プレハブの作成や書き戻し、マテリアル、アニメーション、プロジェクト設定、パッケージ、ビルド）は、読むだけか一部だけにする
- 取り返しのつかない操作（コミット前のアセットの削除、シーンを開き直して未保存の変更を失う、エディタの終了）は許可しない
- 任意のコードや、ほかのコマンドを代わりに動かせるツール（`script_eval`、`script_run`、`script_methodreload_reload*`、`job_start`、`job_batch`、`editor_invoke_menu`）は許可しない

許可リストの外の操作は、Bash から `unity command` を呼べば同じことができてしまう。そのため `.claude/settings.json` の deny ルールで、上の任意実行系の MCP ツールと、Bash からの `unity command`、`unity cmd`、`unity eval`、`unity run`、`unity mcp` を塞ぐ。deny ルールは Claude Code の許可モードによらず効く。

## Considered Options

- CoplayDev/unity-mcp: 利用者が最も多い第三者製。Unity 6.3 以降で AI Assistant パッケージと DLL が衝突するという報告がある。また、Unity 側の設定ボタンがプロジェクト単位の Claude Code の設定を消すため、`.mcp.json` をコミットする運用と合わないので不採用。
- IvanMurzak/Unity-MCP: プロジェクトのパスに空白を含められない（このリポジトリは `My project`）。既定ではクラウドを中継するため不採用。
- CoderGamester/mcp-unity: C# の任意実行がなく、目的の 3 機能もそろっているが、Node.js が要る。また、生成される設定に絶対パスとパッケージ更新で変わるパスが入り、手で直さないとコミットできないため不採用。
- MCP を使わず、バッチモードの Unity でテストを走らせる: エディタが開いている間は、同じプロジェクトをバッチモードで開けないため不採用。
- すべてのツールを公開する: 任意の C# の実行はプロジェクトの外まで壊せる。auto モードでは確認なしに呼ばれうる。CLI の版を上げると新しいツールが黙って増えるため不採用。
- destructive の注釈が付いたツールだけを外す（`--exclude-annotations destructive`）: 一度採用したが、画面の撮影も外れる一方で、保存やプレハブの編集など、人間に残したい操作が残る。また、版を上げると増えたツールが公開されるため、許可リストに切り替えた。
- `unity mcp configure claude-code` で登録する: ユーザー単位の設定に入り、リポジトリで共有できない。また、`--tool-groups` 形式で登録されるため、C# の任意実行が残るので不採用。

## Consequences

- 各マシンで Unity CLI をインストールし、`unity` が PATH にある必要がある。
- ツールはエディタが開いているときだけ使える。
- Claude がシーンを編集したら、人間がエディタで見て保存する。保存しなければ残らない。
- プレハブの中身の編集（`prefab_save_contents`）と、アセットのインポート設定の変更は、その場でファイルに保存される。
- Claude は Bash から Unity CLI でエディタを操作できない。`unity test` や `unity recompile` などの `unity command` 以外のサブコマンドは塞いでいないが、エディタの操作は MCP を通す。
- CLI と Pipeline の版を上げても、許可リストにない新しいツールは公開されない。使いたいものが出たら、許可リストと [unity-mcp.md](../unity-mcp.md) に足す。ツールの名前が変わると、許可リストから黙って消えるので、版を上げたら `/mcp` で一覧を確かめる。
