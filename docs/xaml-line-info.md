# XAML line information services

RPF now supplies the canonical `System.Xaml.IXamlLineInfo` and `System.Xaml.IXamlLineInfoConsumer` interfaces. Existing WPF code can implement and consume these contracts without source changes.

`IXamlLineInfo` exposes the read-only properties `HasLineInfo`, `LineNumber` and `LinePosition`. `IXamlLineInfoConsumer` exposes `ShouldProvideLineInfo` and `SetLineInfo(int lineNumber, int linePosition)`. A reader or service implementation supplies the coordinates, and a consumer decides whether to receive them:

```csharp
if (consumer.ShouldProvideLineInfo && source.HasLineInfo)
{
    consumer.SetLineInfo(source.LineNumber, source.LinePosition);
}
```

The XAML `HasLineInfo` member is a property. `System.Xml.IXmlLineInfo.HasLineInfo()` is a separate BCL method; the validation example adapts that service explicitly.

The [unchanged C# example](../validation/XamlLineInfo/Shared/Calls.cs) uses a real `XmlReader` over multiline XML and transfers the child element's actual line 2, position 4 to a user consumer. Further controls verify that an unavailable source's coordinate properties are never queried and that an opted-out consumer receives no calls. The same source compiles against genuine WindowsDesktop references and the RPF SDK; both binaries execute through the real compatibility host on RPF.

Both interfaces match the pinned WPF public contract, including owner assembly, accessibility, method flags, parameter names and attributes. They add no executable bodies or fields. All preexisting System.Xaml bodies and storage remain unchanged, so an allocation or CPU benchmark would not measure a new product algorithm.

This section supplies the service contracts for reader/writer implementations. Framework XAML reader/writer integration remains separate work. Validation uses .NET10.0.12 on Linux and does not certify native Windows/macOS behavior or complete WPF compatibility. See the [validation receipts](validation/xaml-line-info/summary.json) for exact inputs and scope.

To compile the example through the RPF SDK after building the repository's full XAML compiler:

```sh
dotnet build validation/XamlLineInfo/SourceSdk/SourceSdk.csproj -c Release \
  -p:CandidateRuntimeDirectory=/absolute/path/to/products -warnaserror
```
