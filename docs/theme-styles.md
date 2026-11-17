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
  `SystemParameters.UxThemeName` and `UxThemeColor` still return `Aero` and `NormalColor`, which is what WPF returns on Windows 10 and 11.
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

`Button`, `ToggleButton`, `RepeatButton`, `CheckBox`, `RadioButton`, `Label` and `UserControl` now override `DefaultStyleKey` with their own types, as in WPF. So do `ScrollBar`, `ScrollViewer`, `Thumb` and `GridSplitter`; `GridSplitter` has no Aero2 style yet and keeps its own drawing instead of
taking the thumb style. The track of a scroll bar template is built as a `FrameworkElementFactory` of `Track` whose child factories are its
parts: the first repeat button is the decrease button, the second the increase button and a thumb is the thumb. This stands in for the
property elements `Track.DecreaseRepeatButton`, `Track.IncreaseRepeatButton` and `Track.Thumb` of the XAML. The `ResizeGrip` style is not
ported. See [scroll viewers and scroll bars](templated-scroll-viewer.md) for the control code.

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

## Deviations from WPF

- A `ContentControl`, `HeaderedContentControl`, `ItemsControl`, `HeaderedItemsControl` or `GroupItem` whose `Template` is null (for example with
  `OverridesDefaultStyle` set, or a root element that was never initialized and so never looked up its theme style) still presents its
  content, header and items in RPF's own layout; WPF shows nothing then. RPF's `ContentPresenter` derives from `ContentControl` and uses this
  presentation, and the controls whose theme styles are not ported yet (tab, menu and others)
  rely on it.
- If the theme assembly of the current theme registers no dictionary for PresentationFramework, `PresentationFramework.Aero2`'s
  `themes/aero2.normalcolor` is used instead of no theme style. This affects the classic theme used under high contrast, until the Classic
  theme is ported. WPF would find the classic dictionary there.
- The Windows visual style name is not read from `uxtheme.dll`. Every supported Windows version reports "aero", which maps to Aero2.
- When another thread asks for the theme style of an element, for example from `EndInit` on a worker thread, the answer comes from the
  `DefaultStyleKey` metadata of the element's type, because its local values cannot be read from that thread.
- The popup of the combo box template has no binding of `IsOpen` to `IsDropDownOpen`: the combo box opens and closes the popup itself (see above), and the
  popup reports a close by the user (a click outside, the loss of the window) back to the combo box. The toggle button is bound two way, as in WPF.
  `AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures` and `FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering` do not
  exist: the setters of the text box style of the combo box that WPF applies while the first is false (the automation name, labeled-by and help
  text of the combo box) are applied always, and the ones it applies while the second is false are left out, as its default is true.
- `GridView` has no theme styles yet (`GridViewStyleKey`, `GridViewItemContainerStyleKey`, the scroll viewer and column header styles), so a `ListView`
  with a `GridView` has no template and keeps its own presentation of the header row above the rows, while one without a view takes the style of
  `ListBox`. The key `ł` (the border brush that the list box shares with the tree view and the text box) and the key of the white brush of the text box
  of an editable combo box (U+010F) are defined with their families; the author of the `TextBox` style must not define them again.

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

The styles of `Window`, `ResizeGrip` and `Hyperlink` and `Page` are not ported. `ResizeGrip` needs `Window.IWindowServiceProperty` and the `SetResizeGripControl` link of `Window`, `Hyperlink` is a text element rather than a control and was not looked at in this batch, and `Window` needs the adorner decorator and the resize grip together. `Page` does not use the template machinery of `Control`.

Verified on Linux. Not verified on Windows or macOS, not verified under a Native AOT publish, and not compared with WPF's pixels.
