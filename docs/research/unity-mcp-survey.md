# Claude Code と Unity エディタの連携の調査（2026-12）

調査日: 2026-12-26 ／ 対象: Claude Code CLI 2.1.x、Unity 6000.3.11f1、macOS Apple Silicon、プロジェクトのパス（`My project`。空白を含む）

この調査をもとに決めたことは [ADR-0009](../adr/0009-unity-cli-mcp-for-editor-access.md)、導入と使い方は [unity-mcp.md](../unity-mcp.md) にある。下の「推奨構成の案」は調査時点の案で、採用した設定とは異なる。

## 調査時点の結論: 公式 Unity CLI の MCP で三つの目的を満たす

**結論: Unity 公式の Unity CLI に含まれる `unity mcp` を選ぶのがよい。** このプロジェクトにはすでに必要なもの（Unity CLI 1.0.1、`com.unity.pipeline` 1.2.0、Unity 6000.3.11f1）がそろっている。2026-12-26 にこのマシンの起動中の Editor へ接続して確認したところ、コンソール読み取り（`console_get` / `console_status`）、EditMode テスト（`test_run` / `test_status` / `test_list`）、再コンパイルとコンパイルエラー確認（`script_recompile` / `script_recompile_status`）がすべて MCP ツールとして公開されていた。追加パッケージは要らない。サードパーティ製の三候補には、この環境に固有の障害がそれぞれある。IvanMurzak/Unity-MCP はプロジェクトパスに空白を許さない。CoplayDev/unity-mcp は、manifest に入っている AI Assistant パッケージと Unity 6.3 以降で DLL が衝突するという報告がある。CoderGamester/mcp-unity は Node.js と手作業の `.mcp.json` 修正が要り、最後のリリースは 2026-09 で止まっている。公式 CLI にも注意点が二つある。一つは、任意の C# を実行する `script_eval` が既定で公開されていること。MCP からは `--exclude-annotations destructive` で隠せるが、eval 自体は無効にできない。もう一つは、`unity mcp configure claude-code` は `.mcp.json` を書かず `claude mcp add` を呼ぶこと。したがって、リポジトリにコミットする `.mcp.json` は手で書くことになる。ユーザーが決めるのは主に三点で、MCP と Bash での CLI 直接呼び出しのどちらを使うか、どのツールまで許可するか、C# 任意実行を完全に塞ぐかである。

## 公式 CLI だけが、追加作業なしで三つの目的を満たす

