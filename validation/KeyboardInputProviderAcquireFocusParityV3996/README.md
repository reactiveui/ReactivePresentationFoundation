# KeyboardInputProviderAcquireFocus parity packet V3996

This packet adds the passive `System.Windows.Input.KeyboardInputProviderAcquireFocusEventArgs` payload and its `KeyboardInputProviderAcquireFocusEventHandler` delegate to `PresentationCore`. It is guarded to the exact pushed base `24dea60c73b7a6fd519a875f875f30ef1ccf6428`. A base-tree search over `src` and `schema` contains no `KeyboardInputProviderAcquireFocus` symbol, and both product source paths are absent from the base tree.

The payload preserves the WPF 10.0.13 contract and runtime shape: it is public and unsealed, directly derives from `KeyboardEventArgs`, forwards the exact keyboard device and timestamp through the base constructor, stores the Boolean in the mutable private `_focusAcquired` field, exposes only the public getter, and overrides the protected routed-event dispatch hook with the canonical typed cast and invocation. The public delegate remains nullable-oblivious and carries the exact generated delegate metadata. This family contains no input-provider implementation, focus acquisition, registration, service, or other platform behavior.

## Authorities

| Authority | SHA-256 |
| --- | --- |
| WPF 10.0.13 reference `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| WPF 10.0.13 runtime `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

`records/metadata.json` contains the full selected-type reference, runtime, and candidate contracts. It compares public reference shape, complete runtime shape, assembly ownership, nullable metadata, private field shape, and exact IL opcode sequences. Thirteen real contract mutations are each required to fail.

## Verification

All commands use `/workspace/toolchains/dotnet`, `DOTNET_ROOT=/workspace/toolchains/dotnet`, `NUGET_PACKAGES=/workspace/toolchains/nuget`, and an external `DOTNET_CLI_HOME`. Product builds use `Release`, one exact target framework at a time, `--disable-build-servers`, and `-m:1`.

| Check | Exact-current result |
| --- | --- |
| Strict product builds | PASS on `net8.0`, `net9.0`, `net10.0`, and `net11.0`; zero warnings and zero errors |
| Focused tests | PASS, 7/7 |
| Selected new-product coverage | PASS, 14/14 lines (100%); 0/0 executable branches; the delegate has no sequence points |
| Exact metadata and IL | PASS against both WPF 10.0.13 authorities |
| Mutation controls | PASS, all 13 changed contracts rejected |
| Source consumers | PASS on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| Genuine WPF reference consumer | PASS; compiled only against the official 10.0.13 reference owner and ran against the candidate |
| Multi-target package | PASS; all four assets byte-match their strict-build DLL and contain both selected types |
| Extracted-package consumers | PASS on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| Exact-base closure guard | PASS; existing tracked bytes changed: zero |

The focused tests cover every constructor state, inherited device and timestamp forwarding, base routed-event defaults, inherited null-device validation, exact reflection shape, nullability, and protected dispatch through a derived probe. The dispatch probe verifies sender and payload identity, multicast order, null sender forwarding, handler exception identity, wrong-handler casting, and null-handler failure.

The evidence retained in `records/coverage.cobertura.xml.gz`, `records/metadata.json`, `records/package-validation.json`, and `records/closure.json` is generated from exact-current outputs. The coverage report is stored as deterministic gzip with its original bytes unchanged after decompression. Package binaries and test-run presentation reports are intentionally omitted; the package validator records the package and asset hashes before cleanup.

## Integrated subset

The original reviewed packet contains 23 paths. The repository integration retains nine: both product sources, the focused project and tests, this README, and the four static receipts above. It omits the four executable caller projects and the three evidence-tool projects after reviewing their passing results. Their source hashes remain in `records/closure.json`, which is the closure receipt for the original packet. This keeps unmeasured evidence executables and tools out of the shipped tree while preserving the exact results needed to assess the product contract. No omitted file is required to compile either product source or rerun the retained focused tests.
