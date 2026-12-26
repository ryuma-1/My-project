#!/usr/bin/env bash
# check-lfs.sh と check-meta.sh のテスト。
# テストごとに一時フォルダーへ git init し、ファイルを index に置いてからスクリプトを実行する。
# ファイルは git hash-object で直接置くため、手元の git-lfs の設定に左右されない。
# new_repo は .gitattributes をコミットし、そこに base というブランチを作る。check-lfs.sh は base..HEAD を調べる。
set -uo pipefail

scripts_dir="$(cd "$(dirname "$0")" && pwd)"
failures=0

lfs_pointer='version https://git-lfs.github.com/spec/v1
oid sha256:4d7a214614ab2935c943f9e0ff69d22eadbb8f32b1258daaa5e2ca24d17e2393
size 12345
'

new_repo()
{
    repo="$(mktemp -d)"
    git -C "$repo" init -q
    printf '*.wav filter=lfs diff=lfs merge=lfs -text\n' > "$repo/.gitattributes"
    git -C "$repo" add .gitattributes
    commit 'base'
    git -C "$repo" branch base
}

commit()
{
    git -C "$repo" -c user.name=test -c user.email=test@example.com commit -q -m "$1"
}

# 中身 $2 のファイルをパス $1 として index に置く
stage()
{
    local blob
    blob="$(printf '%s' "$2" | git -C "$repo" hash-object -w --stdin)"
    git -C "$repo" update-index --add --cacheinfo 100644 "$blob" "$1"
}

# $1: 期待する結果（pass か fail）, $2: テスト名, $3: スクリプト名
expect()
{
    local output status
    output="$(cd "$repo" && "$scripts_dir/$3" base 2>&1)"
    status=$?
    if { [ "$1" = pass ] && [ $status -eq 0 ]; } || { [ "$1" = fail ] && [ $status -ne 0 ]; }
    then
        echo "ok: $2"
    else
        echo "NG: $2 (終了コード $status)"
        echo "$output" | sed 's/^/    /'
        failures=$((failures + 1))
    fi
    rm -rf "$repo"
}

# 失敗し、出力に $3 を含むことを確かめる。$1: テスト名, $2: スクリプト名
expect_output()
{
    local output
    output="$(cd "$repo" && "$scripts_dir/$2" base 2>&1)" && { echo "NG: $1 (成功してしまった)"; failures=$((failures + 1)); rm -rf "$repo"; return; }
    if grep -qF -- "$3" <<< "$output"
    then
        echo "ok: $1"
    else
        echo "NG: $1 (出力に $3 がない)"
        echo "$output" | sed 's/^/    /'
        failures=$((failures + 1))
    fi
    rm -rf "$repo"
}

# --- check-lfs.sh ---

new_repo
stage Assets/Audio/bgm.wav 'RIFF....WAVEfmt raw audio'
commit 'add raw wav'
expect fail "LFS の対象の拡張子が LFS に入っていなければ失敗する" check-lfs.sh

new_repo
stage Assets/Audio/bgm.wav "$lfs_pointer"
stage Assets/Sprites/hero.png 'PNG raw pixels'
commit 'add assets'
expect pass "LFS の対象は LFS に入り、対象外はそのままなら成功する" check-lfs.sh

new_repo
stage Assets/Audio/bgm.wav 'RIFF....WAVEfmt raw audio'
commit 'add raw wav'
stage Assets/Audio/bgm.wav "$lfs_pointer"
commit 'move wav to LFS'
expect fail "途中のコミットで LFS に入っていなければ、後で直しても失敗する" check-lfs.sh

new_repo
stage Assets/Audio/theme.ogg 'OggS raw audio'
commit 'add ogg before it was an LFS target'
printf '*.wav filter=lfs diff=lfs merge=lfs -text\n*.ogg filter=lfs diff=lfs merge=lfs -text\n' > "$repo/.gitattributes"
git -C "$repo" add .gitattributes
stage Assets/Audio/theme.ogg "$lfs_pointer"
commit 'make ogg an LFS target'
expect pass "そのコミットの時点で LFS の対象でなければ求めない" check-lfs.sh

# リポジトリの .gitattributes を、CI の Linux と同じく大文字と小文字を区別する設定で使う
new_repo
cp "$scripts_dir/../../.gitattributes" "$repo/.gitattributes"
git -C "$repo" add .gitattributes
git -C "$repo" config core.ignorecase false
stage Assets/Audio/BGM.WAV 'RIFF....WAVEfmt raw audio'
stage Assets/Fonts/Gothic.TTF 'raw font'
commit 'add uppercase assets'
expect_output "拡張子が大文字でも LFS の対象として調べる" check-lfs.sh 'Assets/Fonts/Gothic.TTF'

# --- check-meta.sh ---

new_repo
stage Assets/_Project.meta 'guid: a'
stage Assets/_Project/Hero.cs 'class Hero {}'
expect fail "アセットに .meta がなければ失敗する" check-meta.sh

new_repo
stage Assets/_Project.meta 'guid: a'
stage Assets/_Project/Hero.cs 'class Hero {}'
stage Assets/_Project/Hero.cs.meta 'guid: b'
stage Assets/_Project/Old.cs.meta 'guid: c'
expect fail ".meta だけが残っていれば失敗する" check-meta.sh

new_repo
stage Assets/_Project/Hero.cs 'class Hero {}'
stage Assets/_Project/Hero.cs.meta 'guid: b'
expect fail "フォルダーに .meta がなければ失敗する" check-meta.sh

new_repo
stage Assets/_Project.meta 'guid: a'
stage Assets/_Project/Hero.cs 'class Hero {}'
stage Assets/_Project/Hero.cs.meta 'guid: b'
stage Packages/manifest.json '{}'
expect pass "Assets/ の下がすべて対になっていれば成功する" check-meta.sh

new_repo
stage Packages/manifest.json '{}'
expect pass "Assets/ の下に何もなければ成功する" check-meta.sh

new_repo
stage Assets/Hero.cs 'class Hero {}'
expect_output ".meta が 1 つもなくても、足りないものを示して失敗する" check-meta.sh 'Assets/Hero.cs'

new_repo
stage Assets/音.wav.meta 'guid: a'
stage Assets/音.wav "$lfs_pointer"
expect pass "日本語の名前でも対になっていれば成功する" check-meta.sh

new_repo
stage Assets/.gitkeep ''
stage Assets/Samples~/Demo.cs 'class Demo {}'
stage Assets/Hero.cs.tmp 'tmp'
expect pass "Unity が .meta を作らないもの（. で始まる、~ で終わる、.tmp）は求めない" check-meta.sh

if [ $failures -ne 0 ]
then
    echo "$failures 件失敗"
    exit 1
fi
echo "すべて成功"
