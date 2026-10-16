# ArrayExtension

`System.Windows.Markup.ArrayExtension` now provides the public System.Xaml array markup contract. It derives from `MarkupExtension`, stays open for subclassing, and adds no interface or PresentationCore dependency.

```csharp
using System.Windows.Markup;

var extension = new ArrayExtension(arrayType: typeof(int));
extension.AddChild(value: 31);
var values = (int[])extension.ProvideValue(serviceProvider: null!);
```

The default constructor leaves Type unset. The Type constructor selects an element type; the Array constructor copies the supplied array's current slots and retains reference element identity. Null constructor arguments report `arrayType` or `elements`. `Items` exposes one stable, lazily allocated mutable list. `AddChild` and `AddText` append unchanged values, including null and whitespace. Each successful ProvideValue returns a fresh typed vector; providers are not consulted. Existing source using these canonical public APIs can compile against the portable SDK without source changes.

The Type property intentionally carries `ConstructorArgument("type")`, while the public constructor parameter is `arrayType`. Items has content serialization metadata; class content is Items and its declared return type is Array. The observed PresentationFramework 3.5 forwarding history is recorded separately from reference-facade metadata. Public attributes and Type-before-Items declaration enumeration match the retained observations. TypeDescriptor uses the BCL fallback converter, with contextual reflection for custom AssemblyLoadContext hosts; no new internal converter was invented.

Conversion captures its element type, realizes the stable list, and delegates to BCL ArrayList.ToArray. A public TypeDelegator callback may modify Type or Items. Accepted state changes remain; the in-flight selected type still governs conversion. Only InvalidCastException becomes the observed InvalidOperationException message. That message reads the CURRENT Type.Name: its callback's original error escapes directly, and clearing current Type can produce the observed NullReferenceException. Capacity/rank and other non-cast errors are not wrapped. No retry, state rollback, provider cache or newer-write fence is added. Materialization before callbacks is the bounded implementation model reproducing the observations, rather than a claim about uniquely observed Microsoft allocation timing.

Validation replays the unchanged original 37 coupled Null/Array public-reference observations and eight additional public callback cases against the private implementation. All 45 semantic comparisons pass with explicit owner-path/hash/context transport exclusions; attribute/property order, messages, parameter names, HResult, original/nested errors, states, threads and traces stay compared. Nine sensitivity controls reject altered errors, results and traces. A genuine compiled caller remains unchanged; the same physical source through the actual portable SDK moves from three ArrayExtension CS0246 errors to a strict successful build. Six genuine/SDK control/Null/Array runtime calls return 31 on the selected private owner.

The checked preexisting System.Xaml type/member metadata, fields, properties, events and symbolic method bodies remain unchanged; the new class has exactly two private instance references. The fresh shared test actor covers 27 Array rows, including physical threads and live-idle lifetime controls, plus twelve separately owned derived-readonly helper rows. After upstream schema/test migrations, the shared suite passes 638 WindowsBase + 1,875 PresentationFramework + 175 Skia = 2,688 with no skips. The earlier `058` suite of 2,687 remains historical. The helper and HeaderedContentControl feature have their own commit.

Local allocation observations on Linux .NET 10.0.12 use 128 warmups and 512 samples per mode: default/type construction 32 bytes; copying the tested one-element reference array 128 bytes; first Items 32 bytes; warm Items zero bytes; first AddChild 88 bytes; empty typed result 24 bytes; one reference/value result 32 bytes; two independently fresh results 64 bytes; positive 4,096-byte array 4,120 bytes. Setup is excluded and measured results escape; provider/callback semantics have separate controls. The fixed genuine cost actor was frozen before the candidate build. These measurements do not establish a speedup, cold-process, cross-runtime or native WPF result. Timings are diagnostic only.

See [validation records](validation/array-extension/README.md) and [portable caller/probe sources](../validation/ArrayMarkupExtension). Existing compiler built-ins and Browser/native code are outside this change.

The [published-header source binding](validation/array-extension/records/published47-binding/README.md) and [independent combined validation](validation/combined-header-array/README.md) retain the final source continuity, original callers and complete XML checks.
