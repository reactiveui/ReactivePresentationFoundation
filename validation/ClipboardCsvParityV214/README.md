# Clipboard CSV prerequisite — reviewable draft V214

READY for root review and promotion together with `validation/PresentationEnumRepairsV213`'s `TextDataFormat` correction. No actual product source changed here. No product build, product test, source driver build, native driver build, coverage collection, commit, or push was performed by this worker.

The three complete snapshots in `ProductDraft` add `DataFormats.CommaSeparatedValue`, map canonical enum value 4 to CSV, recognize CSV as UTF-8 text at the managed Rust backend, and correct invalid enum exceptions to the pinned public Clipboard contract. `ProductDraft/clipboard-csv.patch` applies cleanly to the recorded original product hashes; `records/before.sha256` and `records/draft.sha256` pin both sides. The enum draft is owned by V213: CSV = 4, Xaml = 5. Apply both prerequisites before rebuilding consumers. This draft contains no native Rust change: the existing native transport already preserves unknown named byte formats.

## Canonical evidence and boundaries

`CanonicalMetadata` was independently built and run over genuine **10.0.13** reference and runtime PresentationCore PEs. Both retained JSON reports pass the exact bounded gate: physical owner `PresentationCore`; field `System.Windows.DataFormats.CommaSeparatedValue` has exactly Public | Static | InitOnly, a field/String signature with no trailing signature bytes, no metadata Constant, and no field custom attributes. Both report all six enum names/numeric values. V213 owns the complete enum type/field metadata gate; this fixture does not claim full DataFormats/Clipboard API parity.

`FrozenCanonicalCaller` was compiled only against genuine 10.0.13 PresentationCore/WindowsBase reference files. Its executable makes **71 genuine public calls**: CSV field access, plus ContainsText/GetText/SetText across valid and invalid numeric values and null/empty/whitespace/Unicode strings. Running it against the genuine Windows runtime under `artifacts/resource-reference-exception/oracle` on Linux failed at assembly load with `BadImageFormatException` for all calls. These are honest blocked observations in `records/canonical-public-runtime.json`; no Clipboard method body or CSV field initializer executed. No reference assembly was executed, private product member reflected, framework IL rewritten, or Windows native requirement bypassed. This is not a canonical runtime pass.

Public, pinned, MIT-licensed source fills the guidance gap:

| Retained source | Pinned URL |
| --- | --- |
| PublicSource/DataFormats.cs.txt | https://raw.githubusercontent.com/dotnet/wpf/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DataFormats.cs |
| PublicSource/TextDataFormat.cs.txt | https://raw.githubusercontent.com/dotnet/wpf/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/TextDataFormat.cs |
| PublicSource/source-0.cs.txt (clipboard.cs) | https://raw.githubusercontent.com/dotnet/wpf/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/clipboard.cs |
| PublicSource/dataobject.cs.txt | https://raw.githubusercontent.com/dotnet/wpf/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/dataobject.cs |
| PublicSource/LICENSE.TXT | https://raw.githubusercontent.com/dotnet/wpf/v10.0.13/LICENSE.TXT |
| PublicSource/DataFormatNames-1.cs.txt | https://raw.githubusercontent.com/dotnet/winforms/v10.0.13/src/System.Private.Windows.Core/src/System/Private/Windows/Ole/DataFormatNames.cs |
| PublicSource/WINFORMS-LICENSE.TXT | https://raw.githubusercontent.com/dotnet/winforms/v10.0.13/LICENSE.TXT |

`records/public-source.sha256` pins the actual retained bytes. DataFormatNames line 28 gives the exact value `Csv`. WPF DataFormats lines 132 and 157–177 define the public field, six mappings and valid enum set. Clipboard lines 60–62, 129–138 and 195–204 require `InvalidEnumArgumentException` with `format`, integer value and `typeof(TextDataFormat)`. SetText checks null first (`text` parameter); it does not reject empty strings, parse CSV, normalize or trim whitespace. These are source-guided expectations, separate from the blocked genuine runtime observations.

The existing RPF text/XAML source behavior remains the baseline for transport and text conversion. In particular, source currently uses transient copy:false and DataObject's default text conversion, while pinned WPF Clipboard uses copy:true and no text auto-conversion. This bounded CSV prerequisite preserves RPF's current text/XAML transport and aliases; it does not establish equivalence for those broader behaviors or add missing DataObject overloads.

## Static constant and ownership closure

`records/all-textdataformat-consumers.txt` is the complete actual-source scan of src/tests/tools/samples/benchmarks. The only executable actual-source TextDataFormat consumer is Clipboard.cs. Its six switch values are compiled literals, so replacing an enum DLL alone leaves the old Xaml=4 switch in place. PresentationCore links Clipboard/DataFormats/DataObject/IDataObject/TextDataFormat/IClipboardBackend from the source paths under RPF.PresentationFramework. PresentationFramework removes those source files and forwards the public types; its `typeof(TextDataFormat)` forwarding attribute has no enum constant. `records/source-owner-and-dependency-edges.txt` retains the project/forwarding edges. RustClipboardBackend consumes DataFormats strings via fields, not enum numeric values; its missing whitelist still requires the separate change.

