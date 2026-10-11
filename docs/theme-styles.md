# Theme styles

WPF gives every built-in control its look from the theme dictionary of the current system theme: a `Style` per control type, keyed by the
control's `DefaultStyleKey`, with a `ControlTemplate` and triggers. RPF finds and applies these theme styles the same way. The
dictionaries are built in C# instead of being loaded from BAML.

## Design

- **Where the dictionaries live.** As in WPF, each theme assembly holds its theme dictionary. For example, `PresentationFramework.Aero2`
  holds `themes/aero2.normalcolor`. The dictionary is built in C# under `Themes/Aero2/`, with one file per control family. Every family
  adds its resources to one `ResourceDictionary`, using the keys of `Aero2.NormalColor.xaml`: `typeof(Button)`, the dictionary's private
  one-character string keys, and `SystemParameters.FocusVisualStyleKey`. This keeps the theme code next to the chrome classes it uses,
  and it keeps PresentationFramework free of any one theme, as in WPF.
- **How PresentationFramework finds a dictionary without reflection over unknown types.** `System.Windows.SystemResources` is a port of
  WPF's `SystemResources`. It provides `FindThemeStyle` with its per-key cache, `FindResourceInternal` with the resource cache, and a
  `ResourceDictionaries` slot per assembly that records the theme location and the generic location. Where WPF loads a BAML resource,
  RPF uses a factory that the holding assembly registers with `SystemResources.RegisterThemeDictionary(assemblyName, resourceName,
  factory)`.
- **How a theme assembly registers.** The first time PresentationFramework needs the dictionary of the current theme, `SystemResources`
  does what WPF's `LoadExternalAssembly` does. It calls `Assembly.Load` with the name `PresentationFramework.<ThemeName>` and the version
  and public key of PresentationFramework. It then runs the static constructor of the provider type that the assembly names in its
  `[assembly: ThemeDictionaryProvider(typeof(...))]` attribute, where WPF runs the class constructor of `KnownTypeHelper`. No type is
  looked up by name. The attribute parameter is annotated so that trimming keeps the static constructor. A `[ModuleInitializer]` is not
  used because the analyzers forbid it in a library (CA2255). The dictionary itself is built the first time a resource is looked up in it.
  When it is built, its styles and templates are sealed and its freezables are frozen on that thread, so that every thread can share
  them, as with a BAML-loaded theme dictionary. Applications get the theme assemblies through the RPF SDK, which also roots
  `PresentationFramework.Aero2` for trimmed and Native AOT publishing. The test projects reference `PresentationFramework.Aero2` with an
  extern alias.
- **Custom control libraries.** The theme and generic dictionaries of any other assembly plug into the same lookup. They are found where
  the assembly's `ThemeInfoAttribute` declares them. A source-assembly dictionary is looked up in the assembly itself, and an
  external-assembly dictionary in `<Assembly>.<theme>` or `<Assembly>.generic`. The resource names are `themes/<theme>.<color>` and
  `themes/generic`, and the classic fallback is tried as WPF tries it. A library registers factories for these resource names, from the
  provider named by its `ThemeDictionaryProviderAttribute` or directly. The XAML compiler can later emit that registration for a compiled
  `themes/generic.xaml`. That step is not implemented in this phase.
- **The current theme.** `System.Windows.UxThemeWrapper` follows WPF's `UxThemeWrapper`. The theme name is `Aero2` with the color
  `NormalColor`. WPF maps Windows' "aero" to Aero2 on Windows 8 and later, and Linux and macOS use the same default. While
  `SystemParameters.HighContrast` is on, no visual style is active, so the classic theme (`themes/classic` in
  `PresentationFramework.classic`) is selected, as in WPF. A change in high contrast clears the caches and the loaded theme dictionaries.
  `SystemParameters.UxThemeName` and `UxThemeColor` read the visual style from uxtheme.dll on Windows (the file name of the style without extension, and its color scheme; `Classic` and an empty color without a visual style; read again after one second at the earliest). On Linux and macOS they return `Aero` and `NormalColor`, which the ribbon needs to choose its look.
  An internal `UxThemeWrapper.SetThemeOverride` selects another theme the way a system theme change does. Tests use it, as WPF's debug
  `ThemeNameOverride` setting is used.
- **Resolution order.** The resolution order is that of WPF's `StyleHelper.GetThemeStyle`. A local `Style` comes first, then an implicit
  style from the tree or the application, then the theme style. While `OverridesDefaultStyle` is true, an element has no theme style. A
  change to `DefaultStyleKey` or `OverridesDefaultStyle`, from any source including a style setter, makes the element find its theme style
  again, through the property-changed callback that WPF also registers. When the dictionaries have no style for a type key, the default
  value of the type's `Style` property metadata is used. `BasedOn` chains work inside a dictionary. Resources a theme style needs from its
  own dictionary are direct object references, which is the equivalent of `StaticResource`. `DynamicResource` lookups and `FindResource`
  reach the theme and generic dictionaries last, after the tree and the application, for every `ResourceKey`, including
  `ComponentResourceKey` and `SystemParameters.FocusVisualStyleKey`. This holds for a type key too, as in WPF: `FindResource(typeof(Button))`, `TryFindResource`, `StaticResource` and `DynamicResource`
  with a type key return the theme style when the tree and the application have none, so `BasedOn="{StaticResource {x:Type Button}}"` works.
  Only the implicit style lookup of an element (`FrameworkElement.TryFindResource` with `isImplicitStyleLookup`) stops at the application resources,
  as WPF's `FindImplicitStyleResource` does.
- **Coexistence with `DefaultControlStyle`.** The styles that RPF registers in code with `DefaultControlStyle` stand in for theme
  dictionary entries until their control families are ported. That includes the ribbon and the controls not ported yet. A registration
  for a type below the element's `DefaultStyleKey` wins, because such a control did not choose a key of its own (for example
  `CalendarDayButton`, which derives from `Button`). Then comes the theme dictionary style for the key. Then come the remaining
  registrations, found by the element's type. The ribbon's controls override `DefaultStyleKey` with their own types, so the ribbon keeps
  its own styles unchanged.
- **The old portable drawing.** When a control gets a theme template, the portable `OnRender` drawing and the indicator layout of its
  template-less state are removed. WPF has neither. Without a theme dictionary a control has no look, as in WPF.

## Ported control families

