# XAML node pipeline: implementation handoff

This is preparatory contract/oracle evidence. Product implementation, product builds, whole-file coverage, and actual-DLL parity acceptance remain the root task's work. No consumer documentation is added by this slice.

## Canonical API matrix

The 10.0.13 reference metadata has 32 public/protected declaration rows. This counts constructors, property declarations, and their accessors separately, as the worklist does; it excludes the explicit private `IDisposable.Dispose` implementation, which the metadata record also audits.

| Type | Shape | Declaration rows | Required declarations |
| --- | --- | ---: | --- |
| `System.Xaml.XamlWriter` | Public abstract, object base, `IDisposable` | 15 | Protected parameterless constructor; protected nonvirtual `IsDisposed` getter; public abstract `SchemaContext` getter; public nonvirtual `Close()` and `WriteNode(XamlReader reader)`; protected virtual `Dispose(bool disposing)`; seven public abstract writer methods listed below |
| `System.Xaml.XamlNodeList` | Public extensible, object base, no interfaces | 8 | Public constructors `(XamlSchemaContext schemaContext)` and `(XamlSchemaContext schemaContext, int size)`; public nonvirtual get-only `Count`, `Writer`; public nonvirtual `Clear()`, `GetReader()` |
| `System.Xaml.XamlNodeQueue` | Public extensible, object base, no interfaces | 9 | Public constructor `(XamlSchemaContext schemaContext)`; public nonvirtual get-only `Count`, `IsEmpty`, `Reader`, `Writer` |

The writer's seven abstract methods are `WriteGetObject()`, `WriteStartObject(XamlType type)`, `WriteEndObject()`, `WriteStartMember(XamlMember xamlMember)`, `WriteEndMember()`, `WriteValue(object value)`, and `WriteNamespace(NamespaceDeclaration namespaceDeclaration)`. Preserve parameter names. Canonical signatures are nullable-oblivious. `IsDisposed` has no publicly or protectively visible setter. The protected base constructor has an executable body: the writer is not a wholly zero-body type. Abstract writer methods and the abstract schema getter have no executable bodies.

The canonical writer also declares private final virtual explicit `System.IDisposable.Dispose()`, separate from protected `Dispose(bool)`. Neither collection is sealed, disposable, or an `IEnumerable`; implementation should not introduce extra public surface.

## Dependency matrix

| Dependency | Existing product API inspected | Needed behavior |
| --- | --- | --- |
| `XamlReader` and `XamlSubreader` | Abstract state/read contract; `IsDisposed`; `ReadSubtree`, `Skip`; explicit dispose | Internal node readers derive from it; checks on `Read`/index set; inherited skip/subtree ownership |
| `XamlNodeType` | `None`, `StartObject`, `GetObject`, `EndObject`, `StartMember`, `EndMember`, `Value`, `NamespaceDeclaration` | Public dispatch and typed payload selection; internal EOF/line records need not become public enum values |
| `XamlSchemaContext` | Public constructor and identity | Preserve caller's exact context instance on writer/readers; no schema discovery needed for storage |
| `XamlType`, `XamlMember`, `NamespaceDeclaration` | Existing reference types and properties | Retain payload identity; expose payload only for matching node kind |
| `IXamlLineInfo`, `IXamlLineInfoConsumer` | Existing line and consumer interfaces | Writer supplies line markers; readers expose retained line state; consumer reports true |
| `IXamlIndexingReader` | Existing `Count`, get/set `CurrentIndex` | List readers only; raw stored-node indices include line markers |
| `XamlException` | Existing exception type | Reading an open list and reading stale list storage after clear |
| BCL | `List<T>`, `Queue<T>`, `IDisposable`, argument/disposal/index exceptions | Single-process in-memory buffering; no Windows native API required by fixture |

`XamlLanguage.String` and `XamlLanguage.Initialization` are fixture payloads, not storage dependencies. This cohort does not require `XamlServices`, XML readers/writers, object writers/readers, schema invocation, or native WPF components. Its `System.Xaml.XamlWriter` is distinct from `System.Windows.Markup.XamlWriter` in PresentationFramework.

## Observed behavior to preserve

- `WriteNode` reads `NodeType` once, dispatches one matching payload getter, never advances the source reader, and ignores `None`. Null reader throws `ArgumentNullException("reader")`; unknown byte enum values throw `NotImplementedException`. Null payloads are forwarded unchanged. Payload getter failures propagate.
- The base writer performs no disposed check in `WriteNode`: `None` still succeeds after concrete writer close. `Close` and explicit disposal repeatedly invoke a derived `Dispose(bool)` override. Base `Dispose(false)` also sets `IsDisposed`; omitting the base call leaves it false.
- Buffer writers accept all seven node kinds, null payloads, and malformed ordering. They retain reference payload identity. Closed buffer writers reject actual writes and line markers with `ObjectDisposedException`, object name `System.Xaml.XamlWriter`. Closing repeatedly emits EOF only once.
- Both containers reject null context with parameter `schemaContext`. List negative capacity throws `ArgumentOutOfRangeException`, parameter `capacity`; null context wins when both arguments are invalid. Capacity does not affect stored behavior.
- A list requires writer close before `GetReader`; each call returns a separate reader and does not consume nodes. List count excludes EOF and includes line records. Each reader captures count when created. `Clear` discards storage and reopens list mode, but retains the same writer, including its disposed status after close. Existing readers retain their current node/count and can fail on subsequent access to cleared storage.
- Queue writer/reader properties return stable instances. Reading removes stored records. Closing the writer enqueues one EOF sentinel, included in `Count` and `IsEmpty`. Reading an empty open queue returns false and EOF; a later appended node can make the same reader return true again. Closing a reader leaves queued nodes and writer usable, but the cached reader remains closed.
- Readers start at `None`, with `IsEof == false`, null payloads, and zero line coordinates. EOF resets current node/payloads. Close retains the last current node and properties; subsequent read/skip/index set throws `ObjectDisposedException`, object name `System.Xaml.XamlReader`.
- List index `-1` resets to the start; index `Count` selects EOF. Values outside `[-1, Count]` throw `IndexOutOfRangeException`. Indexing a line record reads through to the next public node. Seeking directly to a value does not reconstruct preceding line coordinates; resetting to `-1` resets coordinates.
- Line markers count as storage records and are not returned as public nodes. Coordinates may be zero or negative. Queue `HasLineInfo` updates even when the reader predates the first marker. Queue EOF retains the most recently consumed coordinates; list EOF with trailing-only line records resets coordinates to zero. Consult the per-state oracle, including `list.index.lineinfo`, before simplifying line/seek behavior.

## Root integration boundaries

The public call fixture entry point is `Rpf.Xaml.NodePipelineParity.NodePipelineParityCases.Run()`. It returns 93 named observations with bounded read drains (32 iterations), without any RPF implementation dependency. The 13-element state tuple fields are described in README. The frozen canonical caller can execute against a composed actual System.Xaml actor; compare its JSON to the frozen official output and separately audit actual metadata against the canonical metadata file. Run coverage and whole-cohort checks under the root workflow. This preparatory evidence makes no product metadata, parity-pass, or coverage claim.
