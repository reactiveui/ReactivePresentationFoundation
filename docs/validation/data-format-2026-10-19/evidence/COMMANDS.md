# Reproduction commands

Run from the repository root with `/workspace/toolchains/dotnet` first on `PATH`. The complete command outputs and hashes are retained beside this file.

```bash
for tfm in net8.0 net9.0 net10.0 net11.0; do
  dotnet restore src/RPF.PresentationCore/RPF.PresentationCore.csproj -p:TargetFramework="$tfm"
  dotnet restore build/tasks/SystemWindowsExtensionsOwner/SystemWindowsExtensionsOwner.csproj -p:TargetFramework=net8.0
  dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f "$tfm" --no-restore --no-incremental -warnaserror -p:ContinuousIntegrationBuild=true
  for project in src/RPF.PresentationFramework/RPF.PresentationFramework.csproj tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj validation/DataFormatParityV3881/FocusedTests/FocusedTests.csproj validation/DataFormatParityV3881/SourceCaller/SourceCaller.csproj; do
    dotnet restore "$project" -p:TargetFramework="$tfm"
    dotnet restore build/tasks/SystemWindowsExtensionsOwner/SystemWindowsExtensionsOwner.csproj -p:TargetFramework=net8.0
    dotnet build "$project" -c Release -f "$tfm" --no-restore --no-incremental -warnaserror -p:ContinuousIntegrationBuild=true
  done
done
```

The main and focused actors were invoked directly with `--treenode-filter '/*/*/DataFormatTests/*' --maximum-parallel-tests 1 --report-trx`. The focused net10 actor was invoked again with `--coverage --coverage-output-format cobertura`. `validation/ChangedCodeCoverage` evaluated each complete product file and the tracked union selector.

The validator CLI is the sealed interface documented in `validation/DataFormatParityV3881/DataFormatValidator/Program.cs`. `validator-selftests.tsv` is produced by `ValidatorSelfTests` against the exact official REF/runtime, final candidate, and final normal package. `coverage/validator.json`, `coverage/validator-union.json`, and `coverage/validator-loss.exit` were produced by `validation/ChangedCodeCoverage` over the whole validator source and `validator-changed-lines.json`.

Each package caller restore used `--source <sealed-feed> --no-cache --disable-parallel`, a distinct initially absent `RestorePackagesPath`, and the explicit candidate directory/version. The fixed-net8 ownership project was restored and built into the same cache before the no-restore caller build. `empty-cache/summary.tsv`, `empty-cache/feed.sha256`, the compressed assets files, and the resolved-reference files retain the closure result. `mutations/feed-missing-result.txt` records the `NU1101` loss control after removing the exact `RPF.Core` package.

The exact-63f package/build supplement repeats the owner command above on all four targets at `63f06619edad5abc203ed51082151bf80dc444f0`, repeats the focused build/test on `net8.0`, and packs the already strict-built outputs with:

```bash
dotnet pack src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release --no-build --no-restore -o <output> -warnaserror -p:ContinuousIntegrationBuild=true -m:1 -p:UseSharedCompilation=false --disable-build-servers
```

The four package callers use version `0.1.0-preview.0.832`. The same tracked validator commands replay package, source metadata/resources, and normalized comparisons; the same tracked self-test actor reruns all 80 positive and negative cases against that package. Exact outputs are in `rebase-63f/`, `package/`, `validator/`, and `empty-cache/`. The later exact-9e successor is a path/hash audit because the 63f-to-9e interval intersects none of the 202 mapped destinations; its receipts are in `rebase-9e/`.
