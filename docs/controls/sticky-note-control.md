# StickyNoteControl

[Docs](../README.md) > [Controls](README.md) > StickyNoteControl

**In one line:** A `StickyNoteControl` is a small note that a reader attaches to text in a document.

The reader adds it to a [document viewer](document-viewers.md). The note holds typed text or handwriting. An annotation is a note or highlight that is stored apart from the document.

> [!NOTE]
> **You do not create this control yourself.** The annotation service creates it.

## Let the reader add notes

> [!IMPORTANT]
> **Limit: create the document viewer in C#.** The portable XAML compiler does not accept the document viewers yet.

In this example, `CommandTarget` is the element the command acts on. `CommandParameter` is the author name.

```csharp
using System.IO;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;

public partial class MainWindow : Window
{
    private readonly FlowDocumentScrollViewer _viewer;
    private FileStream? _notesFile;
    private AnnotationService? _notes;

    public MainWindow()
    {
        InitializeComponent();
        _viewer = new FlowDocumentScrollViewer
        {
            Document = new FlowDocument(new Paragraph(new Run("Select some words, then press Add note."))),
        };

        var addNote = new Button
        {
            Content = "Add note",
            Command = AnnotationService.CreateTextStickyNoteCommand,
            CommandTarget = _viewer,
            CommandParameter = "Sam",
        };

        var panel = new DockPanel();
        DockPanel.SetDock(addNote, Dock.Top);
        panel.Children.Add(addNote);
        panel.Children.Add(_viewer);
        Content = panel;

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _notesFile = new FileStream("notes.xml", FileMode.OpenOrCreate, FileAccess.ReadWrite);
        _notes = new AnnotationService(_viewer);
        _notes.Enable(new XmlStreamStore(_notesFile));
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _notes?.Store?.Flush();
        _notes?.Disable();
        _notesFile?.Dispose();
    }
}
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    select(["1. The reader selects text and presses Add note"]):::neutral
    service["2. AnnotationService creates the annotation"]:::neutral
    note["3. A StickyNoteControl appears over the viewer"]:::view
    flush(["4. Flush writes the notes to the store"]):::neutral
    select --> service --> note --> flush
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

The service needs a store, which is where the notes are saved. Here the store is an XML file. `Flush` writes the notes to the file.

## Choose the note commands

| Command on `AnnotationService` | Result |
| --- | --- |
| `CreateTextStickyNoteCommand` | A typed note. |
| `CreateInkStickyNoteCommand` | A handwritten note. |
| `CreateHighlightCommand` | A highlight with no note. |
| `DeleteStickyNotesCommand` | Removes notes in the selection. |
| `ClearHighlightsCommand` | Removes highlights in the selection. |

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Author` | Who wrote the note. |
| `IsExpanded` | Shows the note open or as an icon. |
| `IsActive` | `true` while the reader works in the note. |
| `StickyNoteType` | Text or ink. |
| `CaptionFontFamily`, `CaptionFontSize` | The title style. |
| `PenWidth` | The pen size of an ink note. |

To change how every note looks, write a style with `TargetType` set to `StickyNoteControl`. See [styles and triggers](../fundamentals/styles-and-triggers.md).

## Observe a note reactively

A note has `ObserveIsExpanded()`, `ObserveIsActive()` and `ObserveAuthor()`.

You do not create the note, so you must find it first. Search the [visual tree](../fundamentals/trees.md).

## Decide whether to use annotations

WPF annotations were made for marking up documents and are rarely used today. RPF supports them because WPF has them.

> [!TIP]
> New apps usually **keep notes in their own data** and show them beside the content.

```xml
<DockPanel>
    <ListBox DockPanel.Dock="Right" Width="200" ItemsSource="{Binding Notes}" />
    <TextBox Text="{Binding Article, Mode=OneWay}" IsReadOnly="True" TextWrapping="Wrap" />
</DockPanel>
```

`Notes` and `Article` are properties on your view model. See [collections](../data/collections.md).

## Go deeper

See the [reference row](../reference/system-windows-controls.md) for `StickyNoteControl`.

### How it works

The annotation service creates the control for each text or ink note. It places the control in the adorner layer of the viewer.

A text note edits a `RichTextBox`. An ink note draws on an `InkCanvas`. Each change to the text is written back to the annotation at once.

The note saves its place and size when a title or resize drag ends. Text is stored as XAML in Base64 form. A drag cannot push the whole title off the page.

### Every option

| Property | Type | Default | Effect |
| --- | --- | --- | --- |
| `IsExpanded` | `bool` | `true` | Open note or icon. |
| `IsActive` | `bool`, read-only | `false` | Focus is in the note, or the selection overlaps its anchor. |
| `IsMouseOverAnchor` | `bool`, read-only | `false` | The pointer is over the anchor text. |
| `Author` | `string`, read-only | empty | The annotation's authors, joined by the list separator. |
| `StickyNoteType` | `StickyNoteType`, read-only | `Text` | Text or ink. |
| `CaptionFontFamily`, `CaptionFontSize`, `CaptionFontStretch`, `CaptionFontStyle`, `CaptionFontWeight` | font types | System message font | The title style. |
| `PenWidth` | `double` | Ink default width | Ink pen size. |
| `AnchorInfo` | `IAnchorInfo?` | `null` | The attached anchor. |

The control has two commands. `DeleteNoteCommand` deletes the note from its store. `InkCommand` sets the ink editing mode from its parameter.

Font and `Foreground` values go to the text editor. `Foreground` also sets the ink color.

### Keyboard and focus

The control is not a tab stop. Focus moves to the text or ink inside an expanded note. Expanding a note brings it to the front and focuses it. Collapsing it gives up focus and sends it behind other notes.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `InkCommand` on a text note | `InvalidOperationException`. |
| A template with no matching content part | `InvalidOperationException`. |
| A second annotation attached to one note | `InvalidOperationException`. |
| An annotation that holds both ink and text | `ArgumentException`. |
| A saved note that is too large | `InvalidOperationException`. |

### Extend or replace it

A custom template must use these names.

| Part | Type |
| --- | --- |
| `PART_ContentControl` | `RichTextBox` for text, `InkCanvas` for ink. Required. |
| `PART_TitleThumb`, `PART_ResizeBottomRightThumb` | `Thumb`, to move and resize. |
| `PART_CloseButton`, `PART_IconButton` | `Button`, to collapse and expand. |
| `PART_CopyMenuItem`, `PART_PasteMenuItem`, `PART_DeleteMenuItem`, `PART_InkMenuItem`, `PART_SelectMenuItem`, `PART_EraseMenuItem` | Context menu entries. |

The default style comes from `PresentationUIStyleResources`, under the key `StickyNoteControlStyleKey`.

### Source

- `src/RPF.PresentationFramework/Controls/StickyNoteControl.cs` and its `StickyNoteControl.*.cs` files
- `src/RPF.PresentationFramework/Controls/StickyNote/`
- `src/RPF.PresentationFramework/Controls/PresentationUIResources.StickyNote.cs`

## See also

- [Annotations](../documents/annotations.md)
- [Document viewers](document-viewers.md)
