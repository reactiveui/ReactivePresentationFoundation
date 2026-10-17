# XamlXmlWriter canonical contract and implementation handoff (v105)

Status: design and genuine public API evidence only. No product source was edited, no product build/test was run, and no implementation agent has been started. The owning/root agent retains product builds, tests and commits. All new material lives in `validation/XamlXmlWriterParity`.

## Authoritative evidence

- `records/reference-public-contract.json`: exact declared public/protected metadata, flags, parameter names/defaults, return/parameter/member/type custom attributes, base types and interfaces. Covers XamlXmlWriter, XamlWriter, XamlXmlWriterSettings, XamlXmlWriterException, IXamlLineInfoConsumer. Loaded the official 10.0.13 reference assembly in MetadataLoadContext only. No reference method was executed.
- `records/genuine-final.json`: 246 genuine 10.0.12 observations, including typed value inputs, per-operation partial output, disposal observations, ordered callbacks, and recursive errors (type, message, HResult, parameter/object names, XAML/XML line position, full raw exception and stack). Its `Runtime` contains actual loaded paths, hashes, MVIDs, assembly and file versions. `records/genuine-replay.json` is byte-identical; `records/replay-check.log` records the comparison.
- `Oracle/Program.cs` and `Oracle/Cases.cs`: the complete C# caller. `PublicObservation.schema.json` documents the row/error format. This is a bounded caller, not an exhaustive formal specification.
- `records/frozen-caller-identity.json`: source/build-input, caller DLL/PDB/config hashes, caller MVID, PE CodeView, portable PDB ID and per-document source checksums. `records/source-pdb-checksums-check.log` verifies every PDB document against its source, including compiler-generated documents. The PE PDB checksum and ordinary SHA256 of the complete PDB are separate recorded values.
- `records/frozen-caller/canonical-v105.tar.gz`: original caller source/build files plus exact DLL, PDB, deps/runtimeconfig and MetadataLoadContext dependency. It deliberately does not package Microsoft System.Xaml/WindowsBase. `records/final-evidence.sha256` seals the final evidence and capsule. Do not rebuild or modify this caller to make product results pass.
- `records/oracle-inputs.sha256`: official runtime package/binary, official reference-binary and metadata-tool dependency pins. `records/read-only-source-context.sha256` records the product files read for design context.

Earlier runs are retained, compressed, in `records/exploratory`. They are not final expectations. Two early runs resolved WindowsBase to the shared Core runtime facade; the final caller has an explicit reference, explicit load from the runner directory, and a genuine WindowsBase hash guard. Use only final rows for implementation acceptance.

No Microsoft private method, IL, internal state or private field was inspected or invoked. Runtime reflection is limited to public/protected metadata and assembly identities; own-caller PE/PDB metadata is read for provenance. Stack traces in raw exceptions are ordinary public operation results. No external source guidance was used, so there is no imported-source URL/license/hash to track.

## Frozen identities

| Artifact | SHA256 / identity |
| --- | --- |
| Caller DLL | `2b5ffd1f5ddc75abbbc7f1dc247e304138fab2cb6d9bedda273490a9baa5d07d` |
| Caller PDB | `ade7b482e87f57cbf20cb8294fdd927a73a817c01ae69b2e4a5666ff9090904c` |
| Caller MVID | `8b5345ee-fa5e-404f-9e0a-f6b412c998b4` |
| CodeView GUID / age | `7fb75f8a-7456-4f89-92ba-ece6578b2077` / `1` |
| Genuine System.Xaml | `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48` |
| Genuine WindowsBase | `1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713` |
| System.Xaml MVID | `82506485-7970-479a-9c5a-1a8506ccd7a1` |
| WindowsBase MVID | `c64c5f1b-39c7-40ef-b42a-e9e33936d496` |

Both full genuine assemblies report assembly version 10.0.0.0 and file version 10.0.1226.42308. Their final loaded paths are under `Oracle/bin/Release/net10.0`. CoreLib and System.Private.Xml loaded from the .NET 10.0.12 shared runtime; identities are also in final rows.

## Public/protected shape to implement

Add `System.Xaml.XamlXmlWriter : XamlWriter`, public, nonsealed, `BeforeFieldInit`. Implement exactly six public constructors: each of `Stream stream`, `TextWriter textWriter`, `XmlWriter xmlWriter`, followed by `XamlSchemaContext schemaContext`, with and without `XamlXmlWriterSettings settings`. No additional public interfaces. `SchemaContext` overrides the abstract base getter. `Settings` is a nonvirtual read-only public property returning XamlXmlWriterSettings. `Flush()` is public nonvirtual. Override all seven node-writing methods and protected `Dispose(bool disposing)`. In particular, the canonical parameter name for `WriteStartMember` is **`property`**, while the existing base declaration uses `xamlMember`. Use the canonical metadata file for all exact flags and names.

