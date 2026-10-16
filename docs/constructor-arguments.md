# Constructor argument metadata

RPF supplies WPF's sealed `System.Windows.Markup.ConstructorArgumentAttribute` in System.Xaml. It identifies the constructor parameter represented by a property:

```csharp
using System.Windows.Markup;

public sealed class Example(int mode)
{
    [ConstructorArgument("mode")]
    public int Mode { get; } = mode;
}
```

Reflection and TypeDescriptor consumers can read `ArgumentName`, match it to a constructor parameter and reconstruct a value. The attribute applies once to a property and is not inherited onto an overriding declaration. An unchanged inherited property retains its original declaration's metadata; an override can declare replacement metadata. TypeDescriptor's component-model merging is tested separately from static attribute inheritance.

The public constructor and getter retain WPF's nullable-oblivious annotations and exact parameter name. RPF stores the supplied string reference unchanged, including null, empty and whitespace values. Those edge-case runtime policies have not been verified on native WPF. Metadata instances are immutable and have no dispatcher ownership or global cache.

This foundation validates metadata consumption through reflection and TypeDescriptor. End-to-end constructor-based XAML serialization remains separate parity work. See the [C# compatibility fixtures](../validation/ConstructorArguments/README.md) and [validation record](validation/constructor-argument-attribute/README.md).
