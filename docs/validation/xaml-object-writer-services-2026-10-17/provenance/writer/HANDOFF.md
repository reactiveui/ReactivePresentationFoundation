# XamlObjectWriter parity — v186 canonical design handoff

**READY_CANONICAL_MANAGED_GENUINE.** The unique frozen caller executes 200 observations against genuine, unmodified Windows Desktop runtime 10.0.12 managed PEs: 110 successful operations and 90 observed API failures. There are zero native blocks and zero executed reference assemblies. The independent second genuine run matches every observation byte, and the C# structured replay passes. Product implementation has not started in this task.

## Scope and ownership

Implement `System.Xaml.XamlObjectWriter`, `System.Xaml.XamlObjectWriterSettings`, and the directly required missing `System.Xaml.IXamlObjectWriterFactory`. The exact public and protected contract comes from Windows Desktop **10.0.13 reference metadata**, in `records/reference-public-contract.json.gz`; do not derive signatures from runtime reflection or source guidance. The metadata records raw assembly-qualified types, attributes, parameter flags/defaults, custom attributes/modifiers, visibility, method flags, implementation flags, properties, accessors and base/interface relationships.

The existing source already supplies XamlWriter, XamlWriterSettings, XamlObjectEventArgs, XamlObjectWriterException, XamlSetValueEventArgs, INameScope/INameScopeDictionary, and several service interfaces. Do not replace them casually. At inventory time, writer/settings/factory, IAmbientProvider and AmbientPropertyValue were absent.

**XamlAccessLevel is externally owned.** System.Xaml forwards `System.Xaml.Permissions.XamlAccessLevel` to `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`. Settings.AccessLevel must preserve that physical owner in its raw public signature. Its metadata and nine public factory observations here are dependency evidence, not authorization to define a second XamlAccessLevel in System.Xaml. The parallel `validation/XamlAmbientAccessParity` design owns the ambient prerequisites and the dependency/forwarder recipe. Coordinate that handoff before product implementation.

The writer derives from XamlWriter and implements IXamlLineInfoConsumer. Its declared public operations include two constructors, Result, RootNameScope, SchemaContext, ShouldProvideLineInfo, SetLineInfo, Clear and all seven node-writing methods. Preserve the protected virtual Dispose(bool), OnAfterBeginInit, OnBeforeProperties, OnAfterProperties, OnAfterEndInit and OnSetValue members. The metadata includes all flags; a three-case derived writer verifies overridable hooks and their handled/throw behavior.

## Frozen evidence

- `Oracle/bin/Release/net10.0/XamlObjectWriterParity.CanonicalV186.dll` and its portable PDB are the only final caller. The namespace and assembly name are unique to v186.
- `records/frozen-caller-identity.json` records DLL and PDB hashes, MVID, portable PDB ID, PE debug directory, CodeView and PDB checksum data, and source document recorded/actual checksum agreement. The generated source files recorded by the PDB are preserved in the capsule.
- `records/runtime-pre.sha256` pins the exact caller/runtime PEs and original runtime NuGet archive before both genuine runs; `runtime-post-check.log` verifies them after execution. `loaded-runtime-pre.sha256` and `loaded-runtime-post-check.log` cover every actually loaded assembly.
- Genuine identity guards require the full System.Xaml, WindowsBase and System.Windows.Extensions identities, exact PE SHA256, and `COMPlus_ReadyToRun=0`. The genuine NuGet archive is `/workspace/ReactivePresentationFoundation/artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg`.
- `genuine-final.json.gz` is the canonical observation corpus; `genuine-replay.json.gz` is the independent replay. Adjacent `.provenance.json.gz` sidecars hold complete loaded identities and reference-assembly flags. Runtime provenance is separated from public observations so an independent implementation can produce the same observation schema.
- `records/replay-comparison.json` is the C# replay receipt. `records/controls/summary.json` records 14 mutation controls, with only Raw-only passing. The extra `recursive-raw-only.result.json` verifies that all nested diagnostic Raw fields may differ.
- `records/source-capsule.tar.gz` freezes the final caller source, project/build isolation files, compiled caller DLL/PDB/deps/runtimeconfig, PDB generated documents and identity receipt. `records/evidence.sha256` pins retained artifacts. Files under `records/exploratory` are superseded fixture-development evidence and are never canonical.

The reference inputs are metadata-only. Execution used genuine runtime PEs copied from the successful XamlServicesParity package closure, with guards checked before each run. There was no IL/private-field inspection, patched PE, native shim, exception suppression, reference-assembly execution or native bypass. Only isolated caller compilation ran, with DOTNET_PROCESSOR_COUNT=2, one MSBuild node and shared compilation disabled. No actual source edits, product builds/tests, Git operations, Python or JavaScript editing were performed.

## Observation and comparison contract

`PublicObservation.schema.json` defines the public document: Format, Culture, UICulture, RowCount and the ordered Rows array. Every row has Id, Result, Error, Trace and State. Graph snapshots expose primitive values, objects, collection/dictionary entries and shared-reference IDs. Result/State values must match recursively; preserve reference topology, callback sequence and partial state after errors.

Exceptions contain Type, Message, HResult, ParamName, ObjectName, LineNumber, LinePosition, full unshortened Raw and recursive Inner with the same typed fields. Snapshot getter errors use this same structure inside Result/State. **Only Error.Raw and recursive Inner.Raw diagnostic text are excluded from comparison.** Messages, exception classes, HResults, line/parameter/object fields, nested errors, row ordering, traces and states remain exact. No System.Xaml message-family normalization is allowed. Stack frames remain available within full Raw; they are not separate schema fields.

