# コードの設計方針

コードをどこに置き、部品どうしをどうつなぐかの規約。方針を選んだ理由は [ADR-0003](adr/0003-rails-style-conventions-on-vcontainer.md) を参照。

## 考え方

Ruby on Rails の設計思想を手本にする。

- 設定より規約: 置き場所と名前で役割が決まり、迷わない
- Model を厚く、Flow（Rails の Controller）を薄くする
- 同じことを2か所に書かない
- 新しい画面の雛形は、ジェネレーターで作る
- テストは本体と同じ構成にする

## Rails の型を使う範囲

| 範囲 | 作り方 |
| --- | --- |
| 状態とルール（進行フラグ、所持品、会話の進み具合、セーブする内容） | Rails の型（Model、Flow、View）に従う |
| 移動と当たり判定、描画 | Unity のコンポーネントの作りに従う。無理に純粋な C# へ分けない |
| 演出の再生 | Timeline と UniTask で書く。仕組みは #14 で決める |
| 会話の文章 | Yarn Spinner の台本に書く（[ADR-0004](adr/0004-yarn-spinner-for-dialogue.md)） |

Rails と前提が違う点に注意する。

- 処理は毎フレーム回り続け、Flow は状態を持ったまま生き続ける。ゲーム全体の状態（移動中、会話中、イベント中）とシーンの切り替えは `Core/` が受け持つ。これが Rails のルーティングに当たる。仕組みの詳細は #14 で決める
- Model は自分を保存しない。セーブ（#15）が Model の状態をまとめて書き出す
- 毎フレーム動く処理では、メモリを細かく確保しない（GC でカクつくため）

## 役割

| 役割 | Rails | 中身 |
| --- | --- | --- |
| Model | Model | 状態とルールを持つ C# のクラス。UnityEngine の型は使ってよいが、MonoBehaviour やシーン上のオブジェクトは参照しない |
| Flow | Controller | 入力を受けて Model を動かし、View に反映する。名前は `〇〇Flow` |
| View | View | 画面に表示する MonoBehaviour や UI |
| LifetimeScope | （設定） | その画面で使うものを DI に登録する。名前は `〇〇LifetimeScope` |

## 置き場所

### コード

```text
Assets/_Project/Scripts/Runtime/
├── Core/     Game.Core     シーンの切り替え、ゲーム全体の状態
├── Models/   Game.Models   2つ以上の画面で使う Model
├── Title/    Game.Title    Title の Flow、View、Title だけで使う Model
└── Field/    Game.Field    Field の Flow、View、Field だけで使う Model
```

- 「画面」は、自分の LifetimeScope を持つ単位を指す。Unity のシーンとは限らない。町やダンジョンなど、マップのシーンがいくつあっても Field は1つ
- フォルダ1つにつき asmdef を1つ置く。画面のアセンブリは `Game.Core` と `Game.Models` だけを参照し、画面どうしは参照しない
- 1つの画面だけで使う Model はその画面のフォルダに、2つ以上の画面で使う Model は `Models/` に置く。別の画面の Model を使おうとするとコンパイルエラーになるので、そのときに `Models/` へ移す。置き場所を見れば、どこで使われているかが分かる
- マップごとのコードは作らない。仕掛け（扉、押せる岩など）は、どのマップにも置ける部品として `Field/` に作る

### エディタで作るデータ

```text
Assets/_Project/Maps/
├── Town/      町のシーン、タイルマップ、そのマップだけのプレハブ、演出
└── Dungeon/
```

- マップのデータは、マップごとのフォルダにまとめる
- マップ以外の画面のシーン（Title など）は `Scenes/` に置く

### テスト

`Tests/` の下も、`Scripts/Runtime/` と同じフォルダ構成にする。

## 部品どうしのやり取り

- 呼ぶ相手が決まっているときは、DI で受け取って直接呼ぶ。処理の終わりを待つときは、`await 会話.PlayAsync()` のように待つ（「会話が終わった」のような通知は作らない）
- 変化の通知（「フラグが変わった」など）は、Model が R3 で公開し、受け取る側がその Model を DI で受け取って購読する
- 画面に値を反映するときも、R3 の `ReactiveProperty` を使ってよい
- 演算子は必要な分だけ使い、長くつなげない
- 購読は、購読する側の寿命に合わせて解除する

## DI への登録

- 名前で自動的に登録する仕組みは作らない。登録は LifetimeScope に明示的に書く
- Model の寿命は、フォルダではなく登録先で決める
  - シーンを切り替えても状態を残すもの（進行フラグなど）は `RootLifetimeScope` に登録する
  - その画面にいる間だけ必要なものは、使う画面の LifetimeScope に登録する

## 定義データ

アイテムの名前と効果、進行フラグの一覧など、ゲーム中に変わらないデータ。

- JSON で書き、`Assets/_Project/Data/` に置く
- アイコンやプレハブなどのアセットは、名前（キー）で引く。引く仕組みと、読み込み時の検証は、最初に定義データを使う実装で作る
- プレイヤーに見せる文章は定義データに直接書かず、文章のキーで引く（Rails の `t('items.potion.name')` と同じ形）。文章ファイルの形式は〔未定〕（会話とシナリオの文章は [ADR-0004](adr/0004-yarn-spinner-for-dialogue.md) で Yarn Spinner に決めたが、この文章は含まない）
