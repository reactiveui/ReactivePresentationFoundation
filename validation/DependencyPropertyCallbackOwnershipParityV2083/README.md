# Dependency-property callback ownership replay fixture

This source-only fixture references eight actual frozen RPF actor DLLs. `FocusedTests` contains the 35 behavior cases and one separate default-load-context actor-closure case used for the callback/default ownership correction. `OfficialCaller` separately compiles a public consumer against genuine WPF reference assemblies and dispatches its unchanged bytes on the verified RPF actor.

The [dated validation record](../../docs/validation/dependency-property-callback-ownership-2026-10-18/README.md) records the executed v2094 cohort: plain36/36, covered35/35, restoredclosure1/1, genuine-reference caller135/135, and fifteen rejected defective caller closures. The complete ten-method coverage scope reaches 46/46 executable lines and 28/28 branches. Original strict and focused builds completed with zero warnings/errors. These overlapping focused runs are not a whole-suite or Microsoft WPF runtime result.

## Focused replay

Supply the exact actor matching the retained `CANDIDATE-SHA256SUMS`. It must contain all eight required physical DLLs, product DLL/PDB/deps files and resource satellites. No product source is compiled into this fixture and no product project reference is used. `AssemblyName=RPF.WindowsBase.Tests` preserves the existing friend access used by the original inventory assertions.

```sh
candidate=/absolute/path/to/verified-actor
dotnet restore FocusedTests/FocusedTests.csproj -p:CandidateDir="$candidate"
dotnet build FocusedTests/FocusedTests.csproj -c Release --no-restore -p:CandidateDir="$candidate"
test_dll="$PWD/FocusedTests/bin/Release/net10.0/linux-x64/RPF.WindowsBase.Tests.dll"
dotnet "$test_dll" --progress off --no-ansi --minimum-expected-tests 36
```

Use fresh output paths. SDK and packages are pinned by this fixture's local build inputs. The executed environment used .NET runtime 10.0.13 on Linux x64. `ClosureGuard` checks the eight physical inputs and loaded default-context paths/hashes/identities, including canonical WPF identities. A compile HintPath alone does not establish runtime closure.

## Coverage and restoration

Root's executed coverage selection was `/*/RPF.WindowsBase.Tests/(!ActorClosureTests)/*`, with `--coverage --coverage-output-format cobertura --coverage-settings "$PWD/coverage.runsettings"`. The pinned Microsoft.Testing.Platform 2.5.1 parser requires parentheses for unary negation and class alternatives; square brackets are property syntax. The historical v2099 square-bracket attempt failed and is retained as failed evidence.

Pin all original DLL/PDB bytes before instrumenting, run exactly 35 behavior cases, restore every recorded binary, verify the original hashes, then run `/*/RPF.WindowsBase.Tests/ActorClosureTests/*` separately and require one case. Instrumentation intentionally changes the hashes checked by the closure test. The executed fixture's `bin`/`obj` was losslessly retired after restoration and its final closure pass; source-only evidence retains retirement and fresh verification logs, not those binaries.

`root-whole-methods-v2105.json` is the executed denominator. `coverage-manifest-strict-refactor-v2088.json` pins DependencyProperty source SHA-256 `4efb718875fa54bbcf9d4d569cb30a245d699cca66978723a1d1d079051841bd` and ten complete methods, including all six short dispatchers and the entire new helper. `coverage-manifest.json` is the historical nine-method v2058 scope and must not be used for the v2088 actor. Require at least 98% executable-line and branch coverage across all complete changed methods, and record per-method and aggregate covered/total values; edited lines alone are not the denominator.

`FIXTURE-SHA256SUMS` verifies the current public reproduction files. The evidence archive retains the original preparation manifests and documentation snapshots separately; `INPUT-SHA256SUMS` and the official caller's `PREPARATION-SHA256SUMS` identify those historical preparation inputs.

The behavior cases cover real effective values, ordinary/attached ownership, unrelated and derived added owners, exact virtual merge/base identity, metadata-only bases, callback order, inherited defaults/coercers, cache priming, all registration families and read-only failures/retry. Four supplemental whole-method regressions are included in the 35, alongside the complete selected existing metadata/lifecycle/registry classes and identity reentry case. Broad Freezable/concurrency/retention suites are outside this focused fixture. The existing registry test retains its original three-GC helper.

RPF intentionally retains OnApply-then-validation, success-before-publication and early read-only authority. Runtime-derived metadata compatibility, lazy owner initialization and recursive same-type override transactions are outside this correction. See the [guide](../../docs/dependency-property-callback-ownership.md) for the precise bounded behavior.
