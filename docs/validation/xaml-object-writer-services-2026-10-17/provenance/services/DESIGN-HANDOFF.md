# XamlServices canonical design handoff v178

READY for a fresh implementation agent: frozen genuine managed evidence and canonical metadata are complete. This is design readiness, not candidate parity. All work is confined to this new folder. No product source, existing reader/writer fixture, product build/test or Git state was touched/run. Hold implementation for root assignment.

## Evidence and identities

`records/reference-public-contract.json.gz` reads Microsoft.WindowsDesktop.App.Ref 10.0.13 in MetadataLoadContext only. It retains full raw assembly-qualified type identities, declaration/implementation flags, parameter names/flags/optional/default presence/typed defaults, required/optional modifiers, custom attributes including returns/parameters, base/interfaces, and complete visible constructor/method/property/event/field inventory for XamlServices plus missing XamlObjectWriter and XamlObjectWriterSettings. No reference method executes. Root may commission a separate strong source-owner metadata gate; this local extractor is evidence, not that acceptance gate.

`records/genuine-final.json.gz` is the sole canonical expectation. Its 151 rows comprise 23 null/priority, 16 Parse, 29 Load, 47 Save, 32 Transform and 4 object-writer integration cases. There are 87 successful operations and 64 expected-failure observations, zero native-blocked rows, zero read-budget hits and zero loaded reference assemblies. Final/replay/confirmation JSON files were byte-identical before compression. These establish 10.0.12 managed behavior, not 10.0.13 runtime or native WPF behavior.

Before tested calls, genuine Main validates its own frozen DLL SHA and the SHA/full assembly identities of unmodified official System.Xaml, full WindowsBase and System.Windows.Extensions. All three desktop assets originate from the already pinned `artifacts/reference-extension-oracle` 10.0.12 NuGet package. System.Windows.Extensions is required for managed XamlObjectWriter creation: the transitive reference copy produced by compilation is not executable. See `records/genuine-provenance.json` for URL, entries and pins. No PresentationCore/native WPF type is used.

`records/frozen-caller-identity.json` records unique DLL/PDB hashes, MVID, CodeView GUID/age/path, PE PDB checksum, portable PDB id, source/build input hashes and every PDB source-document checksum including generated documents. Every source checksum matched. Full PDB SHA and PE deterministic PDB checksum are different measurements. `records/frozen-caller/canonical-v178.tar.gz` preserves exact original source/build files/generated sources and caller DLL/PDB/deps/runtimeconfig/MetadataLoadContext helper; Microsoft desktop assemblies are excluded.

`records/runtime-pre.sha256` and post-check cover staged caller/runtime/source/package/reference inputs around replay. `records/loaded-runtime-pre.sha256` and post-check cover every actually loaded DLL before/after confirmation, including CoreLib/XML/desktop helpers. Snapshots record critical RuntimeBefore identities and all RuntimeAfter assembly names/paths/SHA/MVID/file versions/reference status. All hashes remained unchanged. `records/final-evidence.sha256` seals retained evidence and capsule.

Caller DLL SHA: `b5ede649db96e5cf301f2e9c7b5f6a78c7467e3a2e59d9a457bf0907055c2469`; PDB SHA: `864e51452df482593e67f4aaa71f9327a51e812dd973a04b0b93696bdd2a4d84`; MVID: `d8a55cb3-e3b9-4aec-9af8-193f5547ea8a`; CodeView GUID: `b73f0f59-a563-4c96-827a-a93fc6222a66`, age 1.

## Exact bridge surface

Implement public static `System.Xaml.XamlServices`, Object base, flags Public/Abstract/Sealed/BeforeFieldInit; no public constructor/interfaces/declared fields/properties/events. Exactly 14 public static HideBySig methods, no custom type/method/return/parameter attributes, no optional/default parameters:

```csharp
object Load(Stream stream);
object Load(TextReader textReader);
object Load(string fileName);
object Load(XamlReader xamlReader);
object Load(XmlReader xmlReader);
object Parse(string xaml);
string Save(object instance);
void Save(Stream stream, object instance);
void Save(TextWriter writer, object instance);
void Save(string fileName, object instance);
void Save(XamlWriter writer, object instance);
void Save(XmlWriter writer, object instance);
void Transform(XamlReader xamlReader, XamlWriter xamlWriter);
void Transform(XamlReader xamlReader, XamlWriter xamlWriter, bool closeWriter);
```

Use raw metadata identities/attributes, not these display signatures alone. Nullable metadata is absent; follow existing product conventions without adding compiler-generated accessor/nullable attributes. `closeWriter` is not optional. Load(TextReader) uses textReader; Save(TextWriter) uses writer; all object parameters are instance.

## Missing prerequisite

Read-only inspection found XamlServices absent, and also **no XamlObjectWriter or XamlObjectWriterSettings**, only XamlObjectWriterException. Existing reader/writer/schema/type/member and node-buffer foundations are present. The current XML writer's five source files belong to root; this task never edited them.

Complete Load/Parse requires a real managed object writer or an explicitly split prerequisite implementation. A parser shortcut that drops fixups, read-only collections, conversion failures/settings/schema contracts is insufficient. Canonical prerequisite metadata is included so root can assess/split the work. This corpus samples writer integration only; full XamlObjectWriter handler/settings/construction conformance remains future work.

