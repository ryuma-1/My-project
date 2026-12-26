#!/usr/bin/env bash
# .gitattributes で LFS の対象（filter=lfs）なのに、LFS のポインターではなく中身がそのまま
# コミットされているファイルを探す。git-lfs を入れずに clone した環境でコミットすると起きる。
# 最後の状態だけでなく途中のコミットも調べる。マージコミットで取り込むと途中のコミットも main の履歴に残るため。
# 判定はそのコミットの .gitattributes で、コミットのときと同じく git の check-attr に任せる
# （git lfs fsck は大文字の名前の扱いが git と食い違うため使わない）。blob を直接読むので LFS の中身はダウンロードしない。
# 使い方: check-lfs.sh <PR の分岐元のコミット>
set -euo pipefail

found=0
for commit in $(git rev-list --no-merges "$1..HEAD")
do
    # 追加・変更されたファイルの「:旧mode 新mode 旧blob 新blob 状態」と、そのパス
    while IFS= read -r -d '' meta && IFS= read -r -d '' path
    do
        filter="$(git check-attr -z --source="$commit" filter -- "$path" | tr '\0' '\n' | sed -n 3p)"
        [ "$filter" = lfs ] || continue
        blob="$(cut -d' ' -f4 <<< "$meta")"
        if [[ "$(git cat-file blob "$blob" | head -c 100)" != "version https://git-lfs.github.com/spec/v1"* ]]
        then
            echo "LFS に入っていない: $path（コミット $(git rev-parse --short "$commit")）"
            found=1
        fi
    done < <(git diff-tree -r -z --root --no-commit-id --diff-filter=AMT "$commit")
done

if [ $found -ne 0 ]
then
    echo
    echo "git-lfs を入れて（README の「動かし方」）から、このブランチのコミットを LFS に入れ直してください。"
    echo "--yes は作業ツリーを書き換えるので、ほかの変更はコミットか stash で退避してから実行する:"
    echo "  git lfs migrate import --yes --include=\"<上のファイル>\" --include-ref=refs/heads/<ブランチ> --exclude-ref=refs/remotes/origin/main"
    echo "  git lfs checkout"
    echo "  git push --force-with-lease"
    exit 1
fi