| Family | Source (`Aero2.NormalColor.xaml`) | Keys |
| --- | --- | --- |
| Focus visuals | lines 2185-2196 and 2240-2258 | `SystemParameters.FocusVisualStyleKey`, FocusVisual, OptionMarkFocusVisual |
| `Button`, `ToggleButton`, `RepeatButton` | lines 7200-7300: the button brushes and the shared button style | `typeof(Button)`, `typeof(ToggleButton)`, `typeof(RepeatButton)` |
| `CheckBox` | lines 7302-7386: the option mark brushes, style and template | `typeof(CheckBox)` |
| `RadioButton` | lines 4500-4578: the radio button brushes, style and template | `typeof(RadioButton)` |
| `ContentControl` | lines 563-576: a content presenter alone | `typeof(ContentControl)` |
| `HeaderedContentControl` | lines 2397-2412: a stack panel with a presenter of the header (`ContentSource="Header"`) above a presenter of the content | `typeof(HeaderedContentControl)` |
| `ItemsControl` | lines 2451-2469: a border that takes the background, border and padding, around an items presenter | `typeof(ItemsControl)` |
| `GroupItem` and `CollectionViewGroup` | lines 555-560 and 2379-2395: the data template of a group (its name) and a stack panel with the `PART_Header` presenter above the `ItemsPresenter`, indented by 5 | `DataTemplateKey(typeof(CollectionViewGroup))`, `typeof(GroupItem)` |
| `Label` | lines 2476-2509: foreground, background, padding, alignments, border and presenter, disabled trigger | `typeof(Label)` |
| `UserControl` | lines 6323-6340: border and presenter | `typeof(UserControl)` |
| `ScrollBar` and its parts | lines 4639-4960: the scroll bar brushes, the transparent page button style, the line button style, the two thumb styles and the scroll bar style with its vertical template and the horizontal template of its orientation trigger | `typeof(ScrollBar)`, Ƈ-Ɩ (brushes), Ɨ, Ƙ, ƙ, ƚ |
| `ScrollViewer` | lines 4961-4972: the style with the disabled trigger; the template is the default template of the control, as in WPF | `typeof(ScrollViewer)` |
| `Thumb` | lines 5939-5975: the thumb style with its raised edge | `typeof(Thumb)` |
| `ToolTip` | lines 5979-6012: the three tool tip brushes and the style with the status font of the system, a border and a content presenter with the padding as its margin | `typeof(ToolTip)` |
| `GroupBox` | lines 2289-2381: the style and the template of a grid with a margin of 6 on each side, a background border, an outline border whose opacity mask (`BorderGapMaskConverter`, through a multi binding of the width of the header and the size of the border) leaves a gap for the header, the border of the header and the presenter of the content | `typeof(GroupBox)`, Ł (the converter) |
| `Expander` | lines 1679-2184: the focus visual, the four styles of the toggle button of the header (circle, arrow and presenter; turned by a layout transform for `Up`, `Left` and `Right`) and the style with its dock panel and the triggers of `IsExpanded`, `ExpandDirection` and `IsEnabled` | `typeof(Expander)`, ĥ-İ (brushes), ı-ĵ (focus visual and header styles) |
| `Separator` | lines 4975-4995: a border of one pixel height in the dark control color | `typeof(Separator)` |
| `StatusBar`, `StatusBarItem` | lines 5377-5475: the status bar with its border around the items presenter, the style of its separators and the style of its items with the disabled trigger | `typeof(StatusBar)`, `StatusBar.SeparatorStyleKey`, `typeof(StatusBarItem)` |
| `ListBox`, `ListBoxItem` | lines 2512-2639: the border brush that the list box shares with the tree view and the text box, the list box brushes, the list box style (a border around a scroll viewer around the items presenter, the disabled trigger and the trigger that turns content scrolling off for grouped items that are not virtualized) and the item style (the border with the brushes of the mouse over, active selection, inactive selection and disabled states) | `typeof(ListBox)`, `typeof(ListBoxItem)`, ł-Ő (brushes) |
| `ComboBox`, `ComboBoxItem` | lines 7388-7900: the toggle button style with its triggers for an editable and a non-editable combo box, the style of the text box of an editable combo box, the two templates (a grid of the popup with the drop shadow, border, scroll viewer and items presenter, the toggle button and the presenter of the selected item or the text box in a white border), the style that switches them with `IsEditable`, and the item style | `typeof(ComboBox)`, `typeof(ComboBoxItem)`, ï-ÿ and Ā-ě (brushes, styles and templates) |
| `TreeView`, `TreeViewItem` | lines 6021-6317: the tree view style (a border around a scroll viewer that scrolls by pixel unless the items are virtualized, and the trigger that sets the virtualizing stack panel as the items panel), the toggle button of an item with its rotated triangle, and the item style (grid of the toggle button, the header border with `PART_Header` and the `ItemsHost` items presenter, with the triggers of expansion, selection, inactive selection and disabled) | `typeof(TreeView)`, `typeof(TreeViewItem)`, Ǖ-ǟ (brushes, geometry and styles) |
| `GridSplitter` | lines 2260-2287: the style of the preview of a splitter (a translucent rectangle) and the style of the splitter, a border that takes the border and background of the control | `typeof(GridSplitter)`, ƀ (the preview style) |
| `ProgressBar` | lines 4424-4521: the three brushes and the style with the template of a grid (the border, `PART_Track`, the clipped `PART_Indicator` grid with the indicator and the animated `Animation` rectangle) and the visual states `Determinate` and `Indeterminate` that animate the scale and the origin of that rectangle | `typeof(ProgressBar)`, ŷ-Ź (brushes) |
| `Slider`, `TickBar` | lines 4995-5375: the brushes, the six thumb templates, the horizontal and the vertical template (tick bars, the track background with `PART_SelectionRange`, `PART_Track` with its page buttons and thumb) and the style that switches them by orientation | `typeof(Slider)`, ƛ-ƭ (brushes and templates) |
| `TextBoxBase`, `TextBox`, `PasswordBox` | lines 5766-5900: the three border brushes, the style of `TextBoxBase` (a border around the scroll viewer `PART_ContentHost`, the triggers of the disabled, mouse over and keyboard focus states, and the trigger of the inactive selection), the empty style of `TextBox` based on it and the style of `PasswordBox` | `typeof(TextBoxBase)`, `typeof(TextBox)`, `typeof(PasswordBox)`, ƶ-Ƹ (brushes) |
| `RichTextBox` | lines 5908-5936: the style based on the style of `TextBoxBase` with a minimum width of 10, and the style of `FlowDocument` in its resources, which sets `OverridesDefaultStyle` so that the document takes none of the values of the theme style of `FlowDocument` | `typeof(RichTextBox)` |
| `TabControl`, `TabItem` | lines 5476-5780: the eight tab brushes (U+01AE to U+01B5), the style of the tab control with its template (a grid with the `TabPanel` `HeaderPanel`, which is the items host, the border `ContentPanel` and the presenter `PART_SelectedContentHost` of the content source `SelectedContent`; the triggers of `TabStripPlacement` that move the strip by the grid rows and columns and the sizes of the named definitions, and the trigger of the disabled state) and the style of the tab item (two borders, the header presenter, and sixteen multi data triggers for the mouse over, disabled, unselected and selected states of each strip placement) | `typeof(TabControl)`, `typeof(TabItem)` |
| `Menu`, `ContextMenu`, `MenuItem` | lines 585-640, 3193-3265 and 3337-3875: the thirteen menu brushes (U+015B to U+0167), the arrow and check geometries (U+016A, U+016B), the style of the menu (a border around the items presenter), the style and template of the context menu (a drop shadow, a border, a scroll viewer with the opaque rectangle, the strip of the icons and the items), the template `SubmenuContent`, the separator style of menu items, the four templates of the roles of a menu item (`TopLevelItemTemplateKey`, `TopLevelHeaderTemplateKey`, `SubmenuItemTemplateKey` and `SubmenuHeaderTemplateKey`, with the popup `PART_Popup`, its scroll viewer with the scroll buttons and the items presenter) and the style of the menu item, whose triggers of `Role` select the template and the padding | `typeof(Menu)`, `typeof(ContextMenu)`, `typeof(MenuItem)`, `MenuItem.SeparatorStyleKey`, the four template keys and the `SubmenuContent` key |
| `Hyperlink` | lines 2418-2445: the hot track foreground, the underline, the red link under the mouse (while high contrast is off), the gray disabled link and the hand cursor while enabled | `typeof(Hyperlink)` |
| `ToolBar`, `ToolBarTray` | lines 8040-9590: the nineteen brushes (U+01B9 to U+01CB) and the check geometry (U+01CC) of the tool bars, the style of the border that holds the items (U+01CD), the styles that the items of a tool bar take by their type (`ToolBar.SeparatorStyleKey`, `ButtonStyleKey`, `ToggleButtonStyleKey`, `CheckBoxStyleKey`, `RadioButtonStyleKey`, `ComboBoxStyleKey`, `TextBoxStyleKey`, `MenuStyleKey`, with the toggle button of the drop-down of the combo box, U+01CE, and the menu item styles in the resources of the menu style), the style of the grip (U+01CF), the two styles of the overflow button (U+01D0, U+01D1), the style of the tool bar (the overflow button and popup with the `ToolBarOverflowPanel`, the border with the grip, the header and the `ToolBarPanel`, and the triggers of the open overflow, the header, the lock of the tray, the drop shadow and the vertical orientation) and the style of the tray | `typeof(ToolBar)`, `typeof(ToolBarTray)`, the eight `ToolBar` keys, U+01B9 to U+01D1 |
| `ListView` with a `GridView`, `GridViewColumnHeader`, `ListViewItem` | lines 2642-3190: the style of the scroll viewer with the row of the column headers (`GridView.GridViewScrollViewerStyleKey`), the column header brushes (U+0151 to U+0154), the gripper style (U+0155), the style of `GridViewColumnHeader` with the templates of its roles (`Normal`, `Floating`, `Padding`), the style of a list view with a grid view (`GridView.GridViewStyleKey`), the focus visual (U+0156), the item brushes (U+0157 to U+015A) and the item style (`GridView.GridViewItemContainerStyleKey`). WPF has no style for `typeof(ListView)` and `typeof(ListViewItem)`: a list view without a view uses the styles of `ListBox` and `ListBoxItem` | `GridView.GridViewStyleKey`, `GridViewScrollViewerStyleKey`, `GridViewItemContainerStyleKey`, `typeof(GridViewColumnHeader)`, U+0151 to U+015A |

`Button`, `ToggleButton`, `RepeatButton`, `CheckBox`, `RadioButton`, `Label` and `UserControl` now override `DefaultStyleKey` with their own types, as in WPF. So do `ScrollBar`, `ScrollViewer`, `Thumb` and `GridSplitter`; `GridSplitter` has the style of its own, a border; it no longer takes the thumb style. The track of a scroll bar template is built as a `FrameworkElementFactory` of `Track` whose child factories are its
parts: the first repeat button is the decrease button, the second the increase button and a thumb is the thumb. This stands in for the
property elements `Track.DecreaseRepeatButton`, `Track.IncreaseRepeatButton` and `Track.Thumb` of the XAML. See [scroll viewers and scroll bars](templated-scroll-viewer.md) for the control code.