There are no type/member custom attributes on XamlXmlWriter in the reference metadata. Avoid introducing nullable/compiler-generated accessor attributes absent from this contract; follow the neighboring product's explicit-accessor and nullable-metadata conventions. Close and explicit IDisposable.Dispose are inherited from XamlWriter; do not introduce new public disposal surface.

The writer does **not** implement IXamlLineInfoConsumer. It has no line-info entrypoint. Recorded XamlXmlWriterException errors have LineNumber/LinePosition 0/0. XML errors retain their XML line fields separately through the same typed error record.

The existing product already contains XamlWriter, XamlXmlWriterSettings, XamlXmlWriterException and schema/type/member foundations. Do not replace those implementations merely to accommodate this writer. Read-only inspection found no XamlXmlWriter product implementation.

## Constructors, settings and lifetime

All three targets reject null output with their exact parameter names (`stream`, `textWriter`, `xmlWriter`); null schema is `schemaContext`. With both text output and schema null, output wins. Null settings are accepted and supply both settings as false. SchemaContext preserves reference identity. Input settings are copied; each Settings getter yields a new independent snapshot. Mutating either the original settings or a returned snapshot does not mutate writer behavior. There is no duplicate/prefix setting beyond AssumeValidInput and CloseOutput.

TextWriter constructors create document XML (StringWriter yields declaration encoding utf-16). Stream constructors yield UTF-8 with BOM, including an empty Flush emitting the BOM. Passed XmlWriter settings control lexical XML; the probe uses OmitXmlDeclaration=true. Output strings preserve BOM and all lexical whitespace. The output stream cases contain only valid UTF-8 and are decoded with UTF-8 without stripping the BOM.

With TextWriter/Stream targets, CloseOutput=false preserves the supplied target; true disposes it. A supplied XmlWriter receives Close in both tested CloseOutput modes, with different Flush/WriteState ordering. Its own CloseOutput setting remains relevant to its TextWriter. Follow callback rows rather than inferring lifetime from the flag name.

Repeated Close/explicit Dispose succeeds in bounded cases. Flush succeeds even after close. SchemaContext/Settings remain readable after close. Every node write after close, including null arguments, throws ObjectDisposedException for `System.Xaml.XamlXmlWriter`: disposal checks precede argument checks. Protected Dispose(false) and Dispose(true) both mark IsDisposed, finish the XML element and prevent further node writes in the probe. Their Flush callback sequences differ. Closing an incomplete member can drop its pending value and produce an empty object; do not silently invent an EndMember transition.

## State observations

The 154 `transition.<AssumeValidInput>.<state>.<operation>` rows test 7 public histories × 11 operations × both AssumeValidInput values. Each operation is recorded independently after replaying its stated history, then cleanup Close is separately observed. All transition acceptance/error shapes agree between the two settings.

| Public history | Accepted candidate operations among non-null writes |
| --- | --- |
| fresh / pending namespace | StartObject, Namespace |
| object started | StartMember, EndObject, Namespace |
| scalar member started | StartObject, Value, Namespace |
| scalar value pending | StartObject, EndMember, Namespace |
| root completed | none |
| closed | none (ObjectDisposedException) |

Flush succeeds in all seven histories. Other invalid transitions generally throw XamlXmlWriterException, but GetObject exposes distinct public errors: fresh/pending namespace has the special `isObjectFromMember` writer error; scalar members throw InvalidOperationException because their type is not a collection; after root completion it throws InvalidOperationException `Stack empty.` A collection GetObject positive case is provided. Null arguments before disposal throw ArgumentNullException with `type`, **`property`**, or `namespaceDeclaration`, even when the state would otherwise reject the operation.

A member with no value cannot EndMember. A second scalar value is rejected without replacing the first. StartObject after a pending scalar Value is accepted in the bounded matrix, so a simplistic node-grammar validator would reject canonical behavior. Error recovery is operation-specific: final rows preserve follow-up writes and cleanup output after failure. Do not implement a universal permanent-error state unless additional genuine evidence demands it.

## XML, namespaces, members and types

Initial scalar members serialize as attributes in input order (`Name`, then `Count`). Once object/element content begins, a later scalar property becomes a property element. Namespace declarations are emitted sorted by prefix, with default first, independent of their insertion order. Pending namespace writes may therefore require buffering. Explicit prefixes are used for unknown types, nested shadowing works, and the schema's public GetPreferredPrefix override is consulted when default/pending scope does not supply a usable prefix. A requested `p` already bound to another namespace becomes `p1` in the recorded collision case.