Root must refresh the entire compiled-constant closure after final V213/V214 edits: rebuild PresentationCore including linked Clipboard, PresentationFramework and its forwarders, all transitively dependent actual assemblies, and any probes/tests/callers compiled from product source. V213 owns the other three enum closures. Preserve the frozen canonical-reference caller bytes instead of rebuilding them against product. Check every loaded source DLL/PDB path, hash and MVID and invalidate old composed runners before replay; a fresh enum PE plus stale Clipboard PE is not acceptable.

## Root recipes and meaningful checks

The independent tools are already built in Debug/net10.0; logs and frozen caller DLL/PDB hashes are retained. The caller build may be reproduced only against the genuine reference inputs, before freezing pins. Candidate drivers are **unbuilt/unrun drafts** for root, and require a refreshed candidate runtime directory containing the actual final dependency closure.

```sh
DOTNET=/workspace/toolchains/dotnet/dotnet
TASK=/workspace/ReactivePresentationFoundation/validation/ClipboardCsvParityV214
# Exact candidate CSV field gate; V213 separately gates complete enums.
"$DOTNET" "$TASK/CanonicalMetadata/bin/Debug/net10.0/CanonicalMetadata.dll" "$CANDIDATE/PresentationCore.dll"
# Recheck genuine public boundary (Windows runtime PE on Linux remains blocked).
"$DOTNET" "$TASK/FrozenCanonicalCaller/bin/Debug/net10.0/FrozenCanonicalCaller.dll" /workspace/ReactivePresentationFoundation/artifacts/resource-reference-exception/oracle
# Root alone builds this driver against actual source composition.
"$DOTNET" build "$TASK/SourceClipboardDriver/SourceClipboardDriver.csproj" -p:CandidateDirectory="$CANDIDATE"
"$DOTNET" build "$TASK/NativeClipboardDriver/NativeClipboardDriver.csproj" -p:CandidateDirectory="$CANDIDATE"
```

Set CANDIDATE to an absolute directory before use. Stage each root-built driver with its .deps.json/.runtimeconfig.json and all real candidate runtime dependencies, plus the unchanged frozen canonical caller for the source driver. Do not copy canonical Windows implementation DLLs into a source runner or product DLLs into the genuine runtime oracle. Execute each driver from its staged runner directory; these direct-reference drivers do not replace the root's independent launcher/path/hash/MVID safeguards.

The source driver uses only the source public `Clipboard.Backend` extension, a recording backend, and public calls in the frozen canonical-reference assembly. It exercises every numeric format, original text/XAML routing, CSV/XAML independence, absence/empty retrieval, empty/space/tab/newline/Unicode preservation, no CSV/plain-text aliases, and invalid/null argument precedence without backend access. It rejects wrong exceptions or wrong parameter names. It establishes managed source behavior under an explicit backend seam; it does not claim an OS transfer.

The native driver must run as **separate writer/reader processes in a real OS clipboard session with the actual native library**, following the existing NativeClipboardTests ownership handshake. Start `NativeClipboardDriver.dll write NONCE`, wait for READY while retaining the writer process and stdin; run independent `NativeClipboardDriver.dll read NONCE`; require reader exit 0 and PASS; only then send RELEASE and require writer exit 0. Bound the whole handshake and reap both processes on failure. Its Text preflight and UnicodeText/RTF/HTML/CSV/XAML set cover all whitelist true paths; unknown binary and unsupported string cases cover the false path. CSV must read back as an exact string including Unicode/whitespace, while an unrelated binary format stays byte[]. A missing display, native library, session, or transfer is a blocked/failing native check, never a pass or skipped whitelist claim. Do not inject a fake FFI library, invoke private IsText, or infer decode correctness from serialization alone.

## Root acceptance and coverage

Root owns final edits, strict builds/analyzers across required frameworks, complete metadata comparisons, unchanged canonical/legacy replays, focused/regression tests, runtime composition receipts, and measured coverage. Coverage is **unmeasured here**. Refresh source hashes and PDB-derived executable sequence points/branches after every repair, and require at least **98% lines and 98% branches** across every changed executable span and every whole new product file, with no new exclusions and all existing global gates intact. Never substitute source-line estimates or declaration-only percentages.

The initial changed-source candidates are DataFormats.cs field initializer line 22; the **whole** Clipboard.Format expression lines 108–117, including every valid arm and invalid fallback; and the **whole** RustClipboardBackend.IsText short-circuit expression lines 89–90. Field declarations without executable points must be honestly N/A according to actual PDBs; do not invent a 100% denominator. No new product file is proposed; any product file root adds or splits must be included whole. The source public matrix covers the formatter, invalid fallback and CSV field initialization; actual native writer/reader cases are necessary to cover the backend whitelist and prove UTF-8 decoding through FFI. Root must produce the final coverage denominator and results, and preserve the existing broader clipboard regressions. No execution/build success is claimed for the drafted source/native drivers.
