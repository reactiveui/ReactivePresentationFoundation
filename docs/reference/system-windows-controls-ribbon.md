# System.Windows.Controls.Ribbon

[Docs](../README.md) > [API reference](README.md) > System.Windows.Controls.Ribbon

A ribbon is a tabbed toolbar across the top of a window. These namespaces hold the ribbon controls, their key tips and the parts that lay them out. The [Ribbon page](../controls/ribbon.md) teaches how to add the `RPF.Ribbon` package and build a ribbon.

This page covers `System.Windows.Controls.Ribbon`, `System.Windows.Controls.Ribbon.Primitives`, part of `System.Windows.Controls` and part of `Microsoft.Windows.Input`. It ends with the [ribbon observables](#ribbon-observables). [Member conventions](member-conventions.md) explains the members that follow a naming pattern.

## The ribbon frame

These types make the outer structure of a ribbon.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Ribbon` | class | Holds the tabs, the application menu and the quick access toolbar. | `Items`, `SelectedItem`, `ApplicationMenu`, `QuickAccessToolBar`, `ContextualTabGroups` (the list you add groups to), `IsMinimized`, `IsCollapsed` |
| `RibbonTab` | class | One page of the ribbon, which holds groups. | `Header`, `Items`, `IsSelected`, `KeyTip`, `ContextualTabGroupHeader`, `GroupSizeReductionOrder` |
| `RibbonGroup` | class | A titled block of related controls inside a tab. | `Header`, `Items`, `GroupSizeDefinitions`, `IsCollapsed`, `LargeImageSource` |
| `RibbonContextualTabGroup` | class | Names a set of tabs that you show only for some tasks. | `Header`, `Visibility`, `Ribbon` |
| `RibbonWindow` | class | A window that draws its own title bar, so the ribbon can use that space. | `Title`, `Content` |

A quick access toolbar is a short row of buttons that stays visible on every tab. An application menu is the menu at the far left of the tab row.

> [!WARNING]
> **Watch out: collapsed is not minimized.** `IsMinimized` hides the groups and keeps the tab headers. `IsCollapsed` turns on when the window is narrower than 300 units or shorter than 250 units. The `Collapsed` and `Expanded` events follow `IsCollapsed` only.

<details>
<summary><code>Ribbon</code>, <code>RibbonTab</code> and <code>RibbonGroup</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Ribbon.ApplicationMenu` | property | `RibbonApplicationMenu` | The application menu. The default is `null`. |
| `Ribbon.ContextualTabGroupsSource` | property | `IEnumerable` | The data that makes the contextual tab groups. The default is `null`. |
| `Ribbon.ContextualTabGroupStyle` | property | `Style` | The style of the group headers. The default is `null`. |
| `Ribbon.ContextualTabGroupHeaderTemplate` | property | `DataTemplate` | The look of each group header. The default is `null`. |
| `Ribbon.TabHeaderStyle` | property | `Style` | The style of the tab headers. The default is `null`. |
| `Ribbon.TabHeaderTemplate` | property | `DataTemplate` | The look of each tab header. The default is `null`. |
| `Ribbon.TitleTemplate` | property | `DataTemplate` | The look of the title. The default is `null`. |
| `Ribbon.HelpPaneContent` | property | `object` | Content beside the tab headers, such as a help button. The default is `null`. |
| `Ribbon.HelpPaneContentTemplate` | property | `DataTemplate` | The look of the help content. The default is `null`. |
| `Ribbon.IsCollapsed` | property | `bool` | Says if the ribbon is hidden for a small window. The default is `false`. |
| `Ribbon.IsDropDownOpen` | property | `bool` | Says if the minimized ribbon is showing its drop-down. The default is `false`. |
| `Ribbon.ShowQuickAccessToolBarOnTop` | property | `bool` | Puts the quick access toolbar above the tabs. The default is `true`. |
| `Ribbon.WindowIconVisibility` | property | `Visibility` | Shows or hides the window icon. The default is `Visible`. |
| `RibbonContextualTabGroup.HeaderTemplate` | property | `DataTemplate` | The look of the header. The default is `null`. |
| `RibbonContextualTabGroup.HeaderTemplateSelector` | property | `DataTemplateSelector` | Picks the header template. The default is `null`. |
| `RibbonContextualTabGroup.HeaderStringFormat` | property | `string` | Formats the header text. The default is `null`. |
| `RibbonTab.ContextualTabGroupHeader` | property | `object` | Ties the tab to a contextual tab group. The default is `null`. |
| `RibbonTab.GroupSizeReductionOrder` | property | `StringCollection` | Which group shrinks first. The default is `null`. |
| `RibbonTab.HeaderStyle` | property | `Style` | The style of this tab's header. The default is `null`. |
| `RibbonGroup.IsDropDownOpen` | property | `bool` | Says if a collapsed group shows its drop-down. The default is `false`. |
| `Ribbon.IsMinimized` | property | `bool` | Whether only the tab names show. The default is `false`. |
| `RibbonTab.IsSelected` | property | `bool` | Whether this tab is open. The default is `false`. |
| `RibbonContextualTabGroup.Header` | property | `object` | The title of the tab group. The default is `null`. |
| `Ribbon.QuickAccessToolBar` | property | `RibbonQuickAccessToolBar` | The quick access toolbar. The default for `QuickAccessToolBar` is `null`. |
| `Ribbon.Title` | property | `object` | The title of the ribbon. The default for `Title` is `null`. Inside a `RibbonWindow`, a window title that is not empty replaces it. |
| `Ribbon.CheckedBackground` | property | `Brush` | The background while checked. The default for `CheckedBackground` is `null`. |
| `Ribbon.CheckedBorderBrush` | property | `Brush` | The border while checked. The default for `CheckedBorderBrush` is `null`. |
| `Ribbon.FocusedBackground` | property | `Brush` | The background with focus. The default for `FocusedBackground` is `null`. |
| `Ribbon.FocusedBorderBrush` | property | `Brush` | The border with focus. The default for `FocusedBorderBrush` is `null`. |
| `Ribbon.MouseOverBackground` | property | `Brush` | The background under the pointer. The default for `MouseOverBackground` is `null`. |
| `Ribbon.MouseOverBorderBrush` | property | `Brush` | The border under the pointer. The default for `MouseOverBorderBrush` is `null`. |
| `Ribbon.PressedBackground` | property | `Brush` | The background while pressed. The default for `PressedBackground` is `null`. |
| `Ribbon.PressedBorderBrush` | property | `Brush` | The border while pressed. The default for `PressedBorderBrush` is `null`. |

</details>

## Buttons and input controls

A ribbon control is a control made to sit in a ribbon group. The controls in this table share these members.

- `Label` is the text of the control. `SmallImageSource` and `LargeImageSource` set its pictures.
- `KeyTip` sets the letters that run it from the keyboard.
- `ToolTipTitle`, `ToolTipDescription`, `ToolTipImageSource` and three `ToolTipFooter...` properties fill its hint box.
- `QuickAccessToolBarId` identifies its copy in the quick access toolbar.
- `Ribbon` returns the ribbon that holds the control.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonButton` | class | Runs one action when clicked. | `Click`, `Command`, `CornerRadius` |
| `RibbonToggleButton` | class | A button that stays pressed until clicked again. | `IsChecked`, `Checked`, `Unchecked` |
| `RibbonCheckBox` | class | Turns one choice on or off. | `IsChecked`, `Checked`, `Unchecked` |
| `RibbonRadioButton` | class | Picks one choice from a set. | `IsChecked`, `GroupName` |
| `RibbonTextBox` | class | Lets the user type in the ribbon. | `Text`, `TextBoxWidth`, `Command`, `CommandParameter` |
| `RibbonSeparator` | class | Draws a divider, which can have a `Label`. | `Label`, `Ribbon` |
| `RibbonControlGroup` | class | Keeps small controls together as one block. | `Items`, `ControlSizeDefinition` |
| `RibbonControl` | class | Wraps any other content so it can take part in ribbon sizing. | `Content`, `ControlSizeDefinition` |
| `RibbonContentPresenter` | class | Shows content inside a ribbon template and follows ribbon sizing. | `ControlSizeDefinition`, `IsInControlGroup` |

`RibbonSeparator`, `RibbonControlGroup`, `RibbonControl` and `RibbonContentPresenter` have only some of the shared members.

The `CanAddToQuickAccessToolBarDirectly` property lets the user add a control to the quick access toolbar.

<details>
<summary><code>CanAddToQuickAccessToolBarDirectly</code> defaults</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RibbonButton.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonToggleButton.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonCheckBox.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonRadioButton.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonTextBox.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonMenuButton.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonMenuItem.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonGallery.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |
| `RibbonGroup.CanAddToQuickAccessToolBarDirectly` | property | `bool` | The default for `CanAddToQuickAccessToolBarDirectly` is `true`. |

</details>

<details>
<summary><code>RibbonTextBox</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextBoxWidth` | property | `double` | The width of the text box. The default is `0`. |
| `CommandTarget` | property | `IInputElement` | The element the command acts on. The default is `null`. |

</details>

## Menus, drop-downs and galleries

A gallery is a list of choices shown as tiles, often in named categories. These controls open a list below or beside themselves.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonMenuButton` | class | A button that opens a menu. | `Items`, `IsDropDownOpen`, `DropDownOpened`, `DropDownClosed`, `CanUserResizeVertically` |
| `RibbonSplitButton` | class | A button with one part that runs an action and one part that opens a menu. | `Command`, `Click`, `IsCheckable`, `IsChecked`, `LabelPosition` |
| `RibbonMenuItem` | class | One entry in a ribbon menu, which can hold more entries. | `Header`, `ImageSource`, `QuickAccessToolBarImageSource`, `Items` |
| `RibbonSplitMenuItem` | class | A menu entry with a separate part that opens its own submenu. | `Header`, `Command`, `HeaderKeyTip`, `DropDownToolTipTitle` |
| `RibbonApplicationMenu` | class | The application menu, with side and bottom panes. | `AuxiliaryPaneContent`, `FooterPaneContent` |
| `RibbonApplicationMenuItem` | class | An entry in the application menu. | `Level`, `Header`, `ImageSource` |
| `RibbonApplicationSplitMenuItem` | class | A split entry in the application menu. | `Level`, `HeaderKeyTip` |
| `RibbonComboBox` | class | A drop-down list with a box that shows the choice. | `IsEditable`, `IsReadOnly`, `Text`, `SelectionBoxItem`, `SelectionBoxWidth` |
| `RibbonGallery` | class | Shows choices as tiles and keeps track of the selected one. | `SelectedItem`, `SelectedValue`, `SelectedValuePath`, `SelectionChanged`, `Command`, `CanUserFilter`, `ScrollIntoView`, `AllFilterItem` (static, the "show all" filter entry), `FilterCommand` (static routed command that changes the filter) |
| `RibbonGalleryCategory` | class | A titled section of a gallery. | `Header`, `Items`, `MinColumnCount`, `MaxColumnCount` |
| `RibbonGalleryItem` | class | One tile in a gallery. | `Content`, `IsSelected`, `IsHighlighted`, `Selected`, `Unselected` |
| `RibbonFilterMenuButton` | class | The button in a gallery that chooses which category to show. | `Items`, `IsDropDownOpen` |
| `RibbonContextMenu` | class | The right-click menu of ribbon controls. | `HasGallery`, `Items` |

`RibbonGallery` also raises its `Command` when the user picks a tile. Set `CanUserFilter` to let the user show one category at a time.

<details>
<summary><code>RibbonMenuButton</code> and <code>RibbonMenuItem</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RibbonMenuButton.IsDropDownOpen` | property | `bool` | Says if the menu is open. The default is `false`. |
| `RibbonMenuButton.DropDownHeight` | property | `double` | The menu height. The default is `NaN`, which means automatic. |
| `RibbonMenuButton.CanUserResizeVertically` | property | `bool` | Lets the user drag the menu taller. The default is `false`. |
| `RibbonMenuButton.CanUserResizeHorizontally` | property | `bool` | Lets the user drag the menu wider. The default is `false`. |
| `RibbonMenuItem.DropDownHeight` | property | `double` | The submenu height. The default is `NaN`, which means automatic. |
| `RibbonMenuItem.CanUserResizeVertically` | property | `bool` | Lets the user drag the submenu taller. The default is `false`. |
| `RibbonMenuItem.CanUserResizeHorizontally` | property | `bool` | Lets the user drag the submenu wider. The default is `false`. |
| `RibbonMenuItem.QuickAccessToolBarImageSource` | property | `ImageSource` | The picture of the toolbar copy. The default is `null`. |
| `RibbonMenuItem.KeyTip` | property | `string` | The letters that run the entry. The default for `KeyTip` is `null`. |
| `RibbonGalleryItem.KeyTip` | property | `string` | The letters that pick the tile. The default for `KeyTip` is `null`. |

</details>

<details>
<summary><code>RibbonSplitButton</code>, <code>RibbonComboBox</code> and <code>RibbonApplicationMenu</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RibbonSplitButton.Command` | property | `ICommand` | The command the action part runs. The default is `null`. |
| `RibbonSplitButton.CommandParameter` | property | `object` | The value passed to the command. The default is `null`. |
| `RibbonSplitButton.CommandTarget` | property | `IInputElement` | The element the command acts on. The default is `null`. |
| `RibbonSplitButton.IsCheckable` | property | `bool` | Makes the action part a toggle. The default is `false`. |
| `RibbonSplitButton.IsChecked` | property | `bool` | Says if the toggle is pressed. The default is `false`. |
| `RibbonSplitButton.LabelPosition` | property | `RibbonSplitButtonLabelPosition` | Which half shows the label. The default is `Header`. |
| `RibbonSplitButton.HeaderKeyTip` | property | `string` | The key tip of the action part. The default is `null`. |
| `RibbonSplitButton.HeaderQuickAccessToolBarId` | property | `object` | Identifies the toolbar copy of the action part. The default is `null`. |
| `RibbonComboBox.IsEditable` | property | `bool` | Lets the user type in the box. The default is `false`. |
| `RibbonComboBox.StaysOpenOnEdit` | property | `bool` | Keeps the list open while typing. The default is `false`. |
| `RibbonComboBox.SelectionBoxWidth` | property | `double` | The width of the box. The default is `0`. |
| `RibbonComboBox.Text` | property | `string` | The text in the box. The default is empty. |
| `RibbonApplicationMenu.AuxiliaryPaneContent` | property | `object` | Content of the side pane. The default is `null`. |
| `RibbonApplicationMenu.AuxiliaryPaneContentTemplate` | property | `DataTemplate` | The look of the side pane. The default is `null`. |
| `RibbonApplicationMenu.AuxiliaryPaneContentTemplateSelector` | property | `DataTemplateSelector` | Picks the side pane template. The default is `null`. |
| `RibbonApplicationMenu.FooterPaneContent` | property | `object` | Content of the bottom pane. The default is `null`. |
| `RibbonApplicationMenu.FooterPaneContentTemplate` | property | `DataTemplate` | The look of the bottom pane. The default is `null`. |
| `RibbonApplicationMenu.FooterPaneContentTemplateSelector` | property | `DataTemplateSelector` | Picks the bottom pane template. The default is `null`. |

</details>

<details>
<summary><code>RibbonGallery</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SelectedItem` | property | `object` | The chosen item. The default is `null`. |
| `SelectedValue` | property | `object` | The chosen item's value. The default is `null`. |
| `SelectedValuePath` | property | `string` | The property that gives the value. The default is an empty string. |
| `IsSynchronizedWithCurrentItem` | property | `bool?` | Follows the current item of the list. The default is `null`. |
| `MinColumnCount` | property | `int` | The fewest columns. The default is `1`. |
| `MaxColumnCount` | property | `int` | The most columns. The default is `int.MaxValue` (no limit). |
| `ColumnsStretchToFill` | property | `bool` | Widens columns to fill the space. The default is `false`. |
| `IsSharedColumnSizeScope` | property | `bool` | Gives all categories the same column widths. The default is `true`. |
| `CanUserFilter` | property | `bool` | Lets the user choose one category. The default is `false`. |
| `CategoryStyle` | property | `Style` | The style of each category. The default is `null`. |
| `CategoryTemplate` | property | `DataTemplate` | The look of each category. The default is `null`. |
| `GalleryItemStyle` | property | `Style` | The style of each tile. The default is `null`. |
| `GalleryItemTemplate` | property | `DataTemplate` | The look of each tile. The default is `null`. |
| `FilterMenuButtonStyle` | property | `Style` | The style of the filter button. The default is `null`. |
| `FilterPaneContent` | property | `object` | Extra content beside the filter button. The default is `null`. |
| `FilterPaneContentTemplate` | property | `DataTemplate` | The look of that content. The default is `null`. |
| `CommandTarget` | property | `IInputElement` | The element the command acts on. The default is `null`. |
| `PreviewCommandParameter` | property | `object` | The value passed to a preview. The default is `null`. |
| `RibbonGalleryItem.IsSelected` | property | `bool` | Whether the tile is picked. The default is `false`. |

</details>

<details>
<summary><code>RibbonGalleryCategory</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MinColumnCount` | property | `int` | The fewest columns in the category. The default is `1`. |
| `MaxColumnCount` | property | `int` | The most columns in the category. The default is `int.MaxValue` (no limit). |
| `ColumnsStretchToFill` | property | `bool` | Widens columns to fill the space. The default is `false`. |
| `IsSharedColumnSizeScope` | property | `bool` | Shares column widths with the gallery. The default is `false`. |
| `HeaderVisibility` | property | `Visibility` | Shows or hides the category title. The default is `Visible`. |

</details>

## Key tips

A key tip is the letter or letters shown over a control when the user presses Alt or F10. Typing them uses the control. These types are in `System.Windows.Controls`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `KeyTipService` | class | Sets key tips on any element and reports when they appear or are typed. | `SetKeyTip`, `SetKeyTipStyle`, `SetIsKeyTipScope`, `DismissKeyTips`, `AddKeyTipAccessedHandler` |
| `KeyTipControl` | class | Draws the small box that holds the key tip letters. | `Text` |
| `ActivatingKeyTipEventArgs` | class | Lets a handler move or hide a key tip before it appears. | `KeyTipVisibility`, `PlacementTarget`, `KeyTipHorizontalPlacement`, `KeyTipVerticalPlacement`, `KeyTipHorizontalOffset`, `KeyTipVerticalOffset` |
| `ActivatingKeyTipEventHandler` | delegate | Handles the event raised before a key tip appears. | Takes the sender and `ActivatingKeyTipEventArgs` |
| `KeyTipAccessedEventArgs` | class | Reports that the user typed a key tip. | `TargetKeyTipScope` |
| `KeyTipAccessedEventHandler` | delegate | Handles the event raised when a key tip is typed. | Takes the sender and `KeyTipAccessedEventArgs` |
| `KeyTipHorizontalPlacement` | enum | Lines up a key tip left to right against its control. | Values: `KeyTipLeftAtTargetLeft`, `KeyTipLeftAtTargetCenter`, `KeyTipLeftAtTargetRight`, `KeyTipCenterAtTargetLeft`, `KeyTipCenterAtTargetCenter`, `KeyTipCenterAtTargetRight`, `KeyTipRightAtTargetLeft`, `KeyTipRightAtTargetCenter`, `KeyTipRightAtTargetRight` |
| `KeyTipVerticalPlacement` | enum | Lines up a key tip top to bottom against its control. | Values: `KeyTipTopAtTargetTop`, `KeyTipTopAtTargetCenter`, `KeyTipTopAtTargetBottom`, `KeyTipCenterAtTargetTop`, `KeyTipCenterAtTargetCenter`, `KeyTipCenterAtTargetBottom`, `KeyTipBottomAtTargetTop`, `KeyTipBottomAtTargetCenter`, `KeyTipBottomAtTargetBottom` |

A key tip scope is an element whose key tips form their own level. The user reaches them after choosing the element.

<details>
<summary><code>KeyTipControl</code> and <code>ActivatingKeyTipEventArgs</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `KeyTipControl.Text` | property | `string` | The letters in the box. The default is an empty string. |
| `KeyTipHorizontalOffset` | property | `double` | Moves the key tip sideways. Throws `ArgumentException` for `NaN` or an infinite value. |
| `KeyTipVerticalOffset` | property | `double` | Moves the key tip up or down. Throws `ArgumentException` for `NaN` or an infinite value. |

</details>

<details>
<summary><code>KeyTipService</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetKeyTip`, `SetKeyTip` | attached property | `string` on `DependencyObject` | The letters that run the element. Default `null`. |
| `GetKeyTipStyle`, `SetKeyTipStyle` | attached property | `Style` on `DependencyObject` | The style of the key tip box. Default `null`. |
| `GetIsKeyTipScope`, `SetIsKeyTipScope` | attached property | `bool` on `DependencyObject` | Makes the element start a new level of key tips. Default `false`. |
| `AddActivatingKeyTipHandler`, `RemoveActivatingKeyTipHandler` | attached event | `ActivatingKeyTipEventHandler` | Raised before a key tip shows. You can move or hide it. |
| `AddPreviewKeyTipAccessedHandler`, `RemovePreviewKeyTipAccessedHandler` | attached event | `KeyTipAccessedEventHandler` | Raised first, from the window down, when the user types a key tip. |
| `AddKeyTipAccessedHandler`, `RemoveKeyTipAccessedHandler` | attached event | `KeyTipAccessedEventHandler` | Raised from the element up, when the user types a key tip. |
| `DismissKeyTips` | method | static `()` → `void` | Leaves key tip mode. |

</details>

The `Get` and `Set` methods throw `ArgumentNullException` for a `null` element. The identifier fields are `KeyTipProperty`, `KeyTipStyleProperty`, `IsKeyTipScopeProperty`, `ActivatingKeyTipEvent`, `PreviewKeyTipAccessedEvent` and `KeyTipAccessedEvent`.

## Sizing and resizing

A ribbon shrinks its groups when the window gets narrower. A size definition is a description of how large a control or group may be at one step of that shrinking. The table below also uses [freezable](../fundamentals/dependency-properties.md) objects.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonControlSizeDefinition` | class | A freezable object that describes one size of one control. | `ImageSize`, `IsLabelVisible`, `IsCollapsed`, `Width`, `MinWidth`, `MaxWidth` |
| `RibbonControlSizeDefinitionCollection` | class | A list of control size definitions. | `Add`, `Count` |
| `RibbonGroupSizeDefinitionBase` | class | The base of the two kinds of group size definition. | `IsCollapsed` |
| `RibbonGroupSizeDefinition` | class | Gives a size to each control in a group, for one step. | `ControlSizeDefinitions`, `IsCollapsed` |
| `RibbonGroupTemplateSizeDefinition` | class | Replaces the look of a group with a template, for one step. | `ContentTemplate`, `IsCollapsed` |
| `RibbonGroupSizeDefinitionBaseCollection` | class | The list of steps that a group can take. | `Add`, `Count` |
| `RibbonControlLength` | struct | A width given in pixels, in items, as a share of space or automatic. | `Value`, `RibbonControlLengthUnitType`, `IsAuto`, `IsAbsolute`, `IsStar`, `Auto` |
| `RibbonControlLengthUnitType` | enum | Says what the number in a `RibbonControlLength` means. | Values: `Auto`, `Pixel`, `Item`, `Star` |
| `RibbonImageSize` | enum | Says which picture a control shows. | Values: `Collapsed`, `Small`, `Large` |
| `StringCollectionConverter` | class | Turns comma-separated text into a list, for example for `GroupSizeReductionOrder`. | `ConvertFrom`, `ConvertTo` |
| `RibbonControlLengthConverter` | class | Turns text into a `RibbonControlLength`. | `ConvertFrom`, `ConvertTo` |

`GroupSizeReductionOrder` on a `RibbonTab` lists which group shrinks first.

<details>
<summary>Size definition members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RibbonControlSizeDefinition.ImageSize` | property | `RibbonImageSize` | Which picture shows. The default is `Large`. |
| `RibbonControlSizeDefinition.IsLabelVisible` | property | `bool` | Shows the label. The default is `true`. |
| `RibbonControlSizeDefinition.IsCollapsed` | property | `bool` | Hides the control. The default is `false`. |
| `RibbonControlSizeDefinition.Width` | property | `RibbonControlLength` | The width. The default is `Auto`. |
| `RibbonControlSizeDefinition.MinWidth` | property | `RibbonControlLength` | The smallest width. The default is `0`. |
| `RibbonControlSizeDefinition.MaxWidth` | property | `RibbonControlLength` | The largest width. The default is positive infinity (no limit). |
| `RibbonGroupSizeDefinitionBase.IsCollapsed` | property | `bool` | Collapses the group at this step. The default is `false`. |
| `RibbonGroupSizeDefinition.ControlSizeDefinitions` | property | `RibbonControlSizeDefinitionCollection` | One size for each control. The default is an empty list that the constructor creates. |
| `RibbonGroupTemplateSizeDefinition.ContentTemplate` | property | `DataTemplate` | The look of the group at this step. The default is `null`. |
| `RibbonControlLength` | constructor | `RibbonControlLength(double value)`<br>`RibbonControlLength(double value, RibbonControlLengthUnitType type)` | Throws `ArgumentException` for `NaN`, an infinite `Star` value or an unknown unit. |

</details>

## Commands, attached values and events

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonCommands` | class | Holds the commands that the ribbon's right-click menus run. | `AddToQuickAccessToolBarCommand`, `RemoveFromQuickAccessToolBarCommand`, `MinimizeRibbonCommand`, `MaximizeRibbonCommand`, `ShowQuickAccessToolBarAboveRibbonCommand`, `ShowQuickAccessToolBarBelowRibbonCommand` |
| `RibbonControlService` | class | Defines the attached properties that ribbon controls share, so your own control can use them. | `GetLabel`, `SetLabel`, `SetLargeImageSource`, `SetToolTipTitle`, `SetQuickAccessToolBarId`, `AddDismissPopupHandler` |
| `RibbonDismissPopupEventArgs` | class | Carries the request to close open drop-downs. | `DismissMode` |
| `RibbonDismissPopupEventHandler` | delegate | Handles a request to close drop-downs. | Takes the sender and `RibbonDismissPopupEventArgs` |
| `RibbonDismissPopupMode` | enum | Says when a drop-down closes. | Values: `Always`, `MousePhysicallyNotOver` |
| `RibbonApplicationMenuItemLevel` | enum | Places an entry in the application menu. | Values: `Top`, `Middle`, `Sub` |
| `RibbonSplitButtonLabelPosition` | enum | Says which half of a split button shows the label. | Values: `Header`, `DropDown` |

<details>
<summary><code>RibbonControlService</code> members</summary>

**Attached properties you set**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetLabel`, `SetLabel` | attached property | `string` on `DependencyObject` | The text of the control. Default `null`. |
| `GetLargeImageSource`, `SetLargeImageSource` | attached property | `ImageSource` on `DependencyObject` | The large picture. Default `null`. |
| `GetSmallImageSource`, `SetSmallImageSource` | attached property | `ImageSource` on `DependencyObject` | The small picture. Default `null`. |
| `GetToolTipTitle`, `SetToolTipTitle` | attached property | `string` on `DependencyObject` | The title of the hint box. Default `null`. |
| `GetToolTipDescription`, `SetToolTipDescription` | attached property | `string` on `DependencyObject` | The text of the hint box. Default `null`. |
| `GetToolTipImageSource`, `SetToolTipImageSource` | attached property | `ImageSource` on `DependencyObject` | The picture of the hint box. Default `null`. |
| `GetToolTipFooterTitle`, `SetToolTipFooterTitle` | attached property | `string` on `DependencyObject` | The footer title. Default `null`. |
| `GetToolTipFooterDescription`, `SetToolTipFooterDescription` | attached property | `string` on `DependencyObject` | The footer text. Default `null`. |
| `GetToolTipFooterImageSource`, `SetToolTipFooterImageSource` | attached property | `ImageSource` on `DependencyObject` | The footer picture. Default `null`. |
| `GetMouseOverBackground`, `SetMouseOverBackground` | attached property | `Brush` on `DependencyObject` | The background under the pointer. Default `null`. |
| `GetMouseOverBorderBrush`, `SetMouseOverBorderBrush` | attached property | `Brush` on `DependencyObject` | The border under the pointer. Default `null`. |
| `GetPressedBackground`, `SetPressedBackground` | attached property | `Brush` on `DependencyObject` | The background while pressed. Default `null`. |
| `GetPressedBorderBrush`, `SetPressedBorderBrush` | attached property | `Brush` on `DependencyObject` | The border while pressed. Default `null`. |
| `GetCheckedBackground`, `SetCheckedBackground` | attached property | `Brush` on `DependencyObject` | The background while checked. Default `null`. |
| `GetCheckedBorderBrush`, `SetCheckedBorderBrush` | attached property | `Brush` on `DependencyObject` | The border while checked. Default `null`. |
| `GetFocusedBackground`, `SetFocusedBackground` | attached property | `Brush` on `DependencyObject` | The background with focus. Default `null`. |
| `GetFocusedBorderBrush`, `SetFocusedBorderBrush` | attached property | `Brush` on `DependencyObject` | The border with focus. Default `null`. |
| `GetCornerRadius`, `SetCornerRadius` | attached property | `CornerRadius` on `DependencyObject` | How round the corners are. Default zero. |
| `GetControlSizeDefinition`, `SetControlSizeDefinition` | attached property | `RibbonControlSizeDefinition` on `DependencyObject` | The size of the control now. A `null` value uses the default definition. |
| `GetDefaultControlSizeDefinition`, `SetDefaultControlSizeDefinition` | attached property | `RibbonControlSizeDefinition` on `DependencyObject` | The size used when none is set. A `null` value is worked out from the pictures and label. |
| `GetQuickAccessToolBarControlSizeDefinition`, `SetQuickAccessToolBarControlSizeDefinition` | attached property | `RibbonControlSizeDefinition` on `DependencyObject` | The size of the copy in the quick access toolbar. Default `null`. |
| `GetCanAddToQuickAccessToolBarDirectly`, `SetCanAddToQuickAccessToolBarDirectly` | attached property | `bool` on `DependencyObject` | Lets the user add the control to the quick access toolbar. Default `false`. |
| `GetQuickAccessToolBarId`, `SetQuickAccessToolBarId` | attached property | `object` on `DependencyObject` | Identifies the control in the quick access toolbar. Default `null`. |

**Values you only read**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetRibbon` | method | static `(DependencyObject element)` → `Ribbon` | The ribbon that holds the element. Children inherit it. Throws `ArgumentNullException` for `null`. |
| `GetIsInControlGroup` | method | static `(DependencyObject element)` → `bool` | Says whether the element is in a control group. |
| `GetIsInQuickAccessToolBar` | method | static `(DependencyObject element)` → `bool` | Says whether the element is in the quick access toolbar. |
| `GetShowKeyboardCues` | method | static `(DependencyObject element)` → `bool` | Says whether to draw keyboard focus cues. |

**Events**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddDismissPopupHandler`, `RemoveDismissPopupHandler` | attached event | `RibbonDismissPopupEventHandler` | Adds or removes a handler for the request to close drop-downs. |

</details>

The `Get` and `Set` methods throw `ArgumentNullException` for a `null` element. The identifier of the event is `DismissPopupEvent`. The property identifiers are:

- `LabelProperty`, `LargeImageSourceProperty`, `SmallImageSourceProperty`, `RibbonProperty`
- `ToolTipTitleProperty`, `ToolTipDescriptionProperty`, `ToolTipImageSourceProperty`
- `ToolTipFooterTitleProperty`, `ToolTipFooterDescriptionProperty`, `ToolTipFooterImageSourceProperty`
- `MouseOverBackgroundProperty`, `MouseOverBorderBrushProperty`, `PressedBackgroundProperty`, `PressedBorderBrushProperty`
- `CheckedBackgroundProperty`, `CheckedBorderBrushProperty`, `FocusedBackgroundProperty`, `FocusedBorderBrushProperty`
- `CornerRadiusProperty`, `ControlSizeDefinitionProperty`, `DefaultControlSizeDefinitionProperty`, `QuickAccessToolBarControlSizeDefinitionProperty`
- `CanAddToQuickAccessToolBarDirectlyProperty`, `QuickAccessToolBarIdProperty`, `IsInControlGroupProperty`, `IsInQuickAccessToolBarProperty`, `ShowKeyboardCuesProperty`

## Quick access toolbar and hints

The quick access toolbar holds copies of controls. When the user adds a control, the ribbon raises an event so that you can supply the copy.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonQuickAccessToolBar` | class | The row of always visible buttons. | `Items`, `CustomizeMenuButton`, `HasOverflowItems`, `IsOverflowOpen`, `AddCloneHandler`, `RemoveCloneHandler`, `CloneEvent`, `GetIsOverflowItem`, `IsOverflowItemProperty` |
| `RibbonQuickAccessToolBarCloneEventArgs` | class | Lets you supply the copy of a control that is being added. | `InstanceToBeCloned`, `CloneInstance` |
| `RibbonQuickAccessToolBarCloneEventHandler` | delegate | Handles the request for a copy. | Takes the sender and `RibbonQuickAccessToolBarCloneEventArgs` |
| `RibbonToolTip` | class | A larger hint box with a title, text, picture and footer. | `Title`, `Description`, `ImageSource`, `FooterTitle`, `FooterDescription` |
| `RibbonTwoLineText` | class | Draws a label on up to two lines. | `Text`, `TextAlignment`, `TextTrimming`, `SetHasTwoLines`, `HasTwoLinesProperty`, `SetPathData`, `PathDataProperty` (a shape drawn after the text) |

An overflow item is one that does not fit and moves into a small drop-down.

<details>
<summary><code>RibbonQuickAccessToolBar</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsOverflowOpen` | property | `bool` | Says if the overflow drop-down is open. The default is `false`. |
| `RibbonTwoLineText.Text` | property | `string` | The label text. The default is empty. |

</details>

## Preview commands

A preview shows the effect of a choice before the user commits to it. For example, text changes font while the pointer rests on a font tile. These types are in `Microsoft.Windows.Input`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IPreviewCommand` | interface | A command that can also show and undo a preview. | `Preview`, `CancelPreview`, `Execute`, `CanExecute` |
| `IPreviewCommandSource` | interface | A control that passes a value to a preview. `RibbonGallery` implements it. | `PreviewCommandParameter`, `Command`, `CommandParameter` |

`RibbonGallery` calls `Preview` when the highlighted tile changes. It calls `CancelPreview` to undo the preview.

> [!WARNING]
> **Watch out: routed commands have no preview.** A routed command, such as those in `ApplicationCommands`, is never previewed, even if you expect it. Use your own class that implements `IPreviewCommand`.

## Contextual tabs, headers and layout parts

These types are the pieces inside the default ribbon look. You use them only when you write your own ribbon template.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonTabHeader` | class | The clickable title of one tab. | `IsRibbonTabSelected`, `IsContextualTab`, `ContextualTabGroup` |
| `RibbonTabHeaderItemsControl` | class | Holds the row of tab headers. | `Items` |
| `RibbonContextualTabGroupItemsControl` | class | Holds the headers of the contextual tab groups. | `Items`, `Ribbon` |
| `RibbonTitlePanel` | class | Places the title, the quick access toolbar and contextual headers. | `Ribbon` |
| `RibbonContextualTabGroupsPanel` | class | Places contextual group headers above their tabs. | `Ribbon` |
| `RibbonTabHeadersPanel` | class | Lays out and scrolls the tab headers. `MakeVisible` throws `InvalidOperationException` for a rectangle with a `NaN` or infinite value. | `Ribbon`, `HorizontalOffset`, `LineLeft`, `LineRight` |
| `RibbonTabsPanel` | class | Lays out and scrolls the tab contents. `MakeVisible` throws `InvalidOperationException` for a rectangle with a `NaN` or infinite value. | `HorizontalOffset`, `LineLeft`, `LineRight`, `MakeVisible` |
| `RibbonGroupsPanel` | class | Lays out the groups of one tab. | `IsStarLayoutPass`, `RegisterStarLayoutProvider` |
| `RibbonGroupItemsPanel` | class | Lays out the controls of one group. | `StarLayoutCombinations`, `OnInitializeLayout` |
| `RibbonMenuItemsPanel` | class | Lays out the entries of a ribbon menu, creating only visible ones. | `IsStarLayoutPass` |
| `RibbonGalleryCategoriesPanel` | class | Lays out and scrolls the categories of a gallery. | `VerticalOffset`, `LineUp`, `LineDown`, `MakeVisible` |
| `RibbonGalleryItemsPanel` | class | Lays out the tiles of one category. | `Children` |
| `RibbonQuickAccessToolBarPanel` | class | Lays out the visible quick access buttons. | `Children` |
| `RibbonQuickAccessToolBarOverflowPanel` | class | Lays out the buttons that did not fit. | `Children` |

<details>
<summary><code>RibbonTabHeadersPanel</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Ribbon` | property | `Ribbon`, get | The ribbon that holds the panel. |
| `CanHorizontallyScroll` | property | `bool`, get and set | Always `true`. Setting it does nothing. |
| `CanVerticallyScroll` | property | `bool`, get and set | Always `false`. Setting it does nothing. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, get | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, get | The size of the visible part. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, get | How far the content is scrolled. The vertical value is always 0. |
| `ScrollOwner` | property | `ScrollViewer`, get and set | The `ScrollViewer` that drives the panel. |
| `LineLeft`, `LineRight` | method | `()` → `void` | Scrolls sideways by one step. |
| `SetHorizontalOffset` | method | `(double offset)` → `void` | Scrolls to a horizontal offset. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` → `Rect` | Scrolls until a child shows. It scrolls sideways only. |
| `LineUp`, `LineDown`, `PageUp`, `PageDown`, `PageLeft`, `PageRight`, `SetVerticalOffset` | method | `()` → `void`<br>`(double offset)` → `void` | Limit: does nothing. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` → `void` | Limit: does nothing. |

</details>

<details>
<summary><code>RibbonTabsPanel</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanHorizontallyScroll` | property | `bool`, get and set | Always `true`. Setting it does nothing. |
| `CanVerticallyScroll` | property | `bool`, get and set | Always `false`. Setting it does nothing. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, get | The width of the content. The height is always 0. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, get | The width of the visible part. The height is always 0. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, get | How far the content is scrolled. The vertical value is always 0. |
| `ScrollOwner` | property | `ScrollViewer`, get and set | The `ScrollViewer` that drives the panel. |
| `LineLeft`, `LineRight` | method | `()` → `void` | Scrolls sideways by one step. |
| `SetHorizontalOffset` | method | `(double offset)` → `void` | Scrolls to an offset. Throws `ArgumentOutOfRangeException` for `NaN`. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` → `Rect` | Scrolls until a child shows. It scrolls sideways only. |
| `LineUp`, `LineDown`, `PageUp`, `PageDown`, `PageLeft`, `PageRight`, `SetVerticalOffset` | method | `()` → `void`<br>`(double offset)` → `void` | Limit: does nothing. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` → `void` | Limit: does nothing. |

</details>

<details>
<summary><code>RibbonGalleryCategoriesPanel</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanHorizontallyScroll` | property | `bool`, get and set | Whether the panel may scroll sideways. Default `false`. |
| `CanVerticallyScroll` | property | `bool`, get and set | Whether the panel may scroll up and down. Default `true`. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, get | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, get | The size of the visible part. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, get | How far the content is scrolled. |
| `ScrollOwner` | property | `ScrollViewer`, get and set | The `ScrollViewer` that drives the panel. |
| `TargetElement` | property | `UIElement`, get | The element that needs star sizing. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` → `void` | Scrolls by one line. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` → `void` | Scrolls by one visible page. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` → `void` | Scrolls by one wheel step. |
| `SetHorizontalOffset`, `SetVerticalOffset` | method | `(double offset)` → `void` | Scrolls to an offset, kept within the content. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` → `Rect` | Scrolls until the given child area shows. |
| `OnInitializeLayout` | method | `()` → `void` | Prepares the panel before a star layout pass. |

</details>

## Star layout and converters

[Star layout](../fundamentals/layout.md) shares leftover space between items by weight.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IProvideStarLayoutInfoBase` | interface | A panel that reports which element needs star sizing. | `TargetElement`, `OnInitializeLayout` |
| `IProvideStarLayoutInfo` | interface | A panel that also reports its possible size combinations. | `StarLayoutCombinations`, `OnStarSizeAllocationCompleted` |
| `ISupportStarLayout` | interface | A panel that runs star sizing for its children. | `IsStarLayoutPass`, `RegisterStarLayoutProvider`, `UnregisterStarLayoutProvider` |
| `StarLayoutInfo` | class | The space one item asks for and receives. | `RequestedStarWeight`, `RequestedStarMinWidth`, `RequestedStarMaxWidth`, `AllocatedStarWidth` |
| `RibbonScrollButtonVisibilityConverter` | class | Decides whether a ribbon scroll button shows. | `Convert` |
| `RibbonWindowSmallIconConverter` | class | Picks the small icon for the title bar of a `RibbonWindow`. | `Convert` |

`ConvertBack` on `RibbonWindowSmallIconConverter` always throws `NotImplementedException`, as in WPF.

<details>
<summary><code>StarLayoutInfo</code> and <code>RibbonGroupsPanel</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RequestedStarWeight` | property | `double` | The share of spare space asked for. The default is `0`. |
| `RequestedStarMinWidth` | property | `double` | The smallest star width. The default is `0`. |
| `RequestedStarMaxWidth` | property | `double` | The largest star width. The default is positive infinity (no limit). |
| `AllocatedStarWidth` | property | `double` | The width the panel gives. The default is `0`. |
| `RegisterStarLayoutProvider` | method | `void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)` | `RegisterStarLayoutProvider` throws `ArgumentException` when the provider is not an `IProvideStarLayoutInfo`. |
| `UnregisterStarLayoutProvider` | method | `void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider)` | `UnregisterStarLayoutProvider` throws `ArgumentException` when the provider is not an `IProvideStarLayoutInfo`. |

</details>

## Ribbon observables

The `RPF.Reactive.Ribbon` package adds `ObserveX()` methods for the ribbon. Add it by hand, as the [Ribbon page](../controls/ribbon.md) shows. See [Reactive programming](../reactive/README.md).

### Naming rule

- Each class is named after the type it extends, plus `Observables`. `RibbonButtonObservables` extends `RibbonButton`.
- A property `X` gives `element.ObserveX()`. It sends the current value, then each change. See [Observe properties](../reactive/observe-properties.md).
- An event `E` gives `element.ObserveE()`. It sends the event arguments when the event happens. See [Observe events](../reactive/observe-events.md).
- An attached property or event gives a method on the owner type, such as `KeyTipService.ObserveKeyTip(element)`.

You do not call these classes by name. Add the `using` line for the namespace, then call the method.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

// button is a RibbonButton.
IDisposable label = button.ObserveLabel()
    .Subscribe(static text => Console.WriteLine(text));
IDisposable keyTip = KeyTipService.ObserveKeyTip(button)
    .Subscribe(static text => Console.WriteLine(text));
```