## Framework fixes this needed

- `ContentPresenter.ContentSource` is honoured: a presenter whose source is `Header` takes the header, header template, selector and format of a
  `HeaderedContentControl` or `HeaderedItemsControl`, as the XAML loader of WPF binds them.
- `Button.IsDefaulted` follows `UpdateIsDefaulted` of WPF: `IsDefault` and `IsCancel` register the Enter and Escape access keys, a default button
  follows the keyboard focus of its thread (through `Keyboard.AddFocusedElementChanged`, held weakly), and `ButtonBase` makes itself the target of an
  unclaimed `AccessKeyPressed` event. `AccessKeyPressedEventArgs` sets its routed event, as WPF does. Pressing Enter or Escape does not invoke the
  button yet: `AccessKeyManager` does not process those keys and `Window.DialogCancelCommand` does not exist.
- A literal value that a `FrameworkElementFactory` gives a template part now has the precedence of the template (`ParentTemplate`) rather
  than that of a local value, as in WPF. Before this change, a template trigger with a `TargetName` setter could not replace it, for
  example the `Opacity` of the option mark of a check box.
- A `ContentPresenter` nested inside another template part (for example inside the `Border` of a button template) now takes the content
  of its templated control when the template is applied. The cause was that a template root is admitted, and given its owner, when its
  factory creates it, before its descendants exist; `Control.ApplyTemplateFactory` now assigns the owners again once the whole tree is built.
  The measure-time fallback of phase 1 is gone.
- Content that a template gives a content control of the template (for example the groups host of the ribbon template, a `ContentControl`
  whose content is a border around an `ItemsPresenter`) belongs to the template also when that content control presents it through the
  `ContentPresenter` of its own theme template, as in WPF: the items presenter inside it then takes the items host of the templated items
  control.

- When a template is replaced, the presenters of the retired template release the content of the templated control that they presented, so that the presenter of the new template can take the same element. Before this, a header button whose style changed with `ExpandDirection` failed with "A visual already has a parent".
- `Expander` follows `Expander.cs` of WPF: `IsExpanded` and `ExpandDirection` bind two way by default, `IsExpanded` is journaled, the expander is no tab stop, `OnApplyTemplate` finds the toggle button `HeaderSite` (the header button, which now handles the pointer and the keys), and the automation peer raises the expand and collapse event and marks the events source of the header button. `GroupBox`, `ToolTip` (which now overrides only the default background with the info brush) and `Separator` lost their own drawing, measuring and arranging. `StatusBar` takes separators as their own containers, with the status bar separator style, and is no tab stop; `StatusBarItem` is no tab stop and is no longer given `Focusable` false, which WPF does not do.

- `Selector.IsSelectionActive` is read-only, as in WPF, and is maintained: a selector sets it to false locally when it is created, and sets it
  while the keyboard focus is within it or in another focus scope of its window (`OnIsKeyboardFocusWithinChanged` of `Selector`). `TreeView`
  does the same, and `TreeViewItem.IsSelectionActiveProperty` is an owner of the property of `Selector`, so that the items of a tree view
  inherit the value as in WPF. Before, the property was writable by nobody and `TreeViewItem` kept a value of its own.
- `ListBox`, `TreeView` and `ComboBox` no longer draw or lay out anything of their own while they have a theme template: the code template of
  `ListBox`, the scrolling defaults of its attached properties, the border, padding and brush overrides of `TreeView`, the glyph, header
  rectangle and indentation of `TreeViewItem`, the internal expander `TreeViewExpander` and the face button and editor of `ComboBox` are gone.
  The values the controls had are in the theme styles. A tree view takes its virtualizing items panel from the trigger of the theme style (as
  in WPF) and no longer from code.
- A `ComboBox` finds `PART_Popup` and `PART_EditableTextBox` in `OnApplyTemplate`. The drop-down is shown in the popup of the template: the
  combo box puts the host of its items into the items presenter of that popup and opens the popup itself, so that the first layout of the popup
  shows the items. It keeps its own popup for a template that has no `PART_Popup`. `SelectionBoxItem`, its template and its string format are
  what the presenter of the template shows; a selected visual is shown through a projection of it, as WPF shows a rectangle with a visual brush.
- `TreeViewItem` is no tab stop, as in WPF. Its header element for hierarchical virtualization is `PART_Header` of the template while it has
  one, and the offset of its items host is where the template laid the `ItemsHost` presenter.

- `GridSplitter` has the theme style of a border, and `GridSplitterPreview` is gone: the preview of a deferred drag is a plain `Control` with `PreviewStyle`, a translucent rectangle, as in WPF. It is still drawn by the splitter in its own `OnRender` instead of in an adorner.
- `ProgressBar` follows `ProgressBar.cs` of WPF: `OnApplyTemplate` finds `PART_Track`, `PART_Indicator` and `PART_GlowRect`, the width of the indicator is the completed fraction of the width of the track (and follows the value, the range, the orientation and the size of the track), `IsIndeterminate` and the visibility select the visual states `Determinate` and `Indeterminate`, and a glow part is given its gradient and its animation of the margin. The timer feedback and the drawing of the control are gone. The scale and the origin of the moving rectangle of the template are animated by the storyboard of the state, which the visual state manager now stops when the group leaves the state, as WPF does.
- A storyboard can target a property of an object that its target holds, as in `(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)`: the property path is walked through the values and the items of collections (`StoryboardPropertyPath`). A template whose parts animate a transform cannot share a frozen one, so its factory gets a new transform for each instance from a markup extension; the same holds for the visual state groups of a template.
- `Slider` follows `Slider.cs` of WPF: `OnApplyTemplate` finds `PART_Track` and `PART_SelectionRange`, the thumb drag events of the template move the value (`OnThumbDragStarted`, `OnThumbDragDelta` and `OnThumbDragCompleted`, with the automatic tool tip), `IsMoveToPointEnabled` moves to the clicked point of the track in `OnPreviewMouseLeftButtonDown`, the page buttons of the track run `IncreaseLarge` and `DecreaseLarge`, all moves go to the next tick (`MoveToNextTick`, `SnapToTick`), and the selection range element is positioned from the selection and the track. The keys of the slider run the same commands. `TickBar` is the port of `TickBar.cs`: it draws the end ticks, the ticks between them and the selection marks along its placement, with snapping guidelines, and takes the values of its slider (including the room of the thumb as its reserved space) when it enters the template.
- `ToolBar` follows `ToolBar.cs` of WPF: `OnApplyTemplate` gives the panel of the template the orientation of the tool bar, the panel `PART_ToolBarPanel` and the overflow panel `PART_ToolBarOverflowPanel` are found by name, `PrepareContainerForItemOverride` gives the container of an item the tool bar style of its type (through a resource reference and the `DefaultStyleKey`), `HasOverflowItems`, `IsOverflowOpen` (closed until the tool bar is loaded, takes the mouse capture and the focus, closes on Escape, on a click of a button and on a press that nothing handled), the attached `OverflowMode` and `IsOverflowItem`, `MinLength` and `MaxLength`, and `Orientation`, which the tray gives (`OnVisualParentChanged`, and the tray when its orientation changes). `ToolBarPanel` and `ToolBarOverflowPanel` are the ports of the WPF panels: the panel measures the items that cannot overflow first, then the items that overflow as needed, and moves what does not fit to the overflow panel, which takes the items that `IsOverflowItem` marks, without separators, in the order of the items. The container coordinator tells a host panel before it changes the generated children (`Panel.OnGeneratedItemsChanging`), so that the tool bar panel takes the items back from the overflow first. `ToolBarTray` measures a band as WPF does: each tool bar gets the length that is left after the shortest lengths of the others, its `Background` comes from the style and it is a logical parent of its tool bars. Dragging a tool bar by its grip (`ProcessThumbDragDelta` of the tray) is not implemented.
- `ListView` shows a `GridView` through the theme: the header row presenter is in the template of the scroll viewer and takes the columns and the header properties of the view from its templated parent, the row presenter is in the template of the item (a `GridViewRowPresenter` in a template takes `Content` and `GridView.ColumnCollection` of its templated parent as WPF aliases them), and the list view no longer draws a header of its own. `GridView.PrepareItem` only attaches the column collection. `GridViewColumnHeader` finds `PART_HeaderGripper` in `OnApplyTemplate` and resizes its column with it (drag, canceled drag, double click to automatic width), the template of the role `Floating` has `PART_FloatingHeaderCanvas`, and the header no longer lays out a gripper of its own. A header that is dragged to reorder the columns, which creates the floating header, is not implemented: the presenter creates the headers of the columns and the padding header.

