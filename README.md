# My project（仮題）

物語を中心に据えた、2D 見下ろし型の RPG。Unity で個人開発している。

王道ファンタジーの時代からおよそ 1000 年後、魔法をエネルギー源に現代的な技術が発達した世界が舞台。主人公はある日を境に、画面の前にいる「プレイヤー」の声が聞こえるようになる。

- 戦闘はメインにせず、物語の演出として数回だけ入れる
- 完成版のプレイ時間は約4時間（仮）
- PC（Steam）向け。発売時は日本語のみ

詳しくは[企画の前提](docs/game-premise.md)を参照。

## 現在の状態

企画の核を固めている段階で、まだゲームとしては遊べない。

- できているもの: プロジェクトの土台（フォルダ構成、シーンの切り替え、入力設定、テスト）。仮のタイトル画面と仮のフィールドを行き来できる
- 次の区切り: 1章分（15〜30分）が通しで遊べるデモ。2027年4月までに作る

作業は [Issue](https://github.com/ryuma-1/My-project/issues) と [Milestone](https://github.com/ryuma-1/My-project/milestones)（M0 企画の核 → M1 1章デモ → M2 本制作 → M3 リリース）で管理している。

## 動かし方

必要なもの: Unity 6000.3.11f1、Git（UniTask と VContainer を Git から取得するため）、Git LFS

1. リポジトリをクローンし、リポジトリ直下で次を一度実行する（音声などを LFS で扱い、シーンを UnityYAMLMerge で混ぜるため。理由は [ADR-0005](docs/adr/0005-git-lfs-and-unityyamlmerge.md)）
   ```bash
   brew install git-lfs && git lfs install
   git config include.path ../.gitconfig
   ```
2. Unity Hub から開く
3. `Assets/_Project/Scenes/Title.unity` を開いて再生する

| 操作 | キーボード | ゲームパッド |
| --- | --- | --- |
| フィールドへ進む（タイトル画面） | Z / Enter / Space | 下ボタン（Xbox の A） |
| タイトルへ戻る（フィールド） | X / Esc | 右ボタン（Xbox の B） |

テストは、Unity の Test Runner（Window > General > Test Runner）から EditMode と PlayMode をそれぞれ実行する。

## 主な技術

- Universal Render Pipeline（2D）
- Input System（キーボードとゲームパッドに対応）
- [UniTask](https://github.com/Cysharp/UniTask): 非同期処理
- [VContainer](https://github.com/hadashiA/VContainer): 依存性の注入

## フォルダ構成

```
Assets/_Project/   ゲーム本体（シーン、スクリプト、入力設定、テストなど）
docs/              企画、設定資料、設計判断の記録
GLOSSARY.md        用語集
CLAUDE.md          Claude Code 向けの指示とコーディング規約
```

## 資料

以下の資料には物語のネタバレが含まれるものがある。

- [企画の前提](docs/game-premise.md)
- [体験のデザイン](docs/experience-design.md)
- [インタラクト（プレイの中心となる仕組み）](docs/command-interaction.md)
- [用語集](GLOSSARY.md)
- [まだ決まらない案](docs/ideas.md)
- [設定資料のまとめ方](docs/setting-docs.md)
- [作業の流れ](docs/workflow.md)
- [コードの設計方針](docs/architecture.md)
- [設計判断の記録（ADR）](docs/adr/)
