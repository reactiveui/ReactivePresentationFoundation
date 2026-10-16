# NullExtension

`System.Windows.Markup.NullExtension` supplies a null value to ordinary C# callers using the repository SDK:

```csharp
using System.Windows.Markup;

object value = new NullExtension().ProvideValue(serviceProvider: null);
// value is null.
```

Existing source written against WPF needs no call-site change. The public default constructor and open `ProvideValue(IServiceProvider serviceProvider)` override match the canonical declaration and Unknown nullable contract. The class has no owned fields. A null or throwing service provider is ignored; derived overrides still participate through `MarkupExtension`.

The canonical return-type attribute is retained. The independently observed runtime forwarding history identifies PresentationFramework 3.5. Public contextual `TypeDescriptor` discovery returns the BCL `TypeConverter`; NullExtension adds no converter or service/result cache.

Validation covers the genuine-reference and actual repository-SDK caller, eleven narrowly extracted public-observation cases, physical threads and lifetime controls, metadata and all preexisting System.Xaml bodies/fields. The shared current regression run passed 598 WindowsBase, 1,873 Presentation and 175 Skia rows: 2,646 total, with no failures or skips. This shared candidate includes the separately reviewed ICollectionView interface feature; its publication/source binding is recorded with the validation receipts.

A post-only allocation probe measured 24 bytes per escaped construction and zero bytes per warmed `ProvideValue` call; the escaped 4,096-byte array control measured 4,120 bytes. Each mode used 128 warmup operations and 512 samples on Linux .NET 10.0.12. These are local allocation observations, not a WPF speed comparison or cold-start result.

See [validation details](validation/null-extension/README.md) for source provenance, initial failures, exact comparison scope and guards. The official observations use only public managed APIs on Linux; they do not establish native Windows WPF behavior.
