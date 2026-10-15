# Property callback contracts: independent root integration

This checks the composed root build from parent
`c9a1c9e534d5123b231901b86db1b7846309ae67`. It preserves the published
Dispatcher API/optimization, facade forwarding and Application lifetime changes.
The [earlier isolated worker](../property-callback-contracts/README.md) describes
its own 3ca2066 baseline, source-compatibility failures and different products;
those are not relabeled as current root tests.

Actual current DLL hashes are:

| Product | SHA-256 |
| --- | --- |
| RPF.WindowsBase | `e00f994758a83d6af441101211fc7975e313d4fbfc02ee06b7d8643600b4967f` |
| WindowsBase facade | `4ed09fa19ca97d3ee0650b66860b5e746f39d9f1909e043ea53ddf9e8f39489f` |
| PresentationFramework | `ff3282beed3375513f6fafe0a972bb46ef67b575400847b1880e5e09e74e718e` |

The original WPF-reference caller remains unchanged:
`32971fbfcb87e19988da422ef81c36ab2b087a5db6a55fda6b2e29dc56d5dab4`.
The freshly built actual RPF SDK caller is
`b79ea5f57bdee4cd58b6a9165d5e7113caa34b5d89b9643d3c0a961e40b38823`.
Both compile the same physical caller source
`98c547353cd356d52c3e109f08e31fac82b832e0583f265b3d8a9893ba3d4f32`.
The strict current SDK build passes with zero warnings/errors in 4.47 seconds.
Its project imports the real RPF SDK and explicitly pins all six runtime
assembly references. The project, physical source, SDK imports and compiler DLL
are hash-recorded; this project does not emit a separate resolved-reference list.

Both binaries run marker 31 with process exit 0 in fresh private contexts.
Each [receipt](results/) records unchanged actor bytes, every loaded assembly's
path/hash and private context, and the FrameworkElement base chain's actual
DependencyObject owner. The actual implementation, facade and
PresentationFramework products above are all loaded. The original actor checks
canonical named invocation, nullable-compatible coercion method groups, actual
return values and property-change argument identities, with FrameworkElement
construction ensuring the framework participates.

A fresh read-only metadata decode from these exact products matches all three
public callback delegates against Microsoft WPF 10.0.13 reference metadata:

- CoerceValueCallback: canonical `d`/`baseValue`, oblivious reference arguments
  and return.
- PropertyChangedCallback: canonical `d`/`e`, oblivious owner reference and the
  nonnullable value-type change argument.
- ValidateValueCallback: unchanged control with oblivious `value` input.

Each comparison includes type/base/interface flags, constructor and all three
compiler-generated delegate methods, method implementation flags, parameter
names/default flags, recursive effective nullable states, and all compiler and
semantic attributes. Only snapshot labels and the mapped owning assembly name
are excluded. All 12 constructor/method declarations match. Both normalized
complete records and original metadata rows are retained; their comparison
exits 0. No Microsoft implementation body was read or executed.

This is a source-contract repair. The historical genuine caller already
returned 31 before the change, while the isolated old SDK rejected the same
frozen source with six diagnostics. Current strict compilation repairs those
names/nullable boundaries without weakening the caller. It does not establish
complete parity for every API referenced by callbacks, async delegate invocation,
or the whole property system. The earlier own-source checks establish unchanged
generated execution bodies and no added DependencyObject state; they are
historical source/token checks, not fresh root IL-equivalence or performance
measurements. No new benchmark was introduced for these declaration-only edits.

The orchestrator separately reports 203 freshly compiled WindowsBase cases,
1,488 retained current-Application Presentation cases and 159 retained Skia
cases, all 1,850 passing with zero failures/skips at parallelism 2. See the
[current root regression records](../property-callback-contracts-root/README.md).
Those suites are not rerun or double-counted here. The root's initial
cross-filesystem hardlink staging failure occurred before tests; its corrected
staging and raw logs are preserved there. This observer uses plain independent
copies and never attempts a hardlink between /tmp and /workspace.

[Guard records](guards/) pass before/after for all 18 root products, the 534-entry
producer snapshot including schema templates, the entire 66-file private managed
runtime, two caller files and 12 selected actor/SDK/source inputs. The original
caller binaries also match their recorded origins. All runtime copies have
distinct inodes. Later IDE-only main changes leave this producer snapshot
unchanged; the recorded build parent remains c9a1c9e. No prior Dispatcher evidence,
worker proof or root product was modified.

The [C# tool sources](tools/) are supplied as text to make the checks reproducible
without distributing binaries. Restore their ordinary .cs/.csproj names into
separate empty directories. The metadata helper's two reference-pack path locals
identify the pinned public inputs; adjust those paths to the same 10.0.13 packs
on another machine. Its project records the .NET 11 SDK used for that audit,
not an application framework requirement. It references MetadataLoadContext
from the SDK and does not execute target assemblies. For example:

```sh
dotnet run --project Metadata.csproj -- /absolute/coherent-rpf-runtime > metadata.jsonl
dotnet run --project Compare.csproj -- metadata.jsonl
```

The private host is a .NET 10 BCL application. Its complete original source
includes the fixture path and dispatcher-review modes; the fixture mode used
here is:

```sh
dotnet run --project DispatcherPrivateObserver.csproj -- fixture /absolute/coherent-rpf-runtime /absolute/PropertyCallbacks.Genuine.dll PropertyCallbackContracts.Caller Run /absolute/new-receipt.json
```

The strict source fixture remains under
[validation/PropertyCallbackContracts](../../../validation/PropertyCallbackContracts/README.md).
`run-current.sh.txt` records the exact historical local staging. All checks ran
on Linux x64; native UI, Windows/macOS execution and full WPF compatibility are
outside this bounded result. Browser, signing Python and Rust source were not
changed. `files.sha256` covers the published payloads relative to this directory,
excluding itself; no binary runtime or multi-megabyte test report is included.