Dispose both subscriptions when you no longer need them.

### Shared member sets

Many classes add the same methods. The table below uses these set names to stay short. Each name in a set is a method without its `Observe` prefix.

| Set | Members |
| --- | --- |
| Hint | `ToolTipTitle`, `ToolTipDescription`, `ToolTipImageSource`, `ToolTipFooterTitle`, `ToolTipFooterDescription`, `ToolTipFooterImageSource` |
| Drop-down hint | `DropDownToolTipTitle`, `DropDownToolTipDescription`, `DropDownToolTipImageSource`, `DropDownToolTipFooterTitle`, `DropDownToolTipFooterDescription`, `DropDownToolTipFooterImageSource` |
| Control | `CanAddToQuickAccessToolBarDirectly`, `ControlSizeDefinition`, `IsInControlGroup`, `IsInQuickAccessToolBar`, `KeyTip`, `Label`, `LargeImageSource`, `SmallImageSource`, `QuickAccessToolBarControlSizeDefinition`, `QuickAccessToolBarId`, `Ribbon`, `FocusedBackground`, `FocusedBorderBrush`, `MouseOverBackground`, `MouseOverBorderBrush` |
| Pressed | `PressedBackground`, `PressedBorderBrush` |
| Checked | `CheckedBackground`, `CheckedBorderBrush` |

