# Dispatcher API A: independent current-root checks

This bounded Linux x64 validation uses the final root products integrated on
`3ca2066`, preserving dependency-property identity and its validator contract.
It covers API A before the separate allocation optimization. The earlier
[990090c4 worker integration](../dispatcher-current-integration/README.md) and
[original isolated worker](../dispatcher-operations/README.md) remain historical
results with different products and suite counts.

The actual candidate implementation is WindowsBase
`23e980a7a5fd53a2bb60dd068b8d0d81f2eb0a7aa6e411a5648295a11a0f5a26`,
with facade
`c0aba73cb292fe51de44b3fe4cf8a12b674f9acebede6446f87650451624299a`
and PresentationFramework
`b95d45c4da934d5347b034fc0463e0979f88f13daa3a3b99c038ef9bc34168c6`.
The baseline is main's exact dependency-property identity `products002`
closure, WindowsBase
`45bbddcd8deb3479d161c7de015eb6f81cd5127df9c8e93d27e38832c1ceed0b`.
Both private runtime directories contain all 18 managed DLL/PDB/XML products
plus the unchanged measurement, nullable host and CTS actor files: 33 files
per directory. Copies have distinct inodes; no shared hardlink was overwritten.

The original immutable genuine WPF-reference caller is
`0947b20e858ff1f89c16782110af6c557ec28658495d130a05b37a4b9b625897`.
The immutable nullable caller is
`92b57715baf57245ba4c5d32e58125eabc9d4670f85c4b0bdad7ea64454f225e`.
The newly built actual RPF SDK caller is
`e47b6ee15ac83a35fb02a43afe41d0128604903a1472818ba0d0ed9385be6796`;
it compiles the unchanged physical `validation/DispatcherNullable/Shared/Calls.cs`,
SHA-256 `62a82bda967f65061fdaf848f2b4c40bb29bedb859de6ded2e543c418ea24f46`.
Its strict build passes with zero warnings/errors in 4.55 seconds. The recorded
selection is portable `net10.0`, `UseWPF=false`, Microsoft.NETCore.App, and the
actual root Core, WindowsBase implementation and facade reference paths.

| Original actor check | Main baseline | Current root |
| --- | --- | --- |
| Genuine generic operation, owner/shared Task/result/status | TypeLoadException, exit 2 | marker 31, exit 0 |
| Nullable public contract and null callback result | TypeLoadException, marker 0, exit 2 | marker 31, exit 0 |
| Fresh actual SDK caller | Not rerun against unsupported baseline | marker 31, exit 0 |
| Generic allocation actor | MissingMethodException, exit 2 | completes, exit 0 |
| Retained successful operation versus unused CTS | Not rerun against unsupported baseline | both observed sources collected, exit 0 |

The genuine fixture runs inside the original measurement host's private context.
The nullable and SDK receipts separately record private owner path/hash and
unchanged caller bytes. A previously compiled independent observer additionally
reruns the unchanged genuine fixture and records actual private implementation,
facade and fixture owners, verifies both protected virtual dispatch slots and
canonical enum literals, and guards all 18 products around execution. The three
recorded candidate loads are private; this is not a native WPF runtime test.

The CTS actor remains unchanged SHA-256
`48b956c5d6345f8f8c14a0ca52978d71570ff4d0b5708dd6042c2a5ce15e0d9c`.
It executes directly in the fully guarded copied app runtime, retains the
completed generic operation and dispatcher, and reports
`ControlSourceAlive=False CompletedOperationSourceAlive=False` after bounded
collections. Its exact raw output is [results/after-registration.txt](results/after-registration.txt),
with a separate numeric exit record. It is not JSON. The
[original actor source](../dispatcher-operations/inputs/registration-lifetime.cs.txt)
shows the retained objects and collection control. This one observer checks
successful generic completion; the parent regression suite provides the broader
success/fault and Action/generic lifetime coverage.

The exact same measurement host
`593ee4600ae48f683a216d0ea2656c03191dad6acc398735eeb5728fded85991`
warms 20,000 operations and measures 200,000 cached-callback queue/pump operations.
Generic measurement code resides in the unchanged genuine caller.

| Allocation per operation | Main baseline | Current API A |
| --- | ---: | ---: |
| Action | 200 B | 208 B |
| Func&lt;int&gt; | unavailable | 240 B |

These are actual totals of 40,000,000, 41,600,000 and 48,000,000 bytes respectively.
The generic baseline is unavailable, not zero allocation. Elapsed ticks and
frequency are preserved in the JSON; shared-host timings do not certify CPU
speed or native WPF performance. The separate optimization's 168/200 B figures
are not this API A result. The actor does not report collection counts.

The separate metadata reviewer supplied the unchanged [15 payloads](metadata/final-files.sha256),
whose original and copied manifests both pass. All 21 selected genuine rows
match: canonical 19 API rows, the base awaiter and generic type shape, including
slots, parameter names, recursive nullable positions and noncompiler attributes.
Both GetAwaiter methods now have the four genuine semantic attribute records:
`Browsable(false)` and `EditorBrowsable(Never)` on each. Comparison with the
original A metadata differs by exactly those four corrected attribute records.

An expanded auxiliary comparison intentionally exits 1: the existing nongeneric
`DispatcherOperation.Task` getter still has NotNull return metadata whereas the
genuine reference is Unknown. That pre-existing row is unchanged from original
A and lies outside the 21-row successful gate. The negative receipt is retained,
not reclassified as an exact match. This feature therefore does not establish
complete Dispatcher or nullable API parity. Metadata probes inspect public
reference contracts only; no Microsoft implementation bodies were inspected or
executed.

The orchestrator separately rebuilt and ran 203 WindowsBase, 1,488 Presentation
and 159 Skia tests against the final products: 1,850 passes with zero failures
or skips. These include the existing dispatcher lifetime behavior and newly
compiled canonical enum constants. See the
[current root regression records](../dispatcher-api-root/README.md).
Those tests were not rerun or added to the case count by this independent
observer. Earlier RPF consumers embedding the reversed Completed/Executing
enum constants must rebuild; genuine WPF consumers already embed canonical
values.

[Guard records](guards/) pass before and after execution for all 18 products,
522 producer inputs, both entire 33-file runtimes, three copied callers and
18 actor/SDK/source inputs. Supplemental observer source hashes also pass, and
root/worker measurement, genuine, nullable host and shared source files compare
unchanged. The classifier checks actual exception kinds, markers, numeric exits,
allocation totals, private owners and CTS output. The scripts document exact
local historical staging; they require their recorded frozen artifact paths.
No test runtime, binary actor or multi-megabyte report is redistributed here.

Windows/macOS execution, native WPF ordering/performance, the separate lock
optimization and remaining Dispatcher APIs are outside this result. No browser,
Rust or native source was changed. `files.sha256` covers all payloads relative
to this directory, excluding itself.
