# XamlXmlReader implementation handoff

This is design and genuine-oracle evidence for the next implementation task. No product source was edited, built, or tested. No product draft or consumer documentation was created. All new work is confined to this validation folder. Existing dependency source was read without mutation; its hashes and the accepted composed actor hashes are in `records/dependency-source-pins.json`.

## Canonical API boundary

The canonical 10.0.13 reference assembly was used exclusively for metadata and compilation. The executable oracle used the genuine 10.0.12 `System.Xaml.dll` and `WindowsBase.dll` from `artifacts/reference-extension-oracle`. It did not execute the reference assembly or any replacement implementation. `records/pins.json` identifies the exact bytes, MVIDs, runtime, original caller, PDB, inputs, and sources.

The public nonsealed `System.Xaml.XamlXmlReader` derives from `XamlReader` and implements `IXamlLineInfo`. Its complete declared public contract is **37 rows**: 16 constructors, 11 methods including accessors, and 10 properties. The full signatures, parameter names, attributes, modifiers, nullability metadata, method flags, base and interfaces are in `records/canonical-10.0.13-metadata.json`; the exact 37-row inventory is `records/canonical-declared-rows.json`.

For each input below, there are four public constructors: input alone; input plus `XamlSchemaContext schemaContext`; input plus `XamlXmlReaderSettings settings`; input plus schema context and settings, in that order.

| Input CLR type | Canonical parameter name | Meaning |
| --- | --- | --- |
| `Stream` | `stream` | XML bytes |
| `TextReader` | `textReader` | XML text |
| `string` | `fileName` | XML file/URI; **not inline XML text** |
| `XmlReader` | `xmlReader` | Existing XML reader |

Override the seven base read-only properties `NodeType`, `IsEof`, `Namespace`, `Type`, `Value`, `Member`, and `SchemaContext`, plus `bool Read()`. Add the three read-only interface properties `bool HasLineInfo`, `int LineNumber`, and `int LinePosition`. Their accessors are public final virtual newslot through normal implicit interface implementation; the seven base-property accessors and `Read()` are public nonfinal virtual overrides. There are no declared public/protected `Dispose`, `Close`, `Skip`, or `ReadSubtree` rows. Preserve the inherited disposal/skip/subtree surface instead of adding a protected `Dispose` override. The public shape must remain exactly 37 rows.

## Evidence capsule

`records/canonical/genuine-public-oracle.json` contains all **113** process-isolated genuine cases, child exit status, stdout/stderr, original caller identity, actor identity, and parsed observations. All 113 produced managed public observations; **zero** cases were blocked by native failure or timeout. Managed expected exceptions are observations, not substituted successful results.

`records/expected-public-observations.json` preserves complete structured observations. `records/expected-public-node-streams.json` extracts the **73** emitted node-stream cases without interpreting them. `PublicNode.schema.json` describes ordinary node snapshots; lifecycle skip/subtree rows contain additional named control snapshots. `records/coverage-summary.json` lists constructor errors, read errors, and blocked cases separately.

The exact original canonical caller DLL and PDB are gzip capsules in `records/frozen-caller`. Its deps/runtime configuration files accompany them. `records/capsule-verification.json` verifies decompressed DLL/PDB bytes against SHA pins, DLL MVID against the original genuine report, and all pinned source/input/record/runtime files. Preserve these capsules unchanged for candidate execution; do not rebuild an equivalent caller and treat it as the original.

`records/attempt-initial` is superseded exploratory output with its own reported caller identity. Its `dispose-false` case accidentally reused input already consumed during construction; the final caller uses independent input and corrects that case. The first two launch logs preserve missing-runtime-binding setup failures; the final genuine matrix uses the corrected deps binding and genuine runtime bytes. Only `records/canonical` and the extracted expected files are acceptance expectations.

The final caller uses the fixed absolute input `validation/XamlXmlReaderParity/Inputs/basic.xaml`, preserving the same `x:Base` value when its frozen DLL is copied to a candidate runner. The XML-text-as-file-name error additionally depends on the working directory; execute the caller with this validation folder as the working directory. Keep raw canonical results immutable when normalizing environment-specific message paths for a comparison.

## Dependency contract

| Existing dependency | Reader responsibility |
| --- | --- |
| `XamlReader` | Use inherited `IsDisposed`, `Close`, `IDisposable`, `Skip`, and `ReadSubtree`; `Read()` must check disposal. Inherited disposal marks the reader disposed without changing the current node or disposing the XML input in the observed cases. |
| `XamlXmlReaderSettings` / `XamlReaderSettings` | Snapshot the complete settings before reading, including base URI, local assembly, XML language/space, line info, compatibility, protected-root member, UID, and input ownership settings. Null settings use defaults. |
| `XamlSchemaContext` | Retain the supplied instance exactly. Resolve qualified types through schema APIs and honor virtual hooks. The same-assembly protected-internal `GetXamlType(namespace, name, arguments)` is available. Do not create a parallel CLR-type/member descriptor system. |
| `XamlType` | Use `ContentProperty`, collection/dictionary classification, `GetMember`, `GetAttachableMember`, `GetPositionalParameters`, `TypeArguments`, and existing CLR/schema identity. Use unknown `XamlType` descriptors when resolution fails. |
| `XamlMember` / `XamlDirective` | Preserve actual schema descriptors and unknown-member identity. Do not convert a property into a directive by name alone. |
| `XamlLanguage` | Reuse directives such as `Items`, `Initialization`, `PositionalParameters`, `TypeArguments`, `Name`, `Key`, `Base`, XML `lang` and XML `space`; use the existing built-in types. |
| `NamespaceDeclaration` | Emit source namespace declarations, prefix and scoped URI bindings before the object to which they apply. Preserve nested prefix shadowing. |
| `XamlTypeName` / namespace resolver | Parse QName/generic names with a scope-specific namespace resolver; use settings `LocalAssembly` only when the CLR namespace omits an assembly. |
| `XamlBufferNode` | Optional existing private transport for public node type, payload and line coordinates. A reader-specific private frame/queue is also suitable. The reader must not require `XamlNodeList` or `XamlBackgroundReader`. |
| `XamlParseException` / XML exceptions | Preserve the phase and public exception category/coordinates supported by evidence; keep raw genuine errors for diagnosis. Do not replace every parser error with one generic exception. |

