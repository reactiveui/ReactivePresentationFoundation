# Background XAML reader

`XamlBackgroundReader` moves calls to an existing `XamlReader` onto a worker thread and transfers node snapshots to the caller of `Read`. The caller supplies the reader, starts the worker explicitly with `StartThread()`, and remains responsible for the wrapped reader's lifetime.

```csharp
var background = new XamlBackgroundReader(reader);
background.StartThread();
while (background.Read())
{
    // Inspect NodeType and the matching Type, Member, Namespace, or Value.
}
background.Close();
```

The worker uses a bounded queue of 64 node snapshots. `Read` waits when the queue is empty and the worker is active; the worker waits for space when the queue is full. `Close` clears queued snapshots, cancels further production, and wakes a producer blocked on a full queue. It does not close or dispose the wrapped reader, nor wait for an in-progress source `Read` to return.

The worker is a foreground thread. The parameterless `StartThread` names it `XAML reader thread`; the overload accepts a caller-supplied name, including null or an empty string. Starting twice throws `InvalidOperationException`. A consumer must start the worker before calling `Read`: a `Read` before start waits for input, and closing does not release that already-waiting consumer. After close, a subsequent `Read` throws `ObjectDisposedException`. Read the [validation observations](../validation/XamlBackgroundReaderParity/README.md) for bounded details of these lifecycle cases.

Each source node is captured with its kind, relevant payload and line coordinates. `Member`, `Namespace`, `Type`, and `Value` expose the payload only for their corresponding node kinds; other kinds return null. `IXamlLineInfo.HasLineInfo` is cached at construction, while the worker separately checks the source line-info flag before reading coordinates. Without line information, coordinates are zero. A `None` node is skipped as a readable node but still advances the published coordinates. At EOF, the final coordinate pair remains available. A source failure is delivered once by `Read` after any earlier buffered nodes; subsequent reads report EOF.

The constructor rejects a null reader, a null schema context, or a reader that does not implement `IXamlLineInfo`. The constructor's schema-context access and the worker's later line-info access are separate calls. These details, along with error ordering and unknown-node behavior, are covered by genuine-runtime public-call observations.

The compatibility evidence covers managed custom readers on Linux .NET 10.0.12 using the genuine WindowsDesktop 10.0.12 `System.Xaml` runtime. It does not establish behavior for WPF parsing, native handles, dispatcher/COM/STA interactions, arbitrary concurrent use, or other platforms. Canonical API metadata was read separately from Microsoft 10.0.13 reference assemblies; those references were not executed. See the [reader parity record](../validation/XamlBackgroundReaderParity/README.md) and [pipeline metadata record](../validation/XamlPipelineMetadata/README-v68.md).