公式の経路は「Unity CLI + Pipeline パッケージ + `unity mcp`」である。`unity mcp` は、起動中の Editor の Pipeline パッケージが登録しているコマンドを 1 コマンド 1 ツールとして公開する stdio サーバーだ。今回の環境では **193 ツール**が返り、各ツールに MCP の `readOnlyHint` / `destructiveHint` 注釈が付いていた（2026-12-26 のローカル確認。`tools/list` を送った）。三つの目的に必要な機能は次のとおり。`console_get` は tail、レベル絞り込み、カーソル追従ができる。`test_run` は既定で editor mode を走らせ、結果を MCP の応答に直接返す。`script_recompile_status` は再コンパイルの状態を返す。Pipeline の改善もこの用途に効いている。0.7.0-exp.1 でコンソールの取得結果がドメインリロードや Play Mode の切り替えで消えなくなった。1.1.0 で `script recompile --wait` が実際の再コンパイルを待つようになった。**1.2.0 では失敗したテストのメッセージとスタックトレースを返すようになり、コンパイルを止めた asmdef のエラーもファイル名付きで返すようになった**（[com.unity.pipeline CHANGELOG](https://docs.unity3d.com/Packages/com.unity.pipeline@1.2/changelog/CHANGELOG.html)）。このプロジェクトはすでに 1.2.0 なので、この恩恵をそのまま受けられる。

Bash から CLI を直接呼ぶ方法もある。`unity recompile` はコンパイル失敗で exit 6 を返す。`unity test` は NUnit XML を書き出し、テスト失敗で exit 8 を返す（[Editor and project commands](https://docs.unity.com/en-us/unity-cli/reference/editor-project-commands)）。`unity logs --console` で Editor のコンソールを読める。Unity 自身も、シェルを実行できるエージェントには MCP より CLI 直接呼び出しの方が「faster and use fewer tokens」だと書いている。さらに、CLI の MCP モードは「not deprecated and remains fully supported」とも明記している（[Replace MCP Server with Unity CLI](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli)）。非推奨になったのは AI Assistant パッケージ内の旧 MCP サーバーである（[AI Assistant 2.18 manual](https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.18/manual/integration/unity-mcp-landing.html)）。CLI は無料で Unity AI のサブスクリプションは不要、localhost のみで動き、オフラインでも使える（同ページ）。

インストール済みの公式プラグイン `unity@unity-agent-plugin` は、スキルと SessionStart フックだけを含み、**MCP サーバーは同梱していない**（[Unity plugin: Claude Code](https://docs.unity.com/en-us/ai/unity-plugin/claude-code)）。したがって、`.mcp.json` を別に書いても競合しない。ただし入っている 0.1.8-beta は古く、upstream の最新は 0.1.12-beta（[unity-agent-plugin](https://github.com/Unity-Technologies/unity-agent-plugin)）。CLI も 1.0.1 のままで、公式リリースノート上の最新は 1.3.0（2026-12-03）である（[Release notes 2026](https://docs.unity.com/en-us/unity-cli/release-notes/2026)）。起動中のサーバーは 1.4.0 があると通知していた（ローカル確認）。1.1.0 では Editor がリロード中のときに `--timeout` の範囲で待つ処理が入った（[Release notes Nov 2026](https://docs.unity.com/en-us/unity-cli/release-notes/2026/november)）。テストや再コンパイルのたびにリロードが走る使い方では、この改善が効く。

## 四候補の比較: 公式以外は、この環境で必ずどこかに障害がある

| 観点 | 公式 `unity mcp` | CoplayDev/unity-mcp | IvanMurzak/Unity-MCP | CoderGamester/mcp-unity |
|---|---|---|---|---|
| 最新版・更新 | CLI 1.3.0（2026-12-03、1.4.0 の通知あり）、Pipeline 1.2.0（2026-12-18） | 安定版 v10.3.0（2026-10-04）、beta 10.3.1 はほぼ毎日更新 | 2.2.1（2026-12-26）、2026 年に 161 リリース、破壊的変更が頻繁 | 1.5.0（2026-09-03）、最終コミット 2026-10-11 |
| ライセンス | CLI はプロプライエタリ（無料）。プラグインは Unity Companion License | MIT | Apache-2.0（一部 PolyForm Shield） | MIT |
| Claude Code の対応 | 最低版の明記なし。`unity mcp configure` が claude-code に対応。2.1.358 で動作を確認（ローカル） | 最低版の明記なし。2.1.269 での報告あり（[#1397](https://github.com/CoplayDev/unity-mcp/issues/1397)） | 最低版の明記なし。2.1.295 での接続不具合が修正済み（[#1016](https://github.com/IvanMurzak/Unity-MCP/issues/1016)） | 最低版の明記なし。Claude Code 関連の issue はすべてクローズ済み |
| Unity 要件 | 6.0 以上 | 2021.3 以上 | 2022.3 以上（CI で 6000.3 をテスト） | package.json は 2022.3、README は「Unity 6 or later」（食い違い） |
| 実行時の要件 | `unity` が PATH にあること | Python 3.10+ と uv/uvx | ネイティブバイナリを `Library/` にダウンロード（既定はクラウド接続） | Node.js 18+ と npm、`npm run build` |
| コンソール | `console_get` | `read_console` | RQL `console` | `get_console_logs` |
| EditMode テスト | `test_run`（同期で結果を返す） | `run_tests` + `get_test_job`（非同期。`testing` グループは既定で無効） | `tests-run` | `run_tests` |
| コンパイルエラー | `script_recompile(_status)`、CLI の `unity recompile` | 専用ツールなし（`refresh_unity` → `read_console`） | `tests-run` などが返す | `recompile_scripts` が CompilerMessage を返す |
| C# 任意実行 | `script_eval` を既定で公開。無効化はできない | `execute_code`（既定で非表示。エージェント自身が有効化できる） | `csharp-exec` を既定で公開 | なし（`execute_menu_item` はある） |
| テレメトリ | 環境変数で停止できる | 既定で有効。`api-prod.coplay.dev` に送信 | クラウドリレーにメタデータを 90 日保存 | 記載なし |
| この環境での障害 | 実質なし | AI Assistant と DLL が衝突するという報告 | **空白入りパスは非対応** | `.mcp.json` に手作業の修正が要る |

出典: 公式は [Release notes 2026](https://docs.unity.com/en-us/unity-cli/release-notes/2026)、[com.unity.pipeline CHANGELOG](https://docs.unity3d.com/Packages/com.unity.pipeline@1.2/changelog/CHANGELOG.html)、[Unity CLI security](https://docs.unity.com/en-us/unity-cli/unity-cli-security)、[Turn off data collection](https://docs.unity.com/en-us/unity-cli/data-collection-privacy-controls/turn-off-data-collection)。Coplay は [Releases](https://github.com/CoplayDev/unity-mcp/releases)、[Tool groups](https://coplaydev.github.io/unity-mcp/guides/tool-groups)、[Telemetry](https://coplaydev.github.io/unity-mcp/architecture/telemetry)。IvanMurzak は [README](https://github.com/IvanMurzak/Unity-MCP#readme)、[installation.md](https://github.com/IvanMurzak/Unity-MCP/blob/main/docs/installation.md)、[default-mcp-tools.md](https://github.com/IvanMurzak/Unity-MCP/blob/main/docs/default-mcp-tools.md)。CoderGamester は [README](https://github.com/CoderGamester/mcp-unity)、[RecompileScriptsTool.cs](https://github.com/CoderGamester/mcp-unity/blob/main/Editor/Tools/RecompileScriptsTool.cs)、[McpUtils.cs @1.5.0](https://github.com/CoderGamester/mcp-unity/blob/1.5.0/Editor/Utils/McpUtils.cs)。

**IvanMurzak は、この環境では対象外になる。** 公式ドキュメントの要件に「A project path without spaces. The plugin logs an error at startup when the path contains one.」とある（[installation.md](https://github.com/IvanMurzak/Unity-MCP/blob/main/docs/installation.md)）。このリポジトリの `My project` はこれに当たる。さらに、既定のモードはクラウド（`https://ai-game.dev/mcp`）である。ローカルモードの設定は `Library/` 配下の OS 固有バイナリへの絶対パスか、パスから導かれるポートを含む。クラウド設定には失効しない Bearer キーが入る（[CLI commands](https://github.com/IvanMurzak/Unity-MCP/blob/main/cli/docs/commands.md)）。どれもコミットする `.mcp.json` には向かない。

**CoplayDev は機能も人気（約 17k スター）も十分だが、この manifest とは相性が悪い。** 二次情報ではあるが、Unity 6.3 以上では AI Assistant と MCP for Unity が異なる版の `System.Collections.Immutable` を同梱していて、プロジェクトがコンパイルできなくなるという（[GameDev AI Hub](https://gamedevaihub.com/claude-code-unity-mcp-setup/)）。さらに Unity 側の「Configure」ボタンは `claude mcp remove --scope project UnityMCP` を実行してから local スコープに登録し直す。そのため、コミットした `.mcp.json` のエントリを消してしまう（[McpClientConfiguratorBase.cs](https://github.com/CoplayDev/unity-mcp/blob/main/MCPForUnity/Editor/Clients/McpClientConfiguratorBase.cs)）。また、「操作してからコンソールのエラーを確認する」という使い方を不安定にするノイズ混入の Issue（#1434）がまだ開いている（[#1434](https://github.com/CoplayDev/unity-mcp/issues/1434)）。

**CoderGamester は三つの目的に一番素直なツールを持ち、C# 任意実行もない。** 一方で運用の手間が大きい。`recompile_scripts` は `CompilationPipeline` の CompilerMessage をエラー優先で返す。1.5.0 からはプロジェクトごとのトークン認証が必須になり、パッケージ追加も既定で無効になった（[1.5.0 release](https://github.com/CoderGamester/mcp-unity/releases/tag/1.5.0)）。空白入りパスの不具合は 1.3.0 で直っている（[1.3.0 release](https://github.com/CoderGamester/mcp-unity/releases/tag/1.3.0)）。ただし「Configure (Project)」が生成する `.mcp.json` には、`Library/PackageCache/...@<hash>/` というパッケージ更新のたびに変わる相対パスと、**絶対パスの `env` 二つ**が入る（[McpUtils.cs @1.5.0](https://github.com/CoderGamester/mcp-unity/blob/1.5.0/Editor/Utils/McpUtils.cs)）。コミットする前に手で直す必要がある。

その他の候補も見た。FunplayAI/funplay-unity-mcp（MIT、v0.8.2、2026-12-22）は `get_compilation_errors` と `wait_for_compilation` を持ち、Python も外部デーモンも要らない（[README](https://github.com/FunplayAI/funplay-unity-mcp)）。ただし Unity 6.3 での動作は未検証。akiojin/unity-cli は MCP ではなく Rust 製 CLI と Claude Code プラグインの組み合わせだが、rc 版が毎日のように出ていて、確認なしで自動更新する（[README](https://github.com/akiojin/unity-cli)）。emeryporter/UnityMCP は GPL-3.0 で、スターは 13 しかない（[repo](https://github.com/emeryporter/UnityMCP)）。どれも公式を置き換えるほどの理由はない。MCP を使わない方法では、Editor が開いているプロジェクトを batchmode で同時に開けない（「only a single instance of Unity can run at a time」、[Unity 6.3 Manual](https://docs.unity.com/en-us/engine/6000.3/manual/unity-editor/command-line-arguments/editor)）。そのため `-runTests` は Editor を閉じるか別の worktree で走らせるしかない。`~/Library/Logs/Unity/Editor.log` を読む方法は設定不要だが（[Log files](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/project-configuration/log-files)）、コンパイルエラーの書式は公式に保証されていない。

## 権限は三層で絞る: MCP フラグ、Claude Code の deny、Bash

公式 CLI には「読み取り専用モード」という名前のフラグはない。代わりに `unity mcp` には `--tools` / `--exclude-tools`（ワイルドカードとグループ名が使える）、`--exclude-annotations`、`--tool-groups` がある。ローカル確認では、**`--exclude-annotations destructive` で 193 ツールが 130 に減った。`script_eval` は消え、`console_get`・`test_run`・`script_recompile` は残った。** リリースノートも「`--exclude-annotations destructive` blocks deleting assets or running C# in the Editor」と説明している（[Release notes Nov 2026](https://docs.unity.com/en-us/unity-cli/release-notes/2026/november)）。注意したいのは、`unity mcp configure` が新しいエントリに書き込む `--tool-groups` 形式である。この形式では 42 ツールにまとまるが、`script_eval` と `script_run` は個別ツールとして残る（ローカル確認）。つまり configure の既定のままでは、C# 任意実行が公開される。

公式のセキュリティページは「You can't disable `eval`.」と明言している。MCP から隠しても「An agent that can run shell commands can still call `eval` directly.」とも書いている（[Unity CLI security](https://docs.unity.com/en-us/unity-cli/unity-cli-security)）。したがって、C# 任意実行を本当に塞ぐには Claude Code 側の permissions.deny が必要になる。対象は MCP ツール名（`mcp__unity__script_eval` など）と、Bash の `unity eval` 系の両方である。通信の面では、Pipeline 0.8.0 以降は 127.0.0.1 だけで待ち受ける。トークンは所有者だけが読める `Library/Pipeline/.unity-pipeline-port` に置かれ、トークンなしのリクエストには 401 を返し、Web ページからのリクエストも拒否する（同ページ）。トークンは `Library/`（git 管理外）にあり実行時に読まれるので、`.mcp.json` に秘密情報は入らない。

テレメトリは環境変数で止められる。`DO_NOT_TRACK=1` または `UGS_CLI_TELEMETRY_DISABLED=1`、起動カウントは `UNITY_NO_CLI_INVOKED_TELEMETRY=1`、クラッシュレポートは `UNITY_NO_CRASH_REPORT=1`、更新チェックは `UNITY_NO_UPDATE_CHECK=1`。アカウント単位では `unity analytics opt-out` で止められる（[Turn off data collection](https://docs.unity.com/en-us/unity-cli/data-collection-privacy-controls/turn-off-data-collection)）。プロジェクト名、パス、プロジェクトの内容は送信されない（[Data collection and privacy](https://docs.unity.com/en-us/unity-cli/data-collection-privacy-controls)）。

### 推奨構成の案（調査時点の案。採用しなかった）

採用した設定は、サーバー名が `unity-editor-mcp` で、`--tools` の許可リストでツールを 95 個に絞り、deny ルールは対象を広げている。[unity-mcp.md](../unity-mcp.md) を参照。

`Packages/manifest.json` は変更不要。`com.unity.pipeline` 1.2.0 が入っている。リポジトリ直下の `.mcp.json` の案は次のとおり。

```json
{
  "mcpServers": {
    "unity": {
      "type": "stdio",
      "command": "unity",
      "args": ["mcp", "--exclude-annotations", "destructive"],
      "env": {
        "DO_NOT_TRACK": "1",
        "UNITY_NO_CLI_INVOKED_TELEMETRY": "1"
      }
    }
  }
}
```

`--project-path` は付けていない。Claude Code はリポジトリ直下から起動するので、カレントディレクトリからプロジェクトが自動検出されるはずだ。公式は毎回 `--project-path` を付けるよう推奨しているが（[Release notes Dec 2026](https://docs.unity.com/en-us/unity-cli/release-notes/2026/december)）、絶対パスをコミットするとマシンに依存し、相対パス `.` が受け付けられるかは確認していない。JSON の args 配列は要素ごとに渡されるので、パスの空白でシェルのクォート問題は起きない（推論）。さらに絞るなら、`--tools "console_*,test_*,script_recompile*"` のような許可リストに切り替える（未検証）。`.claude/settings.json` の permissions.deny には、`mcp__unity__script_eval`、`mcp__unity__script_run`、`Bash(unity eval*)`、`Bash(unity command script eval*)`、`Bash(unity command script run*)` を入れる案になる（ツール名の接頭辞は Claude Code の命名規則にもとづく推論）。

## 確認済み・推論・未検証の区別

| 区分 | 内容 | 根拠 |
|---|---|---|
| 確認済み（ローカル） | `unity mcp` は 193 ツール。`--exclude-annotations destructive` で 130 になり、`script_eval` が消えて三目的のツールは残る。`--tool-groups` では 42 ツールで、eval は残る | 2026-12-26 にこのマシンで `tools/list` を実行 |
| 確認済み（ローカル） | `~/.claude.json` に mcpServers はなく、`.mcp.json` もない。プラグイン 0.1.8-beta が user スコープ。`unity` は PATH 上にある | ローカル確認 |
| 確認済み（公式） | eval は無効化できない。localhost のみで、トークン認証。テレメトリの停止方法 | [Unity CLI security](https://docs.unity.com/en-us/unity-cli/unity-cli-security)、[Turn off data collection](https://docs.unity.com/en-us/unity-cli/data-collection-privacy-controls/turn-off-data-collection) |
| 確認済み（公式） | IvanMurzak は空白入りパスに非対応 | [installation.md](https://github.com/IvanMurzak/Unity-MCP/blob/main/docs/installation.md) |
| 二次情報 | Coplay と AI Assistant が Unity 6.3 以上で DLL 衝突する | [GameDev AI Hub](https://gamedevaihub.com/claude-code-unity-mcp-setup/)（ベンダー系ブログ） |
| 二次情報 | MCP のツール定義が 2 万〜2.8 万トークン程度を消費する | [Better Design](https://better-design.com/blog/unity-mcp)、[StraySpark](https://www.strayspark.studio/blog/claude-code-unity-what-works-2026)（いずれも競合製品の販売元） |
| 推論 | 上の `.mcp.json` と deny ルールで目的の三機能が使え、C# 任意実行は塞がる | 確認済みの事実からの組み立て |
| 確認済み（ローカル） | `unity mcp configure claude-code` は `claude mcp add --scope user --transport stdio unity-editor-mcp unity mcp -- --tool-groups` を実行する | 2026-12-26 に `--dry-run` で確認 |
| 確認済み（ローカル） | `--exclude-annotations destructive` で外れるツールには `capture_*`（画面の撮影）、`console_clear`、`script_eval`、`script_run` も含まれる | 2026-12-26 に除外前後の `tools/list` を比較 |
| 確認済み（ローカル） | `.mcp.json`（`unity mcp --exclude-annotations destructive`）経由で、Claude Code から `console_get` でログを取り、`test_run` で EditMode テスト 11 件の結果（各テストの fullName、status、message、stackTrace）を受け取れた。`console_status` は `groundTruth.compilationFailed` と `compiling` を返す。`--project-path` なしでも、リポジトリ直下から起動すればエディタが見つかる | 2026-12-26 に MCP の JSON-RPC と `claude -p --mcp-config .mcp.json` で確認 |
| 確認済み（ローカル） | `--tools` に名前を並べると、そのツールだけが公開される（95 個を指定し、`tools/list` が同じ 95 個を返した）。CLI 1.0.1 には `unity eval` がなく（`unknown command 'eval'`）、Bash からの C# 実行は `unity command script eval` / `script run`（別名 `cmd`）。`.claude/settings.json` の `Bash(unity command *)` の deny で、Claude Code からの実行が拒否された | 2026-12-26 にローカルと `claude -p` で確認 |
| 確認済み（ローカル） | CLI を 1.0.1 から 1.4.0 に更新しても、エディタのコマンド 190 個の名前は変わらず、`--tools` の 95 個がそのまま公開された。`console_status`、`test_run`（11 件すべて Passed）、`script_recompile` も動いた | 2026-12-26 に `unity commands` と `claude -p --mcp-config .mcp.json` で確認 |
| 未検証 | テストが失敗したときの `test_run` の応答 | 実行していない |
| 未検証 | `unity mcp` がツール呼び出しごとにテレメトリを送るか。MCP 接続に `unity auth login` が必要か。1.4.0 のリリースノートの内容 | 公式に記載が見つからない |
| 未検証 | Funplay・emeryporter が Unity 6.3 で動くか。Coplay と AI Assistant の衝突がこの版でも起きるか | 実機で確認していない |

## まとめ

この調査で見えたのは、比較の軸が機能の多さよりも、既存の環境とどれだけ衝突しないかにあるということだ。主要四候補は、三つの目的の機能そのものはどれもそろえている。差がついたのはパスの空白、manifest に入っているパッケージ、コミットできる設定かどうかという、このリポジトリ固有の条件である。公式 CLI はそのすべてに当てはまらず、しかもすでにインストールされていた。一方で、「C# 任意実行を無効にできない」という性質は公式でも同じだった。安全性は MCP サーバーを選ぶことでは決まらず、Claude Code の deny ルールで決まる。

調査時点では、使い方（MCP か Bash での CLI 直接呼び出しか）、公開範囲、C# 任意実行を deny で塞ぐか、`.mcp.json` の細部、CLI とプラグインの更新が未決だった。決めた内容は [ADR-0009](../adr/0009-unity-cli-mcp-for-editor-access.md) にある。
