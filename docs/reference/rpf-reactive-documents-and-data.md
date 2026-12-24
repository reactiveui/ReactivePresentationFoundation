# Document, data, shape and other observables

[Docs](../README.md) > [API reference](README.md) > Document, data, shape and other observables

These extension classes add `ObserveX()` members to documents, data binding, shapes, navigation, the Windows shell and smaller areas.

[RPF.Reactive](rpf-reactive.md) explains the method names, the values you receive, when to dispose and how to read the tables.

## Documents

These cover [flow documents and fixed documents](../documents/README.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Documents;

// link is a Hyperlink.
link.ObserveClick()
    .Subscribe(_ => status.Text = "Clicked")
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md) shows.

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `TextElementObservables` | `TextElement` | `ObserveBackground`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground`, `ObserveTextEffects`<br>Attached: `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground` | None |
| `InlineObservables` | `Inline` | `ObserveBaselineAlignment`, `ObserveFlowDirection`, `ObserveTextDecorations` | None |
| `RunObservables` | `Run` | `ObserveText` | None |
| `HyperlinkObservables` | `Hyperlink` | `ObserveCommand`, `ObserveCommandParameter`, `ObserveCommandTarget`, `ObserveNavigateUri`, `ObserveTargetName` | `ObserveClick`, `ObserveRequestNavigate` |
| `BlockObservables` | `Block` | `ObserveBorderBrush`, `ObserveBorderThickness`, `ObserveBreakColumnBefore`, `ObserveBreakPageBefore`, `ObserveClearFloaters`, `ObserveFlowDirection`, `ObserveIsHyphenationEnabled`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveMargin`, `ObservePadding`, `ObserveTextAlignment`<br>Attached: `ObserveIsHyphenationEnabled`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveTextAlignment` | None |
| `ParagraphObservables` | `Paragraph` | `ObserveKeepTogether`, `ObserveKeepWithNext`, `ObserveMinOrphanLines`, `ObserveMinWidowLines`, `ObserveTextDecorations`, `ObserveTextIndent` | None |
| `ListObservables` | `List` | `ObserveMarkerOffset`, `ObserveMarkerStyle`, `ObserveStartIndex` | None |
| `ListItemObservables` | `ListItem` | `ObserveBorderBrush`, `ObserveBorderThickness`, `ObserveFlowDirection`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveMargin`, `ObservePadding`, `ObserveTextAlignment` | None |
| `TableObservables` | `Table` | `ObserveCellSpacing` | None |
| `TableColumnObservables` | `TableColumn` | `ObserveBackground`, `ObserveWidth` | None |
| `TableCellObservables` | `TableCell` | `ObserveBorderBrush`, `ObserveBorderThickness`, `ObserveColumnSpan`, `ObserveFlowDirection`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObservePadding`, `ObserveRowSpan`, `ObserveTextAlignment` | None |
| `AnchoredBlockObservables` | `AnchoredBlock` | `ObserveBorderBrush`, `ObserveBorderThickness`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveMargin`, `ObservePadding`, `ObserveTextAlignment` | None |
| `FigureObservables` | `Figure` | `ObserveCanDelayPlacement`, `ObserveHeight`, `ObserveHorizontalAnchor`, `ObserveHorizontalOffset`, `ObserveVerticalAnchor`, `ObserveVerticalOffset`, `ObserveWidth`, `ObserveWrapDirection` | None |
| `FloaterObservables` | `Floater` | `ObserveHorizontalAlignment`, `ObserveWidth` | None |
| `FlowDocumentObservables` | `FlowDocument` | `ObserveBackground`, `ObserveColumnGap`, `ObserveColumnRuleBrush`, `ObserveColumnRuleWidth`, `ObserveColumnWidth`, `ObserveFlowDirection`, `ObserveFontFamily`, `ObserveFontSize`, `ObserveFontStretch`, `ObserveFontStyle`, `ObserveFontWeight`, `ObserveForeground`, `ObserveIsColumnWidthFlexible`, `ObserveIsHyphenationEnabled`, `ObserveIsOptimalParagraphEnabled`, `ObserveLineHeight`, `ObserveLineStackingStrategy`, `ObserveMaxPageHeight`, `ObserveMaxPageWidth`, `ObserveMinPageHeight`, `ObserveMinPageWidth`, `ObservePageHeight`, `ObservePagePadding`, `ObservePageWidth`, `ObserveTextAlignment`, `ObserveTextEffects` | `ObserveChanged` |
| `TextRangeObservables` | `TextRange` | None | `ObserveChanged` |
| `TypographyObservables` | `Typography` | Attached: `ObserveAnnotationAlternates`, `ObserveCapitalSpacing`, `ObserveCapitals`, `ObserveCaseSensitiveForms`, `ObserveContextualAlternates`, `ObserveContextualLigatures`, `ObserveContextualSwashes`, `ObserveDiscretionaryLigatures`, `ObserveEastAsianExpertForms`, `ObserveEastAsianLanguage`, `ObserveEastAsianWidths`, `ObserveFraction`, `ObserveHistoricalForms`, `ObserveHistoricalLigatures`, `ObserveKerning`, `ObserveMathematicalGreek`, `ObserveNumeralAlignment`, `ObserveNumeralStyle`, `ObserveSlashedZero`, `ObserveStandardLigatures`, `ObserveStandardSwashes`, `ObserveStylisticAlternates`, `ObserveStylisticSet1`, `ObserveStylisticSet10`, `ObserveStylisticSet11`, `ObserveStylisticSet12`, `ObserveStylisticSet13`, `ObserveStylisticSet14`, `ObserveStylisticSet15`, `ObserveStylisticSet16`, `ObserveStylisticSet17`, `ObserveStylisticSet18`, `ObserveStylisticSet19`, `ObserveStylisticSet2`, `ObserveStylisticSet20`, `ObserveStylisticSet3`, `ObserveStylisticSet4`, `ObserveStylisticSet5`, `ObserveStylisticSet6`, `ObserveStylisticSet7`, `ObserveStylisticSet8`, `ObserveStylisticSet9`, `ObserveVariants` | None |
| `GlyphsObservables` | `Glyphs` | `ObserveBidiLevel`, `ObserveCaretStops`, `ObserveDeviceFontName`, `ObserveFill`, `ObserveFontRenderingEmSize`, `ObserveFontUri`, `ObserveIndices`, `ObserveIsSideways`, `ObserveOriginX`, `ObserveOriginY`, `ObserveStyleSimulations`, `ObserveUnicodeString` | None |
| `FixedDocumentObservables` | `FixedDocument` | `ObservePrintTicket` | None |
| `FixedDocumentSequenceObservables` | `FixedDocumentSequence` | `ObservePrintTicket` | None |
| `FixedPageObservables` | `FixedPage` | `ObserveBackground`, `ObserveBleedBox`, `ObserveContentBox`, `ObservePrintTicket`<br>Attached: `ObserveBottom`, `ObserveLeft`, `ObserveNavigateUri`, `ObserveRight`, `ObserveTop` | None |
| `PageContentObservables` | `PageContent` | `ObserveSource` | `ObserveGetPageRootCompleted` |
| `DocumentReferenceObservables` | `DocumentReference` | `ObserveSource` | None |
| `DocumentReferenceCollectionObservables` | `DocumentReferenceCollection` | None | `ObserveCollectionChanged` |
| `DocumentPageObservables` | `DocumentPage` | None | `ObservePageDestroyed` |
| `DocumentPaginatorObservables` | `DocumentPaginator` | None | `ObserveComputePageCountCompleted`, `ObserveGetPageCompleted`, `ObservePagesChanged` |
| `DynamicDocumentPaginatorObservables` | `DynamicDocumentPaginator` | None | `ObserveGetPageNumberCompleted`, `ObservePaginationCompleted`, `ObservePaginationProgress` |