- `PasswordBox` and `TextBox` use the border and the scroll viewer `PART_ContentHost` of their theme template and host their text in it. A text box or password box without a template that has a content host keeps drawing its text itself, without border and background.
- An `ItemsControl` takes a panel of its template that has `Panel.IsItemsHost` as the host of its containers, as WPF does, instead of the panel of
  `ItemsPanel`. `TabControl` hosts its tabs in the `TabPanel` of its template this way. A tab control still keeps its own container coordinator, which
  tracks the occurrences of repeated items. Its selected content is shown by the presenter `PART_SelectedContentHost` of the content source
  `SelectedContent`, which takes `SelectedContent`, `SelectedContentTemplate`, `SelectedContentTemplateSelector` and `SelectedContentStringFormat`
  (and the presenters of a menu item take `Icon` through the content source `Icon`). A selector of templates therefore receives that presenter as its
  container, as in WPF. `RetainsContent`, which WPF does not have, shows the grid of the retained contents in that presenter.
- `TabPanel` is the port of `TabPanel.cs`: the headers of a strip at the top or the bottom flow into rows that are justified by the search for the most
  even distribution (`TabHeaderDistribution`), the row of the selected tab is next to the content, a collapsed header is skipped, and a strip on the left
  or the right is one column. `TabControl` and `TabItem` take `IsTabStop`, directional and tab navigation and the offscreen behavior from WPF, and the tab
  item has the border flags of `IsSelected`. `SelectedContentTemplate`, the selector and the format come from the selected tab when it has a template, a
  selector or a format, as in `UpdateSelectedContent`. The content alignments of the selected tab go to the presenter.
- A setter or a trigger of a template can name a content element of the template, such as a row or a column definition of a grid, as its target. The
  template trigger evaluator applies the value in the template layers of the content element, and a literal that a factory gives a definition has the
  precedence of the template, so that such a trigger replaces it. The tab control moves its strip by the sizes of its named definitions this way.
- A theme style whose setter or trigger takes the template from a resource (the menu item style, whose triggers of `Role` set the template through a
  dynamic resource of a component key) now activates the template at the theme initialization boundary, as one that has the template itself.
- `MenuItem` has no portable drawing of its own any more: its measure, arrange and render without a template are gone, and `ContextMenu` has no
  registered style. A separator of a submenu takes `MenuItem.SeparatorStyleKey` as in `PrepareContainerForItemOverride` of WPF.

## Deviations from WPF

- A `ContentControl`, `HeaderedContentControl`, `ItemsControl`, `HeaderedItemsControl` or `GroupItem` whose `Template` is null (for example with
  `OverridesDefaultStyle` set, or a root element that was never initialized and so never looked up its theme style) still presents its
  content, header and items in RPF's own layout; WPF shows nothing then. RPF's `ContentPresenter` derives from `ContentControl` and uses this
  presentation, and the controls whose theme styles are not ported yet
  rely on it.
- If the theme assembly of the current theme registers no dictionary for PresentationFramework, `PresentationFramework.Aero2`'s
  `themes/aero2.normalcolor` is used instead of no theme style. This affects the classic theme used under high contrast, until the Classic
  theme is ported. WPF would find the classic dictionary there.
- The Windows visual style name is not read from `uxtheme.dll`. Every supported Windows version reports "aero", which maps to Aero2.
- When another thread asks for the theme style of an element, for example from `EndInit` on a worker thread, the answer comes from the
  `DefaultStyleKey` metadata of the element's type, because its local values cannot be read from that thread.
- The popup of the combo box template has no binding of `IsOpen` to `IsDropDownOpen`: the combo box opens and closes the popup itself (see above), and the
  popup reports a close by the user (a click outside, the loss of the window) back to the combo box. The toggle button is bound two way, as in WPF. The cause is still there: `ComboBox` shows the popup of the template itself so that the first layout of the popup finds its items (`ComboBox.UpdateDropDown`), and opening the popup through a binding would skip that step and a user close would reach the combo box only through the binding, so the binding stays left out (the code was reviewed again with the highlight work; restoring the binding was not tried).
  `AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures` and `FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering` do not
  exist: the setters of the text box style of the combo box that WPF applies while the first is false (the automation name, labeled-by and help
  text of the combo box) are applied always, and the ones it applies while the second is false are left out, as its default is true.
- `GridView` has no theme styles yet (`GridViewStyleKey`, `GridViewItemContainerStyleKey`, the scroll viewer and column header styles), so a `ListView`
  with a `GridView` has no template and keeps its own presentation of the header row above the rows, while one without a view takes the style of
  `ListBox`. The key `ł` (the border brush that the list box shares with the tree view and the text box) and the key of the white brush of the text box
  of an editable combo box (U+010F) are defined with their families; the author of the `TextBox` style must not define them again.
- The row and the column of the track of a slider template have no binding of their minimum size to the minimum size of the slider: a definition is no visual, and RPF does not evaluate the template bindings of a `FrameworkContentElement` in a template. The track takes the minimum size instead, which has the same effect on its row or column.
- A `TickBar` takes the values of its slider when it becomes a part of the template and again when the slider has found its track, where WPF does it in `OnPreApplyTemplate`, which RPF has no equivalent of.
- The automatic tool tip of a slider is not repositioned after each step of a drag: RPF's tool tip does not expose its popup.
- `RichTextBox` has the style of WPF with the style of its document and the `Hyperlink` style in its resources (a blue link under the mouse and a gray disabled link). A value that a style, the theme style or a trigger gives a text element is no edit of the document: it lays the editor out and paints it again, but adds no undo unit and raises no `TextChanged` (`FlowDocument` has an internal `PresentationChanged` notification for it). A change of `IsEnabled` is no edit either. A change of a read-only state such as `IsMouseOver` is no edit and no change of the layout: it only paints the editor again, builds no document layout and raises no `PresentationChanged`, so the pointer moving over table cells costs no layout; a value that a trigger on that state gives an element still lays the editor out. As in WPF a `FlowDocument` is disabled while its rich text box does not enable its document (`IsDocumentEnabled`), so the hyperlinks of a default rich text box are gray. The editor shows its document in a view inside `PART_ContentHost` (see `textbox-content-host.md`); a template without that part shows no document, as in WPF, and the rich text box no longer draws a border, a background or scroll bars itself. The documents that the paginator shows and the viewer of flow documents use the theme template, or a template of their own (a border with the page inset around the part) that the paginator gives its host.
- The popup `PART_Popup` of the templates of the menu item has no binding of `IsOpen` to `IsSubmenuOpen`, and the combo box has none either: the menu item opens
  and closes the popup itself, and reports a close by the user back. The popups take their animation from `MenuPopupAnimationKey`
  as the sources do. The second trigger of the red hyperlink of the sources, which needs the accessibility switch of .NET Framework 4.7,
  is left out as that switch is off by default and does not exist here. The template keys of the roles are dynamic resources, as in the sources.
- A hyperlink takes the style of `Hyperlink` by its default style key and follows its triggers: the red link under the mouse, the gray disabled link and the hand cursor. The input system reports the text element under the pointer (see `content-pointer-input.md`), so a real pointer over a link in a `TextBlock` makes it red and shows the hand cursor, and a link in a `RichTextBox` turns blue.
- A parentless root element does not take its theme template when it is measured (the tab control, for example): put it in a panel or a window first.

## Default style keys of the content and item controls

As in WPF, `ContentControl`, `HeaderedContentControl`, `ItemsControl` and `GroupItem` set their own types as `DefaultStyleKey`, and so do the
controls WPF gives a key of their own that derive from them: `ComboBox`, `ComboBoxItem`, `ContextMenu`, `DataGrid`, `DataGridCell`,
`DataGridCellsPresenter`, `DataGridColumnHeader`, `DataGridColumnHeadersPresenter`, `DataGridDetailsPresenter`, `DataGridRowHeader`, `Expander`,
`Frame`, `GridViewColumnHeader`, `GroupBox`, `ListBox`, `ListBoxItem`, `Menu`, `MenuItem`, `NavigationWindow`, `StatusBar`, `StatusBarItem`,
`TabControl`, `TabItem`, `ToolBar`, `ToolTip`, `TreeView`, `TreeViewItem` and `Window`. The controls WPF gives no key of their own take the key of
their base: a plain `HeaderedItemsControl` takes the `ItemsControl` style and shows no header, as in WPF, and `ListView` takes the key of
`ListBox`. Until their own theme styles are ported, the controls with a key of their own keep the styles registered with `DefaultControlStyle`
or their presentation without a template. `ContentPresenter`, which derives from `ContentControl` in RPF but is no control in WPF, clears the
key and has no theme style.

