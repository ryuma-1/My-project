# Git LFS には重い素材だけを入れ、シーンは UnityYAMLMerge で混ぜる

音声、PSD、動画、フォントは Git LFS に入れ、ドット絵の PNG と Aseprite のファイル（`.aseprite`）は通常の Git に入れる。ドット絵は 1 枚が数 KB〜数十 KB と小さく、版ごとに丸ごと履歴に残っても膨らみ方はわずかで、LFS の手間（clone ごとの設定、公開リポジトリで他人の clone も数えられる通信量）に見合わない。一方、外注を想定している音声（[game-premise.md](../game-premise.md)）や日本語のフォントは 1 ファイルが数 MB 以上になり、通常の Git に入れると履歴が大きく膨らむ。ある種類のファイルを後から LFS に移すには、すでにコミットした分の履歴を書き換える必要があるため、まだ 1 つもコミットしていない今のうちに LFS の対象として指定する。

シーンやプレハブなど Unity の YAML のファイルは、Unity に付属する UnityYAMLMerge で混ぜる。Git が行単位で混ぜると、オブジェクト同士の ID の参照が壊れたり、衝突マーカーが入ってシーンが開けなくなったりするためである。ドライバーの設定はリポジトリ直下の `.gitconfig` に書いてコミットし、clone ごとに `git config include.path ../.gitconfig` で読み込む。

対象の拡張子は [.gitattributes](../../.gitattributes) に書く。

## Considered Options

- LFS を使わない: git-lfs の導入が要らないが、音声などを最初にコミットする前に LFS の指定を足し忘れると、履歴の書き換えが必要になる。外注の納品物をうっかりそのままコミットする事故を、今のうちに防ぐほうを選んだため不採用。
- PNG と `.aseprite` も含め、バイナリはすべて LFS に入れる: 小さいファイルまで LFS の容量と通信量を使い、得るものが少ないため不採用。
- UnityYAMLMerge の設定コマンドを docs に書き、各環境で `git config` を実行する: 設定がリポジトリに残らず、環境が増えたときや Unity のバージョンを新しくしたときに、各環境で打ち直す必要がある。`.gitconfig` をコミットしておけば、パスを直すのは 1 か所で済むため不採用。
- シーンを自動では混ぜず（`merge=binary`）、衝突したらどちらか一方の版を選ぶ: 設定は要らないが、衝突するたびに片方の変更を Unity で作り直すことになるため不採用。

## Consequences

- clone ごとに `brew install git-lfs`、`git lfs install`、`git config include.path ../.gitconfig` を一度実行する必要がある。git-lfs を入れずに LFS の対象のファイルをコミットすると、通常の Git に入ってしまう。
- `.gitconfig` には UnityYAMLMerge のパスが Unity のバージョン番号込みで書かれている。Unity のバージョンを新しくしたら、このパスを直す。
- 別々のオブジェクトや項目を変えた場合は自動で混ざる。同じ項目を両方のブランチで変えた場合は衝突になり、ファイルは自分の側の版のまま残る（衝突マーカーは入らない）。`git checkout --theirs` か `--ours` でどちらかを選び、残したい変更を Unity で入れ直す。
- LFS の対象にない種類の大きなファイル（3D モデルなど）を使うことになったら、最初にコミットする前に `.gitattributes` に足す。
- GitHub の LFS には無料の容量と通信量の上限がある。音声が増えてきたら使用量を確認する。
