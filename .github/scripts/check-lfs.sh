#!/usr/bin/env bash
# .gitattributes で LFS の対象（filter=lfs）なのに、LFS のポインターではなく中身がそのまま
# コミットされているファイルを探す。git-lfs を入れずに clone した環境でコミットすると起きる。
# index の blob を直接読むので、LFS の中身はダウンロードしない。
set -euo pipefail

found=0
while IFS= read -r -d '' path && IFS= read -r -d '' _attr && IFS= read -r -d '' value
do
    [ "$value" = lfs ] || continue
    if [[ "$(git cat-file blob ":$path" | head -c 100)" != "version https://git-lfs.github.com/spec/v1"* ]]
    then
        echo "LFS に入っていない: $path"
        found=1
    fi
done < <(git ls-files -z | git check-attr --stdin -z filter)

if [ $found -ne 0 ]
then
    echo
    echo "git-lfs を入れて（README の「動かし方」）、上のファイルをコミットし直してください:"
    echo "  git rm --cached <ファイル> && git add <ファイル>"
    exit 1
fi
