#!/usr/bin/env bash
# Assets/ の下で、アセットと .meta が対になっているかを確かめる。
# .meta がないと、別の環境で Unity が新しい GUID を振り、参照が切れる。
# Git は空のフォルダーを持たないため、ファイルが 1 つもないフォルダーの .meta は「.meta だけが残っている」とみなす。
set -euo pipefail

# 日本語の名前を \351... と引用符で囲まずに出すため core.quotePath=false にする。
# Unity が読み込まない（.meta を作らない）もの: . で始まる、~ で終わる、cvs という名前、.tmp で終わる。
tracked="$(git -c core.quotePath=false ls-files -- Assets/ \
    | grep -Ev '(^|/)(\.[^/]*|[^/]*~|cvs|[^/]*\.tmp)(/|$)' || true)"

# .meta が要るもの: ファイルと、それを含む Assets/ より下のフォルダー
assets="$( (grep -v '\.meta$' <<< "$tracked" || true) | awk -F/ '
    {
        path = $1
        for (i = 2; i <= NF; i++) { path = path "/" $i; print path }
    }' | sort -u)"
metas="$( (grep '\.meta$' <<< "$tracked" || true) | sed 's/\.meta$//' | sort -u)"

missing="$(comm -23 <(echo "$assets") <(echo "$metas") | grep -v '^$' || true)"
orphaned="$(comm -13 <(echo "$assets") <(echo "$metas") | grep -v '^$' || true)"

if [ -n "$missing" ]
then
    echo ".meta がない（Unity で開いて生成された .meta をコミットしてください）:"
    sed 's/^/  /' <<< "$missing"
fi
if [ -n "$orphaned" ]
then
    echo ".meta だけが残っている（元のアセットを消したなら .meta も消してください）:"
    sed 's/$/.meta/; s/^/  /' <<< "$orphaned"
fi
[ -z "$missing" ] && [ -z "$orphaned" ]
