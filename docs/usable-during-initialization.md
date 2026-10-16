# UsableDuringInitializationAttribute

RPF supplies `System.Windows.Markup.UsableDuringInitializationAttribute` in `System.Xaml`, with the canonical sealed class, constructor and readonly capability:

```csharp
using System.Windows.Markup;

[UsableDuringInitialization(true)]
public class InitializableItem
{
}

[UsableDuringInitialization(false)]
public sealed class CompletedItem : InitializableItem
{
}
```

The attribute applies once to a class. Its metadata is inherited unless a derived class supplies a replacement. `new UsableDuringInitializationAttribute(usable: true).Usable` returns the supplied boolean; the object has no dispatcher ownership or mutable state. Ordinary reflection and `TypeDescriptor` expose effective inherited or replaced metadata.

The canonical type is legitimately sealed in WPF. RPF preserves that restriction. Existing WPF source using the attribute needs no call-site migration.

This delivery is the metadata prerequisite. It does not attach the attribute to ResourceDictionary, implement that dictionary's initialization/URI interfaces, or establish XAML schema/object-writer behavior. Those producers require separate integration and behavioral checks.

[Validation receipts](validation/usable-initialization/README.md) record exact public-reference metadata, unchanged existing System.Xaml bodies/fields, genuine and actual SDK callers, compiler usage negatives and 2,223 composed Linux tests. Construction measures 24 B for either capability and a retained getter 0 B on the available runtime. Ordinary reflection materializes usage metadata at 600 B per call in this fixture; no global cache was added to hide that cost. The same unchanged retained ConstructorArgumentAttribute actor measures 24 B construction/0 B getter before and after. These are managed allocation observations, not native WPF speed comparisons. Windows and macOS runtime verification remains pending.
