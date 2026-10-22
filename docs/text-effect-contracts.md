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

## Symbol ranges and resolved targets

`TextEffectResolver.Resolve` now traverses the symbol-based `TextPointer` contexts described in [symbol-based text pointers](symbol-text-pointers.md). Offsets count Run UTF-16 code units, element opening/closing tags, and embedded-object symbols; the FlowDocument root adds no tags. This is separate from the editor's UTF-16 projection and its synthesized CRLF/object placeholders.

Resolve validates `effect`, `startPosition`, and `endPosition` in that order, then rejects different documents or reversed ranges with `ArgumentException`. It walks the half-open range in document order, skips non-text contexts, and clones the supplied effect once for each selected contiguous Run text block. Each clone receives a document-start symbol distance in `PositionStart` and the selected text-symbol count in `PositionCount`, replacing the source effect's range values. The target is the text block's immediate parent. Empty or structural-only ranges produce no targets. Resolve leaves the source effect unchanged and returns targets without enabling them.

`TextEffectTarget` tests the exact effect instance in the element's current `TextEffects` collection. Enable creates a collection only when the current value is null, adds the instance when absent, and otherwise returns. Disable removes only the first identical entry. Replacing the collection changes enabled state; duplicate references can leave a target enabled after one Disable. Frozen collections are not copied automatically: operations that require mutation throw through the collection, while already-present Enable and absent Disable remain no-ops.

Pointers retain live Run and element anchors across supported edits, but the runtime remains scoped: detached elements are unsupported, full Unicode shaping/caret behavior and WPF forced layout revalidation are absent, and complex arbitrary tree edits are not a complete WPF text-container implementation. This work makes no claim of full WPF parity. Runtime validation of the new pointer/resolver behavior is pending; the implementation descriptions above are based on source inspection.
