# PrintDialog

[Docs](../README.md) > [Controls](README.md) > PrintDialog

**In one line:** `PrintDialog` lets the user choose a printer and settings, then prints your content.

## Show the dialog and print

```xml
<StackPanel>
    <Button Content="Print" Click="OnPrint" />
    <StackPanel x:Name="Report">
        <TextBlock Text="Sales report" />
    </StackPanel>
</StackPanel>
```

```csharp
using System.Windows;
using System.Windows.Controls;

private void OnPrint(object sender, RoutedEventArgs e)
{
    var dialog = new PrintDialog();
    if (dialog.ShowDialog() == true)
    {
        dialog.PrintVisual(Report, "Sales report");
    }
}
```

`ShowDialog` returns `true` when the user chooses to print. `PrintVisual` prints one [visual](../graphics/drawings-and-visuals.md) on one page. Every control is a visual.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    show(["1. Call ShowDialog"]):::view
    choice{"What did the user choose?"}:::neutral
    print(["2. It returns true. Call PrintVisual or PrintDocument"]):::neutral
    cancel(["It returns false. Nothing changes"]):::neutral
    apply(["It returns false. The dialog keeps the new choices"]):::neutral
    show --> choice
    choice -->|"Print"| print
    choice -->|"Cancel"| cancel
    choice -->|"Apply, then close"| apply
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

`PrintDialog` is not a XAML element. Create it in C#.

> [!WARNING]
> **Watch out: no printer set up.** `PrintVisual` and `PrintDocument` then throw `ArgumentNullException`. Check that `dialog.PrintQueue` is not `null`.

## Print several pages

Pass a [paginator](../documents/paginators.md) to `PrintDocument`:

```csharp
dialog.PrintDocument(paginator, "Weekly report");
```

See [printing](../documents/printing.md) for how to get a paginator from a document.

## Let the user choose pages

```csharp
var dialog = new PrintDialog
{
    UserPageRangeEnabled = true,
    MinPage = 1,
    MaxPage = 20,
};

if (dialog.ShowDialog() == true && dialog.PageRangeSelection == PageRangeSelection.UserPages)
{
    var first = dialog.PageRange.PageFrom;
    var last = dialog.PageRange.PageTo;
}
```

> [!WARNING]
> **Watch out: page ranges are not applied for you.** The dialog only records the choice. Your paginator must print just those pages.

## Fit content to the page

`PrintableAreaWidth` and `PrintableAreaHeight` give the page size in device-independent units.

```csharp
using System.Windows;

Report.Measure(new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight));
Report.Arrange(new Rect(Report.DesiredSize));
```

These are the [measure and arrange](../fundamentals/layout.md) steps of layout.

> [!WARNING]
> **Watch out: the screen changes too.** Doing this to a control that is on screen moves it until the next layout.

## Members

| Member | What it does |
| --- | --- |
| `ShowDialog()` | Shows the dialog. |
| `PrintVisual(visual, description)` | Prints one visual on one page. |
| `PrintDocument(paginator, description)` | Prints every page of a paginator. |
| `UserPageRangeEnabled` | Lets the user type a page range. |
| `CurrentPageEnabled`, `SelectedPagesEnabled` | Offers "current page" or "selection". |
| `MinPage`, `MaxPage` | The page numbers allowed. |
| `PageRange`, `PageRangeSelection` | The pages the user chose. |
| `PrintQueue` | The chosen printer. |
| `PrintTicket` | The chosen settings, such as copies and paper size. |

## Know what each system shows

This applies to the `Portable` backend.

| System | Dialog |
| --- | --- |
| Windows | The Windows print dialog. |
| macOS | The macOS print panel. |
| Linux | A print window drawn by RPF. |

> [!IMPORTANT]
> **Limit: Linux and macOS need CUPS.** Printing there needs a CUPS (Common UNIX Printing System) server. It is the print service of those systems.

## Go deeper

See the [`PrintDialog` reference row](../reference/system-windows-controls.md). The printer types are in [System.Printing](../reference/system-printing.md).

### How it works

`PrintDialog` is a plain class. It has no dependency properties and no events. `ShowDialog` picks the first dialog that works:

1. A registered `IPrintDialogService`. RPF registers one on macOS.
2. On Windows, the system `PrintDlgEx` dialog.
3. A window that RPF builds from its own controls.

`ShowDialog` returns `true` only for Print. If the user picks Apply and closes, it returns `false`. Your dialog object still keeps the new choices. Cancel changes nothing.

`PrintVisual` and `PrintDocument` write XPS to `PrintQueue` with `PrintTicket`. The `description` becomes the job name.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `PageRangeSelection` | `PageRangeSelection` | `AllPages` |
| `PageRange` | `PageRange` | 0 to 0 |
| `UserPageRangeEnabled`, `SelectedPagesEnabled`, `CurrentPageEnabled` | `bool` | `false` |
| `MinPage` | `uint` | `1` |
| `MaxPage` | `uint` | `9999` |
| `PrintQueue` | `PrintQueue` | the default printer, or `null` |
| `PrintTicket` | `PrintTicket` | the user's ticket for the printer, else its defaults, else empty |
| `PrintableAreaWidth`, `PrintableAreaHeight` | `double` | read-only |

The printable size comes from the printer's capabilities. Without them, RPF uses the ticket's paper size and orientation. Without that, it uses Letter, 816 by 1056.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `ArgumentNullException` | `PrintVisual` or `PrintDocument` gets `null`, or `PrintQueue` is `null`. |
| `ArgumentException` | A `PageRange` page is less than 1. |
| `ArgumentException` | You set `MinPage` or `MaxPage` while its current value is 0. |
| `PrintQueueException` | The printable size is read and the printer cannot be asked. |
| `InvalidOperationException` | The macOS panel is shown off the main thread. |

A `PageRange` given backwards is turned around. Read `PageRange` only when `PageRangeSelection` is `UserPages`.

The first read of the width or height after a print asks the printer. Read both once and keep the values. After you change `PrintTicket`, one of the two can keep its old value.

The dialog that RPF draws accepts one page, or a range such as `1-5`, between `MinPage` and `MaxPage`. It also sets copies and collation.

### Threading

Call the class from the UI thread. It opens a modal window and reads your visuals.

### Extend or replace it

Set `RPF.Presentation.PresentationRuntime.PrintDialogService` to show your own dialog. Return `null` from `Show` to use the RPF window instead.

The `CUPS_SERVER` environment variable names the CUPS server on Linux and macOS. It takes a socket path, or a host and port. Without it, RPF looks for the local CUPS socket.

### Differences from WPF

- macOS uses its print panel. It offers no "current page" choice and no Apply.
- Linux uses RPF's window. Its Properties button lists the options the printer supports.
- With no CUPS server, Linux and macOS have no printers, so `PrintQueue` is `null`.

### Source

- `src/RPF.PresentationFramework/Controls/PrintDialog.cs` and `PrintDialogWindow.cs`
- `src/RPF.PresentationFramework/Printing/`
- `src/RPF.System.Printing/Spooling/`

## See also

- [Printing](../documents/printing.md)
- [Paginators](../documents/paginators.md)
- [File dialogs](file-dialogs.md)
