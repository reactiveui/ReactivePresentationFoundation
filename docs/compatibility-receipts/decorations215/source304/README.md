# Accepted metadata coercion

Independent style, trigger and inherited writes now retain accepted metadata-coercion state even when they have no current-value envelope. A sparse index reuses promoted local storage without creating raw local assignments; frozen copies retain an independent index. Inspection evaluates no getter, coercer or application equality.

The prepared state is armed immediately before the effective Core write, consumed at actual storage acceptance, and recorded before comparison/notification callbacks. Deferred cache materialization cannot consume an unarmed preparation. Rejected preparation retains old state; accepted writes survive notification failure and newer nested writes retain authority. Initial unresolved expression installation clears the replaced constraint. A coercer returning UnsetValue retains the previous effective value for independent publications as native WPF does, while preserving the new raw source for later recoercion.

## Evidence

- Initial five runtime failures reproduced the missing independent/initialized flag. After the acceptance fix, twelve cases passed and three additional independent UnsetValue cases failed; the final cohort passes all fifteen. Earlier analyzer failures are retained in the archive.
- Genuine WPF probes ran on .NET 10.0.13 and .NET 11 RC3 with native assembly paths recorded. Seventeen observations per target match RPF on Windows and Fedora: effective value, current/coercion flags and raw local value. Portable probes use reflection only to inspect the existing private modifier bridge. They do not implement or prove the public helper API; base-source classification is deliberately outside this comparison.
- Whole-solution Release builds on both OS and both TFMs have zero warnings/errors. Core/WindowsBase/Presentation: Windows 13838 passed, 2 expected skips; Fedora 13840 passed, 0 skips.
- Canonical verification: Windows 17315 passed, 30 expected skips; Fedora 17307 passed, 22 expected skips. Four Windows and two Fedora dashboard routes pass five cases each. Both final package feeds verify thirty-nine identities/CRC and eight framework assembly members against current build bytes.
- Changed source bytes match Windows/Fedora and their normalized Git blobs. Coverage uses fresh raw reports, without merged branch inflation; exact added-line results and remaining branch gaps are in validation-summary.json. Both archives were reopened and each member's SHA-256 verified.

## Reproduce and continue

The archives contain native/portable probe sources, exact scripts, raw logs, package inventories and raw coverage. Verification uses `dotnet run --disable-build-servers --file tools/Build.cs -- verify --skip-pack` after rebuilding thirty-nine packages. Fedora uses the existing source-synchronized mirror, the normal rpf account, private display/bus wrapper and separately supplied reviewed native engines. It is not a fresh Git checkout. The initial Fedora launcher mistakenly ran as root: Git ownership checks failed, and the private session wrapper rejected root. Only that identified build was stopped, newly root-owned files from its invocation in the mirror were returned to rpf, and the complete gate reran under rpf. Those logs remain archived. An exploratory .NET 11 probe ran before the strict build completed and therefore used older framework copies; final comparisons ran after compilation.

Exact public DependencyPropertyHelper APIs, remaining accepted source/modifier integration and genuine template-definition/dynamic-value provenance remain required. These scoped results do not establish full WPF/API parity, physical hardware support or full-framework Native AOT acceptance. Continue the tracked queue next actions.
