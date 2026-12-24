# Controls

[Docs](../README.md) > Controls

A control is an element the user can see and use, such as a button or a text box. You put controls inside a window to build your app. RPF keeps the WPF names, mostly in the `System.Windows.Controls` namespace.

> [!NOTE]
> **These pages use terms without explaining them.** Read [core concepts](../core-concepts.md) first.

Each page shows the smallest working example first, then common tasks.

> [!IMPORTANT]
> **Limit: some controls need C#.** The portable XAML compiler does not accept them yet. Their pages say so.

## Where to start

1. [Window](window.md): the frame that holds everything else.
2. [Grid](grid.md) and [StackPanel](stack-panel.md): place things on the screen.
3. [TextBlock](text-block.md), [TextBox](text-box.md) and [Button](button.md): show text, take input and respond to clicks.
4. [ListBox](list-box.md): show a list from your data.

Read the other pages when you need them.

## How the pieces fit

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Window(["Window"]):::view -->|"holds one"| Panel(["Layout panel"]):::view
    Panel -->|"arranges many"| Controls(["Controls"]):::view
    Controls -->|"a list uses"| Items(["Item containers"]):::view
    Items -->|"arranged by"| ItemPanel(["A panel, often virtualizing"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
```

## Layout panels

| Page | What it covers |
| --- | --- |
| [Grid](grid.md) | Rows and columns. |
| [GridSplitter](grid-splitter.md) | A bar that resizes rows or columns. |
| [UniformGrid](uniform-grid.md) | A grid where every cell is the same size. |
| [StackPanel](stack-panel.md) | Elements in one column or row. |
| [WrapPanel](wrap-panel.md) | A row that starts a new line when full. |
| [DockPanel](dock-panel.md) | Elements attached to the edges. |
| [Canvas](canvas.md) | Exact positions that you choose. |
| [VirtualizingStackPanel](virtualizing-stack-panel.md) | A stack panel that creates only visible items. |

## Containers and windows

| Page | What it covers |
| --- | --- |
| [Window](window.md) | The frame with a title bar that holds your content. |
| [Frame and Page](frame-and-page.md) | Moving between screens of content. |
| [ContentControl](content-control.md) | Controls that show one piece of content. |
| [Border](border.md) | A line and background around one element. |
| [GroupBox](group-box.md) | A titled box around related controls. |
| [Expander](expander.md) | Content that opens and closes under a header. |
| [TabControl](tab-control.md) | Several pages that share one space. |
| [Headered controls](headered-controls.md) | Controls with a title as well as content. |
| [ScrollViewer](scroll-viewer.md) | Scrolling content that does not fit. |
| [Viewbox](viewbox.md) | Scaling content to fill a space. |
| [Popup](popup.md) | Content that floats on top of the window. |
| [ToolTip](tool-tip.md) | A hint that appears under the pointer. |

## Buttons

| Page | What it covers |
| --- | --- |
| [Button](button.md) | Running an action when the user presses. |
| [RepeatButton](repeat-button.md) | A button that repeats while held down. |
| [ToggleButton](toggle-button.md) | A button that stays pressed. |
| [CheckBox](check-box.md) | One choice that is on or off. |
| [RadioButton](radio-button.md) | One choice from a group. |
| [Hyperlink](hyperlink.md) | Clickable text, like a web link. |

## Text

| Page | What it covers |
| --- | --- |
| [TextBlock](text-block.md) | Text the user reads. |
| [TextBox](text-box.md) | Plain text the user types. |
| [PasswordBox](password-box.md) | Secret text. |
| [RichTextBox](rich-text-box.md) | Editing text with formatting. |
| [Label](label.md) | A caption for another control. |
| [AccessText](access-text.md) | Text with a keyboard shortcut letter. |
| [Document viewers](document-viewers.md) | Reading long documents. |
| [StickyNoteControl](sticky-note-control.md) | Notes attached to document text. |

## Values and dates

| Page | What it covers |
| --- | --- |
| [Slider](slider.md) | Picking a number by dragging. |
| [ProgressBar](progress-bar.md) | How much of a task is done. |
| [ScrollBar](scroll-bar.md) | A draggable handle over a number range. |
| [Thumb](thumb.md) | A draggable handle for your own controls. |
| [Calendar](calendar.md) | A month view for picking dates. |
| [DatePicker](date-picker.md) | A date box with a drop-down calendar. |

## Lists and data

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Nest(["Items inside items?"]) -->|"yes"| Tree(["TreeView"]):::view
    Nest -->|"no"| Columns(["Columns?"])
    Columns -->|"yes, to edit or sort"| Grid(["DataGrid"]):::view
    Columns -->|"yes, to read"| ListView(["ListView"]):::view
    Columns -->|"no"| Pick(["User picks an item?"])
    Pick -->|"no"| Items(["ItemsControl"]):::view
    Pick -->|"yes, from a drop-down"| Combo(["ComboBox"]):::view
    Pick -->|"yes, from an open list"| ListBox(["ListBox"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
```

| Page | What it covers |
| --- | --- |
| [ItemsControl](items-control.md) | The shared base of list controls. |
| [Selection](selector.md) | Selection rules that list controls share. |
| [ListBox](list-box.md) | A list where the user picks items. |
| [ComboBox](combo-box.md) | A drop-down list. |
| [ListView](list-view.md) | A list shown in columns. |
| [DataGrid](data-grid.md) | An editable table. |
| [TreeView](tree-view.md) | Items that contain other items. |
| [UI virtualization](virtualization.md) | Keeping long lists quick. |

## Menus and bars

| Page | What it covers |
| --- | --- |
| [Menu](menu.md) | The command menu at the top of a window. |
| [ContextMenu](context-menu.md) | The right-click menu. |
| [ToolBar](tool-bar.md) | A strip of buttons for common actions. |
| [StatusBar](status-bar.md) | A strip of short facts. |
| [Ribbon](ribbon.md) | A tabbed tool bar, from a separate package. |
| [Separator](separator.md) | A line between groups of items. |

## Media and drawing

| Page | What it covers |
| --- | --- |
| [Image](image.md) | Showing a picture. |
| [MediaElement](media-element.md) | Playing video and sound. |
| [InkCanvas](ink-canvas.md) | Drawing with a mouse, finger or pen. |
| [Viewport3D](viewport-3d.md) | Showing a 3D scene. |
| [WebBrowser](web-browser.md) | Showing web pages. |

For shapes, brushes and animation, see the [graphics pages](../graphics/README.md).

## Dialogs

| Page | What it covers |
| --- | --- |
| [MessageBox](message-box.md) | A short message with buttons. |
| [File dialogs](file-dialogs.md) | Picking a file or folder. |
| [PrintDialog](print-dialog.md) | Choosing a printer and printing. |

## Building your own

| Page | What it covers |
| --- | --- |
| [UserControl](user-control.md) | A new control made from existing controls. |
| [Custom controls](custom-controls.md) | A control whose look others can replace. |
| [Adorners](adorners.md) | Drawing on top of an element. |

## See also

- [Core concepts](../core-concepts.md)
- [Layout](../fundamentals/layout.md)
- [Data binding](../data/data-binding.md)
- [Documentation home](../README.md)
