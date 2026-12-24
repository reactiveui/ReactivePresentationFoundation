# System.Windows.Controls observables

[Docs](../README.md) > [API reference](README.md) > System.Windows.Controls observables

These extension classes add `ObserveX()` members to the controls and layout panels. The classes are in the `System.Windows.Controls` and `System.Windows.Controls.Primitives` namespaces.

[RPF.Reactive](rpf-reactive.md) explains the method names, the values you receive, when to dispose and how to read the tables.

> [!WARNING]
> **Watch out: the base type is in another namespace.** `button.ObserveIsPressed()` comes from `ButtonBaseObservables`, in the namespace of `ButtonBase`. Add `using System.Windows.Controls.Primitives;` or the compiler cannot find it.

## Base classes and content

Start here when a member is missing from a control's own row. Also read the rows for [`FrameworkElement` and `UIElement`](rpf-reactive-windows-and-input.md#elements-windows-and-the-application), which hold size, visibility and mouse events.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls;

// panel is a ContentControl and status is a TextBlock.
panel.ObserveHasContent()
    .Subscribe(full => status.Text = full ? "Loaded" : "Empty")
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md) shows.

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `ControlObservables` | `Control` | `ObserveBackground`, `ObserveBorderBrush`, `ObserveBorderThickness`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground`, `ObserveHorizontalContentAlignment`, `ObserveIsTabStop`, `ObservePadding`, `ObserveTabIndex`, `ObserveTemplate`, `ObserveVerticalContentAlignment` | `ObserveMouseDoubleClick`, `ObservePreviewMouseDoubleClick` |
| `ContentControlObservables` | `ContentControl` | `ObserveContent`, `ObserveContentStringFormat`, `ObserveContentTemplate`, `ObserveContentTemplateSelector`, `ObserveHasContent` | None |
| `ContentPresenterObservables` | `ContentPresenter` | `ObserveContent`, `ObserveContentSource`, `ObserveContentStringFormat`, `ObserveContentTemplate`, `ObserveContentTemplateSelector`, `ObserveRecognizesAccessKey` | None |
| `HeaderedContentControlObservables` | `HeaderedContentControl` | `ObserveHasHeader`, `ObserveHeader`, `ObserveHeaderStringFormat`, `ObserveHeaderTemplate`, `ObserveHeaderTemplateSelector` | None |
| `ItemsControlObservables` | `ItemsControl` | `ObserveAlternationCount`, `ObserveDisplayMemberPath`, `ObserveGroupStyleSelector`, `ObserveHasItems`, `ObserveIsGrouping`, `ObserveIsTextSearchCaseSensitive`, `ObserveIsTextSearchEnabled`, `ObserveItemBindingGroup`, `ObserveItemContainerStyle`, `ObserveItemContainerStyleSelector`, `ObserveItemStringFormat`, `ObserveItemTemplate`, `ObserveItemTemplateSelector`, `ObserveItemsPanel`, `ObserveItemsSource`<br>Attached: `ObserveAlternationIndex` | None |
| `HeaderedItemsControlObservables` | `HeaderedItemsControl` | `ObserveHasHeader`, `ObserveHeader`, `ObserveHeaderStringFormat`, `ObserveHeaderTemplate`, `ObserveHeaderTemplateSelector` | None |
| `ItemContainerGeneratorObservables` | `ItemContainerGenerator` | None | `ObserveItemsChanged`, `ObserveStatusChanged` |
| `PageObservables` | `Page` | `ObserveBackground`, `ObserveContent`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveForeground`, `ObserveKeepAlive`, `ObserveTemplate`, `ObserveTitle` | None |
| `FrameObservables` | `Frame` | `ObserveBackStack`, `ObserveCanGoBack`, `ObserveCanGoForward`, `ObserveForwardStack`, `ObserveJournalOwnership`, `ObserveNavigationUIVisibility`, `ObserveSandboxExternalContent`, `ObserveSource` | `ObserveContentRendered`, `ObserveFragmentNavigation`, `ObserveLoadCompleted`, `ObserveNavigated`, `ObserveNavigating`, `ObserveNavigationFailed`, `ObserveNavigationProgress`, `ObserveNavigationStopped` |

## Layout panels and sizing

