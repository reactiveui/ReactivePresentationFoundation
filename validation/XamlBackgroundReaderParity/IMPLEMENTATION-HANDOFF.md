# XamlBackgroundReader implementation handoff (pre-acceptance)

This is implementation evidence, not a public consumer guide. No product implementation, product builds, existing-suite runs, acceptance, commits or pushes were performed by this task.

## Exact API

`records/canonical-10.0.13-metadata.json` is the metadata-only canonical contract (WindowsDesktop 10.0.13). It contains 25 declared member rows: one constructor, 14 methods (including ten getters), and ten properties; including the type makes 26 rows. Inherited `Close`, `Skip`, `ReadSubtree` and explicit `IDisposable.Dispose` belong to XamlReader, not newly declared members.

Declare a nonsealed public `XamlBackgroundReader : XamlReader, IXamlLineInfo`. Public constructor `XamlBackgroundReader(XamlReader wrappedReader)`. Override getters `IsEof`, `Member`, `Namespace`, `NodeType`, `SchemaContext`, `Type`, `Value`; override `bool Read()` and protected `void Dispose(bool disposing)`. Declare nonvirtual public `void StartThread()` and `void StartThread(string threadName)`. Implement nonvirtual get-only `HasLineInfo`, `LineNumber`, `LinePosition` (canonical CLR flags are final virtual new-slot implicit interface implementations). No additional public surface.

## Public observations to implement

- Null constructor argument throws `ArgumentNullException`, parameter `wrappedReader`. A wrapped reader not implementing IXamlLineInfo throws `InvalidCastException` during construction. A reader advertising `HasLineInfo=false` is accepted and yields false/zero/zero throughout.
- Construction does not advance the source. Initial node None, IsEof=false, all payloads null, coordinates zero. The schema context is the wrapped reader's exact context object; the fixture observes two source SchemaContext queries in construction and one for its explicit identity check.
- Explicit StartThread is required. A consuming Read without a producer did not return within the isolated 12-second watchdog; this is bounded liveness evidence, not proof of an infinite wait. Do not auto-start in Read.
- StartThread creates a different foreground thread. Parameterless default name is `XAML reader thread`. Named/null/empty names are preserved. Calling StartThread again while worker is blocked in source Read throws `InvalidOperationException`, message `Thread is already started.`
- Preserve ordered node and relevant payload snapshots. Namespace prefix/namespace, object type, member, and value appear only at their corresponding node. GetObject has no object type in this fixture. Preserve per-node line coordinates when advertised. Worker thread reads source; consumer reads snapshots.
- On source EOF, consuming Read returns false, NodeType becomes None and payloads null. IsEof=true. Last coordinates survive EOF. Additional Reads continue false.
- Source exceptions cross to the consuming Read with original exception type/message. Prior nodes can be consumed before the error. First-node error leaves initial state/IsEof=false; later error leaves last consumed node/payload/coordinates intact. Source is not disposed when it reaches EOF or throws.
- Close does not close/dispose the wrapped reader, before start or after EOF. Close on a worker blocked in the custom source Read returns without waiting for source release; the fixture then releases the source and its process terminates normally. Cancellation must allow an in-progress source Read to return independently and must not seize ownership of the source lifetime.
- Properties remain readable after Close and preserve current state. Read after Close throws `ObjectDisposedException`, ObjectName `System.Xaml.XamlReader`. A second Close throws `ObjectDisposedException` with ObjectName `Microsoft.Win32.SafeHandles.SafeWaitHandle` in this runtime. StartThread after Close returns normally; no source read-count assertion is made across that asynchronous boundary.
- Inherited Skip and ReadSubtree operate through consumer snapshots. Skip at StartObject advances to the following node. ReadSubtree yields the balanced object nodes and leaves the parent at the next node.

## Suggested internal design

Keep constructor and consumer state independent of producer position. A producer thread should enqueue immutable node snapshots, per-node line metadata and a terminal EOF/error marker. Use bounded buffers and explicit producer/consumer synchronization; avoid unbounded prefetch, polling sleeps and Task.Run (which changes thread naming/background semantics). Cancellation must release both waiting sides and allow a source Read already in progress to return on its own. Preserve exception identity/stack with ExceptionDispatchInfo where possible. Use the metadata and oracle directly when deciding disposal details; incidental Linux native wait-handle messages are evidence, not a complete Windows resource-lifecycle model.

The fixture does not establish canonical buffer size, buffer handoff timing, exception identity equality or stack preservation, behavior of malformed enum values, arbitrary property getter failures, null schema contexts, simultaneous consumers/starts/disposals, derived Dispose(false), or the entire set of races. Those need additional bounded public probes if an implementation decision depends on them.

## Portable and native limits

The genuine WindowsDesktop 10.0.12 System.Xaml runtime assembly was run under Linux .NET 10.0.12 using custom managed readers only, with ReadyToRun disabled. These cases cover managed threading, events, node buffering and public reader state. They do not establish Windows WPF dispatcher/COM/STA behavior, native parser or renderer integration, XamlXmlReader or XamlObjectReader parsing, visual-tree construction, platform scheduling guarantees or Windows exception-message text. No Microsoft private IL was inspected, and reference assemblies were never executed.

## Retained caller

`Oracle/Program.cs` is a standalone C# public-call fixture compiled against canonical 10.0.13 references. The checked-in frozen DLL/PDB gzip files, deps/runtimeconfig, hashes, caller/actor MVID in genuine output and provenance allow exact replay. Master execution launches each named scenario in an isolated process, captures JSON, and kills a scenario after 12 seconds. Worker scenarios synchronize via ManualResetEventSlim (3-second entry/release wait, 5-second source gate bound); there are no polling sleeps. The no-start scenario intentionally reaches the process watchdog. Process isolation also protects the run from foreground workers remaining alive after a fault.

Root owns implementation acceptance, candidate builds, canonical API comparison, actual-DLL tests and coverage. Nothing in this handoff claims candidate parity or coverage acceptance.
