#!/usr/bin/env bash
set -euo pipefail
script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
directory="$(mktemp -d "${TMPDIR:-/tmp}/rpf-finite-alias-XXXXXXXX")"
mkdir -p "$directory/sub/sub"
touch "$directory/dict.xaml"
ln "$directory/dict.xaml" "$directory/sub/dict.xaml"
export RPF_ALIAS_DIRECTORY="$directory"
dotnet run --project "$script_dir/FiniteAliasRpf.csproj" --configuration Release \
    -p:UseArtifactsOutput=true "-p:ArtifactsPath=$script_dir/artifacts-linux" -- --minimum-expected-tests 1
