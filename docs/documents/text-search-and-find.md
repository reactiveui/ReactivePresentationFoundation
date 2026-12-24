# Find text in a document

[Docs](../README.md) > [Documents](README.md) > Find text in a document

**In one line:** the document viewers have a built-in toolbar that searches a long document.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    input(["1. Search in code: give a document and search text"]):::neutral
    begin(["2. Start at the beginning of the document"]):::neutral
    isText{"3. Is there text at this position?"}:::neutral
    contains{"4. Does this text hold the search text?"}:::neutral
    range(["5. Return the found TextRange"]):::view
    move{"Is there a next position?"}:::neutral
    none(["Return null: nothing found"]):::neutral
    input --> begin --> isText
    isText -->|"yes"| contains
    isText -->|"no"| move
    contains -->|"yes"| range
    contains -->|"no"| move
    move -->|"yes, move to it"| isText
    move -->|"no"| none
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Open the find toolbar

The user presses Ctrl+F while the [viewer](README.md) has focus. You can also open it in code.

```csharp
reader.Find();
```

`reader` is a `FlowDocumentReader`. `Find()` also exists on `FlowDocumentScrollViewer`, `FlowDocumentPageViewer` and `DocumentViewer`. `DocumentViewer` shows [fixed documents](fixed-documents-and-xps.md).

F3 searches again. Esc closes the toolbar. The toolbar has options to match case and whole words. It also has options for accents and for Arabic text.

## Turn find off

`FlowDocumentReader` has a property for it.

> [!IMPORTANT]
> **Limit: create the viewers in C#.** The portable XAML compiler does not accept them yet.

```csharp
using System.Windows.Controls;

var reader = new FlowDocumentReader { IsFindEnabled = false };
```

## Search in code

> [!IMPORTANT]
> **Limit: no search method.** RPF, like WPF, has no public method that searches a `FlowDocument`.

Walk the text with [`TextPointer`](rich-text-editing.md) positions.

```csharp
using System.Windows.Documents;

static TextRange? FindWord(FlowDocument document, string word)
{
    var position = document.ContentStart;

    while (position is not null)
    {
        if (position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
        {
            var text = position.GetTextInRun(LogicalDirection.Forward);
            var index = text.IndexOf(word, StringComparison.CurrentCultureIgnoreCase);
            if (index >= 0)
            {
                var start = position.GetPositionAtOffset(index);
                var end = start?.GetPositionAtOffset(word.Length);
                return start is null || end is null ? null : new TextRange(start, end);
            }
        }

        position = position.GetNextContextPosition(LogicalDirection.Forward);
    }

    return null;
}
```

The result is a [`TextRange`](rich-text-editing.md). Highlight it in an editor:

```csharp
if (FindWord(Editor.Document, "torch") is { } match)
{
    Editor.Selection.Select(match.Start, match.End);
    Editor.Focus();
}
```

`Editor` is a [`RichTextBox`](rich-text-editing.md).

> [!WARNING]
> **Watch out: this search misses split words.** It looks inside one [`Run`](flow-documents.md). A partly bold word spans two runs. Join neighboring runs if you need it.

## Limits

- The reading order of text on a fixed page can differ from WPF, so find results can differ.
- The toolbar belongs to the viewer. A `RichTextBox` has no find toolbar.

## Go deeper

The types are [`FlowDocumentReader` and `DocumentViewer`](../reference/system-windows-controls.md).

### How it works

1. The viewer creates the find toolbar when you first open it, and removes it on close.
2. A search starts from the selection and goes down, or up.
3. A match becomes the selection, and the viewer scrolls or turns to it.
4. With no match, a message box says the search reached the end. The search does not wrap around.

Matching uses the culture of the document's language. Case is ignored unless you ask to match it.

### Every option

| Toolbar option | Effect |
|---|---|
| Search direction | Shift+F3 searches up, F3 searches down |
| Match case | Compares upper and lower case |
| Match whole word | The match must have separators on both sides |
| Match diacritics | Accents must match |
| Match kashida, match alef hamza | Arabic letter forms must match |

`FlowDocumentReader.IsFindEnabled` is `true` by default. Setting it to `false` closes the toolbar.

### Exceptions and edge cases

An empty search text finds nothing. `Find` does nothing when the viewer has no document to search.

### Source

- `src/RPF.PresentationFramework/Controls/FindToolBarController.cs`
- `src/RPF.PresentationFramework/Documents/TextFindEngine.cs`
- `src/RPF.PresentationFramework/Documents/FixedTextContainer.Find.cs`

## See also

- [Edit rich text](rich-text-editing.md)
- [Flow documents](flow-documents.md)
