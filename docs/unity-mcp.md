# Claude Code から Unity エディタを操作する

Claude Code は、Unity 公式の Unity CLI に含まれる MCP サーバー（`unity mcp`）を通して、開いているエディタのログを読み、テストを走らせ、コンパイルの状態を確かめ、シーンを編集する。これを選んだ理由と、ツールの絞り方の考え方は [ADR-0009](adr/0009-unity-cli-mcp-for-editor-access.md)、候補の比較は [research/unity-mcp-survey.md](research/unity-mcp-survey.md) にある。

## 仕組み

- Unity 側: `com.unity.pipeline` パッケージ（`Packages/manifest.json` に入っている）が、エディタの中で 127.0.0.1 だけに開いたサーバーを立てる。接続に使うトークンは `Library/Pipeline/` にあり、コミットされない。
- Claude Code 側: リポジトリ直下の `.mcp.json` に書いた `unity-editor-mcp` サーバーを、Claude Code が `unity mcp --tools <許可するツール>` として起動する。このサーバーが開いているエディタを見つけてつなぐ。
- `.claude/settings.json` の deny ルールで、任意のコードを動かせる MCP ツールと、Bash からの `unity command`、`unity cmd`、`unity eval`、`unity run`、`unity mcp` を塞いでいる。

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

承認を間違えて拒否したときは、`claude mcp reset-project-choices` を実行してから起動し直す。

`unity mcp configure claude-code` は実行しない。ユーザー単位の設定に、許可リストのない別の設定を足してしまう。

## 許可しているツール

193 個のうち 95 個を許可している。★ は Issue #68 の目的（ログ、テスト、コンパイル）に使うもの。

| 分野 | 範囲 | ツール |
| --- | --- | --- |
| コンソール | ★のみ | `console_get`★、`console_status`★ |
| テスト | すべて | `test_run`★、`test_status`★、`test_list`★、`test_cancel`★ |
| スクリプト | 一部 | `script_recompile`★、`script_recompile_status`★、`script_attach` |
| エディタ | 読むだけ | `editor_status`、`editor_search`、`editor_get_bug_report_args`、`editor_skill_info` |
| Play Mode と実行中のゲーム | 読む＋書き換え | `runtime_status`、`editor_playmode_list_instances`、`editor_playmode_start`、`editor_playmode_stop`、`editor_playmode_pause`、`editor_playmode_set_run_in_background`、`runtime_set_target_frame_rate`、`runtime_set_time_scale`、`runtime_simulate_key`、`runtime_simulate_pointer` |
| 画面の撮影 | すべて | `capture_game_view`、`capture_scene_view`、`capture_editor_window` |
| シーン | 読むだけ | `scene_list_open`、`scene_get_hierarchy` |
| GameObject | すべて | `gameobject_find`、`gameobject_get_selection`、`gameobject_set_selection`、`gameobject_create`、`gameobject_create_many`、`gameobject_rename`、`gameobject_set_active`、`gameobject_set_layer`、`gameobject_set_tag`、`gameobject_set_parent`、`gameobject_set_transform`、`gameobject_delete` |
| コンポーネント | すべて | `component_get_properties`、`component_get_fields`、`component_add`、`component_set_properties`、`component_set_field`、`component_remove` |
| プレハブ | 読む＋書き換え | `prefab_instantiate`、`prefab_save_contents` |
| アセット | 読む＋書き換え | `asset_find`、`asset_read_text`、`asset_get_import_settings`、`authoring_get_root`、`authoring_set_root`、`asset_refresh`、`asset_create_folder`、`asset_move`、`asset_rename`、`asset_set_import_settings` |
| マテリアル | 読むだけ | `material_get_properties`、`material_get_shader_properties`、`material_list_shaders` |
| アニメーション | 読むだけ | `animation_animator_get_controller`、`animation_clip_get`、`animation_timeline_get` |
| パッケージ | 読むだけ | `package_list`、`package_search`、`package_status` |
| ビルド | 読むだけ | `build_get_settings`、`build_status`、`build_list_platforms`、`build_list_profiles`、`build_target_list`、`build_target_switch_status` |
| プロジェクト設定 | 読むだけ | `settings_audio_get`、`settings_graphics_get`、`settings_input_get`、`settings_physics_get`、`settings_player_get`、`settings_quality_get`、`settings_tags_layers_get`、`settings_time_get`、`settings_runtime_pipeline_get` |
| 診断 | 読むだけ | `diagnostics_get_performance`、`diagnostics_audit_status`、`diagnostics_memory_snapshot_status`、`diagnostics_profiler_record_status`、`diagnostics_profiler_targets`、`diagnostics_recent_analytics` |
| ジョブと Pipeline | 読む＋書き換え（`job_start`、`job_batch` を除く） | `job_status`、`job_wait`、`job_wait_status`、`job_wait_cancel`、`job_cancel`、`pipeline_list_commands`、`pipeline_progress` |
| ライティング、NavMesh、オクルージョン | 使わない | なし |

ツールを足すときは、`.mcp.json` の `--tools` と、この表の両方を直す。

## 使い方

エディタを開いたまま、Claude Code に頼む。よく使うのは次のとおり。

| したいこと | ツール |
| --- | --- |
| コンソールのログを読む | `console_get`（`tail`、`level` で絞れる） |
| コンパイルが通っているか確かめる | `console_status`（`groundTruth.compilationFailed`、`compiling`） |
| スクリプトを再コンパイルする | `script_recompile`、`script_recompile_status` |
| EditMode テストを走らせる | `test_run`（既定は EditMode。結果は応答で返る） |
| 画面を見る | `capture_game_view`、`capture_scene_view`、`capture_editor_window` |
| シーンの状態を見る | `scene_get_hierarchy`、`gameobject_get_selection` |

## 注意

- エディタを閉じているとツールは使えない。
- Claude がシーンを編集しても、保存はしない。エディタで結果を見て、よければ人間が保存する。
- プレハブの中身の編集とアセットのインポート設定の変更は、その場でファイルに保存される。戻すときは git を使う。
- テストや再コンパイルのたびにエディタがスクリプトを読み直すので、その間の呼び出しは待たされることがある。
- Unity CLI の利用状況の送信を止めたいときは、`unity analytics opt-out` を実行するか、環境変数 `DO_NOT_TRACK=1` を設定する。