## Genuine findings

Null input/output failures use canonical parameter names. Save with both target and instance null rejects the target first; null instance is valid x:Null. Transform rejects reader before writer regardless of closeWriter and does not dispose on those failures. Parse(null) names xaml. Non-null empty filename Load fails through ArgumentException(inputUri); missing filename retains FileNotFoundException.

Load consumes supplied stream/text/XML/XAML readers and leaves them open. XML readers reach EndOfFile on success or Error on malformed XML; XAML readers reach None/IsEof=true. A supplied XamlXmlReader with CloseInput=true remains open immediately after Load. The fixture samples state before its later explicit cleanup; cleanup callbacks are not evidence about Load ownership. Basic POCO, string/x:Null, nested objects, read-only List<string>, self/back/forward references succeed. Setter/conversion/unknown type/member errors retain recursive diagnostics and XAML lines. Duplicate assignment throws XamlDuplicateMemberException.

Save string/path/stream/TextWriter produces formatted XAML without an XML declaration. Text has no BOM; stream has UTF-8 EF BB BF, with exact byte output retained. Supplied XmlWriter formatting follows its settings. Stream/TextWriter remain open. Supplied XmlWriter closes, even inside an open outer element, completing that element. Supplied XamlWriter closes after successful Save and its SchemaContext is queried before graph reading. Getter failure precedes node callbacks for the recording XamlWriter and leaves it open; wrapped XML cleanup differs. Preserve exact partial output, Flush counts, nodes, references/generated names/nulls.

Transform starts with Read and copies subsequent nodes until EOF, skipping the already-current node. A reader positioned on StartObject copies its remainder only. Default Transform behaves like explicit true: close writer after success. False leaves it open; neither closes the reader. Empty input still closes the writer if requested. There is no bridge root-depth validation: recording writer receives two roots, loose Value and unfinished object streams unchanged. Unknown enum node fails with NotImplementedException. Read/NodeType/write callback failures propagate and prevent final writer close. Final Close failures propagate. A finally-based writer close would contradict these rows.

Line-info callbacks are observable: reader HasLineInfo and writer ShouldProvideLineInfo precede reading. Positive nodes query LineNumber twice and LinePosition once, then SetLineInfo before WriteNode's NodeType/typed getter. Disabled line info omits SetLineInfo. Follow rows for exact order. ScriptReader's overread budget bounds fixture mistakes; no canonical row reaches it.

## Independent implementation approach

Implement Transform first on existing public contracts, preserving validation, initial Read, line-info order, dispatch and success-only close. Compose Save using XamlObjectReader/XamlXmlWriter/Transform while preserving writer schema, formatting and ownership differences. Build Load/Parse on a real XamlObjectWriter with reader schema and public XML reader foundation. Preserve conversion/name fixups. These are design recommendations derived from public results, not statements about Microsoft internals.

Use independent managed product code. Never delegate product behavior to genuine binaries. No external source guidance was used, hence no imported-source URL/license/hash. No Microsoft private fields/state, IL or method bodies were inspected. Own caller PE/PDB reads are provenance only.

## Candidate comparison and remaining gates

The frozen caller exposes public `XamlServicesParityV178.Program.Collect(string output)` for a root-owned candidate launcher. Genuine Main remains official-hash guarded. Root should stage exact frozen DLL/PDB/product dependencies, validate independent candidate provenance before/after, and invoke Collect publicly. Candidate RuntimeAfter must identify product System.Xaml/intended WindowsBase; no accidental official desktop implementation. Do not rebuild/change the caller to make results pass.

The C# verifier checks ordered row count/unique IDs and all result/state/trace/recursive error keys/fields exactly. It ignores only recursive error Raw/StackTrace and Message for exactly XamlParseException, XamlObjectWriterException, XamlXmlWriterException and XamlObjectReaderException. All raw diagnostics remain in snapshots. Message is exact for all other types, including callbacks/arguments/XML/duplicate-member errors. Type/HResult/parameter/object names, separate XAML/XML lines and recursive Inner have no broad ignore. Runtime hashes are separate provenance checks and are not compared with Microsoft's expected hashes. `PublicObservation.schema.json` specifies exact recursive error/row envelope; verifier enforces canonical key sets rather than running a separate schema engine.

Thirteen mutation controls reject missing/extra/duplicate rows, error type/HResult/parameter/inner/line, trace/result/state changes and accept only Raw/StackTrace diagnostic changes. See controls summary and receipts.

Implementation acceptance still needs root-owned strong metadata checks, frozen candidate caller comparison, repository product/analyzer builds, focused/regression tests and required actual-product changed-code line/branch coverage. None were run here. Preserve reader/writer evidence. Add a new versioned supplement for material uncertainty; never silently rewrite this freeze.

Bounds: no native WPF graphs or exhaustive object-writer settings/handlers, attachable/event properties, custom markup grammar/constructor arguments/dictionary keys, XML DTD/security, reentrant callbacks, adversarial readers or concurrency. Zero native blocks applies only to these 151 rows.
