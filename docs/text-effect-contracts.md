# Text effect resources

`System.Windows.Media.TextEffect` describes a range of text positions with optional foreground, transform and clip resources. The managed resource uses WPF dependency-property defaults, validation, typed cloning and freezing. The resource API does not itself apply effects to renderer text runs.

PositionStart and PositionCount default to zero and individually accept every nonnegative integer. Neither property clamps a range to text length nor rejects a sum that would overflow. Negative property assignments fail dependency-property validation with ArgumentException. The constructor checks a negative positionCount first with ArgumentOutOfRangeException; a negative positionStart reaches dependency-property validation instead. All three child resources default to null and participate in the Freezable graph.

The [official constructor](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/TextEffect.cs) and [generated resource](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/TextEffect.cs) guide the behavior. `TextEffectTests` checks range boundaries, null resources, child freezing and independent clones. SDK/settings-only migration remains unchanged.

## Effect collections

`TextEffectCollection` supplies the canonical generic and nongeneric list contracts and nested Enumerator. It owns its Freezable children, tracks duplicate references separately and detaches ownership after the last occurrence is removed. Mutable copies clone every slot independently; frozen copies may retain frozen children. Structural edits invalidate enumeration, while edits to child resources preserve it.

The internal frozen empty collection serves as a prototype for owner defaults. Generic and nongeneric null/type validation retain their distinct exception contracts. `TextEffectCollectionTests` checks graph copies, freeze, duplicates, array validation, constructor guards and versioned enumeration against the [official generated collection](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/TextEffectCollection.cs).

The collection declares WPF's Localizability attribute with category None and readability Unreadable. A focused reflection test protects that tooling metadata, which is outside the generic declaration probe's scope.

## Framework owners

TextElement, TextBlock and FlowDocument expose the canonical TextEffects dependency-property field and CLR property. They share the same dependency-property identity, with render-only framework metadata. Effects do not inherit into child text elements. Each owner receives its own mutable default collection; the public metadata default remains a shared frozen empty prototype. Explicit null is accepted, and clearing the local value restores a fresh default.

Registration preserves default-factory state when copying supplied metadata into global registration metadata. This matters for unrelated added owners such as TextBlock: copying only DefaultValue would expose the immutable prototype instead of an independent mutable collection. Unspecified added-owner and override metadata preserve the factory; explicit null replaces it. Owner and metadata regression tests cover those paths and document change notifications.

These are scoped member additions. The existing owner classes still have unrelated WPF API gaps; in particular, this work does not repair FlowDocument's inheritance or implement renderer text effects.