A data template for content is found by the type of the content or, as in WPF, by its nearest base type below `object` (the keys are tried in
that order, through the tree, the application and the theme), which the group template of the theme needs. `FrameworkElement.ToolTipProperty`
is now assigned in the static constructor of `FrameworkElement`: its field initializer ran the static constructors of the tool tip service,
the popup and the window before `DefaultStyleKeyProperty` was assigned.

## Not ported yet

`DocumentViewer`, `Frame` and `NavigationWindow` are ported: see the last section.

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.

## Calendar, date picker and data grid

`Aero2.NormalColor.xaml` lines 26-555 and 1368-1663 (calendar family, date picker) and 913-1366 (data grid) are ported in
`CalendarStyles.cs`, `DatePickerStyles.cs` and `DataGridStyles.cs`. The state groups and storyboards of the templates are built per template instance
(`ThemeStates`). `Control` has `UpdateVisualState`/`ChangeVisualState` as in WPF; `ButtonBase`, `TextBoxBase`, `CalendarItem`, `CalendarDayButton`,
`CalendarButton`, `DatePicker`, `DatePickerTextBox` and `ProgressBar` override it.

- `Calendar`, `CalendarItem`, `CalendarDayButton`, `CalendarButton`, `DatePicker` and `DatePickerTextBox` set their `DefaultStyleKey`, draw nothing and
  have no code template. `CalendarItem` finds `PART_Root` children, buttons, views and the `DayTitleTemplateResourceKey` data template as in WPF.
- `DataGrid`, `DataGridRow`, `DataGridCell`, `DataGridColumnHeader`, `DataGridRowHeader`, the two presenters and the details presenter use their templates.
  The cell draws the grid lines of the grid itself. The column header grippers resize columns (the left one the column before, a canceled drag restores
  the width), the row header grippers resize rows. The row finds its cells presenter, row header and details presenter in its template.
  `HorizontalGridLinesBrush`/`VerticalGridLinesBrush` default to black, `Horizontal/VerticalScrollBarVisibility` are owners of the `ScrollViewer` properties.
- Object animations (`ObjectAnimationUsingKeyFrames`) are accepted for any property type, as in WPF (`AnimationStore`).

Deviations and gaps: `VisualTransition.GeneratedDuration` is stored but RPF generates no transition (state storyboards have duration 0). The color
animations with key frames of the date picker button are plain `ColorAnimation`s with the same end values. The accessibility switch conditions of the cell and
text box styles are left out (switch off by default). The spacer column of the horizontal scroll bar of the data grid is a bordered spacer in a dock panel,
because a column definition takes no binding to an ancestor. Not ported: column reordering by dragging (floating header and drop separator styles exist but
no drag uses them), the `DataGridCellsPanel`/`DataGridRowsPresenter` internals of WPF (virtualized cells, frozen column offsets from scrolling, `DataGridColumnHeadersPresenter`
filler sizing), row details frozen scrolling, and the validation error template path of the row header (present in the template, not exercised against a real
validation error). DatePicker `TabNavigation`/`IsTabStop` metadata of WPF is not applied.

Verified on Linux. Not verified on Windows or macOS, and not compared with WPF's pixels.

## Window, resize grip, page, flow documents and text elements

`Aero2.NormalColor.xaml` lines 687-760 (the flow document and its text elements), 4410-4421 (`Page`), 4598-4637 (`ResizeGrip`) and 6348-6394 (`Window`) are
ported in `TextElementStyles.cs` and `WindowStyles.cs`.

- **Window.** The style gives the system colors and a template of a border around an `AdornerDecorator` that holds the content presenter. While `ResizeMode`
  is `CanResizeWithGrip` a trigger sets the template U+01E0, which adds the `ResizeGrip` named `WindowResizeGrip` (collapsed, no tab stop, in the bottom right
  corner) and shows it while `WindowState` is `Normal`. `Window` draws nothing itself any more. `Window.IWindowServiceProperty` (an inheritable internal property
  that holds the window, as in WPF) gives every `ResizeGrip` its window: the grip calls `SetResizeGripControl` and `ClearResizeGripControl`, as in
  `ResizeGrip.cs`. Where WPF answers `WM_NCHITTEST` for the grip (`HandleWmNcHitTestMsg`), `WindowChromeHitTester` finds a point on the grip of a window without
  a `WindowChrome` as a resize from the bottom right (bottom left for `RightToLeft`), and the platform window starts that resize on a press. A window with a
  `WindowChrome` resizes through the chrome, as before. Verified with the hit tester only: no native resize was started on a real display.
- **Adorner layer.** Because every window now holds an `AdornerDecorator`, the adorner layer, which covers the content, would take every pointer hit.
  `UIElement.HitsOwnBounds` (internal) is false for `AdornerLayer`, and `VisualTreeHelper`, `VisualHitTester` (Skia) and the tool tip hit test skip a layer that
  no adorner is hit in.
- **Page.** `Page` has the default style key of `Page`. RPF applies control templates in `Control` only, and `ControlTemplate` accepts `Control` target types
  only, so the page keeps a `PageTemplateHost` (a content control) as its only visual child: the page gives it the template, the content and the background,
  and the template of the theme (a border that takes `Page.Background` around a presenter of `Page.Content`) is untyped. A user template of a page cannot be
  built with `ControlTemplate(typeof(Page))` in RPF, as before.
- **Flow document and text elements.** A `FrameworkContentElement` now takes its theme style when it is initialized (`OnInitialized`), as in WPF: the values
  of the style for its `DefaultStyleKey` are applied below the values of the styles of the tree, unless `OverridesDefaultStyle` is true, and a change of that
  property or of the key finds the style again. The values are in the theme layer (`DependencyPropertyHelper.GetValueSource` reports `DefaultStyle`) and are
  no change of the content of a text element (they raise no `Changed` event). `FlowDocument`, `Bold`, `Italic`, `Underline`, `Paragraph`, `List` and `Floater`
  have their `DefaultStyleKey`. The styles are: `FlowDocument` justified, Georgia, 16; `Bold` bold; `Italic` italic; `Underline` underlined; `Paragraph` and
  `List` with automatic margins (and padding for `List`); `Floater` aligned right. Elements that are initialized by their children (`AddLogicalChild`,
  `TextElementCollection`), by the codecs or by `EndInit` have them. `FlowDocument.CloneInline` and the XAML codec initialize elements before they copy or
  read formatting. The `DataTemplate`s of `FlowDocument`, `FixedDocument` and `FixedDocumentSequence` (lines 760-775) are not ported yet, see below.
- The document of a `RichTextBox` takes no theme style: see the deviations.
- **Triggers of a content element.** The `Trigger`, `MultiTrigger`, `DataTrigger`, `MultiDataTrigger` and `EventTrigger` of a `Style` apply to a `FrameworkContentElement` (a content element has no template). The triggers of the theme style go into the theme layer, above the setters of the theme style and below everything an application style sets; the triggers of an application style are in the style trigger layer. The conditions of a data trigger are evaluated for the content element (a binding relative to itself, to the data context or to an element by name finds it through the logical tree). `BeginStoryboard` and the actions that control a storyboard run for a content element. A theme change makes an initialized content element find its theme style (and its triggers) again the next time it is read, or when the element that hosts it refreshes its resources.
- The values a style, the theme style or a trigger gives a text element are no edits of the document (see the rich text box): they repaint and lay the document out again, and a local value stays an edit.

Deviations: `Bold`, `Italic` and `Underline` still also set their value in their constructors, as before, so that a detached element reads it (WPF reads it only
after the element is initialized). The `Hyperlink` style is taken by hyperlinks, with its triggers (see `FrameworkContentElement` triggers below).
`Block.Margin` has no layout effect in RPF yet, so the automatic margin of `Paragraph` is a value only. `Window` is not hosted in a template of its own when the
window has no native host and is not initialized (the first measure of a parentless root does not take the theme template); showing it initializes it.

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.

## Document viewer, frame and navigation window

`Aero2.NormalColor.xaml` lines 799-900 (`DocumentViewer` and the component resource key `DocumentGridPageContainerWithBorder`), 4258-4410 and 7121-7200
(`NavigationWindow`, the plain and the down level chrome keyed by `SystemParameters.NavigationChromeStyleKey` and `NavigationChromeDownLevelStyleKey`, with the
styles of the green buttons and drop downs at 6414-7120) and 7906-8100 (`Frame`) are ported in `DocumentViewerStyles.cs`, `NavigationStyles.cs`,
`FrameStyles.cs`, `NavigationWindowStyles.cs` and `NavigationChromeStyles.cs`.