## Data binding and collections

See [Data binding](../data/data-binding.md) and [Collection views](../data/collection-views.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.ComponentModel;

// view is an ICollectionView.
view.ObserveCurrentChanged()
    .Subscribe(_ => status.Text = $"{view.CurrentItem}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `BindingObservables` | `Binding` | Attached: `ObserveXmlNamespaceManager` | Attached: `ObserveSourceUpdated`, `ObserveTargetUpdated` |
| `BindingOperationsObservables` | `BindingOperations` | None | Static: `ObserveCollectionRegistering`, `ObserveCollectionViewRegistering` |
| `CollectionContainerObservables` | `CollectionContainer` | `ObserveCollection` | None |
| `CollectionViewObservables` | `CollectionView` | None | `ObserveCurrentChanged`, `ObserveCurrentChanging` |
| `CollectionViewSourceObservables` | `CollectionViewSource` | `ObserveCanChangeLiveFiltering`, `ObserveCanChangeLiveGrouping`, `ObserveCanChangeLiveSorting`, `ObserveCollectionViewType`, `ObserveIsLiveFiltering`, `ObserveIsLiveFilteringRequested`, `ObserveIsLiveGrouping`, `ObserveIsLiveGroupingRequested`, `ObserveIsLiveSorting`, `ObserveIsLiveSortingRequested`, `ObserveSource`, `ObserveView` | `ObserveFilter` |
| `DataSourceProviderObservables` | `DataSourceProvider` | None | `ObserveDataChanged` |
| `ICollectionViewObservables` | `ICollectionView` | None | `ObserveCurrentChanged`, `ObserveCurrentChanging` |

## Shapes

See [Shapes](../graphics/shapes.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Shapes;

// box is a Rectangle.
box.ObserveStrokeThickness()
    .Subscribe(width => status.Text = $"{width}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `ShapeObservables` | `Shape` | `ObserveFill`, `ObserveStretch`, `ObserveStroke`, `ObserveStrokeDashArray`, `ObserveStrokeDashCap`, `ObserveStrokeDashOffset`, `ObserveStrokeEndLineCap`, `ObserveStrokeLineJoin`, `ObserveStrokeMiterLimit`, `ObserveStrokeStartLineCap`, `ObserveStrokeThickness` | None |
| `LineObservables` | `Line` | `ObserveX1`, `ObserveX2`, `ObserveY1`, `ObserveY2` | None |
| `PathObservables` | `Path` | `ObserveData` | None |
| `PolygonObservables` | `Polygon` | `ObserveFillRule`, `ObservePoints` | None |
| `PolylineObservables` | `Polyline` | `ObserveFillRule`, `ObservePoints` | None |
| `RectangleObservables` | `Rectangle` | `ObserveRadiusX`, `ObserveRadiusY` | None |

## Navigation

See [Navigation](../fundamentals/navigation.md). `PageFunction<T>` is a page that returns a result of type `T`.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Navigation;

// window is a NavigationWindow.
window.ObserveShowsNavigationUI()
    .Subscribe(shows => status.Text = $"{shows}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `NavigationWindowObservables` | `NavigationWindow` | `ObserveBackStack`, `ObserveCanGoBack`, `ObserveCanGoForward`, `ObserveForwardStack`, `ObserveSandboxExternalContent`, `ObserveShowsNavigationUI`, `ObserveSource` | `ObserveFragmentNavigation`, `ObserveLoadCompleted`, `ObserveNavigated`, `ObserveNavigating`, `ObserveNavigationFailed`, `ObserveNavigationProgress`, `ObserveNavigationStopped` |
| `NavigationServiceObservables` | `NavigationService` | None | `ObserveFragmentNavigation`, `ObserveLoadCompleted`, `ObserveNavigated`, `ObserveNavigating`, `ObserveNavigationFailed`, `ObserveNavigationProgress`, `ObserveNavigationStopped` |
| `JournalEntryObservables` | `JournalEntry` | `ObserveName`<br>Attached: `ObserveKeepAlive`, `ObserveName` | None |
| `JournalEntryUnifiedViewConverterObservables` | `JournalEntryUnifiedViewConverter` | Attached: `ObserveJournalEntryPosition` | None |
| `BaseUriHelperObservables` | `BaseUriHelper` | Attached: `ObserveBaseUri` | None |
| `PageFunctionObservables` | `PageFunction<T>` | None | `ObserveReturn` |

## Windows shell and dialogs

The shell is the part of Windows that draws the taskbar and title bars. See [Windows](../fundamentals/windows.md) and [File dialogs](../controls/file-dialogs.md).

```csharp
using Microsoft.Win32;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

var dialog = new OpenFileDialog();
dialog.ObserveFileOk()
    .Subscribe(e => e.Cancel = dialog.FileName.EndsWith(".tmp", StringComparison.Ordinal))
    .DisposeWith(_subscriptions);
dialog.ShowDialog();
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `FileDialogObservables` | `FileDialog` | None | `ObserveFileOk` |
| `OpenFolderDialogObservables` | `OpenFolderDialog` | None | `ObserveFolderOk` |
| `JumpListObservables` | `JumpList` | None | `ObserveJumpItemsRejected`, `ObserveJumpItemsRemovedByUser` |
| `TaskbarItemInfoObservables` | `TaskbarItemInfo` | `ObserveDescription`, `ObserveOverlay`, `ObserveProgressState`, `ObserveProgressValue`, `ObserveThumbButtonInfos`, `ObserveThumbnailClipMargin` | None |
| `ThumbButtonInfoObservables` | `ThumbButtonInfo` | `ObserveCommand`, `ObserveCommandParameter`, `ObserveCommandTarget`, `ObserveDescription`, `ObserveDismissWhenClicked`, `ObserveImageSource`, `ObserveIsBackgroundVisible`, `ObserveIsEnabled`, `ObserveIsInteractive`, `ObserveVisibility` | `ObserveClick` |
| `WindowChromeObservables` | `WindowChrome` | `ObserveCaptionHeight`, `ObserveCornerRadius`, `ObserveGlassFrameThickness`, `ObserveNonClientFrameEdges`, `ObserveResizeBorderThickness`, `ObserveUseAeroCaptionButtons`<br>Attached: `ObserveIsHitTestVisibleInChrome`, `ObserveResizeGripDirection`, `ObserveWindowChrome` | None |

## Annotations, automation and diagnostics

See [Annotations](../documents/annotations.md) and [Accessibility](../platform/accessibility.md), which covers automation. The diagnostics classes help you find faults.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Automation;

AutomationProperties.ObserveName(saveButton)
    .Subscribe(name => status.Text = name)
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `AnnotationObservables` | `Annotation` | None | `ObserveAnchorChanged`, `ObserveAuthorChanged`, `ObserveCargoChanged` |
| `AnnotationStoreObservables` | `AnnotationStore` | None | `ObserveAnchorChanged`, `ObserveAuthorChanged`, `ObserveCargoChanged`, `ObserveStoreContentChanged` |
| `AutomationPropertiesObservables` | `AutomationProperties` | Attached: `ObserveAcceleratorKey`, `ObserveAccessKey`, `ObserveAutomationId`, `ObserveCulture`, `ObserveHeadingLevel`, `ObserveHelpText`, `ObserveIsColumnHeader`, `ObserveIsDialog`, `ObserveIsOffscreenBehavior`, `ObserveIsRequiredForForm`, `ObserveIsRowHeader`, `ObserveItemStatus`, `ObserveItemType`, `ObserveLabeledBy`, `ObserveLiveSetting`, `ObserveName`, `ObservePositionInSet`, `ObserveSizeOfSet` | None |
| `DesignerPropertiesObservables` | `DesignerProperties` | Attached: `ObserveIsInDesignMode` | None |
| `PresentationTraceSourcesObservables` | `PresentationTraceSources` | Attached: `ObserveTraceLevel` | None |
| `BindingDiagnosticsObservables` | `BindingDiagnostics` | None | Static: `ObserveBindingFailed` |
| `ResourceDictionaryDiagnosticsObservables` | `ResourceDictionaryDiagnostics` | None | Static: `ObserveGenericResourceDictionaryLoaded`, `ObserveStaticResourceResolved`, `ObserveThemedResourceDictionaryLoaded`, `ObserveThemedResourceDictionaryUnloaded` |
| `VisualDiagnosticsObservables` | `VisualDiagnostics` | None | Static: `ObserveVisualTreeChanged` |

## XAML, printing, packages and XPS

Few apps use [XPS](../documents/fixed-documents-and-xps.md) today. Prefer PDF for new documents.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Markup;

// reader is a XamlReader that loads XAML asynchronously.
reader.ObserveLoadCompleted()
    .Subscribe(_ => status.Text = "Loaded")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `XamlReaderObservables` | `XamlReader` | None | `ObserveLoadCompleted` |
| `XmlAttributePropertiesObservables` | `XmlAttributeProperties` | Attached: `ObserveXmlNamespaceMaps`, `ObserveXmlSpace`, `ObserveXmlnsDefinition`, `ObserveXmlnsDictionary` | None |
| `BamlLocalizerObservables` | `BamlLocalizer` | None | `ObserveErrorNotify` |
| `IXamlNameResolverObservables` | `IXamlNameResolver` | None | `ObserveOnNameScopeInitializationComplete` |
| `PrintTicketObservables` | `PrintTicket` | None | `ObservePropertyChanged` |
| `SerializerWriterObservables` | `SerializerWriter` | None | `ObserveWritingCancelled`, `ObserveWritingCompleted`, `ObserveWritingPrintTicketRequired`, `ObserveWritingProgressChanged` |
| `PackageDigitalSignatureManagerObservables` | `PackageDigitalSignatureManager` | None | `ObserveInvalidSignatureEvent` |
| `XpsPackagingPolicyObservables` | `XpsPackagingPolicy` | None | `ObservePackagingProgressEvent` |
| `XpsSerializationManagerObservables` | `XpsSerializationManager` | None | `ObserveXpsSerializationPrintTicketRequired`, `ObserveXpsSerializationProgressChanged` |
| `XpsSerializationManagerAsyncObservables` | `XpsSerializationManagerAsync` | None | `ObserveXpsSerializationCompleted` |

## See also

- [RPF.Reactive overview](rpf-reactive.md)
- [Window, element and input observables](rpf-reactive-windows-and-input.md)
- [Media observables](rpf-reactive-media.md)
