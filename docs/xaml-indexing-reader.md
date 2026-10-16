# Indexed XAML reader service

RPF supplies the canonical `System.Xaml.IXamlIndexingReader` interface:

```csharp
public interface IXamlIndexingReader
{
    int Count { get; }
    int CurrentIndex { get; set; }
}
```

Existing WPF readers and consumers can implement/use it without source changes. The public type, two properties, three accessor signatures/flags and setter parameter match the pinned WPF contract. It adds no product executable body or state.

The [C# example](../validation/XamlIndexingReader/Shared/Calls.cs) snapshots actual element names and line coordinates from a multiline BCL `XmlReader` into an external node set. Its user reader implements both this interface and `IXamlLineInfo`. A consumer reads Count, seeks from root to child, verifies the child and its actual line2/position4, then seeks back to root/line1. An empty-set control checks Count0 and unavailable line information without dereferencing a nonexistent node.

Cursor range/sentinel policy belongs to a concrete reader implementation; this contract does not add a framework parser, cursor cache or validation algorithm. The sample is a real user implementation, rather than an automatic RPF XamlReader producer.

The same physical source compiles against genuine WindowsDesktop references and the RPF SDK. Before the addition the SDK reports the missing interface, while the genuine binary has an expected missing-type failure on RPF and a separately passing healthy control. After the addition, both binaries execute through the real compatibility host. [Validation receipts](validation/xaml-indexing-reader/summary.json) pin the exact sources, metadata and results.

All preexisting System.Xaml bodies and fields remain unchanged. A synthetic allocation or CPU benchmark would not measure a new product algorithm here. Managed validation uses .NET10.0.12 on Linux; native Windows/macOS and full framework reader behavior remain separate validation work.

After building the repository's full XAML compiler, build the example with independently compiled RPF products:

```sh
dotnet build validation/XamlIndexingReader/SourceSdk/SourceSdk.csproj -c Release \
  -p:CandidateRuntimeDirectory=/absolute/path/to/products -warnaserror
```
