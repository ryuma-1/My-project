# Claude Code から Unity エディタを操作する

Claude Code は、Unity 公式の Unity CLI に含まれる MCP サーバー（`unity mcp`）を通して、開いている Unity エディタのコンソールのログを読み、テストを走らせ、コンパイルの状態を確かめる。これを選んだ理由は [ADR-0009](adr/0009-unity-cli-mcp-for-editor-access.md)、候補の比較は [research/unity-mcp-survey.md](research/unity-mcp-survey.md) にある。

## 仕組み

- Unity 側: `com.unity.pipeline` パッケージ（`Packages/manifest.json` に入っている）が、エディタの中で 127.0.0.1 だけに開いたサーバーを立てる。接続に使うトークンは `Library/Pipeline/` にあり、コミットされない。
- Claude Code 側: リポジトリ直下の `.mcp.json` に書いた `unity-editor-mcp` サーバーを、Claude Code が `unity mcp --exclude-annotations destructive` として起動する。このサーバーが開いているエディタを見つけてつなぐ。
- `--exclude-annotations destructive` で、destructive の注釈が付いたツールを外している。何が外れて何が残るかは [ADR-0009](adr/0009-unity-cli-mcp-for-editor-access.md) にある。

## 導入

マシンごとに一度だけ行う。

1. Unity CLI をインストールする。

   ```bash
   curl -fsSL https://unity.com/install.sh | bash
   ```

   入っているかは `unity --version` で確かめる。1.1.0 以降では、エディタがスクリプトを読み直している間、エラーにせず待つようになったので、古い版なら `unity self-update` で更新する。
2. Unity エディタでこのプロジェクトを開く。
3. リポジトリ直下で `claude` を起動し、`unity-editor-mcp` を使うか聞かれたら承認する。
4. `/mcp` で `unity-editor-mcp` が connected になっていれば使える。

`unity mcp configure claude-code` は実行しない。ユーザー単位の設定に、C# の任意実行を含む別の設定（`--tool-groups` 形式）を足してしまう。

## 使い方

エディタを開いたまま、Claude Code に頼む。主に使うツールは次のとおり。

| したいこと | ツール |
| --- | --- |
| コンソールのログを読む | `console_get`（`tail`、`level` で絞れる） |
| コンパイルが通っているか確かめる | `console_status`（`compilationFailed`、`compiling`） |
| スクリプトを再コンパイルする | `script_recompile`、`script_recompile_status` |
| EditMode テストを走らせる | `test_run`（既定は EditMode。結果は応答で返る） |
| テストの一覧や途中の状態を見る | `test_list`、`test_status` |
| エディタやシーンの状態を見る | `editor_status`、`scene_list_open`、`scene_get_hierarchy`、`gameobject_get_selection` |

公開されているツールの一覧は、`/mcp` から `unity-editor-mcp` を選ぶと見られる。

## 注意

- エディタを閉じているとツールは使えない。
- テストや再コンパイルのたびにエディタがスクリプトを読み直すので、その間の呼び出しは待たされることがある。
- C# の任意実行は MCP からは外したが、Bash から `unity eval` などを呼べば実行できる。Claude Code が Bash でこれらを実行する許可を求めてきたら、拒否する。
- Unity CLI の利用状況の送信を止めたいときは、`unity analytics opt-out` を実行するか、環境変数 `DO_NOT_TRACK=1` を設定する。