### Extension classes

A method marked "(attached)" takes the element as its argument.

| Extension class | Type it extends | Methods it adds, without `Observe` |
| --- | --- | --- |
| `KeyTipControlObservables` | `KeyTipControl` | `Text` |
| `KeyTipServiceObservables` | `KeyTipService` | `ActivatingKeyTip` (attached), `IsKeyTipScope` (attached), `KeyTip` (attached), `KeyTipAccessed` (attached), `KeyTipStyle` (attached), `PreviewKeyTipAccessed` (attached) |
| `RibbonApplicationMenuItemObservables` | `RibbonApplicationMenuItem` | `Level` |
| `RibbonApplicationMenuObservables` | `RibbonApplicationMenu` | `AuxiliaryPaneContent`, `AuxiliaryPaneContentTemplate`, `AuxiliaryPaneContentTemplateSelector`, `FooterPaneContent`, `FooterPaneContentTemplate`, `FooterPaneContentTemplateSelector` |
| `RibbonApplicationSplitMenuItemObservables` | `RibbonApplicationSplitMenuItem` | `Level` |
| `RibbonButtonObservables` | `RibbonButton` | Control set, Hint set, Pressed set, `CornerRadius`, `ShowKeyboardCues` |
| `RibbonCheckBoxObservables` | `RibbonCheckBox` | Control set, Hint set, Pressed set, Checked set, `ShowKeyboardCues` |
| `RibbonComboBoxObservables` | `RibbonComboBox` | `IsEditable`, `IsReadOnly`, `SelectionBoxItem`, `SelectionBoxItemStringFormat`, `SelectionBoxItemTemplate`, `SelectionBoxItemTemplateSelector`, `SelectionBoxWidth`, `ShowKeyboardCues`, `StaysOpenOnEdit`, `Text` |
| `RibbonContentPresenterObservables` | `RibbonContentPresenter` | `ControlSizeDefinition`, `IsInControlGroup`, `IsInQuickAccessToolBar` |
| `RibbonContextMenuObservables` | `RibbonContextMenu` | `HasGallery` |
| `RibbonContextualTabGroupItemsControlObservables` | `RibbonContextualTabGroupItemsControl` | `Ribbon` |
| `RibbonContextualTabGroupObservables` | `RibbonContextualTabGroup` | `Header`, `HeaderStringFormat`, `HeaderTemplate`, `HeaderTemplateSelector`, `Ribbon` |
| `RibbonControlGroupObservables` | `RibbonControlGroup` | `ControlSizeDefinition`, `Ribbon` |
| `RibbonControlObservables` | `RibbonControl` | `ControlSizeDefinition`, `IsInControlGroup`, `IsInQuickAccessToolBar` |
| `RibbonControlServiceObservables` | `RibbonControlService` | `CanAddToQuickAccessToolBarDirectly` (attached), `CheckedBackground` (attached), `CheckedBorderBrush` (attached), `ControlSizeDefinition` (attached), `CornerRadius` (attached), `DefaultControlSizeDefinition` (attached), `DismissPopup` (attached), `FocusedBackground` (attached), `FocusedBorderBrush` (attached), `IsInControlGroup` (attached), `IsInQuickAccessToolBar` (attached), `Label` (attached), `LargeImageSource` (attached), `MouseOverBackground` (attached), `MouseOverBorderBrush` (attached), `PressedBackground` (attached), `PressedBorderBrush` (attached), `QuickAccessToolBarControlSizeDefinition` (attached), `QuickAccessToolBarId` (attached), `Ribbon` (attached), `ShowKeyboardCues` (attached), `SmallImageSource` (attached), `ToolTipDescription` (attached), `ToolTipFooterDescription` (attached), `ToolTipFooterImageSource` (attached), `ToolTipFooterTitle` (attached), `ToolTipImageSource` (attached), `ToolTipTitle` (attached) |
| `RibbonControlSizeDefinitionObservables` | `RibbonControlSizeDefinition` | `ImageSize`, `IsCollapsed`, `IsLabelVisible`, `MaxWidth`, `MinWidth`, `Width` |
| `RibbonGalleryCategoryObservables` | `RibbonGalleryCategory` | `ColumnsStretchToFill`, `HeaderVisibility`, `IsSharedColumnSizeScope`, `MaxColumnCount`, `MinColumnCount` |
| `RibbonGalleryItemObservables` | `RibbonGalleryItem` | Hint set, Pressed set, Checked set, `IsHighlighted`, `IsPressed`, `IsSelected`, `KeyTip`, `MouseOverBackground`, `MouseOverBorderBrush`, `Ribbon`, `Selected`, `Unselected` |
| `RibbonGalleryObservables` | `RibbonGallery` | Hint set, `AllFilterItemContainerStyle`, `AllFilterItemTemplate`, `CanAddToQuickAccessToolBarDirectly`, `CanUserFilter`, `CategoryStyle`, `CategoryTemplate`, `ColumnsStretchToFill`, `Command`, `CommandParameter`, `CommandTarget`, `FilterItemContainerStyle`, `FilterItemContainerStyleSelector`, `FilterItemTemplate`, `FilterItemTemplateSelector`, `FilterMenuButtonStyle`, `FilterPaneContent`, `FilterPaneContentTemplate`, `GalleryItemStyle`, `GalleryItemTemplate`, `HighlightedItem`, `IsSharedColumnSizeScope`, `IsSynchronizedWithCurrentItem`, `MaxColumnCount`, `MinColumnCount`, `PreviewCommandParameter`, `QuickAccessToolBarId`, `Ribbon`, `SelectedItem`, `SelectedValue`, `SelectedValuePath`, `SelectionChanged`, `SmallImageSource` |
| `RibbonGroupObservables` | `RibbonGroup` | Hint set, `CanAddToQuickAccessToolBarDirectly`, `GroupSizeDefinitions`, `IsCollapsed`, `IsDropDownOpen`, `IsInQuickAccessToolBar`, `KeyTip`, `LargeImageSource`, `MouseOverBackground`, `MouseOverBorderBrush`, `QuickAccessToolBarId`, `Ribbon`, `SmallImageSource` |
| `RibbonGroupSizeDefinitionBaseObservables` | `RibbonGroupSizeDefinitionBase` | `IsCollapsed` |
| `RibbonGroupSizeDefinitionObservables` | `RibbonGroupSizeDefinition` | `ControlSizeDefinitions` |
| `RibbonGroupTemplateSizeDefinitionObservables` | `RibbonGroupTemplateSizeDefinition` | `ContentTemplate` |
| `RibbonMenuButtonObservables` | `RibbonMenuButton` | Control set, Hint set, Pressed set, `CanUserResizeHorizontally`, `CanUserResizeVertically`, `DropDownClosed`, `DropDownHeight`, `DropDownOpened`, `HasGallery`, `IsDropDownOpen`, `IsDropDownPositionedAbove` |
| `RibbonMenuItemObservables` | `RibbonMenuItem` | Hint set, Pressed set, Checked set, `CanAddToQuickAccessToolBarDirectly`, `CanUserResizeHorizontally`, `CanUserResizeVertically`, `DropDownHeight`, `HasGallery`, `ImageSource`, `IsDropDownPositionedLeft`, `KeyTip`, `MouseOverBackground`, `MouseOverBorderBrush`, `QuickAccessToolBarId`, `QuickAccessToolBarImageSource`, `Ribbon` |
| `RibbonObservables` | `Ribbon` | Pressed set, Checked set, `ApplicationMenu`, `Collapsed`, `ContextualTabGroupHeaderTemplate`, `ContextualTabGroupStyle`, `ContextualTabGroupsSource`, `Expanded`, `FocusedBackground`, `FocusedBorderBrush`, `HelpPaneContent`, `HelpPaneContentTemplate`, `IsCollapsed`, `IsDropDownOpen`, `IsHostedInRibbonWindow`, `IsMinimized`, `MouseOverBackground`, `MouseOverBorderBrush`, `QuickAccessToolBar`, `ShowQuickAccessToolBarOnTop`, `TabHeaderStyle`, `TabHeaderTemplate`, `Title`, `TitleTemplate`, `WindowIconVisibility` |
| `RibbonQuickAccessToolBarObservables` | `RibbonQuickAccessToolBar` | `CustomizeMenuButton`, `HasOverflowItems`, `IsOverflowOpen`, `Ribbon`, `Clone` (attached), `IsOverflowItem` (attached) |
| `RibbonRadioButtonObservables` | `RibbonRadioButton` | Control set, Hint set, Pressed set, Checked set, `CornerRadius`, `ShowKeyboardCues` |
| `RibbonSeparatorObservables` | `RibbonSeparator` | `Label`, `Ribbon` |
| `RibbonSplitButtonObservables` | `RibbonSplitButton` | Drop-down hint set, Checked set, `Click`, `Command`, `CommandParameter`, `CommandTarget`, `HeaderKeyTip`, `HeaderQuickAccessToolBarId`, `IsCheckable`, `IsChecked`, `LabelPosition` |
| `RibbonSplitMenuItemObservables` | `RibbonSplitMenuItem` | Drop-down hint set, `HeaderKeyTip`, `HeaderQuickAccessToolBarId` |
| `RibbonTabHeaderObservables` | `RibbonTabHeader` | Checked set, `ContextualTabGroup`, `FocusedBackground`, `FocusedBorderBrush`, `IsContextualTab`, `IsRibbonTabSelected`, `MouseOverBackground`, `MouseOverBorderBrush`, `Ribbon` |
| `RibbonTabObservables` | `RibbonTab` | `ContextualTabGroup`, `ContextualTabGroupHeader`, `GroupSizeReductionOrder`, `HeaderStyle`, `IsSelected`, `KeyTip`, `Ribbon`, `TabHeaderLeft`, `TabHeaderRight` |
| `RibbonTextBoxObservables` | `RibbonTextBox` | Control set, Hint set, `Command`, `CommandParameter`, `CommandTarget`, `ShowKeyboardCues`, `TextBoxWidth` |
| `RibbonToggleButtonObservables` | `RibbonToggleButton` | Control set, Hint set, Pressed set, Checked set, `CornerRadius`, `ShowKeyboardCues` |
| `RibbonToolTipObservables` | `RibbonToolTip` | `Description`, `FooterDescription`, `FooterImageSource`, `FooterTitle`, `HasFooter`, `HasHeader`, `ImageSource`, `IsPlacementTargetInRibbonGroup`, `Ribbon`, `Title` |
| `RibbonTwoLineTextObservables` | `RibbonTwoLineText` | `BaselineOffset`, `LineHeight`, `LineStackingStrategy`, `Padding`, `PathFill`, `PathStroke`, `Text`, `TextAlignment`, `TextDecorations`, `TextEffects`, `TextTrimming`, `HasTwoLines` (attached), `PathData` (attached) |
| `RibbonContextualTabGroupsPanelObservables` | `RibbonContextualTabGroupsPanel` | `Ribbon` |
| `RibbonGroupsPanelObservables` | `RibbonGroupsPanel` | `IsStarLayoutPass` |
| `RibbonTabHeadersPanelObservables` | `RibbonTabHeadersPanel` | `Ribbon` |
| `RibbonTitlePanelObservables` | `RibbonTitlePanel` | `Ribbon` |
| `StarLayoutInfoObservables` | `StarLayoutInfo` | `AllocatedStarWidth`, `RequestedStarMaxWidth`, `RequestedStarMinWidth`, `RequestedStarWeight` |