Repeated declarations of the same prefix in one scope throw XamlXmlWriterException even if URI is unchanged and even with AssumeValidInput=true. The prefix `xml` is rejected by WriteNamespace, including its conventional URI. `xmlns`, `a:b`, and an empty namespace with a nonempty prefix fail later through the XML layer in distinct operations; retain those timing differences. Exact errors and partial XML are in the prefix rows.

Duplicate members are rejected early when AssumeValidInput=false (`The member 'Name' has already been written.`). With true, the second member passes into XML emission, then XmlException occurs at EndMember for duplicate attribute `Name`. This setting does not suppress state, argument or namespace checks.

WriteValue accepts string and null. Integers, booleans, doubles and arbitrary custom objects throw ArgumentException (`value`) without invoking user ToString; the probe's invocation count is zero. Null becomes a Null object node in the tested initialization/property contexts. Initialization strings become element text; significant whitespace triggers xml:space="preserve". Attribute strings beginning `{` receive the `{}` literal escape. XML escaping and CR/LF normalization differ between attributes and text and are recorded lexically. Delegate escaping to BCL XmlWriter where appropriate.

The positive type/member cases cover custom scalar/object properties, unknown XamlType/XamlMember, x:Name, String initialization, NullExtension, readonly List<string> GetObject/items, and generic List<string> with x:TypeArguments emitted as an element in the recorded history. Preserve canonical XAML namespace aliases; do not serialize CLR `String`/`NullExtension` names mechanically.

## Extensibility and errors

Public user callbacks are observable behavior, not implementation details. SchemaProbe.GetPreferredPrefix and TypeProbe.GetXamlNamespaces successes/faults are recorded. XmlProbe wraps a real BCL XmlWriter and records every overridden public operation. It can throw CallbackFailure at WriteStartElement, WriteStartAttribute, WriteString, Flush, or Close. The sentinel propagates directly rather than becoming a XamlXmlWriterException; later state/error/output sequences are preserved. Some faults happen at EndMember or root EndObject, after the earlier public call successfully buffered input. This timing matters for lazy output.

Use the recorded callback order and multiplicity. Do not call arbitrary ToString/type converters/property getters to recover a rejected value, query extra metadata eagerly, or wrap callbacks indiscriminately. Public type/schema callbacks may throw and must not be replaced with private-field shortcuts.

## Suggested product design and validation boundary

An object/member stack with explicit public-history states, per-object namespace scope, duplicate-member tracking, and delayed scalar-member output is a reasonable independent design. Separate namespace/prefix selection from lexical XML emission. Preserve the distinction between a normal object and GetObject collection frames. Use BCL XmlWriter for XML syntax/escaping and retain enough pending data to choose attribute versus property element before emission. This is a design recommendation derived from public results, not an assertion about Microsoft's internals.

First implement the exact metadata surface and basic string/custom-property roundtrips, then state/argument priorities, lifetime/settings and namespace/duplicate behavior, then callback timing. The implementation must remain independent C#/Rust product code, with no dependency on the genuine runtime as its implementation.

A future root-controlled candidate launcher can invoke the **public** `XamlXmlWriterParityV105.Program.Collect(string output)` entrypoint in the unchanged frozen caller DLL. This public entrypoint intentionally does not enforce the genuine Main hash guards; it records whichever runtime the launcher selected. Root must verify candidate assembly provenance and caller DLL/PDB pins before/after invocation. The canonical command-line Main remains hash-guarded for both genuine assemblies. No candidate launcher or product execution was created in this task.

Compare every row's ordered operations, typed results, lexical Output, callback sequences and recursive semantic error fields. Keep full Raw/StackTrace as evidence, but do not demand Microsoft private stack frame names from independent product code. Check target public/protected metadata and custom attributes separately against the reference record. Candidate loaded paths/hashes/MVIDs must identify the built product, never the official System.Xaml used to produce expectations. Do not edit canonical source, rows, or fingerprints to conceal a mismatch.

This bounded corpus does not establish exhaustive behavior for attachable/event members, custom markup-extension argument grammars, every XAML directive, x:Arguments/constructor combinations, special collection/dictionary keys, deep native WPF types, output writers with custom Settings/WriteState semantics, custom schema/member overrides beyond the probes, or adversarial reentrant callbacks. Extend evidence in a new caller/version if implementation work exposes a material uncertainty; preserve this freeze. It does not justify declaring full XamlXmlWriter parity before the root's product builds, independent-caller comparison and required repository checks pass.
