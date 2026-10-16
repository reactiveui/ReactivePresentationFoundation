# Destination, prefix and name services

RPF supplies three canonical `System.Xaml` contracts for markup extensions, converters and other XAML service consumers:

| Contract | Member |
| --- | --- |
| `IDestinationTypeProvider` | `Type GetDestinationType()` |
| `INamespacePrefixLookup` | `string LookupPrefix(string ns)` |
| `IXamlNameProvider` | `string GetName(object value)` |

All five reference-type parameter/return positions have WPF's oblivious (`Unknown`) nullable metadata. Existing WPF implementations and callers therefore retain their nullable source behavior, including named `ns:` and `value:` arguments. Nullable warning analysis remains enabled around the declarations.

The [C# example](../validation/XamlWriterServices/Shared/Calls.cs) creates a real user `IServiceProvider` consumed by a `MarkupExtension`. Its destination service reports `PropertyInfo.PropertyType`, its namespace map supplies a prefix, and its identity map supplies the target object's name. The extension requests all three services and checks their resulting values. A separate entry exercises nullable forwarding through the canonical contracts.

The providers and their mapping/null policies belong to the example. This section supplies their common interfaces; framework serialization, schema contexts and automatic service production remain separate work. No `NamespaceDeclaration` prerequisite or new cache is introduced.

The same physical example compiles against genuine WindowsDesktop references and the RPF SDK, and both binaries execute on RPF through the real compatibility host. Before implementation the SDK reports the missing interfaces and the genuine-reference binary fails to load the first missing service type; a separate healthy existing-interface control succeeds. See the [validation receipts](validation/xaml-writer-services/summary.json) for pinned inputs and outcomes.

The three interfaces add no executable bodies or fields. All preexisting System.Xaml bodies and storage are preserved; a synthetic allocation/CPU benchmark would not measure a new product algorithm. Validation runs on Linux with .NET10.0.12 and does not certify native Windows/macOS behavior or complete WPF compatibility.

After building the repository's full XAML compiler, compile the example through the RPF SDK using independently built products:

```sh
dotnet build validation/XamlWriterServices/SourceSdk/SourceSdk.csproj -c Release \
  -p:CandidateRuntimeDirectory=/absolute/path/to/products -warnaserror
```
