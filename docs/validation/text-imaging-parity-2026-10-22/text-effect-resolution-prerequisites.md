# TextEffectResolver and TextEffectTarget investigation

No product source or tests are staged. Exact WPF resolution cannot be implemented on the current flattened position model without first changing its text-container semantics.

## Required public API

The canonical reference at `docs/validation/return-carrier-2026-10-18/Guidance/PresentationFramework.ref.cs.txt:10629` declares:

- `public static class TextEffectResolver` with `public static TextEffectTarget[] Resolve(TextPointer startPosition, TextPointer endPosition, TextEffect effect)`.
- Nonsealed `public class TextEffectTarget`, no public constructor, get-only `DependencyObject Element`, `bool IsEnabled`, and `TextEffect TextEffect`, plus `void Enable()` and `void Disable()`.

The reference's internal parameterless constructor is a reference-assembly artifact; official implementation has an internal `(DependencyObject element, TextEffect effect)` constructor. It null-checks both arguments.

## Official implementation evidence

- [dotnet/wpf TextEffectResolver.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEffectResolver.cs), lines 33–103: first null-checks `effect`, then validates the position pair. It traverses actual text-pointer contexts, skips all non-character symbols, clones the supplied effect once per continuous character block, targets each block's immediate parent, sets `PositionStart` to the text-container start's symbol distance, and sets `PositionCount` to the selected character block's symbol distance. Resolve returns targets without enabling them and leaves the source effect unchanged.
- [dotnet/wpf ValidationHelper.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ValidationHelper.cs), lines 48–59: null-checks `startPosition`, then `endPosition`; different containers or reversed positions cause `ArgumentException` without an explicit parameter name.
- `TextEffectResolver.cs`, lines 144–203: enabled state comes from reference identity in the owner's current effects collection. Enable creates/assigns a collection only when null, returns if the exact instance is present, otherwise adds it. Disable removes only the first identical entry. Collection replacement and duplicate entries therefore matter. Frozen collections are not cloned: operations needing Add/Remove throw through the collection; existing/absent no-op cases return before mutation. This is required behavior, not a reason to make collections mutable automatically.

## Concrete current-model blockers

- `src/RPF.PresentationFramework/Documents/TextPointer.cs:7` documents UTF-16 offsets. The pointer stores only `(FlowDocument Document, int Offset, LogicalDirection)` and computes comparisons/distance using flattened `CurrentOffset`. It has no structural symbol position, containing text-container abstraction, context traversal, or immediate-parent lookup.
- `src/RPF.PresentationFramework/Documents/TextElement.cs:134` obtains its content boundaries from flattened segment offsets. Lines 140 and 143 alias `ElementStart` to `ContentStart` and `ElementEnd` to `ContentEnd`; opening and closing element edges have already been discarded.
- `src/RPF.PresentationFramework/Documents/FlowDocument.cs:220` (`GetElementPointer`) derives positions from descendant text segments. `GetSegments` and `AppendBlocks`/`AppendInlines` flatten Run text, synthesize paragraph and LineBreak CRLF text, emit an object replacement character for InlineUIContainer, and omit Span boundaries. These synthetic characters are not WPF character-symbol blocks.
- Consequently, a resolver over segments would expose flattened offsets as `TextEffect.PositionStart`, lose WPF structural indexes and boundary identity, and risk treating synthesized text as resolvable characters. A Run-only implementation would be an approximation expressly excluded from this task. No such implementation or placeholder is staged.

## Minimal prerequisites for a future exact implementation

1. A symbol-aware text container with element-start/element-end, character, and embedded-element positions, supporting actual parent scopes and stable boundary identity, including empty elements and nested spans.
2. TextPointer positions backed by that container, with WPF-compatible symbol-based comparison/distance and forward pointer-context navigation. Preserve existing editor UTF-16 operations through explicit conversions rather than silently changing their meaning.
3. Distinct TextElement element/content boundaries and correct FlowDocument container boundaries; paragraph/LineBreak/object symbols must remain structural rather than flattened character blocks.
4. Tests exercising nested and adjacent Runs, empty elements, structural-only ranges, embedded elements, paragraph/line breaks, cross-container/reversed/null guards, copied effect ranges, source immutability, and reference-based enable/disable/frozen/duplicate behavior.

After those prerequisites, the target wrapper itself is straightforward, but shipping it alone would leave it without its public producer and would create an incomplete feature.
