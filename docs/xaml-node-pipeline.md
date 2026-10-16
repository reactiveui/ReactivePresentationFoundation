# XAML node streams and buffers

`XamlWriter` emits a forward sequence of XAML node calls. `XamlReader` exposes one current node at a time. `XamlNodeList` retains a completed sequence for independent replay; `XamlNodeQueue` exposes a consumable sequence. These are node transport APIs: they do not parse XML, load objects, or provide the complete WPF XAML stack.

For the related background-reader contract, see [Background XAML readers](xaml-background-reader.md). The combined actual-producer harness and its receipts are described in [XAML pipeline parity](../validation/XamlPipelineParity/README.md); public declaration details and canonical metadata evidence are retained in [node pipeline validation](../validation/XamlNodePipelineParity/README.md).

## Writing and reading nodes

A writer's abstract methods correspond to the node kinds: `WriteNamespace`, `WriteStartObject`, `WriteGetObject`, `WriteEndObject`, `WriteStartMember`, `WriteEndMember`, and `WriteValue`. `WriteNode(reader)` copies the reader's current node without advancing that reader. `XamlNodeType.None` is ignored; an unknown node kind throws `NotImplementedException`. `Close()` disposes the writer.

A reader starts before a node. `Read()` selects the next node and returns `true`; when no node remains, it returns `false` and `IsEof` reports the end marker. The node-specific properties (`Namespace`, `Type`, `Member`, and `Value`) return the matching payload only for their corresponding current node kind, and otherwise return `null`. `SchemaContext` identifies the context associated with the stream.

`Skip()` consumes the current object or member, including nested regions, when positioned on `StartObject` or `StartMember`, then advances once. At other node kinds it advances once. `ReadSubtree()` returns a view over the reader's current position and advances that same underlying reader as the subtree is consumed. Disposing the subreader does not dispose its parent. Close readers when finished. Calls to `Read` after disposal fail with `ObjectDisposedException` for these buffered readers.

## Retained list and consuming queue

`XamlNodeList` is written through its `Writer`. Close that writer before calling `GetReader()`: the list rejects reads until writing has completed. Each `GetReader()` creates a reader with its own index, so readers replay the same retained records independently. `Count` includes stored line-information records, but excludes the writer's end-of-stream marker. `Clear()` removes records and returns the list to write mode; it retains the same writer, including its disposal state. Consequently, a list cleared after its writer was closed cannot be written through that disposed writer.

`XamlNodeQueue` exposes one shared, lazily created `Reader`. Reads dequeue records, so the queue is consumed and the reader is not an independent replay view. `Count` includes queued line-information and end-of-stream records; `IsEmpty` reflects whether the queue currently contains records. Closing its writer enqueues the end marker. If the reader reaches an empty queue before a writer close marker arrives, it reports end-of-stream for that read; a later writer append can make records available on a subsequent read. The queue has no clear or reset operation.

Both buffers retain payload references; they do not clone or serialize values. Line records are control records, not public `XamlNodeType` values. Buffered readers expose `IXamlLineInfo`; coordinates report the most recently consumed line record. `HasLineInfo` becomes true when the buffer has received line information, including when it arrives after a queue reader was created. The list's reader count and seek index are based on raw records, so line records participate in indexing.

## Evidence and boundaries

The public-behavior fixture observes the writer, list, and queue contracts against the genuine WindowsDesktop 10.0.12 `System.Xaml.dll`; the compile-time canonical reference is WindowsDesktop 10.0.13 and was inspected as metadata only. The retained node caller contains 119 named observations (93 original cases plus 26 supplemental cases). The combined current actual-producer run is recorded separately and covers node and background-reader APIs together. See the two validation READMEs for exact receipts, source identity and limits.

The validation establishes only the described public contracts and exercised scenarios. It does not establish full WPF or XML parser behavior, native Windows integration, or compatibility outside the recorded node pipeline surface.
