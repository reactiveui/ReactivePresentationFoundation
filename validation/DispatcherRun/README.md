# Dispatcher.Run validation

This validation accompanies `d2e49cfc`, which adds the public static parameterless
`void Dispatcher.Run()` wrapper over the existing default frame loop. Product
behavior and limits are described in [Dispatcher.Run](../../docs/dispatcher-run.md).

## Retained results

`records/focused-tests.txt` records **7 passed, 0 failed, 0 skipped** on Linux:

- Queued callback execution on the owner and subsequent reentry.
- Nested `Run` calls exiting together and later reentry.
- Shutdown stopping the main frame and rejecting later entry.
- Disabled processing rejecting entry without consuming queued work.
- Unhandled callback failure unwinding the frame and permitting reentry.
- Handled callback failure allowing later work.
- Foreign queued work waking and exiting an idle frame.

`records/changed-lines.json` selects the whole new
`src/RPF.WindowsBase/Dispatcher.Run.cs`, not a favorable subset of it.
`records/coverage-receipt.json` and `coverage-gate.txt` record **1/1 executable
lines (100%)**, **0/0 branches (N/A)**, passing the 98% gate. The aggregate product
coverage reported by the test runner is not the changed-file denominator.

`records/reference-metadata.txt` records one matching selected signature against
`Microsoft.WindowsDesktop.App.Ref` **10.0.13**, `ref/net10.0/WindowsBase.dll`,
plus the official XML summary. The metadata-only probe compares method and return
flags, parameters and custom attributes, including nullable annotations. Explicit
`NullableContextAttribute(0)` is normalized to the reference's implicit oblivious
context. The parameterless void API has no nullable parameter or return values.
The probe does not execute Microsoft implementation bodies.

Separately, the author inspected the public
[dotnet/wpf v10.0.0 implementation](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/Dispatcher.cs#L286-L289)
as a source cross-check of `Run`'s call to `PushFrame(new DispatcherFrame())`.
That source URL and observation are retained in the metadata evidence; this is
not a claim that no Microsoft body was inspected, nor an exact 10.0.13 source audit.

`Genuine` compiles `Shared/RunCaller.cs` against genuine WPF **10.0.13** references;
`reference-caller-resolved-references.txt` records the resolved reference paths.
`BinaryCaller` loads that unchanged binary with the actual WindowsBase façade in
an isolated load context, verifies that Dispatcher resolves to `RPF.WindowsBase`,
and invokes it twice on a bounded owner thread. `binary-caller-receipt.json`
records two queued callbacks, exit/reentry, actual loaded identities and paths,
and equal caller hashes before and after:
`48b9a371e6cc27aaa00492b42c1df318644f52d22d9446c62570130f9d391823`.
This is execution through the façade, not just a compilation check or a mocked host.

The official native dispatcher path is blocked by unavailable `user32.dll` on
Linux. No native official runtime equivalence is claimed. These results cover
the RPF managed queue and unchanged reference-compiled caller compatibility;
they do not establish Windows message dispatch, COM pumping, synchronization
context installation or hooks.

## Historical inputs and safe reproduction

`records/product-base.txt` identifies the pre-change base;
`product-diff.patch` preserves the product delta. `product-inputs.sha256`,
`reference-inputs.sha256`, `validation-inputs.sha256`, and
`binary-caller-runtime-inputs.sha256` pin the product, references, validation
sources and runtime inputs. The product and reference immutability receipts
record successful hash checks. The historical product DLL hash is
`d7b569ab0f84bfa20014c1619f0b5964420d519c91c44dbdfa967e7e817f11b5`;
the façade hash is
`a4a1cf2b5abeda25f41115cecf96533dbda17d68d410e96ad739fd7e58777b3c`.

`records/invocations.txt` preserves the original commands, including staging and
receipt paths. Treat it as a historical transcript: replaying it verbatim would
overwrite retained artifacts. To rerun against the retained actor, first verify
its hashes from the repository root, then direct fresh results elsewhere:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
sha256sum -c validation/DispatcherRun/records/product-inputs.sha256 || exit 1
sha256sum -c validation/DispatcherRun/records/reference-inputs.sha256 || exit 1
sha256sum -c validation/DispatcherRun/records/validation-inputs.sha256 || exit 1
sha256sum -c validation/DispatcherRun/records/binary-caller-runtime-inputs.sha256 || exit 1
run_output=$(mktemp -d /tmp/dispatcher-run.XXXXXX)
dotnet run --project validation/DispatcherRun/DispatcherRun.csproj \
  -c Release -p:BuildProjectReferences=false --no-restore -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml --results-directory "$run_output"
dotnet run --project validation/ChangedCodeCoverage -c Release --no-build -- \
  --source-root "$PWD" --report "$run_output/coverage.cobertura.xml" \
  --receipt "$run_output/coverage-receipt.json" \
  --manifest validation/DispatcherRun/records/changed-lines.json
dotnet validation/DispatcherRun/Metadata/bin/Release/net11.0/Metadata.dll \
  > "$run_output/reference-metadata.txt"
dotnet validation/DispatcherRun/BinaryCaller/bin/Release/net10.0/BinaryCaller.dll \
  artifacts/dispatcher-run/binary-runtime \
  validation/DispatcherRun/Genuine/bin/Release/net10.0-windows/Genuine.dll \
  > "$run_output/binary-caller-receipt.json"
```

Stop on any hash mismatch; do not relabel a later rebuilt product as the historical
actor. These commands require the retained actor, host binaries, pinned SDKs and
reference packs. For a fresh build, use a separate checkout/output area and
record new identities and receipts rather than replacing the pinned evidence.
