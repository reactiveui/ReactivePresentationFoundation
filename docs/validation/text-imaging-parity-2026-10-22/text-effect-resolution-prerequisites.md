# TextEffectResolver and TextEffectTarget prerequisite status

The former flattened-position blocker has been addressed by symbol-based pointers and an explicit separate editor projection. `TextEffectResolver` and `TextEffectTarget` are implemented against those symbol contexts. The focused Linux tests pass; this document does not claim full WPF parity.

## Required public API

The canonical reference at `docs/validation/return-carrier-2026-10-18/Guidance/PresentationFramework.ref.cs.txt:10629` declares:

- `public static class TextEffectResolver` with `public static TextEffectTarget[] Resolve(TextPointer startPosition, TextPointer endPosition, TextEffect effect)`.
- Nonsealed `public class TextEffectTarget`, no public constructor, get-only `DependencyObject Element`, `bool IsEnabled`, and `TextEffect TextEffect`, plus `void Enable()` and `void Disable()`.

The reference's internal parameterless constructor is a reference-assembly artifact; the implementation uses an internal `(DependencyObject element, TextEffect effect)` constructor and null-checks both arguments.

## Implementation evidence and current behavior

The [official resolver implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEffectResolver.cs) and [position-pair validation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ValidationHelper.cs) supplied the behavioral reference for this implementation.

`TextSymbolSnapshot` captures Run UTF-16 code units, distinct element-start/element-end symbols, embedded-child symbols, and immediate parent scopes. Empty elements and nested Spans retain structural boundaries. The FlowDocument root has no enclosing symbols. `TextElement` exposes distinct element/content edges, and document boundaries span the root's content.

`TextPointer` comparison, distance, offset navigation, and context traversal use symbol positions. The snapshot's separate editor UTF-16 projection preserves synthesized Paragraph/LineBreak CRLF and inline-object placeholders through explicit conversions; these are not character blocks exposed to the resolver. Live pointers retain surviving Run-relative or adjacent-element anchors, map precise Run replacements using logical gravity, and use a replacement-interval fallback when an anchor disappears. See [symbol-based text pointers](../../symbol-text-pointers.md) for the coordinate model and editing scope.

Resolve null-checks `effect`, then `startPosition`, then `endPosition`. Different documents or reversed positions cause `ArgumentException`. It traverses the half-open range, skips non-text contexts, and clones the supplied effect once per selected contiguous character block. Each target receives that block's immediate parent and a clone whose `PositionStart` is the document-start symbol distance and whose `PositionCount` is the selected text-symbol distance. Targets are returned disabled; the source effect is unchanged.

Enabled state uses reference identity in the owner's current effects collection. Enable creates/assigns a collection only when null, returns if the exact instance is present, and otherwise adds it. Disable removes only the first identical entry. Collection replacement and duplicate entries affect enabled state. Frozen collections are not cloned: required Add/Remove operations throw through the collection; existing/absent no-op cases return before mutation.

## Remaining runtime limits

- Detached text elements do not have a supported independent pointer container; pointer access requires attachment to a FlowDocument.
- Insertion navigation uses per-Run text-element boundaries and supported structural positions. Full Unicode shaping and WPF caret behavior, including arbitrary cross-formatting/script boundaries, are absent.
- Layout methods use current RichTextBox arranged geometry through the editor projection. WPF forced layout revalidation is absent.
- Supported Run edits and inline/paragraph splits retain the tree, but complex arbitrary tree edits and fallback anchor mapping do not implement a complete WPF `TextContainer`.
- Renderer application of text effects and unrelated owner API/inheritance gaps remain outside this change.

## Scoped validation

The net10.0 presentation test project builds with zero warnings and errors. All 156 selected tests pass on Linux: 27 pointer/edit/anchor/layout tests, 114 rich-text/editor/codec tests, nine FlowDocument tests, three selection tests and three resolver/target tests. The metadata comparison has no missing or extra accessible declarations for the six selected pointer/effect types. See the [validation record](../symbol-text-pointers-2026-10-22/README.md) for scope and receipts. These checks do not establish full renderer or arbitrary text-container behavior.
