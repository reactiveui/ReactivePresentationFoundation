# Handled-event routing validation

This fixture validates the handled-routing section committed as `174f1fcb`.
It references actual product DLLs and links no product source. The seven tests
cover bubble/tunnel/direct routing and handled transitions; typed hooks and
accessors; compatibility flags, duplicates and multicast removal; typed
multicast removal; mutation snapshots and reentrancy; validation, owner access,
exceptions, custom delegates and null routes; and a genuine reference-compiled
caller executing against RPF.

## Final evidence

The authoritative capture is [records/NullableRelease/provenance.json](records/NullableRelease/provenance.json).
Its coherent Release run passed all seven tests with 59/59 selected executable
lines and 48/48 selected branches (100% each; gate minimum 98%). Root reran the
final seven tests and coverage gate. The report is one unfiltered collector run,
retained losslessly as `coverage.cobertura.xml.gz`; no merged reports or collector
source/member exclusions were used. This is changed-section coverage, not
whole-assembly or registry coverage.

The final metadata comparison matches the exact public declaration and effective
`NullabilityInfoContext` states from `Microsoft.WindowsDesktop.App.Ref` 10.0.13.
The two reference parameters are `Unknown`/`Unknown`; `bool` and `void` are
`NotNull`/`NotNull`. The initial nullable declaration/warning regression is
preserved under `NullableRelease/before`. The correction only disables nullable
annotations around the three-parameter declaration; the retained source proof
shows that removing those directives reproduces the previous Release source.
No Microsoft method bodies or private fields were inspected or executed.

The unchanged genuine caller (SHA256
`16A9E364D29C1866B6AC1C01EEC4BBD6E547CB8EB16E5C084EC788604C8CF9EA`)
was compiled against genuine PresentationCore/WindowsBase reference assemblies,
has no candidate references at compile time, and executes against RPF. Its Debug
binary was reused in the final Release fixture without rebuilding.

The final executed DLL hashes are:

| Product | SHA256 |
| --- | --- |
| PresentationCore | `2D29DD7C9C3326AF505818C63806FA14A0604F3C173DD99648190B7A0B8780F9` |
| RPF.WindowsBase | `74D90262AC391A5B3174D09163AD19D8F0A3353DF9751E7AF85775AA81B92561` |
| System.Xaml | `7881C66874C80064D23E9684A234528F1DB6E3D532F50D7E6614FA5888A06D42` |
| RPF.Core | `EF882DCE4759EF38504DDFBF6B26769633504FCCD85589073C903C13D1AA630B` |

PresentationCore was freshly built from the captured composed sources; the
registry source was uncommitted at capture. Dependencies were reused from their
frozen own-project Release outputs. These records do not claim that every
producer was built at capture HEAD. Source, evaluated compile inputs,
configuration inputs, PDB and copied/executed binary hashes are retained alongside
the provenance. Two earlier failed strict registry builds are also retained.
The two nonexecutable PSH1007 suppression attributes are included in the
changed-line manifest and contribute no executable coverage denominator.

Earlier Debug evidence (68/68 lines, 48/48 branches) and the initial Release
evidence before the nullable fix (59/59 lines, 48/48 branches) are historical.
All 37 prior evidence files remain byte-for-byte preserved; their checksum
checks are retained. They do not replace the final nullable-corrected capture.

## Running the fixture

Run from the repository root after preparing the actual product outputs and
the genuine caller. The captured environment used SDK
`11.0.100-rc.2.26504.105`, targeting `net10.0`:

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build validation/HandledEventRouting/FocusedTests/FocusedTests.csproj -c Release -p:ProductConfiguration=Release -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal
dotnet run --project validation/HandledEventRouting/FocusedTests/FocusedTests.csproj -c Release -p:ProductConfiguration=Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/handled-routing-focused-review
```

`-c` selects the fixture configuration; `ProductConfiguration` independently
selects all four own-project product DLL paths and defaults to `Release`.
The genuine caller path remains `Genuine/bin/Debug/net10.0`.

The metadata utility takes repository root, optional product configuration
(default `Release`) and optional output directory (default
`validation/HandledEventRouting/records/<configuration>`). Use a fresh output
directory to preserve captures:

```bash
dotnet build validation/HandledEventRouting/Metadata/Metadata.csproj -c Release -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal
dotnet run --project validation/HandledEventRouting/Metadata/Metadata.csproj -c Release --no-build --no-restore -- /workspace/ReactivePresentationFoundation Release artifacts/handled-routing-metadata-review
```

It requires `NUGET_PACKAGES` and the reference packages, records declaration
metadata/XML and hashes, and generates changed-line ranges from the current
uncommitted diff against current HEAD. After committing the section, that diff
is no longer the captured section: use the retained manifest for the pinned
report, or prepare a manifest for the intended comparison baseline.

For the final pinned capture, the recorded gate command was:

```bash
dotnet run --project validation/ChangedCodeCoverage --no-build --no-restore -- --source-root /workspace/ReactivePresentationFoundation --report artifacts/handled-routing-focused-nullable-release/coverage.cobertura.xml --receipt validation/HandledEventRouting/records/NullableRelease/changed-coverage.json --manifest validation/HandledEventRouting/records/NullableRelease/changed-lines.json
```

Native input/device routes, mixed content routes and class-event registration
are outside this fixture's handled-routing claim. See
[the consumer guide](../../docs/handled-event-routing.md) for registration and
delivery behavior.