The C# verifier rejects missing/extra rows, duplicate IDs, extra row/error/document fields and mutated structured fields. Its canonical document is fixed at 200 unique ordered rows. A future candidate should emit exactly this public schema and separately retain its own runtime provenance. Do not weaken the verifier to admit implementation differences.

## Implementation design from observed behavior

Use a writer context with an object/member frame stack, per-object duplicate-member tracking, namespace frames, a name scope/fixup table, current line information and a separate persistent Result field. Keep ordinary object creation, GetObject read-only collection acquisition, member value assignment, collection Add, dictionary Add, markup return values and unresolved name fixups as distinct transitions. The 84 `state.*` cases specify ordering for null arguments, disposal and illegal node streams; derive the exception choice and partial state from these observations instead of replacing every error with one generic XamlObjectWriterException.

Settings defaults are five false Boolean flags and null root, URI, access level, name scope and delegates. `new XamlObjectWriterSettings(null)` throws ArgumentNullException with parameter `settings`. All 32 Boolean combinations test copying; root, external name scope and delegates retain reference identity, and mutating the original Boolean afterward does not mutate the copy. A null writer settings argument is accepted; null schema context is rejected.

Result starts null, and RootObjectInstance supplies an existing compatible root without constructing another object. The wrong-root observation is a XamlParseException with the exact root/target XAML type names. **Clear preserves an already published Result**, resets the in-progress object/member state, and permits another root. Clearing an unfinished object does not implicitly finish its initialization. Repeated Close/Dispose is accepted. Disposed operations normally throw ObjectDisposedException before argument/state handling, while individual getters have their own behavior captured in snapshots.

Creation and assignment must pass through protected hooks and settings delegates. Preserve constructor → BeginInit → after-begin → before-properties when raised → assignments → after-properties → EndInit → after-end order as recorded for each path; not every shape raises every callback. OnSetValue returning true, or settings XamlSetValueHandler setting Handled, suppresses ordinary assignment. Delegate and override failures propagate directly. Constructor, property setter and BeginInit/EndInit failures are wrapped with their original recursive inner exception and current XAML line data. Nine `failure.*` observations isolate each failure point, including after-properties and after-end.

Normal repeated member assignment throws XamlDuplicateMemberException. SkipDuplicatePropertyCheck permits both setters to run and the later value wins. IgnoreCanConvert skips CanConvertFrom and invokes conversion even if the converter would reject that source type. The converter records its target property, root, destination type, name and namespace services and writer factory. Markup extensions record ProvideValue, target/root/name/namespace/ambient/factory services; root SkipProvideValueOnRoot preserves the extension object and avoids its ProvideValue call. Throwing extensions remain observable failures.

Names require delayed assignment rather than merely returning null for an unknown name. Existing backward/self references and forward references preserve object identity. An unresolved reference fails when the root is completed. External names are registered only when RegisterNamesOnExternalNamescope is true; external FindName calls and their order are part of the trace. RootNameScope before any object genuinely throws NullReferenceException in both tested settings; after the named root completes it resolves the root. Its exposed scope is a wrapper rather than the same external scope instance.

Read-only Items and Map use GetObject/Items semantics. Collection values, converted integer dictionary keys, duplicate dictionary-add failures, null values and nested objects have separate observations. Ambient service queries for Item.Theme see the nested `dark` value and the outer null value in recorded order. The factory service returns parent settings and another writer with a schema context. Ambient/provider/access support belongs to the coordinated prerequisites; do not replace their contracts with fixture-specific shortcuts.

## Replay and next task

Do not rebuild or modify this frozen caller. Its output folder already contains the genuine runtime PEs. Verify retained bytes first:

```sh
sha256sum -c /workspace/ReactivePresentationFoundation/validation/XamlObjectWriterParity/records/runtime-pre.sha256
```

For a new genuine confirmation, choose an unused output path and run:

```sh
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlObjectWriterParity/Oracle/bin/Release/net10.0/XamlObjectWriterParity.CanonicalV186.dll genuine /absolute/unused-output.json /workspace/ReactivePresentationFoundation/validation/XamlObjectWriterParity/records/frozen-caller-identity.json
```

Use the same frozen C# executable to compare candidate observations; `verify` accepts plain JSON or `.gz` inputs:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlObjectWriterParity/Oracle/bin/Release/net10.0/XamlObjectWriterParity.CanonicalV186.dll verify /workspace/ReactivePresentationFoundation/validation/XamlObjectWriterParity/records/genuine-final.json.gz /absolute/candidate.json /absolute/unused-comparison.json
```

The next fresh implementation task should first integrate the ambient/external-owner prerequisites, then implement settings/factory/state transitions and service/fixup behavior against this corpus. Use a separately named candidate caller/build output and retain candidate provenance. Match 10.0.13 raw public metadata and all 200 rows before claiming parity. This bounded corpus covers its stated managed behavior; it does not establish parity for every possible XAML type, custom collection, security policy or deferred-content scenario.

No external implementation source was consulted or copied for this design; the proposed architecture is derived from public metadata and public observations. Consequently there is no third-party source/license snapshot to claim as evidence.
