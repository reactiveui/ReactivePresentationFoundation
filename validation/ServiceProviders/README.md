# ServiceProviders validation

This fixture checks `System.Windows.Markup.ServiceProviders` in the actual Release `RPF.WindowsBase.dll` and its forwarding through `WindowsBase.dll`. See the [consumer guide](../../docs/service-providers.md) for usage and edge cases. The evidence below is a frozen 2026-10-16 capture, not a repository-wide parity claim.

`Metadata/Program.cs` reads WindowsDesktop **10.0.13** reference metadata without executing it. It compares public/protected types and members, constructor signatures, interfaces, flags, parameter names, nullable metadata and custom attributes, including each attribute's constructor signature and typed arguments. The normalized product and canonical shapes match, including `Browsable(false)` and `EditorBrowsable(Never)`.

`Probe/Program.cs` is a typed caller compiled against the canonical WindowsBase 10.0.13 reference. The unchanged caller runs in separate contexts against the genuine managed WindowsBase **10.0.12** runtime and the product WindowsBase facade with `COMPlus_ReadyToRun=0`. All 30 normalized observation rows match. They cover empty and independent providers, lookup identity through `IServiceProvider`, missing keys, null argument order and parameter names, identical registration, rejection of distinct but equal objects, retained registrations after failure, expansion, self-registration, directional `TypeDelegator` equality, hash-call counts and reentrant hashing. No private Microsoft implementation state or method bodies are inspected.

## Frozen evidence

The parent root's independent rerun is `artifacts/service-providers-composed-v10/independent-root-review/`. Its `test-run.log` records **8/8** tests passed. `coverage-receipt.json` applies the whole-file gate to `src/RPF.WindowsBase/Markup/ServiceProviders.cs`: **9/9 executable lines and 6/6 branches, both 100%**. The gate reads one unfiltered actual-product-DLL Cobertura report; the denominator is this source file, not the whole assembly. The tests additionally cover subclass/interface dispatch and loaded product identity.

The same directory contains empty `metadata-comparison.diff` and `probe-comparison.diff`, raw and normalized metadata/observations, build logs, source hashes, actor hashes and runtime identity. `actor-before.sha256` and `actor-after.txt` identify and verify the frozen actor inputs. `runtime-identity.json` records the loaded test copy's path and matching product MVID; its on-disk hash during coverage collection can reflect instrumentation. It is not a pristine-product hash assertion.

The source SHA-256 for this capture is `579b44294b6d9cf6e0918101213d61aaa5225ee979b70d47ba8edac4eb1a4571`; the frozen `RPF.WindowsBase.dll` SHA-256 is `132d33da09a40b618c4d1ebbb38103a9f1ed47024743c89a1cb2514b1cc996fb`. Use the receipts for the associated PDB and facade identities. `baseline.txt` records checkout HEAD at execution time and does not by itself identify the compiled inputs.

The earlier directory named `artifacts/service-providers-composed-v10/root/` was produced by the worker despite its directory label. Keep it and the other worker captures separate from the parent root's `independent-root-review/` acceptance evidence. The older `records/source-*` captures are supplementary source-module evidence and do not establish actual-product acceptance.

Strict Release net10.0 product builds are separately recorded in `artifacts/duration-repeat-composed-v9/wb-build.log` and `facade-build.log`: WindowsBase implementation **11.54 seconds**, facade **9.26 seconds**, each with **0 warnings and 0 errors**. These logs describe those captured builds; the validation runner does not build product projects.

## Reproduce

Run from the repository root after the product owner has built and frozen the intended Release implementation, PDB and facade, and built the shared `ChangedCodeCoverage` gate. The independent root rerun used these actor paths:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
bash validation/ServiceProviders/run-product.sh \
  artifacts/service-providers-composed-v10/independent-root-review \
  artifacts/service-providers-composed-v10/actor/RPF.WindowsBase.dll \
  artifacts/service-providers-composed-v10/actor/WindowsBase.dll
```

For a new capture, replace the evidence directory with a fresh path. The runner's metadata writer uses `FileMode.CreateNew`, so do not overwrite a retained capture. Omitting the actor arguments selects the implementation and facade under their respective `src/*/bin/Release/net10.0/` directories. The facade directory must contain the identical implementation DLL.

The provisioned runner requires the WindowsDesktop 10.0.13 reference directory, .NETCore 10.0.12 reference pack, SDK 10.0.401 MetadataLoadContext library, `jq`, and the staged genuine runtime `artifacts/reference-extension-oracle/WindowsBase.dll`. Inspect `run-product.sh` for their exact paths. It builds only the validation tools with `BuildProjectReferences=false`, compares metadata and public observations, runs the eight actual-DLL tests with coverage, invokes the existing whole-file coverage gate, and verifies the actor hashes afterward. Retain the raw coverage XML and logs with their receipts and provenance. These checks do not exercise a complete XAML reader or establish full XAML integration.