- **Document viewer.** `DocumentViewer` has its own `DefaultStyleKey`. The template has the tool bar, a scroll viewer named `PART_ContentHost` and the find
  tool bar host `PART_FindToolBarHost`. As `DocumentViewer.FindContentHost` does, the viewer puts a reduced port of WPF's `DocumentGrid`
  (`Documents/DocumentGrid.cs`, one page, no text editor, no thumbnails, no page cache) into the scroll viewer as its content and its scroll info; the grid
  lays the pages out with the spacing, the zoom and the number of pages across of the viewer, and the offsets, extent and viewport go both ways between the
  grid, the scroll viewer and the viewer. A template with no scroll viewer of that name throws, as in WPF. The page borders of `ShowPageBorders` come from the
  bordered style of the page container. `DocumentViewerBase` shows its default page view only while it has no template. `OnRender`, the code template and
  `DefaultControlStyle` of the viewer are gone.
- **Frame and navigation window.** Both have their `DefaultStyleKey`, use `PART_FrameCP` and `PART_NavWinCP`, and take their bar from the template: the menu
  with the drop down of the journal, the flare and the back and forward buttons (`NavigationCommands.BrowseBack`, `BrowseForward`, `NavigateJournal`). The
  bar of a frame shows for `NavigationUIVisibility.Visible`, or `Automatic` while the frame owns its journal; the bar of a window follows `ShowsNavigationUI`.
  `NavigateJournal` takes the journal entry from the data context of the element that runs it (the item of the menu), as the menu items of the theme send it.
  The two chrome styles of the window use the legacy buttons, which list the stacks once (the binding is one time, as in the sources).

Not ported: the text editor and thumbnails of the document viewer (`DocumentViewer` has the tool bar and the context menu of PresentationUI, but still no find). The styles of
the chrome are in the dictionary but nothing selects them yet, as in WPF a window takes them only through the system parameter of the platform.

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.

## Flow document viewers (PresentationUI)

`FlowDocumentPageViewer` and `FlowDocumentReader` override `DefaultStyleKey` with `new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentPageViewer")`
and `"PUIFlowDocumentReader"`, as WPF's `SinglePageViewer.cs` and `FlowDocumentReader.cs` do. Their styles are in the generic dictionary of the PresentationUI assembly
(`PresentationUI/Themes/Generic.xaml`, lines 8000 to the end), ported in `Controls/PresentationUIResources*.cs` of PresentationFramework.

- **Lookup.** WPF marks PresentationUI with `ThemeInfo(None, SourceAssembly)`. In RPF PresentationUI holds only the empty `PresentationUIStyleResources`
  class and references nothing but WindowsBase, so PresentationFramework (which references PresentationUI, the opposite of WPF's direction) builds the
  dictionary and registers it in `SystemResources` under the assembly name `PresentationUI` (`SystemResources.PresentationUI.cs`). `ResourceDictionaries`
  gives that assembly the locations `(None, SourceAssembly)`. A `ComponentResourceKey` whose `TypeInTargetAssembly` is `PresentationUIStyleResources` then
  resolves through the ordinary generic dictionary lookup, with the per-key cache. The dictionary is built in C# when it is first used (no runtime XAML
  parsing), sealed and frozen like the Aero2 dictionaries.
- **Page viewer.** `PUIFlowDocumentPageViewer`: the template with `PART_FindToolBarHost`, the page number text, the previous and next page buttons
  (`NavigationCommands.PreviousPage`, `NextPage`), the zoom out and zoom in buttons and the zoom slider (`IncreaseZoom`, `DecreaseZoom`, `Zoom`), the
  find button (`ApplicationCommands.Find`), and the context menu `PUIFlowViewers_ContextMenu` (Copy, Select All; created again for each lookup, as
  `x:Shared="False"` does). The brushes, geometries and the button, toggle, radio, repeat button and slider styles it uses are ported with it.
- **Reader.** `PUIFlowDocumentReader` has `PART_ContentHost` (a `Border` that holds the viewer of the current mode), `PART_FindToolBarHost`, the page,
  two page and scroll mode radio buttons (`SwitchViewingMode` with the mode as parameter), the find button and the page navigation panel, which collapses
  in scroll mode. The reader puts the viewer of its mode into `PART_ContentHost` when the template is applied and when the mode changes; the page viewer
  takes `PUIPageViewStyleKey` or `PUITwoPageViewStyleKey`, whose templates show one or two `DocumentPageView`s. Without a template (or with one that has no
  `PART_ContentHost`) the reader still shows the viewer as its visual child, as before. `SwitchViewingMode` with no parameter goes to the next enabled mode.
- **Page views.** `DocumentViewerBase.PageViews` no longer asks for itself while the page views are being built (a viewer whose template has a
  `DocumentPageView` asked for the collection during the update).

- **Scroll viewer and scroll view.** `FlowDocumentScrollViewer` has `DefaultStyleKey` `PUIFlowDocumentScrollViewer`: the template has `PART_ContentHost` (a
  `ScrollViewer`), `PART_ToolBarHost` (collapsed unless `IsToolBarVisible`, or while the find tool bar is shown) with `PART_FindToolBarHost` and the zoom
  buttons and slider. The reader shows its scroll mode viewer with `PUIScrollViewStyleKey` (the content host alone). The viewer still lays its document out in
  a composed `RichTextBox`, which scrolls by itself, so the template scroll viewer holds that text box with both scroll bars disabled and the visibilities of
  the viewer are given to the text box: deviation from WPF, where the scroll viewer of the template scrolls a `FlowDocumentView`.
- **Find tool bar.** `ApplicationCommands.Find` (Ctrl+F, `Find()`), F3 (Shift+F3 searches up) and Escape work on `FlowDocumentPageViewer`, `FlowDocumentReader`
  and `FlowDocumentScrollViewer`, and the command is enabled once the template has `PART_FindToolBarHost` and a document is set (and `IsFindEnabled` for the
  reader). The tool bar (`MS.Internal.Documents.FindToolBar`, built in code from `FindToolBar.xaml`) has the search box with its prompt, the find previous and
  next buttons and the options menu (whole word, case, diacritic, kashida, alef hamza), styled with `PUIFlowViewers_FindToolBar`. The search
  (`TextFindEngine`, `DocumentViewerHelper.Find`) follows WPF: it starts at the insertion point, at the selection, or at the edge of the view when the
  insertion point is out of view; it selects the match and brings it into view (a page viewer turns to the page, the scroll viewer scrolls its text box); a search
  without a match shows the message of WPF (or nothing when the platform has no display for a message box). Differences: the search compares with the
  culture of the document, but the diacritics, kashida and alef hamza options are handled by RPF itself rather than by native string comparison; the scroll viewer
  searches from the insertion point (it does not know the first visible position); the tool bar does not animate the border when the search box gets the focus.
- **Document viewer.** `PUIDocumentViewerToolBarStyleKey` (print, copy, zoom in, zoom out, actual size, page width, whole page, two pages), `PUIDocumentViewerButtonStyle`,
  the nine glyph brushes (`PUIDocumentViewer*Button`, kept as text in `PresentationUIGlyphs*.cs` and built without XAML) and `PUIDocumentViewerContextMenu`
  (Copy, Find, zoom in, zoom out, acting on the placement target) are in the dictionary. The Aero2 `DocumentViewer` style uses the tool bar style for its
  tool bar host and the context menu. The other theme families of RPF (Aero, AeroLite, Classic, Luna, Royale) have no `DocumentViewer` style at all, so
  there is nothing there to point at the keys yet.
- **Sticky note.** `StickyNoteControl` has `DefaultStyleKey` `StickyNoteControlStyleKey`, with the styles, templates and sizes of PresentationUI
  (`StickyNoteExpandedTextTemplate` and `StickyNoteExpandedInkTemplate` with `PART_TitleThumb`, `PART_CloseButton`, the edit menu items, `PART_ContentControl` and
  `PART_ResizeBottomRightThumb`; `StickyNoteIconTemplate` with `PART_IconButton`). The ink template holds an `InkCanvas`. Not ported: the close and open opacity
  animations of the templates and the paragraph margin style of the text box (the note logic of WPF, which the annotation service drives, is not in RPF).
- **Resource dictionaries.** A generic dictionary is built without publishing changes (`ResourceDictionary.SuppressPublication`): the entries it adds used
  to make every element with a resource reference look its resources up again while the dictionary was still being built, so that the first element to ask for
  a key of a lazily built dictionary never got it.

Not ported: the sizing of the toolbars to the pixel, and the `PUIDocumentApplication*`, `PUISignature*` and `PUIRMStatus*` resources of the XPS viewer application.

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.

## Generated theme dictionaries (Aero, AeroLite, Classic, Luna, Royale)

