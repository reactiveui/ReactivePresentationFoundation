# TypeExtension

RPF provides the open `System.Windows.Markup.TypeExtension` class in System.Xaml, including its three constructors, mutable `Type`/`TypeName` properties, overridable `ProvideValue`, nullable source contract and runtime descriptor converter. Ordinary WPF callers retain the same source and public API.

```csharp
using System.Windows.Markup;

var direct = new TypeExtension(typeof(Customer));
Type customerType = (Type)direct.ProvideValue(null);

// A caller-owned IServiceProvider can supply IXamlTypeResolver for runtime names.
var named = new TypeExtension("models:Customer");
Type resolved = (Type)named.ProvideValue(services);
```

Assigning `Type` clears `TypeName`; assigning `TypeName` clears the cached `Type`. A successful name resolution populates `Type` and retains the current name. Repeated `ProvideValue` calls then return the cached type without retaining or invoking the provider. Supplying a direct or cached type also permits a null service provider. Reentrant service/resolver callbacks follow the observed WPF outer-call publication behavior; the class does not add a generation counter or retry loop.

The runtime converter is discovered through `TypeDescriptor`. It adds `InstanceDescriptor` output for the base public `TypeExtension(Type)` constructor, using the current `Type` value. This includes a null argument for an unresolved/default state; RPF reproduces that observed descriptor rather than selecting a string constructor or resolving the name during serialization. Other conversions use the existing BCL TypeConverter behavior. The `Type` and `TypeName` property converters remain the ordinary BCL converters.

Applications using a custom AssemblyLoadContext should enter that actual assembly owner's contextual-reflection scope when resolving attributed converters. Official managed-runtime observations returned a BCL fallback in the isolated plain context and the attributed converter in the corresponding owner context. The default application test runner exercises ordinary discovery separately. This boundary is about runtime discovery and does not require WPF application source to change during an ordinary SDK migration.

The public reference facade omits two runtime attributes on TypeExtension and one on its MarkupExtension base. RPF includes the independently observed TypeConverterAttribute and legacy TypeForwardedFrom identities. Reference-declared signatures, slots, other attributes and all eight nullable positions match exactly; whole-class attribute equality to that reference facade is deliberately reported false. The additional converter is internal and adds no public API type.

Validation uses 43 finite class-policy observations, 40 public converter observations and eight public discovery controls from the verified official managed System.Xaml runtime. No Microsoft implementation bodies, private converter constructors or private fields were inspected. RPF tests cover those policies plus real service callbacks, synchronized physical-thread handoff, retained/released provider and descriptor graphs, and public class/property descriptor consumers. Original genuine-reference binaries and the same physical source compiled through the RPF SDK exercise the public contract.

An early descriptor fixture inferred that the converter must be the BCL fallback. Its original source and the resulting negative observations remain preserved as historical policy evidence. The five other original entry points pass unchanged for both genuine and SDK actors; a separate unchanged genuine/SDK supplemental contract checks the verified runtime attributes and descriptors in an explicit owner context. The historical assertion is not reported as an ABI failure or silently changed into a passing test.

On the available Linux .NET10.0.12 host, constructors allocate 32 B and warmed direct/cached/reset-and-resolve operations allocate 0 B per call in the fixed actor. Warm contextual converter discovery and string conversion allocate 0 B; construction descriptors allocate 136 B. A separate object allocation control measures 24 B. These are synchronous managed allocation measurements, with warmup and actual service counters; diagnostic CPU samples do not establish a speed ranking against WPF.

The implementation retains two instance references and caches a successfully resolved type. It retains no provider; its converter retains no extension instances and caches only the fixed public constructor metadata. This section supplies the runtime class/service consumer; it does not claim a general XamlReader/schema-writer implementation or replace the compiler's existing x:Type handling. Managed Linux observations do not certify native Windows or macOS behavior, which remains subject to later platform validation.
