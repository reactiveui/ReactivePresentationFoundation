# Grid definition length validation evidence

This fixture exercises the `RowDefinition.Height` and `ColumnDefinition.Width` dependency-property callbacks added to require `((GridLength)value).Value >= 0`. The public contract is described in the [guide](../../docs/grid-definition-length-validation.md).

## Retained results

| Evidence | Result |
| --- | --- |
| [Canonical typed caller](records/actor-canonical-caller.json), compiled against the genuine 10.0.13 reference | 194 candidate observations: 158 ordinary results and 36 expected negative Pixel/Star write exceptions; zero unexpected results |
| [Four focused tests](FocusedTests/Contracts.cs), [actor run](records/actor-validation.txt) | 4 passed, 0 failed |
| [Baseline focused run](records/baseline-tests.txt) | 2 passed, 2 failed: callback registration and rejected-write preservation |
| [Changed-line coverage receipt](records/actor-coverage-receipt.json) and [manifest](records/coverage-manifest.json) | 12/12 executable lines, 100%; 0/0 reported branches; 98% gate passed |
| [Strict source preflight](records/strict-source-preflight.txt) | Build succeeded, 0 warnings, 0 errors |
| Independent root rerun: [coverage receipt](records/root/actor-coverage-receipt.json), [run log](records/root/run.log.gz) | 4 passed, 0 failed; 12/12 changed executable lines; 0/0 reported branches; gate passed |

The tests cover both axes, Auto/Pixel/Star, finite extremes and subnormals, positive and negative zero, callback presence and direct invocation, `IsValidValue` type rejection, one-star defaults, accepted writes, rejected writes preserving effective and local values, recovery after rejection, clearing values, and independent instances. The write paths are CLR assignment, `SetValue`, and `SetCurrentValue`, each exercised directly and through the unchanged canonical-reference-compiled caller. Constructor and converter behavior have separate fixtures; this is a focused callback regression suite.

The [verification summary](records/verification.json) pins the root-produced actor's SHA-256 to `faf347a65a1d712f7915adf2b8a809c6119d400b4e562fcceb72a26430aa8e19`. The [runtime observation](records/actor-coverage-runtime.json) records MVID `efb96508-0151-4e3a-af47-42bbee27110f`, the actual loaded module, and coverage instrumentation. The collector's [before](records/actor-coverage-before.json) and [after](records/actor-coverage-after.json) snapshots retain input identities and restoration evidence. Instrumented loaded-file hashes differ from the original actor hash by design.

The independent root rerun separately retains its [runtime observation](records/root/actor-coverage-runtime.json), [before snapshot](records/root/actor-coverage-before.json), [after snapshot](records/root/actor-coverage-after.json), and [compressed coverage report](records/root/coverage.cobertura.xml.gz). The strict composed product build is retained in [PresentationFramework build output](records/product-build/pf-build.log.gz) and [PresentationCore build output](records/product-build/pc-build.log.gz), alongside [actor hashes](records/product-build/actor.sha256), [source identities](records/product-build/sources-before.sha256), [source verification](records/product-build/sources-after-check.txt), [dependency identities](records/product-build/deps-before.sha256), and [dependency verification](records/product-build/deps-after-check.txt). The PresentationFramework build completed in 48.45 seconds with zero warnings and zero errors.

## Genuine runtime boundary

The reference-compiled caller executes on the RPF candidate. Its 194 rows are candidate observations, not a differential comparison with successful genuine WPF execution.

- [Genuine runtime attempt](records/genuine-runtime-attempt.json): native module initialization fails because `api-ms-win-crt-heap-l1-1-0.dll` is unavailable.
- [Genuine PresentationFramework and WindowsBase with RPF PresentationCore](records/genuine-pf-windowsbase-rpf-presentationcore-substitution.json): process exits with code 139 (`SIGSEGV`), with no behavior observed.
- [Unchanged genuine PresentationFramework with RPF dependencies](records/unchanged-pf-rpf-dependency-substitution.json): all 194 observations are blocked during type initialization by missing private metadata members, including `PropertyMetadata.set_IsInherited(Boolean)` and `_flags`. [Provenance](records/dependency-substitution-provenance.json) records the substituted assemblies.

Neither substitution establishes genuine WPF behavior. No full presentation suite pass is claimed.

## Reproduction

From the repository root, after producing the composed actor:

```sh
validation/GridDefinitionValidation/run-focused.sh artifacts/font-converters-composed-v6/actor
```

The runner builds the focused fixture, copies the candidate assemblies into its isolated execution directory, captures module identity and input snapshots, runs the four tests under coverage, and applies the changed-line gate. The independent root rerun is retained under [records/root](records/root/run.log.gz).