These types arrange other elements. Many of their members are [attached properties](../fundamentals/attached-properties.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls;

// card is an element inside a Grid.
Grid.ObserveRow(card)
    .Subscribe(row => status.Text = $"Row {row}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `PanelObservables` | `Panel` | `ObserveBackground`, `ObserveIsItemsHost`<br>Attached: `ObserveZIndex` | None |
| `GridObservables` | `Grid` | `ObserveShowGridLines`<br>Attached: `ObserveColumn`, `ObserveColumnSpan`, `ObserveIsSharedSizeScope`, `ObserveRow`, `ObserveRowSpan` | None |
| `DefinitionBaseObservables` | `DefinitionBase` | `ObserveSharedSizeGroup` | None |
| `RowDefinitionObservables` | `RowDefinition` | `ObserveHeight`, `ObserveMaxHeight`, `ObserveMinHeight` | None |
| `ColumnDefinitionObservables` | `ColumnDefinition` | `ObserveMaxWidth`, `ObserveMinWidth`, `ObserveWidth` | None |
| `GridSplitterObservables` | `GridSplitter` | `ObserveDragIncrement`, `ObserveKeyboardIncrement`, `ObservePreviewStyle`, `ObserveResizeBehavior`, `ObserveResizeDirection`, `ObserveShowsPreview` | None |
| `CanvasObservables` | `Canvas` | Attached: `ObserveBottom`, `ObserveLeft`, `ObserveRight`, `ObserveTop` | None |
| `DockPanelObservables` | `DockPanel` | `ObserveLastChildFill`<br>Attached: `ObserveDock` | None |
| `StackPanelObservables` | `StackPanel` | `ObserveOrientation` | None |
| `VirtualizingPanelObservables` | `VirtualizingPanel` | Attached: `ObserveCacheLength`, `ObserveCacheLengthUnit`, `ObserveIsContainerVirtualizable`, `ObserveIsVirtualizing`, `ObserveIsVirtualizingWhenGrouping`, `ObserveScrollUnit`, `ObserveVirtualizationMode` | None |
| `VirtualizingStackPanelObservables` | `VirtualizingStackPanel` | `ObserveIsVirtualizing`, `ObserveOrientation`, `ObserveVirtualizationMode` | Attached: `ObserveCleanUpVirtualizedItem` |
| `WrapPanelObservables` | `WrapPanel` | `ObserveItemHeight`, `ObserveItemWidth`, `ObserveOrientation` | None |
| `BorderObservables` | `Border` | `ObserveBackground`, `ObserveBorderBrush`, `ObserveBorderThickness`, `ObserveCornerRadius`, `ObservePadding` | None |
| `ViewboxObservables` | `Viewbox` | `ObserveStretch`, `ObserveStretchDirection` | None |
| `UniformGridObservables` | `UniformGrid` | `ObserveColumns`, `ObserveFirstColumn`, `ObserveRows` | None |
| `BulletDecoratorObservables` | `BulletDecorator` | `ObserveBackground` | None |
| `SelectiveScrollingGridObservables` | `SelectiveScrollingGrid` | Attached: `ObserveSelectiveScrollingOrientation` | None |

## Buttons, menus and toolbars

Use these to react to clicks and checked states. See [Button](../controls/button.md) and [Menu](../controls/menu.md). For an application action, a [command](../fundamentals/commands.md) is often the better choice.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls.Primitives;

saveButton.ObserveClick()
    .Subscribe(_ => status.Text = "Saved")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `ButtonBaseObservables` | `ButtonBase` | `ObserveClickMode`, `ObserveCommand`, `ObserveCommandParameter`, `ObserveCommandTarget`, `ObserveIsPressed` | `ObserveClick` on `WindowsWpf`. On `Portable`, `ObserveClick()` is a method of `ButtonBase` itself. |
| `ButtonObservables` | `Button` | `ObserveIsCancel`, `ObserveIsDefault`, `ObserveIsDefaulted` | None |
| `ToggleButtonObservables` | `ToggleButton` | `ObserveIsChecked`, `ObserveIsThreeState` | `ObserveChecked`, `ObserveIndeterminate`, `ObserveUnchecked` |
| `RadioButtonObservables` | `RadioButton` | `ObserveGroupName` | None |
| `RepeatButtonObservables` | `RepeatButton` | `ObserveDelay`, `ObserveInterval` | None |
| `MenuItemObservables` | `MenuItem` | `ObserveCommand`, `ObserveCommandParameter`, `ObserveCommandTarget`, `ObserveIcon`, `ObserveInputGestureText`, `ObserveIsCheckable`, `ObserveIsChecked`, `ObserveIsHighlighted`, `ObserveIsPressed`, `ObserveIsSubmenuOpen`, `ObserveIsSuspendingPopupAnimation`, `ObserveItemContainerTemplateSelector`, `ObserveRole`, `ObserveStaysOpenOnClick`, `ObserveUsesItemContainerTemplate` | `ObserveChecked`, `ObserveClick`, `ObserveSubmenuClosed`, `ObserveSubmenuOpened`, `ObserveUnchecked` |
| `MenuObservables` | `Menu` | `ObserveIsMainMenu` | None |
| `MenuBaseObservables` | `MenuBase` | `ObserveItemContainerTemplateSelector`, `ObserveUsesItemContainerTemplate` | None |
| `ContextMenuObservables` | `ContextMenu` | `ObserveCustomPopupPlacementCallback`, `ObserveHasDropShadow`, `ObserveHorizontalOffset`, `ObserveIsOpen`, `ObservePlacement`, `ObservePlacementRectangle`, `ObservePlacementTarget`, `ObserveStaysOpen`, `ObserveVerticalOffset` | `ObserveClosed`, `ObserveOpened` |
| `ContextMenuServiceObservables` | `ContextMenuService` | Attached: `ObserveContextMenu`, `ObserveHasDropShadow`, `ObserveHorizontalOffset`, `ObserveIsEnabled`, `ObservePlacement`, `ObservePlacementRectangle`, `ObservePlacementTarget`, `ObserveShowOnDisabled`, `ObserveVerticalOffset` | Attached: `ObserveContextMenuClosing`, `ObserveContextMenuOpening` |
| `ToolBarObservables` | `ToolBar` | `ObserveBand`, `ObserveBandIndex`, `ObserveHasOverflowItems`, `ObserveIsOverflowOpen`, `ObserveOrientation`<br>Attached: `ObserveIsOverflowItem`, `ObserveOverflowMode` | None |
| `ToolBarTrayObservables` | `ToolBarTray` | `ObserveBackground`, `ObserveIsLocked`, `ObserveOrientation`<br>Attached: `ObserveIsLocked` | None |
| `ToolBarOverflowPanelObservables` | `ToolBarOverflowPanel` | `ObserveWrapWidth` | None |
| `StatusBarObservables` | `StatusBar` | `ObserveItemContainerTemplateSelector`, `ObserveUsesItemContainerTemplate` | None |

## Text and input

These types show or edit text and ink. See [TextBox](../controls/text-box.md) and [InkCanvas](../controls/ink-canvas.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls;

nameBox.ObserveText()
    .Subscribe(text => greeting.Text = $"Hello, {text}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `TextBlockObservables` | `TextBlock` | `ObserveBackground`, `ObserveBaselineOffset`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground`, `ObserveIsHyphenationEnabled`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObservePadding`, `ObserveText`, `ObserveTextAlignment`, `ObserveTextDecorations`, `ObserveTextEffects`, `ObserveTextTrimming`, `ObserveTextWrapping`<br>Attached: `ObserveBaselineOffset`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveTextAlignment` | None |
| `AccessTextObservables` | `AccessText` | `ObserveBackground`, `ObserveBaselineOffset`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveText`, `ObserveTextAlignment`, `ObserveTextDecorations`, `ObserveTextEffects`, `ObserveTextTrimming`, `ObserveTextWrapping` | None |
| `LabelObservables` | `Label` | `ObserveTarget` | None |
| `TextBoxBaseObservables` | `TextBoxBase` | `ObserveAcceptsReturn`, `ObserveAcceptsTab`, `ObserveAutoWordSelection`, `ObserveCaretBrush`, `ObserveHorizontalScrollBarVisibility`, `ObserveIsInactiveSelectionHighlightEnabled`, `ObserveIsReadOnly`, `ObserveIsReadOnlyCaretVisible`, `ObserveIsSelectionActive`, `ObserveIsUndoEnabled`, `ObserveSelectionBrush`, `ObserveSelectionOpacity`, `ObserveSelectionTextBrush`, `ObserveUndoLimit`, `ObserveVerticalScrollBarVisibility` | `ObserveSelectionChanged`, `ObserveTextChanged` |
| `TextBoxObservables` | `TextBox` | `ObserveCharacterCasing`, `ObserveMaxLength`, `ObserveMaxLines`, `ObserveMinLines`, `ObserveText`, `ObserveTextAlignment`, `ObserveTextDecorations`, `ObserveTextWrapping` | None |
| `PasswordBoxObservables` | `PasswordBox` | `ObserveCaretBrush`, `ObserveIsInactiveSelectionHighlightEnabled`, `ObserveIsSelectionActive`, `ObserveMaxLength`, `ObservePasswordChar`, `ObserveSelectionBrush`, `ObserveSelectionOpacity`, `ObserveSelectionTextBrush` | `ObservePasswordChanged` |
| `RichTextBoxObservables` | `RichTextBox` | `ObserveIsDocumentEnabled` | None |
| `SpellCheckObservables` | `SpellCheck` | Attached: `ObserveCustomDictionaries`, `ObserveIsEnabled`, `ObserveSpellingReform` | None |
| `TextSearchObservables` | `TextSearch` | Attached: `ObserveText`, `ObserveTextPath` | None |
| `ValidationObservables` | `Validation` | Attached: `ObserveErrorTemplate`, `ObserveErrors`, `ObserveHasError`, `ObserveValidationAdornerSite`, `ObserveValidationAdornerSiteFor` | Attached: `ObserveError` |
| `InkCanvasObservables` | `InkCanvas` | `ObserveActiveEditingMode`, `ObserveBackground`, `ObserveDefaultDrawingAttributes`, `ObserveEditingMode`, `ObserveEditingModeInverted`, `ObserveStrokes`<br>Attached: `ObserveBottom`, `ObserveLeft`, `ObserveRight`, `ObserveTop` | `ObserveActiveEditingModeChanged`, `ObserveDefaultDrawingAttributesReplaced`, `ObserveEditingModeChanged`, `ObserveEditingModeInvertedChanged`, `ObserveGesture`, `ObserveSelectionChanged`, `ObserveSelectionChanging`, `ObserveSelectionMoved`, `ObserveSelectionMoving`, `ObserveSelectionResized`, `ObserveSelectionResizing`, `ObserveStrokeCollected`, `ObserveStrokeErased`, `ObserveStrokeErasing`, `ObserveStrokesReplaced` |
| `InkPresenterObservables` | `InkPresenter` | `ObserveStrokes` | None |

## Lists, selection and trees

`Selector` holds the selection members that list controls share. See [ListBox](../controls/list-box.md), [ComboBox](../controls/combo-box.md) and [TreeView](../controls/tree-view.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls.Primitives;

// fruitList is a ListBox.
fruitList.ObserveSelectedIndex()
    .Subscribe(index => status.Text = $"Item {index}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `SelectorObservables` | `Selector` | `ObserveIsSynchronizedWithCurrentItem`, `ObserveSelectedIndex`, `ObserveSelectedItem`, `ObserveSelectedValue`, `ObserveSelectedValuePath`<br>Attached: `ObserveIsSelected`, `ObserveIsSelectionActive` | `ObserveSelectionChanged`<br>Attached: `ObserveSelected`, `ObserveUnselected` |
| `ListBoxObservables` | `ListBox` | `ObserveSelectedItems`, `ObserveSelectionMode` | None |
| `ListBoxItemObservables` | `ListBoxItem` | `ObserveIsSelected` | `ObserveSelected`, `ObserveUnselected` |
| `ComboBoxObservables` | `ComboBox` | `ObserveIsDropDownOpen`, `ObserveIsEditable`, `ObserveIsReadOnly`, `ObserveMaxDropDownHeight`, `ObserveSelectionBoxItem`, `ObserveSelectionBoxItemStringFormat`, `ObserveSelectionBoxItemTemplate`, `ObserveShouldPreserveUserEnteredPrefix`, `ObserveStaysOpenOnEdit`, `ObserveText` | `ObserveDropDownClosed`, `ObserveDropDownOpened` |
| `ComboBoxItemObservables` | `ComboBoxItem` | `ObserveIsHighlighted` | None |
| `TabControlObservables` | `TabControl` | `ObserveContentStringFormat`, `ObserveContentTemplate`, `ObserveContentTemplateSelector`, `ObserveRetainsContent`, `ObserveSelectedContent`, `ObserveSelectedContentStringFormat`, `ObserveSelectedContentTemplate`, `ObserveSelectedContentTemplateSelector`, `ObserveTabStripPlacement` | None |
| `TabItemObservables` | `TabItem` | `ObserveIsSelected`, `ObserveTabStripPlacement` | `ObserveSelected`, `ObserveUnselected` |
| `TreeViewObservables` | `TreeView` | `ObserveSelectedItem`, `ObserveSelectedValue`, `ObserveSelectedValuePath` | `ObserveSelectedItemChanged` |
| `TreeViewItemObservables` | `TreeViewItem` | `ObserveIsExpanded`, `ObserveIsSelected`, `ObserveIsSelectionActive` | `ObserveCollapsed`, `ObserveExpanded`, `ObserveSelected`, `ObserveUnselected` |
| `ListViewObservables` | `ListView` | `ObserveView` | None |
| `GridViewObservables` | `GridView` | `ObserveAllowsColumnReorder`, `ObserveColumnHeaderContainerStyle`, `ObserveColumnHeaderContextMenu`, `ObserveColumnHeaderStringFormat`, `ObserveColumnHeaderTemplate`, `ObserveColumnHeaderTemplateSelector`, `ObserveColumnHeaderToolTip`<br>Attached: `ObserveColumnCollection` | None |
| `GridViewColumnObservables` | `GridViewColumn` | `ObserveCellTemplate`, `ObserveCellTemplateSelector`, `ObserveHeader`, `ObserveHeaderContainerStyle`, `ObserveHeaderStringFormat`, `ObserveHeaderTemplate`, `ObserveHeaderTemplateSelector`, `ObserveWidth` | None |
| `GridViewColumnHeaderObservables` | `GridViewColumnHeader` | `ObserveColumn`, `ObserveRole` | None |
| `GridViewHeaderRowPresenterObservables` | `GridViewHeaderRowPresenter` | `ObserveAllowsColumnReorder`, `ObserveColumnHeaderContainerStyle`, `ObserveColumnHeaderContextMenu`, `ObserveColumnHeaderStringFormat`, `ObserveColumnHeaderTemplate`, `ObserveColumnHeaderTemplateSelector`, `ObserveColumnHeaderToolTip` | None |
| `GridViewRowPresenterObservables` | `GridViewRowPresenter` | `ObserveContent` | None |
| `GridViewRowPresenterBaseObservables` | `GridViewRowPresenterBase` | `ObserveColumns` | None |

## Data grid

See [DataGrid](../controls/data-grid.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls;

// people is a DataGrid.
people.ObserveSorting()
    .Subscribe(e => status.Text = $"Sorting by {e.Column.Header}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `DataGridObservables` | `DataGrid` | `ObserveAlternatingRowBackground`, `ObserveAreRowDetailsFrozen`, `ObserveAutoGenerateColumns`, `ObserveCanUserAddRows`, `ObserveCanUserDeleteRows`, `ObserveCanUserReorderColumns`, `ObserveCanUserResizeColumns`, `ObserveCanUserResizeRows`, `ObserveCanUserSortColumns`, `ObserveCellStyle`, `ObserveCellsPanelHorizontalOffset`, `ObserveClipboardCopyMode`, `ObserveColumnHeaderHeight`, `ObserveColumnHeaderStyle`, `ObserveColumnWidth`, `ObserveCurrentCell`, `ObserveCurrentColumn`, `ObserveCurrentItem`, `ObserveDragIndicatorStyle`, `ObserveDropLocationIndicatorStyle`, `ObserveEnableColumnVirtualization`, `ObserveEnableRowVirtualization`, `ObserveFrozenColumnCount`, `ObserveGridLinesVisibility`, `ObserveHeadersVisibility`, `ObserveHorizontalGridLinesBrush`, `ObserveHorizontalScrollBarVisibility`, `ObserveIsReadOnly`, `ObserveMaxColumnWidth`, `ObserveMinColumnWidth`, `ObserveMinRowHeight`, `ObserveNewItemMargin`, `ObserveNonFrozenColumnsViewportHorizontalOffset`, `ObserveRowBackground`, `ObserveRowDetailsTemplate`, `ObserveRowDetailsTemplateSelector`, `ObserveRowDetailsVisibilityMode`, `ObserveRowHeaderActualWidth`, `ObserveRowHeaderStyle`, `ObserveRowHeaderTemplate`, `ObserveRowHeaderTemplateSelector`, `ObserveRowHeaderWidth`, `ObserveRowHeight`, `ObserveRowStyle`, `ObserveRowStyleSelector`, `ObserveRowValidationErrorTemplate`, `ObserveSelectionMode`, `ObserveSelectionUnit`, `ObserveVerticalGridLinesBrush`, `ObserveVerticalScrollBarVisibility` | `ObserveAddingNewItem`, `ObserveAutoGeneratedColumns`, `ObserveAutoGeneratingColumn`, `ObserveBeginningEdit`, `ObserveCellEditEnding`, `ObserveColumnDisplayIndexChanged`, `ObserveColumnHeaderDragCompleted`, `ObserveColumnHeaderDragDelta`, `ObserveColumnHeaderDragStarted`, `ObserveColumnReordered`, `ObserveColumnReordering`, `ObserveCopyingRowClipboardContent`, `ObserveCurrentCellChanged`, `ObserveInitializingNewItem`, `ObserveLoadingRow`, `ObserveLoadingRowDetails`, `ObservePreparingCellForEdit`, `ObserveRowDetailsVisibilityChanged`, `ObserveRowEditEnding`, `ObserveSelectedCellsChanged`, `ObserveSorting`, `ObserveUnloadingRow`, `ObserveUnloadingRowDetails` |
| `DataGridColumnObservables` | `DataGridColumn` | `ObserveActualWidth`, `ObserveCanUserReorder`, `ObserveCanUserResize`, `ObserveCanUserSort`, `ObserveCellStyle`, `ObserveDisplayIndex`, `ObserveDragIndicatorStyle`, `ObserveHeader`, `ObserveHeaderStringFormat`, `ObserveHeaderStyle`, `ObserveHeaderTemplate`, `ObserveHeaderTemplateSelector`, `ObserveIsAutoGenerated`, `ObserveIsFrozen`, `ObserveIsReadOnly`, `ObserveMaxWidth`, `ObserveMinWidth`, `ObserveSortDirection`, `ObserveSortMemberPath`, `ObserveVisibility`, `ObserveWidth` | `ObserveCopyingCellClipboardContent`, `ObservePastingCellClipboardContent` |
| `DataGridBoundColumnObservables` | `DataGridBoundColumn` | `ObserveEditingElementStyle`, `ObserveElementStyle` | None |
| `DataGridTextColumnObservables` | `DataGridTextColumn` | `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground` | None |
| `DataGridCheckBoxColumnObservables` | `DataGridCheckBoxColumn` | `ObserveIsThreeState` | None |
| `DataGridComboBoxColumnObservables` | `DataGridComboBoxColumn` | `ObserveDisplayMemberPath`, `ObserveEditingElementStyle`, `ObserveElementStyle`, `ObserveItemsSource`, `ObserveSelectedValuePath` | None |
| `DataGridHyperlinkColumnObservables` | `DataGridHyperlinkColumn` | `ObserveTargetName` | None |
| `DataGridTemplateColumnObservables` | `DataGridTemplateColumn` | `ObserveCellEditingTemplate`, `ObserveCellEditingTemplateSelector`, `ObserveCellTemplate`, `ObserveCellTemplateSelector` | None |
| `DataGridRowObservables` | `DataGridRow` | `ObserveAlternationIndex`, `ObserveDetailsTemplate`, `ObserveDetailsTemplateSelector`, `ObserveDetailsVisibility`, `ObserveHeader`, `ObserveHeaderStyle`, `ObserveHeaderTemplate`, `ObserveHeaderTemplateSelector`, `ObserveIsEditing`, `ObserveIsNewItem`, `ObserveIsSelected`, `ObserveItem`, `ObserveItemsPanel`, `ObserveValidationErrorTemplate` | `ObserveSelected`, `ObserveUnselected` |
| `DataGridCellObservables` | `DataGridCell` | `ObserveColumn`, `ObserveIsEditing`, `ObserveIsReadOnly`, `ObserveIsSelected` | `ObserveSelected`, `ObserveUnselected` |
| `DataGridColumnHeaderObservables` | `DataGridColumnHeader` | `ObserveCanUserSort`, `ObserveDisplayIndex`, `ObserveIsFrozen`, `ObserveSeparatorBrush`, `ObserveSeparatorVisibility`, `ObserveSortDirection` | None |
| `DataGridRowHeaderObservables` | `DataGridRowHeader` | `ObserveIsRowSelected`, `ObserveSeparatorBrush`, `ObserveSeparatorVisibility` | None |

## Ranges, scrolling and popups

A range control holds a number between a minimum and a maximum. See [Slider](../controls/slider.md), [ScrollViewer](../controls/scroll-viewer.md) and [Popup](../controls/popup.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls.Primitives;

// slider is a Slider, which gets Value from RangeBase.
slider.ObserveValue()
    .Subscribe(value => status.Text = $"{value:0}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `RangeBaseObservables` | `RangeBase` | `ObserveLargeChange`, `ObserveMaximum`, `ObserveMinimum`, `ObserveSmallChange`, `ObserveValue` | `ObserveValueChanged` |
| `SliderObservables` | `Slider` | `ObserveAutoToolTipPlacement`, `ObserveAutoToolTipPrecision`, `ObserveDelay`, `ObserveInterval`, `ObserveIsDirectionReversed`, `ObserveIsMoveToPointEnabled`, `ObserveIsSelectionRangeEnabled`, `ObserveIsSnapToTickEnabled`, `ObserveOrientation`, `ObserveSelectionEnd`, `ObserveSelectionStart`, `ObserveTickFrequency`, `ObserveTickPlacement`, `ObserveTicks` | None |
| `ProgressBarObservables` | `ProgressBar` | `ObserveIsIndeterminate`, `ObserveOrientation` | None |
| `ScrollBarObservables` | `ScrollBar` | `ObserveOrientation`, `ObserveViewportSize` | `ObserveScroll` |
| `TrackObservables` | `Track` | `ObserveIsDirectionReversed`, `ObserveMaximum`, `ObserveMinimum`, `ObserveOrientation`, `ObserveValue`, `ObserveViewportSize` | None |
| `ThumbObservables` | `Thumb` | `ObserveIsDragging` | `ObserveDragCompleted`, `ObserveDragDelta`, `ObserveDragStarted` |
| `TickBarObservables` | `TickBar` | `ObserveFill`, `ObserveIsDirectionReversed`, `ObserveIsSelectionRangeEnabled`, `ObserveMaximum`, `ObserveMinimum`, `ObservePlacement`, `ObserveReservedSpace`, `ObserveSelectionEnd`, `ObserveSelectionStart`, `ObserveTickFrequency`, `ObserveTicks` | None |
| `ScrollViewerObservables` | `ScrollViewer` | `ObserveCanContentScroll`, `ObserveComputedHorizontalScrollBarVisibility`, `ObserveComputedVerticalScrollBarVisibility`, `ObserveContentHorizontalOffset`, `ObserveContentVerticalOffset`, `ObserveExtentHeight`, `ObserveExtentWidth`, `ObserveHorizontalOffset`, `ObserveHorizontalScrollBarVisibility`, `ObserveIsDeferredScrollingEnabled`, `ObservePanningDeceleration`, `ObservePanningMode`, `ObservePanningRatio`, `ObserveScrollableHeight`, `ObserveScrollableWidth`, `ObserveVerticalOffset`, `ObserveVerticalScrollBarVisibility`, `ObserveViewportHeight`, `ObserveViewportWidth`<br>Attached: `ObserveCanContentScroll`, `ObserveHorizontalScrollBarVisibility`, `ObserveIsDeferredScrollingEnabled`, `ObservePanningDeceleration`, `ObservePanningMode`, `ObservePanningRatio`, `ObserveVerticalScrollBarVisibility` | `ObserveScrollChanged` |
| `ScrollContentPresenterObservables` | `ScrollContentPresenter` | `ObserveCanContentScroll` | None |
| `ExpanderObservables` | `Expander` | `ObserveExpandDirection`, `ObserveIsExpanded` | `ObserveCollapsed`, `ObserveExpanded` |
| `ToolTipObservables` | `ToolTip` | `ObserveCustomPopupPlacementCallback`, `ObserveHasDropShadow`, `ObserveHorizontalOffset`, `ObserveIsOpen`, `ObservePlacement`, `ObservePlacementRectangle`, `ObservePlacementTarget`, `ObserveShowsToolTipOnKeyboardFocus`, `ObserveStaysOpen`, `ObserveVerticalOffset` | `ObserveClosed`, `ObserveOpened` |
| `ToolTipServiceObservables` | `ToolTipService` | Attached: `ObserveBetweenShowDelay`, `ObserveHasDropShadow`, `ObserveHorizontalOffset`, `ObserveInitialShowDelay`, `ObserveIsEnabled`, `ObserveIsOpen`, `ObservePlacement`, `ObservePlacementRectangle`, `ObservePlacementTarget`, `ObserveShowDuration`, `ObserveShowOnDisabled`, `ObserveShowsToolTipOnKeyboardFocus`, `ObserveToolTip`, `ObserveVerticalOffset` | Attached: `ObserveToolTipClosing`, `ObserveToolTipOpening` |
| `PopupObservables` | `Popup` | `ObserveAllowsTransparency`, `ObserveChild`, `ObserveCustomPopupPlacementCallback`, `ObserveHasDropShadow`, `ObserveHorizontalOffset`, `ObserveIsOpen`, `ObservePlacement`, `ObservePlacementRectangle`, `ObservePlacementTarget`, `ObservePopupAnimation`, `ObserveStaysOpen`, `ObserveVerticalOffset` | `ObserveClosed`, `ObserveOpened` |

## Dates, documents and media

These types show calendars, documents, images and other rich content. See [Calendar](../controls/calendar.md), [Document viewers](../controls/document-viewers.md) and [MediaElement](../controls/media-element.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls;

// calendar is a Calendar.
calendar.ObserveSelectedDate()
    .Subscribe(date => status.Text = date?.ToShortDateString() ?? "No date")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `CalendarObservables` | `Calendar` | `ObserveCalendarButtonStyle`, `ObserveCalendarDayButtonStyle`, `ObserveCalendarItemStyle`, `ObserveDisplayDate`, `ObserveDisplayDateEnd`, `ObserveDisplayDateStart`, `ObserveDisplayMode`, `ObserveFirstDayOfWeek`, `ObserveIsTodayHighlighted`, `ObserveSelectedDate`, `ObserveSelectionMode` | `ObserveDisplayDateChanged`, `ObserveDisplayModeChanged`, `ObserveSelectedDatesChanged`, `ObserveSelectionModeChanged` |
| `CalendarDateRangeObservables` | `CalendarDateRange` | None | `ObservePropertyChanged` |
| `CalendarButtonObservables` | `CalendarButton` | `ObserveHasSelectedDays`, `ObserveIsInactive` | None |
| `CalendarDayButtonObservables` | `CalendarDayButton` | `ObserveIsBlackedOut`, `ObserveIsHighlighted`, `ObserveIsInactive`, `ObserveIsSelected`, `ObserveIsToday` | None |
| `DatePickerObservables` | `DatePicker` | `ObserveCalendarStyle`, `ObserveDisplayDate`, `ObserveDisplayDateEnd`, `ObserveDisplayDateStart`, `ObserveFirstDayOfWeek`, `ObserveIsDropDownOpen`, `ObserveIsTodayHighlighted`, `ObserveSelectedDate`, `ObserveSelectedDateFormat`, `ObserveText` | `ObserveCalendarClosed`, `ObserveCalendarOpened`, `ObserveDateValidationError`, `ObserveSelectedDateChanged` |
| `DocumentViewerObservables` | `DocumentViewer` | `ObserveCanDecreaseZoom`, `ObserveCanIncreaseZoom`, `ObserveCanMoveDown`, `ObserveCanMoveLeft`, `ObserveCanMoveRight`, `ObserveCanMoveUp`, `ObserveExtentHeight`, `ObserveExtentWidth`, `ObserveHorizontalOffset`, `ObserveHorizontalPageSpacing`, `ObserveMaxPagesAcross`, `ObserveShowPageBorders`, `ObserveVerticalOffset`, `ObserveVerticalPageSpacing`, `ObserveViewportHeight`, `ObserveViewportWidth`, `ObserveZoom` | None |
| `DocumentViewerBaseObservables` | `DocumentViewerBase` | `ObserveCanGoToNextPage`, `ObserveCanGoToPreviousPage`, `ObserveDocument`, `ObserveMasterPageNumber`, `ObservePageCount`<br>Attached: `ObserveIsMasterPage` | `ObservePageViewsChanged` |
| `DocumentPageViewObservables` | `DocumentPageView` | `ObservePageNumber`, `ObserveStretch`, `ObserveStretchDirection` | `ObservePageConnected`, `ObservePageDisconnected` |
| `FlowDocumentPageViewerObservables` | `FlowDocumentPageViewer` | `ObserveCanDecreaseZoom`, `ObserveCanIncreaseZoom`, `ObserveIsInactiveSelectionHighlightEnabled`, `ObserveIsSelectionActive`, `ObserveMaxZoom`, `ObserveMinZoom`, `ObserveSelectionBrush`, `ObserveSelectionOpacity`, `ObserveZoom`, `ObserveZoomIncrement` | None |
| `FlowDocumentReaderObservables` | `FlowDocumentReader` | `ObserveCanDecreaseZoom`, `ObserveCanGoToNextPage`, `ObserveCanGoToPreviousPage`, `ObserveCanIncreaseZoom`, `ObserveDocument`, `ObserveIsFindEnabled`, `ObserveIsInactiveSelectionHighlightEnabled`, `ObserveIsPageViewEnabled`, `ObserveIsPrintEnabled`, `ObserveIsScrollViewEnabled`, `ObserveIsSelectionActive`, `ObserveIsTwoPageViewEnabled`, `ObserveMaxZoom`, `ObserveMinZoom`, `ObservePageCount`, `ObservePageNumber`, `ObserveSelectionBrush`, `ObserveSelectionOpacity`, `ObserveViewingMode`, `ObserveZoom`, `ObserveZoomIncrement` | None |
| `FlowDocumentScrollViewerObservables` | `FlowDocumentScrollViewer` | `ObserveCanDecreaseZoom`, `ObserveCanIncreaseZoom`, `ObserveDocument`, `ObserveHorizontalScrollBarVisibility`, `ObserveIsInactiveSelectionHighlightEnabled`, `ObserveIsSelectionActive`, `ObserveIsSelectionEnabled`, `ObserveIsToolBarVisible`, `ObserveMaxZoom`, `ObserveMinZoom`, `ObserveSelectionBrush`, `ObserveSelectionOpacity`, `ObserveVerticalScrollBarVisibility`, `ObserveZoom`, `ObserveZoomIncrement` | None |
| `StickyNoteControlObservables` | `StickyNoteControl` | `ObserveAuthor`, `ObserveCaptionFontFamily`, `ObserveCaptionFontSize`, `ObserveCaptionFontStretch`, `ObserveCaptionFontStyle`, `ObserveCaptionFontWeight`, `ObserveIsActive`, `ObserveIsExpanded`, `ObserveIsMouseOverAnchor`, `ObservePenWidth`, `ObserveStickyNoteType` | None |
| `ImageObservables` | `Image` | `ObserveSource`, `ObserveStretch`, `ObserveStretchDirection` | `ObserveDpiChanged`, `ObserveImageFailed` |
| `MediaElementObservables` | `MediaElement` | `ObserveBalance`, `ObserveIsMuted`, `ObserveLoadedBehavior`, `ObserveScrubbingEnabled`, `ObserveSource`, `ObserveStretch`, `ObserveStretchDirection`, `ObserveUnloadedBehavior`, `ObserveVolume` | `ObserveBufferingEnded`, `ObserveBufferingStarted`, `ObserveMediaEnded`, `ObserveMediaFailed`, `ObserveMediaOpened`, `ObserveScriptCommand` |
| `SoundPlayerActionObservables` | `SoundPlayerAction` | `ObserveSource` | None |
| `Viewport3DObservables` | `Viewport3D` | `ObserveCamera`, `ObserveChildren` | None |
| `WebBrowserObservables` | `WebBrowser` | None | `ObserveLoadCompleted`, `ObserveNavigated`, `ObserveNavigating` |

## See also

- [RPF.Reactive overview](rpf-reactive.md)
- [Controls](../controls/README.md)
- [System.Windows.Controls types](system-windows-controls.md)