`PresentationFramework.Aero2` has a hand-written dictionary. The other theme assemblies carry a theme dictionary of the same size in WPF
(`themes/aero.normalcolor`, `themes/aerolite.normalcolor`, `themes/classic`, `themes/luna.normalcolor`, `themes/luna.homestead`,
`themes/luna.metallic` and `themes/royale.normalcolor`, each a `Style` with a template and triggers for about 63 control types). Porting them by hand
is too much work, so RPF generates the C# of these dictionaries from the XAML of dotnet/wpf v11.0.0. No XAML is read at run time.

- **The choice of the generator.** `src/RPF.Xaml.Compiler` compiles the pages and resources of an application into code that fills the
  properties of objects. It has no emitter for `FrameworkElementFactory` template trees, for the `Setter` and trigger objects of a style with the type
  of a dependency property, for the animations of visual states, or for the keys of theme dictionaries (`ComponentResourceKey`, the types of the controls),
  and it resolves the types of an application, not those of the reference assemblies of WPF. Adding all of this to a compiler that is bundled in the SDK would have
  made a second code path next to the working one, so the theme dictionaries are generated by a small tool of their own,
  `tools/ThemeDictionaryGenerator`. The tool is not part of any build. Run it with `dotnet run` after a change to the tool, and check in what it writes.
- **What the tool reads.** The upstream theme XAML and the reference assemblies of WPF 11.0.0 (`PresentationFramework`, `PresentationCore`, `WindowsBase`,
  `System.Xaml`, `PresentationUI` and the theme assembly itself, for its chrome types), which it opens without running any code
  (`System.Reflection.MetadataLoadContext`). The reference assemblies give the type of every property, so that a value such as `Margin="1,2"`, `Fill="#FF707070"`
  or `Value="true"` becomes a typed expression, the content property of each type, and the collections that take children.
- **What it writes.** One partial class for each XAML file, for example `Microsoft.Windows.Themes.AeroNormalColorDictionary`, in
  `src/RPF.PresentationFramework.<Theme>/Themes/<Theme>/`. Each file starts with the license lines, `Adapted from dotnet/wpf v11.0.0, <path>` and a line that says the tool
  wrote it (the files are not marked with the auto-generated header that makes the compiler skip the analyzers, so the analyzers check them). The class
  builds the `ResourceDictionary` in one initialization phase: a static method for each resource, a chunk of `_resources.Add(key, Create123())` calls per
  `Build…` method. A style is `new Style(typeof(T), basedOn)` with `Setter`s, `Trigger`s, `MultiTrigger`s, `DataTrigger`s and `MultiDataTrigger`s of the objects
  of the XAML; a template is a `FrameworkElementFactory` tree with `SetValue`, `SetBinding`, `SetResourceReference` and `TemplateBindingExtension`; storyboards of visual
  states are built as the objects of the XAML. Method bodies are kept below the limits of the analyzers (60 lines): large trees continue in further methods. A literal
  that is used more than twice, a long text and every number other than 0, 1 and -1 become a named constant. Values written as text, such as thicknesses, colors, path data and
  durations, go through `ThemeBuildSupport` (`src/RPF.PresentationFramework.Themes.Shared`), which calls the converters and parsers of the framework.
- **Registration.** The static constructor of the class registers the element types of the templates (`FrameworkElementFactoryTypeRegistry`), the
  dictionary with `SystemResources.RegisterThemeDictionary` (so that the system theme can select it) and the source URIs with `ResourceDictionary.RegisterSource`
  (`/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml`, and its lower case form). The assembly names the class with
  `[assembly: ThemeDictionaryProvider(typeof(...))]`. A `ResourceDictionary.Source` of that form, or of the
  `pack://application:,,,/PresentationFramework.Aero;component/themes/...` form, loads the theme assembly the first time (`SystemResources.TryLoadThemeAssembly`; only
  assemblies called `PresentationFramework.*` are loaded this way) and then finds the registered factory.
- **Objects per instance.** WPF creates every object of a template again for each instance. A `FrameworkElementFactory` shares the values it holds, so the tool gives each
  instance its own objects where it matters: the `VisualStateGroups` of an element and every freezable that a storyboard of the template animates (found from `Storyboard.TargetName`
  and `Storyboard.TargetProperty`) are created by a method through `ThemeBuildSupport.Fresh` and `ThemeBuildSupport.Groups`. All other freezables are frozen.
- **What the tool does not take from the XAML.** `StaticResource` of a system color or system parameter key becomes the value
  (`SystemColors.HighlightColor`), as the loader of WPF reads it when it loads the dictionary. `Binding Source={x:Static SystemParameters.HighContrast}`
  becomes the binding of the framework to the setting, so that it follows the setting (`ThemeBuildSupport.HighContrastBinding`), as in the hand-written Aero2 dictionary. A
  condition on `AccessibilitySwitches.UseNetFx47…` or `FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering` is decided when the tool runs (the first are
  false, the other is true): a trigger that can never hold is left out, and a condition that always holds is dropped. The binding of `Popup.IsOpen` to `IsDropDownOpen` in the combo box
  template is left out because the combo box of RPF opens the popup itself (as in the hand-written Aero2 dictionary). A `ControlTemplate` of a `Page` has no `TargetType`,
  because the `ControlTemplate` of RPF accepts only types derived from `Control`. A `FrameworkElementFactory` has no way to set `Resources`, so the resources of an element of a
  template are created where the template refers to them with `StaticResource`; `DynamicResource` references to such keys are not supported.
- **What the generated dictionaries leave out or approximate.** A trigger on a property that RPF has no dependency property for is left out (the tool prints a warning; no trigger of the generated dictionaries is left out for this reason now). `ComboBox.IsSelectionBoxHighlighted` is a read-only dependency property in RPF as in WPF, where its field is private: RPF keeps it in an internal field `ComboBox.IsSelectionBoxHighlightedProperty`, which the theme assemblies read through `InternalsVisibleTo`, and the tool knows the property as such (`TypeModel.InternalDependencyProperties`), so the triggers of the Classic, Luna (three colors) and Royale combo box templates on it are generated. The property is coerced as in WPF, when `IsDropDownOpen`, the keyboard focus within and the highlight of the selected item change (`ComboBox.UpdateSelectionBoxHighlighted` of WPF is the coercion). A gradient stop or a color animation whose color is a
  `DynamicResource` of a system color (Classic: the active caption and window colors of two gradients, the highlight text and active caption text colors of two animations) takes
  the color the system has when the dictionary is built, because a freezable holds no resource reference. The tool prints these as warnings. `GridViewRowPresenter`, `Slider` and `DataGrid`
  parts that rely on bindings of definitions are generated as in the XAML, which RPF does not evaluate everywhere (see the table below).
- **Framework support this needed.** `ResourceDictionary.Source` finds a registered source by the pack form of the URI, and loads a theme assembly for a source that names one. A
  `FrameworkElementFactory` for a `BulletDecorator` takes its first child as the bullet (the `Bullet` property element of the XAML), as it takes the first
  repeat button of a `Track` as its decrease button. The theme assemblies see the internals of PresentationFramework as `PresentationFramework.Aero2` does.

### Comparison with the hand-written Aero2 dictionary

`tests/RPF.Themes.Tests/GeneratedAero2` holds the Aero2 dictionary generated into a test-only namespace (`--test-mode`, without registration), and
`GeneratedAero2DictionaryTests` compares it with the hand-written one: the keys (the generated dictionary has every key of the hand-written one), the styles of Button, CheckBox, ComboBox,
ListBox, ScrollBar, TabControl, TextBox, Menu and DataGrid (setters, template trees, part names and element types, trigger conditions and setters) and every other entry both dictionaries
have. Where the hand-written code is not the XAML, the test lists the key. These are the places (the hand-written Aero2 code was not changed):

| Key | The hand-written dictionary differs from the XAML in |
| --- | --- |
| `typeof(DataGrid)` | A dock panel with a spacer takes the place of the grid that holds the horizontal scroll bar, whose first column is as wide as the frozen columns (RPF does not evaluate a `FindAncestor` binding of a column definition). The generated dictionary has the XAML grid, so the frozen columns offset is not applied until RPF does evaluate it. |
| `typeof(DataGridCell)` | The border thickness of a high contrast cell is a `DynamicResource`, where the XAML has a `StaticResource`; the high contrast condition is a `DataTrigger`, where the generated dictionary has a `MultiDataTrigger` with the accessibility switch dropped. |
| `typeof(Slider)` and the two slider templates | The names of the track borders are left out, and `MinHeight` and `MinWidth` are set on the border (`TemplateBinding`), where the XAML sets them on a row or column definition. |
| `typeof(DatePicker)` | `20*` columns are `*`. |
| `typeof(DatePickerTextBox)` | The name `WatermarkContent` is left out. |
| `GridViewScrollViewerStyleKey` | The vertical scroll bar comes before the horizontal one in the template. |
| `GridViewItemContainerStyleKey` | The `GridViewRowPresenter` takes `Content` and `Columns` from the templated parent by template bindings. |
| `MenuItem.TopLevelHeaderTemplateKey`, `MenuItem.SubmenuHeaderTemplateKey`, `typeof(Frame)`, `typeof(NavigationWindow)` and three private keys | The popup of a menu item has no binding of `IsOpen` to `IsSubmenuOpen`, because the menu item of RPF opens it. |

