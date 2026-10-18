# Color value-core actual-DLL fixture

The fixture references eight physical candidate DLLs and compiles no product source. Supply CandidateDir with the exact eight-entry CANDIDATE-SHA256SUMS, six matching product DLL/PDB pairs and all dependencies/satellites. Match the resolved dependency versions to the producer assets. Build from this directory using its retained props/targets/packages and the recorded SDK; require zero warnings/errors.

```bash
dotnet restore FocusedTests/FocusedTests.csproj -r linux-x64 -p:CandidateDir="$ACTOR" --disable-parallel
dotnet build FocusedTests/FocusedTests.csproj -c Release -r linux-x64 --no-restore -p:CandidateDir="$ACTOR" --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false
```

Set COLOR_VALUE_ORACLE_CSV to the frozen [SourceOracle](SourceOracle/README.md) CSV and COLOR_VALUE_ORACLE_SHA256 to its documented hash. Use the retained bounded-process launcher and exact Linux x64 .NET 10.0.13 runtime configuration for execution. Preserve complete commands in receipts. Plain selection runs the behavior and physical closure cases (2/2); covered selection runs only behavior (1/1). Before instrumentation, back up and hash every runner DLL/PDB. Restore and verify the complete inventory afterward, then rerun only physical closure (1/1).

`changed-methods.json` selects whole Color.cs (`ranges: null`), including initialization. Require at least 98% lines and 98% branches independently. Replacement final coverage is 125/125 lines and 50/50 branches; exact current actor, paths and report hash are recorded in the [dated dossier](../../docs/validation/color-value-core-2026-10-18/README.md). Historical lost receipts are not current evidence.

Pass the included `coverage-settings.xml` through `--coverage-settings` when collecting coverage. It is byte-identical to the repository settings used in the recorded execution and retains automatic-property instrumentation.

The fixture validates all 256 byte and 800 float inputs, pair synchronization, mutation, Clamp, equality/hash, providers/formatting and RPF extensions. Its separate closure case validates eight actual module paths, identities and hashes. Counts overlap across runs. [OfficialCaller](OfficialCaller/README.md) separately compiles against genuine reference assemblies. Neither fixture establishes Windows/native ABI, ICC, rendering or complete Color/WPF parity. Consumers compiled against earlier init setters require recompilation.