The source foundation already contains these contracts. No new public helper types or modifications to the schema foundation are required for the first reader slice. If a dependency mismatch is discovered, isolate and report it rather than silently changing accepted schema semantics inside the reader.

## Implementation structure and bounded first scope

Start with one product type and private helpers. Normalize the four input families into a configured `XmlReader`, retain the explicit schema/settings snapshot, maintain namespace and object/member frames, and expose one current public node plus queued nodes/line coordinates. Separate XML scanning, schema resolution, and node emission so compatibility and markup parsing can be added without changing the public reader contract.

Implement the full 37-row API in the first slice, with behavior initially bounded to constructor argument validation; initial/current/EOF/disposed state; namespace declarations; known and unknown objects; scalar attributes/property elements; nested content objects; XML language/space/base and line info; schema-instance retention; and the observed input lifetime. This is a development boundary, not a full-parity claim. The complete frozen case inventory remains the acceptance backlog.

Then extend that same reader to read-only/implicit collections and dictionaries, directives, attached members, built-in initialization, markup extension expansion, compatibility processing, UID/protected-root/local-assembly settings, and the remaining parser error timing. Keep the implementation within standalone `System.Xaml`; WPF object creation, dependency properties, BAML, object writing, and `ProvideValue` invocation are outside this task. A reader emits markup-extension objects and members; it does not instantiate them.

Avoid a whole-document `XDocument` translation as the core design. The genuine constructor performs bounded read-ahead and can fail before `Read()`, while property-element errors can arise after earlier public nodes. Reading the whole XML eagerly or deferring all parsing until `Read()` changes the observed phase. A streaming scanner with a small node queue makes those boundaries reviewable.

## Specific genuine behavior to preserve

- All 16 null-input cases reject the canonical input parameter name. Explicit null schema contexts reject `schemaContext`; null settings are accepted. Default overloads create a schema context and explicit overloads retain the supplied instance.
- Initial state is `None`, `IsEof=false`, null namespace/type/member/value, coordinates zero. `HasLineInfo` is fixed by the setting/capability and can already be true before the first node.
- Only the payload for the current node kind is populated. Successful EOF is `None`, `IsEof=true`; repeated `Read()` returns false. Close preserves the current state. A subsequent `Read()` throws `ObjectDisposedException` with object name `System.Xaml.XamlXmlReader`, including after protected inherited `Dispose(false)`.
- The tracked text/stream/XML sources remain undisposed after Close, both before reading and after EOF, including `CloseInput=true`. Do not impose conventional stream ownership semantics that disagree with these observed cases.
- `Root.Children` emits `StartMember Children`, `GetObject`, `StartMember _Items`, child objects, `EndMember`, `EndObject`, `EndMember`. A collection root emits its own `_Items` member. Dictionary entries carry `x:Key` nodes.
- Unknown types and members produce unknown descriptors and still emit nodes. The duplicate-member case emits both occurrences without reader-level duplicate rejection.
- Scalar initialization is emitted as string values even for `x:Int32` in these cases. No converter or markup extension is evaluated by the reader.
- Text whitespace is collapsed in the default text-content case and preserved for `xml:space`/the corresponding setting. Comments do not become public nodes; CDATA contributes text content.
- ProvideLineInfo yields token-specific coordinates; namespace declarations, start objects, member/value/end nodes can have different source positions. EOF can retain the final line coordinate; use the recorded stream rather than resetting coordinates indiscriminately.
- `{}` escapes a literal attribute value. Positional/named/nested markup extensions expand to public object/member nodes. Malformed markup, empty/malformed XML, DTD prohibition, and multiple roots can throw during construction in the recorded cases.
- An already-positioned empty-element `XmlReader` case throws an internal subclass of `XamlParseException` exposed through public exception observation; a fresh `ReadSubtree()` wrapper is a separate case. A UID on a property element produces a read-time parser error unless the ignore setting is enabled. Preserve these raw records; do not count internal-name exactness as proven by a generic public exception alone.

## Follow-on validation contract

After implementation is separately authorized, first compare the complete declared metadata against the 37-row canonical inventory. Then run the original frozen caller against the candidate actor with its unchanged identity, fixed inputs, and working directory. Validate complete node order, payload identity/shape, string value type, unknown flags, line coordinates, constructor versus read error phase, state after Close/EOF, schema identity, and input lifetime. Derive expected values only from the canonical records; do not generate expectations from the implementation.

The original caller directly invokes all 16 constructors and the concrete read/getter surface. Its metadata/schema tools do not inspect Microsoft method bodies. No private Microsoft IL, reflection over private state, patched runtime, or substitute oracle was used. No public WPF source was downloaded or copied for this design; future source guidance should retain its public URL, MIT license, and content hash separately.

This work ran only isolated canonical-caller/metadata builds and genuine oracle processes. Product builds, product tests, git operations, Python, and consumer documentation were outside its scope.
