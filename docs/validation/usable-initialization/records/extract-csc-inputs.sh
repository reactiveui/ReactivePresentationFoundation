#!/usr/bin/env bash
set -euo pipefail
log="$1"; project_dir="$2"; prefix="$3"
mapfile -t commands < <(rg '^[[:space:]]*/[^ ]*/Roslyn/bincore/csc ' "$log")
[[ ${#commands[@]} == 1 ]]
# The frozen commands use repository/toolchain paths without whitespace. Preserve
# literal quotes while splitting, then remove surrounding quotes from each path.
read -r -a arguments <<< "${commands[0]}"
printf '%s\n' "${arguments[@]}" > "$prefix-arguments.txt"
: > "$prefix-input-paths.unsorted.txt"
for index in "${!arguments[@]}"; do
 argument="${arguments[$index]}"; input=
 case "$argument" in
  /reference:*|/analyzer:*|/analyzerconfig:*|/additionalfile:*|/keyfile:*|/sourcelink:*|/embed:*) input=${argument#*:} ;;
  /resource:*|/linkresource:*) input=${argument#*:}; input=${input%%,*} ;;
  @*) printf 'Response file requires explicit expansion: %s\n' "$argument" >&2; exit 1 ;;
  *) if [[ "$index" == 0 || "$argument" == *.cs || "$argument" == *.cs\" ]]; then input="$argument"; fi ;;
 esac
 [[ -n "$input" ]] || continue
 input=${input#\"}; input=${input%\"}
 [[ "$input" = /* ]] || input="$project_dir/$input"
 resolved=$(realpath -e "$input")
 [[ -f "$resolved" ]]
 printf '%s\n' "$resolved" >> "$prefix-input-paths.unsorted.txt"
done
sort -u "$prefix-input-paths.unsorted.txt" > "$prefix-input-paths.txt"
xargs -d '\n' sha256sum < "$prefix-input-paths.txt" > "$prefix-inputs.sha256"
sha256sum -c "$prefix-inputs.sha256" > "$prefix-inputs-check.txt"
