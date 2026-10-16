# XAML writer settings validation

This fixture validates `System.Xaml.XamlWriterSettings`: its two empty constructors, null acceptance, distinct object identity, inheritance and declared public/protected metadata. See the [consumer guide](../../docs/xaml-writer-settings.md). Settings-reader behavior and writer-pipeline integration are outside this evidence.

## Evidence and scope

`Metadata/Program.cs` loads the WindowsDesktop **10.0.13 reference assembly** and the actual product through MetadataLoadContext. It compares the selected type's declared public/protected shape exactly, including assembly identity, type flags, base type, interfaces, constructors, methods, properties, fields, events, attributes, parameter flags/names, modifiers and nullable metadata. The normalized `.types` records match. This inspects metadata only, without executing the reference assembly or inspecting Microsoft method bodies or private fields. It is a selected-type comparison, not whole-assembly parity.

`Caller/Calls.cs` is compiled against that canonical reference assembly. `Probe/Program.cs` executes the same unchanged caller DLL in separate processes against the official managed System.Xaml **10.0.12 runtime oracle** and the actual product, with `COMPlus_ReadyToRun=0`. This runtime baseline is distinct from the 10.0.13 reference metadata baseline. Normalization removes only the actor binary hash and actor identity (path/MVID); the caller hash remains in the comparison, and a post-probe hash check also verifies the caller is unchanged. Observations match for default, copy, repeated-copy and null-copy construction, derived-constructor chaining, derived state, exact base-copy type and distinct object identity.

`FocusedTests/Contracts.cs` contains three tests against the actual product DLL: `ConstructionAndCopy`, `InheritanceAndCopy` and `PublicMetadata`. The composed-product run at `artifacts/xaml-writer-settings-composed-v6/worker-guarded-run/` and the independent rerun at `artifacts/xaml-writer-settings-composed-v6/root-guarded-run/` each passed **3/3 tests**. Each whole-file coverage receipt reports **4/4 executable lines (100%)**, **0/0 branches (N/A)**, no selected ranges and a passing gate. The runner's low assembly-wide coverage percentage is not the selected-file gate result.

Each test checks its loaded System.Xaml assembly against the expected absolute runner path and the frozen producer's MVID, then writes its own receipt under `runtime-guards/`. Before launch the runner compares the test-directory DLL and PDB byte-for-byte with the producer and captures their hashes. After the coverage collector restores the binaries, it repeats those comparisons and checks the captured hashes. It also checks source, producer DLL/PDB, reference and oracle hashes after the run. These checks bind the test execution and coverage to the producer at `artifacts/xaml-writer-settings-composed-v6/actor/`.

The shared strict Release net10.0 System.Xaml build passed with **zero warnings and zero errors** in **6.39 seconds**; its [retained log](records/product-build/build.log.gz) comes from `artifacts/expression-converter-composed-v6/sx-build.log`. This shared build is separate from the fixture runner, which does not build the product.

## Reproduce

From the repository root in the provisioned workspace, build the product and coverage tool, then use a fresh evidence directory:

```sh
source /workspace/setup/activate.sh
dotnet build src/RPF.System.Xaml/RPF.System.Xaml.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false --nologo
dotnet build validation/ChangedCodeCoverage -c Release -m:1 -p:UseSharedCompilation=false --nologo
bash validation/XamlWriterSettings/run.sh /absolute/path/to/new-evidence
```

The first optional argument selects the evidence directory; without it the runner creates `artifacts/xaml-writer-settings-XXXXXX`. The second optional argument selects an existing product DLL; the default is `src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll`. Its matching PDB must exist alongside it. To reproduce the frozen-producer checks, pass `artifacts/xaml-writer-settings-composed-v6/actor/System.Xaml.dll` as the second argument. Do not reuse an evidence directory: metadata outputs use `FileMode.CreateNew`.

The runner builds Metadata, Caller, Probe and FocusedTests with project-reference builds disabled and `ActorAssemblyPath` set to the selected producer. It compares metadata, probes oracle and product with the unchanged caller, launches the guarded focused tests with Cobertura collection, checks restored binaries and input hashes, then invokes the already-built ChangedCodeCoverage tool for the entire `src/RPF.System.Xaml/XamlWriterSettings.cs` file. `SourcePreflight` is a separate source-compilation fixture and is not built by this runner.

Prerequisites include `/workspace/setup/activate.sh`, `jq`, restored dependencies, the WindowsDesktop 10.0.13 reference pack, the .NETCore.App 10.0.12 reference pack, SDK 10.0.401's MetadataLoadContext library and the staged oracle at `artifacts/reference-extension-oracle/System.Xaml.dll`. The runner does not download the oracle. Review its fixed workspace paths when using another environment.

## Records

`records/reference-metadata-10.0.13.json` retains the canonical selected-type metadata. `records/oracle-runtime-10.0.12.json` retains the canonical caller's oracle observations; `oracle-inputs.sha256` and `validation-inputs.sha256` identify the baseline inputs and fixture sources. The retained build and source-preflight logs describe their respective compilation checks.

The [independent root records](records/root/) retain reference and actor metadata, normalized shapes and an empty `metadata-comparison.diff`; oracle and actor observations and an empty `runtime-comparison.diff`; caller checks; expected-runner identity; and input and runner before/after hash manifests and checks. The [coverage receipt](records/root/coverage-receipt.json) binds the source and report hashes to the selected-file result. Its [compressed Cobertura report](records/root/coverage.cobertura.xml.gz) and [compressed run log](records/root/run.log.gz) retain the underlying coverage and test output. [Per-test runtime path/MVID receipts](records/root/runtime-guards/) retain the guarded test execution identities.

The [shared product-build records](records/product-build/) retain the compressed strict build log, `sx-sources-before.sha256`, `sx-sources-after-check.txt` and `actor.sha256`, identifying the build inputs and captured actor. The composed worker and independent root artifact directories retain their original captures and additional local build/test logs. Local artifact paths identify captures from this workspace; fresh runs produce their own paths and hashes. These records establish the bounded constructor and metadata contract described above.
