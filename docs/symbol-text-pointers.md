# Symbol-based text pointers

`TextPointer` identifies a live boundary in a `FlowDocument` symbol sequence. Its public comparison, distance, and offset-navigation operations use symbols, not the editor's flattened text offsets. This implementation supplies structural positions needed by text-effect resolution; it does not establish full WPF text-container parity. The Linux validation run passed 27 focused pointer, editing, anchor and layout tests, plus the affected editor/document regressions. See the [validation record](validation/symbol-text-pointers-2026-10-22/README.md).

## Symbols and boundaries

`TextSymbolSnapshot` captures the document tree, immediate containing scope at every boundary, element boundaries, and Run text. Each UTF-16 code unit in a Run contributes one text symbol. Each attached text element contributes one opening and one closing symbol, including empty Runs and formatting Spans. An `InlineUIContainer` with a child also contributes one embedded-element symbol. The `FlowDocument` root contributes no opening or closing tags: its content boundaries are the container boundaries.

For a document containing a Paragraph containing `Run("ab")`, the sequence is:

```text
<Paragraph> <Run> a b </Run> </Paragraph>
0           1     2 3 4      5            6   boundary offsets
```

The Run's `ElementStart`, `ContentStart`, `ContentEnd`, and `ElementEnd` are therefore 1, 2, 4, and 5. The document's content start and end are 0 and 6. `GetOffsetToPosition` measures signed symbol distance; `GetPositionAtOffset` can visit structural boundaries and returns null beyond the container. A surrogate pair occupies two symbols even when insertion navigation treats it as one text element.

`GetPointerContext` distinguishes text, element starts, element ends, embedded elements, and the absence of adjacent content. `GetNextContextPosition` crosses a whole contiguous text block or one structural/object symbol. `GetTextInRun` and `GetTextRunLength` expose adjacent Run text only, excluding structural symbols. `Parent` reports the immediate containing scope; `Paragraph` searches its ancestors.

## Live positions and edits

Pointers retain their previous immutable snapshot and synchronize against the document's current snapshot when read. Surviving Run identity and a Run-relative boundary preserve positions when surrounding content changes. Precise Run replacements map affected boundaries using `LogicalDirection`: backward gravity retains the replacement's beginning, and forward gravity follows its end. Surviving adjacent element identities preserve structural anchors. When the anchor disappears, a common-prefix/common-suffix replacement mapping collapses or shifts the position and clamps it to the new container.

The editing partial supports Run text insertion/deletion, inline line-break insertion, and paragraph splitting through supported inline ancestors. These operations retain the flow tree rather than rebuilding it from flattened text. Paragraph splitting rejects a Hyperlink ancestor. These supported paths and the fallback anchor mapping are not a complete implementation of arbitrary WPF text-container edits.

## Separate editor projection

`TextSymbolSnapshot` also records an explicit UTF-16 editor projection. Run code units each contribute one projected unit; Paragraph and LineBreak closing symbols project to CRLF, and inline objects project to one unit (including an empty `InlineUIContainer` placeholder). Structural formatting tags otherwise contribute no projected text. Synthetic CRLF and object placeholders are not Run text blocks for effect resolution.

Internal `TextPointer.FromTextOffset` and `Utf16Offset` bridge this projection for editor and layout integration. Multiple structural boundaries can share one editor offset, so conversion uses logical direction to choose a side; the projection is not a one-to-one round trip. Editor offsets must not be passed directly as public symbol distances.

## Insertion and layout limits

Insertion navigation uses per-Run `StringInfo.ParseCombiningCharacters` boundaries and supported structural insertion positions, with normalization across mergeable formatting edges. It does not provide full Unicode shaping or WPF caret behavior across arbitrary script and formatting boundaries.

Layout methods delegate through the document's `RichTextBox` formatting owner and the editor projection. `HasValidLayout` reports current arranged geometry; character rectangles are empty without the required layout. WPF-style forced layout revalidation is absent.

Detached text elements are unsupported: obtaining their pointers requires an attached document. Complex arbitrary tree edits do not constitute a complete WPF `TextContainer`. Renderer application of text effects remains outside this pointer/resolver work. See [text-effect contracts](text-effect-contracts.md) and the [resolution prerequisite status](validation/text-imaging-parity-2026-10-22/text-effect-resolution-prerequisites.md).
