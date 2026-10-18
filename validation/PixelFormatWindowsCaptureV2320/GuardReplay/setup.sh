#!/bin/sh
# ROOT-EXECUTED fixture preparation only. Never operates on a product checkout.
set -eu
# An inherited Git repository/index/config override must never redirect fixture writes.
unset GIT_DIR GIT_WORK_TREE GIT_COMMON_DIR GIT_INDEX_FILE GIT_OBJECT_DIRECTORY GIT_ALTERNATE_OBJECT_DIRECTORIES GIT_NAMESPACE GIT_SHALLOW_FILE GIT_CONFIG GIT_CONFIG_PARAMETERS GIT_CONFIG_COUNT GIT_TEMPLATE_DIR GIT_DEFAULT_HASH GIT_DEFAULT_REF_FORMAT
export GIT_CONFIG_NOSYSTEM=1 GIT_CONFIG_GLOBAL=/dev/null
proposal=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
fixture_root=$(mktemp -d /tmp/pixel-capture-guard-fixtures-v2333.XXXXXXXX)
scope='validation/Capture source [literal]'
mkdir -p "$fixture_root/seed/$scope" "$fixture_root/fake-bin" "$fixture_root/evidence" "$fixture_root/host-logs"
cp "$proposal/synthetic-dotnet.sh" "$fixture_root/fake-bin/dotnet"
chmod 700 "$fixture_root/fake-bin/dotnet"
printf '%s\n' 'SYNTHETIC fixture capture source; never compiled' > "$fixture_root/seed/$scope/Program.cs"
printf '%s\n' 'SYNTHETIC fixture project; never built' > "$fixture_root/seed/$scope/PixelFormatWindowsCapture.csproj"
printf '%s\n' 'baseline outside capture scope' > "$fixture_root/seed/unrelated.txt"
git -C "$fixture_root/seed" init -q --initial-branch=main --object-format=sha1
git -C "$fixture_root/seed" config --local user.name 'Synthetic guard fixture'
git -C "$fixture_root/seed" config --local user.email 'synthetic-guard@example.invalid'
git -C "$fixture_root/seed" config --local commit.gpgsign false
git -C "$fixture_root/seed" config --local tag.gpgsign false
git -C "$fixture_root/seed" add --all
git -C "$fixture_root/seed" -c core.hooksPath=/dev/null commit --no-gpg-sign -qm 'Synthetic capture baseline'
baseline=$(git -C "$fixture_root/seed" rev-parse HEAD)
cases="$fixture_root/cases.json"
printf '{"fixtureRoot":"%s","fakeBin":"%s/fake-bin","cases":[\n' "$fixture_root" "$fixture_root" > "$cases"
separator=''
for case_id in exact-pinned-clean newer-ancestor-unrelated committed-capture-change local-tracked-capture-change local-untracked-capture-file valid-known-nonancestor; do
    repo="$fixture_root/$case_id"
    git clone -q --no-hardlinks "$fixture_root/seed" "$repo"
    git -C "$repo" config --local user.name 'Synthetic guard fixture'
    git -C "$repo" config --local user.email 'synthetic-guard@example.invalid'
    git -C "$repo" config --local commit.gpgsign false
    git -C "$repo" config --local tag.gpgsign false
    expected="$baseline"
    gate='runtime'
    case "$case_id" in
        newer-ancestor-unrelated)
            printf '%s\n' 'unrelated committed delta' >> "$repo/unrelated.txt"
            git -C "$repo" add unrelated.txt
            git -C "$repo" -c core.hooksPath=/dev/null commit --no-gpg-sign -qm 'Unrelated newer commit'
            printf '%s\n' 'unrelated local tracked delta' >> "$repo/unrelated.txt"
            printf '%s\n' 'unrelated local untracked delta' > "$repo/unrelated-local.txt"
            ;;
        committed-capture-change)
            printf '%s\n' 'committed capture delta' >> "$repo/$scope/Program.cs"
            git -C "$repo" add --all
            git -C "$repo" -c core.hooksPath=/dev/null commit --no-gpg-sign -qm 'Capture committed delta'
            gate='diff'
            ;;
        local-tracked-capture-change)
            printf '%s\n' 'local capture tracked delta' >> "$repo/$scope/Program.cs"
            gate='status'
            ;;
        local-untracked-capture-file)
            printf '%s\n' 'local capture untracked delta' > "$repo/$scope/Untracked.cs"
            gate='status'
            ;;
        valid-known-nonancestor)
            git -C "$repo" switch -q -c side
            printf '%s\n' 'known sibling commit delta' >> "$repo/unrelated.txt"
            git -C "$repo" add unrelated.txt
            git -C "$repo" -c core.hooksPath=/dev/null commit --no-gpg-sign -qm 'Known nonancestor commit'
            expected=$(git -C "$repo" rev-parse HEAD)
            git -C "$repo" switch -q main
            gate='ancestor'
            ;;
    esac
    head=$(git -C "$repo" rev-parse HEAD)
    printf '%s{"id":"%s","root":"%s","project":"%s/%s","scope":"%s","output":"%s/evidence/%s","head":"%s","expectedCommit":"%s","gate":"%s"}' "$separator" "$case_id" "$repo" "$repo" "$scope" "$scope" "$fixture_root" "$case_id" "$head" "$expected" "$gate" >> "$cases"
    separator=',
'
done
printf '\n]}\n' >> "$cases"
printf '%s\n' "$cases"