### Regenerating and testing

Build the reference assemblies once (they are the ones of the Microsoft.WindowsDesktop.App.Ref package, version 11.0.0), then run for one XAML file:

```
dotnet run --project tools/ThemeDictionaryGenerator -c Release -- --xaml <wpf>/src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml \
  --out src/RPF.PresentationFramework.Aero/Themes/Aero --class AeroNormalColorDictionary --namespace Microsoft.Windows.Themes \
  --assembly PresentationFramework.Aero --resource themes/aero.normalcolor --theme-assembly PresentationFramework.Aero \
  --source-label src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml \
  --refs "<ref/net11.0 of the desktop pack>;<ref/net11.0 of the Microsoft.NETCore.App pack>" \
  --uri /PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml --uri /PresentationFramework.Aero;component/themes/aero.normalcolor.xaml
```

`--test-mode --extern-alias <alias> --skip-using <namespace> --namespace <ns>` writes a dictionary without the registration, for the tests. The output is deterministic: generating again changes no file.

`tests/RPF.Themes.Tests` has `GeneratedAero2DictionaryTests` (the comparison above), `AeroDictionaryTests` (the Aero source, the part names and chromes of a button, check box, combo box, scroll bar and progress bar,
and the selection by the system theme) and `ThemeFamilyDictionaryTests` (the same for AeroLite, Classic, the three colors of Luna, and Royale: the relative and pack sources, the parts of a button, the check box bullets, the scroll bar
tracks, and the system theme).

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.

## The Fluent theme (PresentationFramework.Fluent)

WPF 9 and later ship the Fluent theme in the assembly `PresentationFramework.Fluent`, which has no public type; `Application.ThemeMode` and `Window.ThemeMode` (see [ThemeMode](theme-mode.md)) load its dictionaries. RPF has the same assembly, `src/RPF.PresentationFramework.Fluent`, with the dictionaries built in code by `tools/ThemeDictionaryGenerator` from the XAML of dotnet/wpf v11.0.0 (`Themes/Fluent/`). The reference assemblies of the Microsoft.WindowsDesktop.App.Ref package have no `PresentationFramework.Fluent.dll`, so there is nothing to compare in the API check; the assembly adds the one public type `RPF.Themes.FluentTheme` (an RPF addition, like `Aero2Theme`), whose `Register()` keeps the assembly in a Native AOT executable.

- **Sources.** WPF compiles seven XAML files into BAML: `Themes/Fluent.xaml` (every style and the resources of the controls, without colors), `Themes/Fluent.Light.xaml`, `Themes/Fluent.Dark.xaml` and `Themes/Fluent.HC.xaml` (the same file with one color dictionary added to it) and the color dictionaries `Resources/Theme/Light.xaml`, `Dark.xaml` and `HC.xaml`. The generated `Fluent.Light.xaml` of WPF is `Fluent.xaml` with the entries of `Resources/Theme/Light.xaml` inserted after the 91st line, and likewise for Dark and HC (compared entry by entry, ignoring comments and white space), so RPF generates four classes (`FluentDictionary` and the three color dictionaries `FluentLightPaletteDictionary`, `FluentDarkPaletteDictionary` and `FluentHighContrastPaletteDictionary`, 18,000 lines in all) and builds the three theme dictionaries from them (`FluentThemeDictionaries.Compose`: a new `FluentDictionary` with the entries of the color dictionary added). The seven sources are registered with the URIs of WPF, in the case of WPF and in lower case (`/PresentationFramework.Fluent;component/Themes/Fluent.Light.xaml`, and the `pack://application:,,,/` form that the theme manager writes), and each class has a module initializer, as the other theme assemblies do.
- **Converters.** The three converters of `Controls/` (`AnimationFactorToValueConverter`, `FallbackBrushConverter`, `ViewIsGridViewConverter`, in the namespace `Fluent.Controls`) are ported by hand (internal). `AnimationFactorToValueConverter` tests `double.IsNaN(factor)`, where upstream wrote `factor == double.NaN`, which is never true: a factor that is not a number gives 0 here, where upstream returns NaN.
- **What the generator learned.** Primitive resources (`system:Double`, `system:String`) and `x:Static system:String.Empty`; a `Style` with `BasedOn` and no `TargetType`; `DataTrigger` bindings with a converter (the value is not the type of the path); trigger actions (`EnterActions` and `ExitActions` with `BeginStoryboard` and its storyboard), including the template parts that their animations change (each instance of the template gets its own copy); a freezable with a resource reference, such as `<SolidColorBrush Color="{DynamicResource X}"/>`, which stays a reference (`ThemeBuildSupport.SetResourceReference`; one copy for each instance of a template, one copy for a dictionary or a setter); `TextDecorations="None"`; `{DynamicResource}` entries of a dictionary that name a system color (the accent colors), which hold the color that the system has when the dictionary is built; and bindings to static values that are no dependency properties (`standard:Utility.IsOSWindows11OrNewer`, `ms:FrameworkAppContextSwitches.DisableFluentThemeWindowBackdrop`), which become a binding with that value as its source (`ThemeBuildSupport.IsWindows11OrNewer` reads the version of the operating system, so the window style draws an opaque background everywhere but on Windows 11).
- **Window and backdrop.** The window style of the Fluent theme has a transparent background that the backdrop of Windows 11 shows through. The style falls back to `WindowBackground` for high contrast, a disabled backdrop and every other operating system, as upstream does. The backdrop, the dark title bar and the rounded corners themselves are platform bound, see [ThemeMode](theme-mode.md).
- **Known limitation of the framework.** When the theme dictionary of an application or window is replaced while controls exist, the properties of the controls that read it follow (`Button.Background` takes the colors of the new dictionary), but a part of a template that is bound to such a property with a template binding (the border of a button) keeps the value it had: a change of the merged dictionaries does not reach that binding (a change of one entry of a dictionary does). The theme manager adds the new dictionary before it removes the old one so that no resource is unresolved in between; the cause lies in the notification of resource changes, which this batch did not change.
- **The other generated themes.** The generator now writes literal resources (numbers and texts) where they are used, so the constants it names are numbered differently: generating the Aero dictionary again would change its checked-in files (only the order and the names of constants), which is why the dictionaries of the other themes were not regenerated.
- **Not equal to WPF.** The accent colors are read when the dictionary is built (ThemeManager builds it again when the accent color changes); in WPF they are `DynamicResource` entries of the dictionary. A freezable that refers to a resource resolves it through the application resources or the element that owns it, like any resource reference of RPF.

### Regenerating

```
dotnet run --project tools/ThemeDictionaryGenerator -c Release -- --xaml <wpf>/src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml \
  --out src/RPF.PresentationFramework.Fluent/Themes/Fluent --class FluentDictionary --namespace Microsoft.Windows.Themes \
  --assembly PresentationFramework.Fluent --resource themes/fluent --theme-assembly PresentationFramework.Fluent \
  --source-label src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml \
  --refs "<ref/net11.0 of the desktop pack>;<ref/net11.0 of the Microsoft.NETCore.App pack>;<a folder with a PresentationFramework.Fluent.dll that declares the three converters>" \
  --uri "/PresentationFramework.Fluent;component/Themes/Fluent.xaml" --uri "/PresentationFramework.Fluent;component/themes/fluent.xaml"
```

The same call with `Resources/Theme/Light.xaml`, `Dark.xaml` and `HC.xaml` and the class names above writes the color dictionaries. The reference assemblies have no Fluent assembly, so the tool needs a stub that declares the converter types (the public types of `Fluent.Controls` with the interfaces of the converters); `--initializer-only` writes the module initializers of the hand-written classes `FluentLightDictionary`, `FluentDarkDictionary` and `FluentHighContrastDictionary`.

### Tests

`tests/RPF.Themes.Tests/FluentDictionaryTests.cs` (the seven sources, the palettes, the accent colors, the named parts and the state colors of the controls) and `FluentThemeModeTests.cs` (the theme mode of an application and of a window: loading, replacing, removing, the system theme, the synchronization with the resources, the window style and the platform handlers). `validation/ThemedControlsAot` has a Fluent case (see [Native AOT themes](native-aot-themes.md)).

Not compared with WPF's pixels.

Verified on Linux. Not verified on Windows or macOS.
