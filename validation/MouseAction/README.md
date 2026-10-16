# MouseAction family validation

This is the frozen 2026-10-16 validation record for `MouseAction`, `MouseActionConverter`, and `MouseActionValueSerializer`. Product behavior and usage are described in [the family documentation](../../docs/mouse-action.md). Validation code is C#; `rerun.sh` orchestrates the existing tools without building product projects.

## Authorities and limits

Microsoft.WindowsDesktop.App.Ref 10.0.13 is the declaration authority. [Reference metadata](records/reference-metadata.json) and [normalized declarations](records/reference-normalized-sorted.json) cover all three types, public/protected members, enum constants/storage, flags, parameter names, nullable metadata and custom attributes. Attribute constructor signatures are included: identical-looking string and `Type` attribute payloads are not interchangeable. [Root's comparison](records/root-v11-metadata-comparison.json) passed against the [actual actor metadata](records/root-v11-public-metadata.json).

[The genuine public probe](records/official-public-probe.json) attempted Desktop 10.0.12 converter and serializer construction with no private reflection or method-body inspection. Both were blocked during native PresentationCore module initialization by missing `api-ms-win-crt-heap-l1-1-0.dll`. No native runtime parity claim follows from these attempts.

Public MIT WPF v10.0.0 source supplies behavior guidance. [The provenance receipt](records/source-guidance.json) lists the exact raw URLs; [upstream hashes](records/upstream.sha256), original source headers and [MIT license](records/upstream-LICENSE.TXT) are retained. Sources are [MouseAction.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/MouseAction.cs), [MouseActionConverter.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/MouseActionConverter.cs), [MouseActionValueSerializer.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/MouseActionValueSerializer.cs), and [Strings.resx](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/Resources/Strings.resx). Local `records/upstream-*` copies retain that frozen text.

## Tests and independent identity

[Genuine/Calls.cs](Genuine/Calls.cs) is a typed caller compiled against canonical references, including named arguments. [Caller preflight](records/caller-preflight-build-receipt.json) also compiles the focused contracts against those references. Execution uses the unchanged canonical caller with the frozen RPF actor. Tests cover enum declarations and discovery, every name and all undefined byte values, whitespace/case/culture boundaries, exceptions, byte unboxing, repeated context `Instance` reads, and dynamic TypeDescriptor provider replacement. Serializer tests check ignored context, null read culture, invariant write culture, fresh converter lookup, callback returns and propagated exceptions. The public matrix is supplementary observation, not a native oracle comparison.

The C# [Evidence launcher](Evidence/Program.cs) independently compares original actor files with runner copies before launch, pins SHA256/MVID/paths, and requires the independently frozen canonical caller and its SHA256. Five assemblies are explicitly bound by byte comparison, SHA256 and MVID: PresentationCore, RPF.WindowsBase, System.Xaml, RPF.Core and MouseAction.Genuine. The runtime test asserts each loaded path and MVID against this prelaunch manifest. Frozen originals and all snapshotted DLL/PDB/caller copies are checked again afterward. During collection, runner files may be instrumented; pristine runner hashes are not asserted inside that run. Exact restoration is required afterward.

Evidence generations remain distinct:

| Record | Meaning |
| --- | --- |
| `worker-v10-*` | Preliminary, identity-limited run. [Scope receipt](records/worker-v10-identity-scope.json) explains that copied caller/dependency bindings were incomplete. Superseded for acceptance. |
| `worker-v11-*` | Corrected worker replay with all five original/copy bindings and runtime path/MVID assertions. |
| `root-v11-*` | Independent root replay of that corrected harness against `artifacts/mouse-language-composed-v10/actor`. Acceptance evidence for this family. |

## Independent root result

The root-built actor comes from the strict product builds recorded in [PresentationCore's build log](../../artifacts/mouse-language-composed-v10/pc-build.log) (28.46 seconds) and [PresentationFramework's build log](../../artifacts/mouse-language-composed-v10/pf-build.log) (38.01 seconds), each with zero warnings and errors. The [build script](../../artifacts/parity-orchestration/build-language-mouse-v10.sh) retains source and dependency hash checks around composition.

[Root's replay log](../../artifacts/root-mouse-action-review-v11.log) records frozen source/caller checks and the passing coverage gate. [Plain output](records/root-v11-plain.txt) reports 2/2 passed, and [collector output](records/root-v11-coverage.txt) reports 2/2 passed. Before/runtime/after receipts are retained separately for [plain](records/root-v11-plain-before.json), [plain runtime](records/root-v11-plain-runtime.json), [plain restoration](records/root-v11-plain-after.json), [collector](records/root-v11-coverage-before.json), [collector runtime](records/root-v11-coverage-runtime.json), and [collector restoration](records/root-v11-coverage-after.json).

The [coverage receipt](records/root-v11-coverage-receipt.json) passes the 98% changed-code gate at 40/40 executable lines and 41/41 branches (100% each). It selects both complete converter/serializer source files, with no line ranges. The [raw gzip Cobertura report](records/root-v11-coverage.cobertura.xml.gz) is one unfiltered actual-DLL report; its whole-report line percentage is lower because unrelated executable product code is present. No report merging or module/member exclusion is used. The [enum PE/PDB proof](records/enum-declaration-pdb-proof.json) passes with matching portable-PDB/CodeView GUIDs and source checksum, zero declared enum methods and zero executable sequence points. Its coverage is N/A, with a null percentage. The proof helper's [initial compile failure](records/enum-proof-initial-build-failure.txt) remains separate from its [corrected successful build](records/enum-proof-build.txt).

The actor's PresentationCore SHA256 is `8f2a112d201e55d330cc89db7b7af912b1f1687a4e88d1eb65a251bbae2f3282`, MVID `1466a5d0-1507-470b-b28c-6506a9dbde38`. [Frozen source hashes](records/frozen-source.sha256) bind all three product files. [Frozen caller hashes](records/frozen-caller.sha256) bind `Calls.cs` and canonical caller DLL; the latter is `7fe14d38ccb3a3be11d02023dd103be1e42b06fc0e7d9d1acf7a79bef1007ef9`. Full dependency identity is recorded in the prelaunch/runtime receipts.

## Replay

With the frozen actor, canonical caller, validation tool binaries and repository toolchain available, root's replay command is:

```sh
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
bash validation/MouseAction/rerun.sh \
  artifacts/mouse-language-composed-v10/actor root-v11 \
  > artifacts/root-mouse-action-review-v11.log 2>&1
```

Use a fresh record prefix to preserve accepted evidence when investigating a new run. The script builds only the focused validation project, copies the supplied actor to a dedicated execution directory, executes plain and collector runs sequentially through Evidence, gates the report, compares metadata, compresses the report and rechecks frozen hashes. It does not recreate the actor, native WPF runtime, or canonical caller. Generated bin/obj and HTML reports are not retained evidence.
