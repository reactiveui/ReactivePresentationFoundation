# Window, element and input observables

[Docs](../README.md) > [API reference](README.md) > Window, element and input observables

These extension classes add `ObserveX()` members to elements, windows, the application, input, ink and the [dispatcher](../fundamentals/threading.md).

[RPF.Reactive](rpf-reactive.md) explains the method names, the values you receive, when to dispose and how to read the tables.

## Elements, windows and the application

`UIElement` holds input events and visibility. `FrameworkElement` adds size, styles and data context. See [Windows](../fundamentals/windows.md) and [Application](../fundamentals/application.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;

// window is a Window.
window.ObserveActualWidth()
    .Subscribe(width => status.Text = $"{width:0} wide")
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md) shows.

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `UIElementObservables` | `UIElement` | `ObserveAllowDrop`, `ObserveAreAnyTouchesCaptured`, `ObserveAreAnyTouchesCapturedWithin`, `ObserveAreAnyTouchesDirectlyOver`, `ObserveAreAnyTouchesOver`, `ObserveBitmapEffect` (obsolete), `ObserveBitmapEffectInput` (obsolete), `ObserveCacheMode`, `ObserveClip`, `ObserveClipToBounds`, `ObserveEffect`, `ObserveFocusable`, `ObserveIsEnabled`, `ObserveIsFocused`, `ObserveIsHitTestVisible`, `ObserveIsKeyboardFocusWithin`, `ObserveIsKeyboardFocused`, `ObserveIsManipulationEnabled`, `ObserveIsMouseCaptureWithin`, `ObserveIsMouseCaptured`, `ObserveIsMouseDirectlyOver`, `ObserveIsMouseOver`, `ObserveIsStylusCaptureWithin`, `ObserveIsStylusCaptured`, `ObserveIsStylusDirectlyOver`, `ObserveIsStylusOver`, `ObserveIsVisible`, `ObserveOpacity`, `ObserveOpacityMask`, `ObserveRenderTransform`, `ObserveRenderTransformOrigin`, `ObserveSnapsToDevicePixels`, `ObserveUid`, `ObserveVisibility` | `ObserveDragEnter`, `ObserveDragLeave`, `ObserveDragOver`, `ObserveDrop`, `ObserveFocusableChanged`, `ObserveGiveFeedback`, `ObserveGotFocus`, `ObserveGotKeyboardFocus`, `ObserveGotMouseCapture`, `ObserveGotStylusCapture`, `ObserveGotTouchCapture`, `ObserveIsEnabledChanged`, `ObserveIsHitTestVisibleChanged`, `ObserveIsKeyboardFocusWithinChanged`, `ObserveIsKeyboardFocusedChanged`, `ObserveIsMouseCaptureWithinChanged`, `ObserveIsMouseCapturedChanged`, `ObserveIsMouseDirectlyOverChanged`, `ObserveIsStylusCaptureWithinChanged`, `ObserveIsStylusCapturedChanged`, `ObserveIsStylusDirectlyOverChanged`, `ObserveIsVisibleChanged`, `ObserveKeyDown`, `ObserveKeyUp`, `ObserveLayoutUpdated`, `ObserveLostFocus`, `ObserveLostKeyboardFocus`, `ObserveLostMouseCapture`, `ObserveLostStylusCapture`, `ObserveLostTouchCapture`, `ObserveManipulationBoundaryFeedback`, `ObserveManipulationCompleted`, `ObserveManipulationDelta`, `ObserveManipulationInertiaStarting`, `ObserveManipulationStarted`, `ObserveManipulationStarting`, `ObserveMouseDown`, `ObserveMouseEnter`, `ObserveMouseLeave`, `ObserveMouseLeftButtonDown`, `ObserveMouseLeftButtonUp`, `ObserveMouseMove`, `ObserveMouseRightButtonDown`, `ObserveMouseRightButtonUp`, `ObserveMouseUp`, `ObserveMouseWheel`, `ObservePreviewDragEnter`, `ObservePreviewDragLeave`, `ObservePreviewDragOver`, `ObservePreviewDrop`, `ObservePreviewGiveFeedback`, `ObservePreviewGotKeyboardFocus`, `ObservePreviewKeyDown`, `ObservePreviewKeyUp`, `ObservePreviewLostKeyboardFocus`, `ObservePreviewMouseDown`, `ObservePreviewMouseLeftButtonDown`, `ObservePreviewMouseLeftButtonUp`, `ObservePreviewMouseMove`, `ObservePreviewMouseRightButtonDown`, `ObservePreviewMouseRightButtonUp`, `ObservePreviewMouseUp`, `ObservePreviewMouseWheel`, `ObservePreviewQueryContinueDrag`, `ObservePreviewStylusButtonDown`, `ObservePreviewStylusButtonUp`, `ObservePreviewStylusDown`, `ObservePreviewStylusInAirMove`, `ObservePreviewStylusInRange`, `ObservePreviewStylusMove`, `ObservePreviewStylusOutOfRange`, `ObservePreviewStylusSystemGesture`, `ObservePreviewStylusUp`, `ObservePreviewTextInput`, `ObservePreviewTouchDown`, `ObservePreviewTouchMove`, `ObservePreviewTouchUp`, `ObserveQueryContinueDrag`, `ObserveQueryCursor`, `ObserveStylusButtonDown`, `ObserveStylusButtonUp`, `ObserveStylusDown`, `ObserveStylusEnter`, `ObserveStylusInAirMove`, `ObserveStylusInRange`, `ObserveStylusLeave`, `ObserveStylusMove`, `ObserveStylusOutOfRange`, `ObserveStylusSystemGesture`, `ObserveStylusUp`, `ObserveTextInput`, `ObserveTouchDown`, `ObserveTouchEnter`, `ObserveTouchLeave`, `ObserveTouchMove`, `ObserveTouchUp` |
| `FrameworkElementObservables` | `FrameworkElement` | `ObserveActualHeight`, `ObserveActualWidth`, `ObserveBindingGroup`, `ObserveContextMenu`, `ObserveCursor`, `ObserveDataContext`, `ObserveFlowDirection`, `ObserveFocusVisualStyle`, `ObserveForceCursor`, `ObserveHeight`, `ObserveHorizontalAlignment`, `ObserveInputScope`, `ObserveLanguage`, `ObserveLayoutTransform`, `ObserveMargin`, `ObserveMaxHeight`, `ObserveMaxWidth`, `ObserveMinHeight`, `ObserveMinWidth`, `ObserveName`, `ObserveOverridesDefaultStyle`, `ObserveStyle`, `ObserveTag`, `ObserveToolTip`, `ObserveUseLayoutRounding`, `ObserveVerticalAlignment`, `ObserveWidth`<br>Attached: `ObserveFlowDirection` | `ObserveContextMenuClosing`, `ObserveContextMenuOpening`, `ObserveDataContextChanged`, `ObserveInitialized`, `ObserveLoaded`, `ObserveRequestBringIntoView`, `ObserveSizeChanged`, `ObserveSourceUpdated`, `ObserveTargetUpdated`, `ObserveToolTipClosing`, `ObserveToolTipOpening`, `ObserveUnloaded` |
| `ContentElementObservables` | `ContentElement` | `ObserveAllowDrop`, `ObserveAreAnyTouchesCaptured`, `ObserveAreAnyTouchesCapturedWithin`, `ObserveAreAnyTouchesDirectlyOver`, `ObserveAreAnyTouchesOver`, `ObserveFocusable`, `ObserveIsEnabled`, `ObserveIsFocused`, `ObserveIsKeyboardFocusWithin`, `ObserveIsKeyboardFocused`, `ObserveIsMouseCaptureWithin`, `ObserveIsMouseCaptured`, `ObserveIsMouseDirectlyOver`, `ObserveIsMouseOver`, `ObserveIsStylusCaptureWithin`, `ObserveIsStylusCaptured`, `ObserveIsStylusDirectlyOver`, `ObserveIsStylusOver` | `ObserveDragEnter`, `ObserveDragLeave`, `ObserveDragOver`, `ObserveDrop`, `ObserveFocusableChanged`, `ObserveGiveFeedback`, `ObserveGotFocus`, `ObserveGotKeyboardFocus`, `ObserveGotMouseCapture`, `ObserveGotStylusCapture`, `ObserveGotTouchCapture`, `ObserveIsEnabledChanged`, `ObserveIsKeyboardFocusWithinChanged`, `ObserveIsKeyboardFocusedChanged`, `ObserveIsMouseCaptureWithinChanged`, `ObserveIsMouseCapturedChanged`, `ObserveIsMouseDirectlyOverChanged`, `ObserveIsStylusCaptureWithinChanged`, `ObserveIsStylusCapturedChanged`, `ObserveIsStylusDirectlyOverChanged`, `ObserveKeyDown`, `ObserveKeyUp`, `ObserveLostFocus`, `ObserveLostKeyboardFocus`, `ObserveLostMouseCapture`, `ObserveLostStylusCapture`, `ObserveLostTouchCapture`, `ObserveMouseDown`, `ObserveMouseEnter`, `ObserveMouseLeave`, `ObserveMouseLeftButtonDown`, `ObserveMouseLeftButtonUp`, `ObserveMouseMove`, `ObserveMouseRightButtonDown`, `ObserveMouseRightButtonUp`, `ObserveMouseUp`, `ObserveMouseWheel`, `ObservePreviewDragEnter`, `ObservePreviewDragLeave`, `ObservePreviewDragOver`, `ObservePreviewDrop`, `ObservePreviewGiveFeedback`, `ObservePreviewGotKeyboardFocus`, `ObservePreviewKeyDown`, `ObservePreviewKeyUp`, `ObservePreviewLostKeyboardFocus`, `ObservePreviewMouseDown`, `ObservePreviewMouseLeftButtonDown`, `ObservePreviewMouseLeftButtonUp`, `ObservePreviewMouseMove`, `ObservePreviewMouseRightButtonDown`, `ObservePreviewMouseRightButtonUp`, `ObservePreviewMouseUp`, `ObservePreviewMouseWheel`, `ObservePreviewQueryContinueDrag`, `ObservePreviewStylusButtonDown`, `ObservePreviewStylusButtonUp`, `ObservePreviewStylusDown`, `ObservePreviewStylusInAirMove`, `ObservePreviewStylusInRange`, `ObservePreviewStylusMove`, `ObservePreviewStylusOutOfRange`, `ObservePreviewStylusSystemGesture`, `ObservePreviewStylusUp`, `ObservePreviewTextInput`, `ObservePreviewTouchDown`, `ObservePreviewTouchMove`, `ObservePreviewTouchUp`, `ObserveQueryContinueDrag`, `ObserveQueryCursor`, `ObserveStylusButtonDown`, `ObserveStylusButtonUp`, `ObserveStylusDown`, `ObserveStylusEnter`, `ObserveStylusInAirMove`, `ObserveStylusInRange`, `ObserveStylusLeave`, `ObserveStylusMove`, `ObserveStylusOutOfRange`, `ObserveStylusSystemGesture`, `ObserveStylusUp`, `ObserveTextInput`, `ObserveTouchDown`, `ObserveTouchEnter`, `ObserveTouchLeave`, `ObserveTouchMove`, `ObserveTouchUp` |
| `FrameworkContentElementObservables` | `FrameworkContentElement` | `ObserveBindingGroup`, `ObserveContextMenu`, `ObserveCursor`, `ObserveDataContext`, `ObserveFocusVisualStyle`, `ObserveForceCursor`, `ObserveInputScope`, `ObserveLanguage`, `ObserveName`, `ObserveOverridesDefaultStyle`, `ObserveStyle`, `ObserveTag`, `ObserveToolTip` | `ObserveContextMenuClosing`, `ObserveContextMenuOpening`, `ObserveDataContextChanged`, `ObserveInitialized`, `ObserveLoaded`, `ObserveSourceUpdated`, `ObserveTargetUpdated`, `ObserveToolTipClosing`, `ObserveToolTipOpening`, `ObserveUnloaded` |
| `UIElement3DObservables` | `UIElement3D` | `ObserveAllowDrop`, `ObserveAreAnyTouchesCaptured`, `ObserveAreAnyTouchesCapturedWithin`, `ObserveAreAnyTouchesDirectlyOver`, `ObserveAreAnyTouchesOver`, `ObserveFocusable`, `ObserveIsEnabled`, `ObserveIsFocused`, `ObserveIsHitTestVisible`, `ObserveIsKeyboardFocusWithin`, `ObserveIsKeyboardFocused`, `ObserveIsMouseCaptureWithin`, `ObserveIsMouseCaptured`, `ObserveIsMouseDirectlyOver`, `ObserveIsMouseOver`, `ObserveIsStylusCaptureWithin`, `ObserveIsStylusCaptured`, `ObserveIsStylusDirectlyOver`, `ObserveIsStylusOver`, `ObserveIsVisible`, `ObserveVisibility` | `ObserveDragEnter`, `ObserveDragLeave`, `ObserveDragOver`, `ObserveDrop`, `ObserveFocusableChanged`, `ObserveGiveFeedback`, `ObserveGotFocus`, `ObserveGotKeyboardFocus`, `ObserveGotMouseCapture`, `ObserveGotStylusCapture`, `ObserveGotTouchCapture`, `ObserveIsEnabledChanged`, `ObserveIsHitTestVisibleChanged`, `ObserveIsKeyboardFocusWithinChanged`, `ObserveIsKeyboardFocusedChanged`, `ObserveIsMouseCaptureWithinChanged`, `ObserveIsMouseCapturedChanged`, `ObserveIsMouseDirectlyOverChanged`, `ObserveIsStylusCaptureWithinChanged`, `ObserveIsStylusCapturedChanged`, `ObserveIsStylusDirectlyOverChanged`, `ObserveIsVisibleChanged`, `ObserveKeyDown`, `ObserveKeyUp`, `ObserveLostFocus`, `ObserveLostKeyboardFocus`, `ObserveLostMouseCapture`, `ObserveLostStylusCapture`, `ObserveLostTouchCapture`, `ObserveMouseDown`, `ObserveMouseEnter`, `ObserveMouseLeave`, `ObserveMouseLeftButtonDown`, `ObserveMouseLeftButtonUp`, `ObserveMouseMove`, `ObserveMouseRightButtonDown`, `ObserveMouseRightButtonUp`, `ObserveMouseUp`, `ObserveMouseWheel`, `ObservePreviewDragEnter`, `ObservePreviewDragLeave`, `ObservePreviewDragOver`, `ObservePreviewDrop`, `ObservePreviewGiveFeedback`, `ObservePreviewGotKeyboardFocus`, `ObservePreviewKeyDown`, `ObservePreviewKeyUp`, `ObservePreviewLostKeyboardFocus`, `ObservePreviewMouseDown`, `ObservePreviewMouseLeftButtonDown`, `ObservePreviewMouseLeftButtonUp`, `ObservePreviewMouseMove`, `ObservePreviewMouseRightButtonDown`, `ObservePreviewMouseRightButtonUp`, `ObservePreviewMouseUp`, `ObservePreviewMouseWheel`, `ObservePreviewQueryContinueDrag`, `ObservePreviewStylusButtonDown`, `ObservePreviewStylusButtonUp`, `ObservePreviewStylusDown`, `ObservePreviewStylusInAirMove`, `ObservePreviewStylusInRange`, `ObservePreviewStylusMove`, `ObservePreviewStylusOutOfRange`, `ObservePreviewStylusSystemGesture`, `ObservePreviewStylusUp`, `ObservePreviewTextInput`, `ObservePreviewTouchDown`, `ObservePreviewTouchMove`, `ObservePreviewTouchUp`, `ObserveQueryContinueDrag`, `ObserveQueryCursor`, `ObserveStylusButtonDown`, `ObserveStylusButtonUp`, `ObserveStylusDown`, `ObserveStylusEnter`, `ObserveStylusInAirMove`, `ObserveStylusInRange`, `ObserveStylusLeave`, `ObserveStylusMove`, `ObserveStylusOutOfRange`, `ObserveStylusSystemGesture`, `ObserveStylusUp`, `ObserveTextInput`, `ObserveTouchDown`, `ObserveTouchEnter`, `ObserveTouchLeave`, `ObserveTouchMove`, `ObserveTouchUp` |
| `IInputElementObservables` | `IInputElement` | None | `ObserveGotKeyboardFocus`, `ObserveGotMouseCapture`, `ObserveGotStylusCapture`, `ObserveKeyDown`, `ObserveKeyUp`, `ObserveLostKeyboardFocus`, `ObserveLostMouseCapture`, `ObserveLostStylusCapture`, `ObserveMouseEnter`, `ObserveMouseLeave`, `ObserveMouseLeftButtonDown`, `ObserveMouseLeftButtonUp`, `ObserveMouseMove`, `ObserveMouseRightButtonDown`, `ObserveMouseRightButtonUp`, `ObserveMouseWheel`, `ObservePreviewGotKeyboardFocus`, `ObservePreviewKeyDown`, `ObservePreviewKeyUp`, `ObservePreviewLostKeyboardFocus`, `ObservePreviewMouseLeftButtonDown`, `ObservePreviewMouseLeftButtonUp`, `ObservePreviewMouseMove`, `ObservePreviewMouseRightButtonDown`, `ObservePreviewMouseRightButtonUp`, `ObservePreviewMouseWheel`, `ObservePreviewStylusButtonDown`, `ObservePreviewStylusButtonUp`, `ObservePreviewStylusDown`, `ObservePreviewStylusInAirMove`, `ObservePreviewStylusInRange`, `ObservePreviewStylusMove`, `ObservePreviewStylusOutOfRange`, `ObservePreviewStylusSystemGesture`, `ObservePreviewStylusUp`, `ObservePreviewTextInput`, `ObserveStylusButtonDown`, `ObserveStylusButtonUp`, `ObserveStylusDown`, `ObserveStylusEnter`, `ObserveStylusInAirMove`, `ObserveStylusInRange`, `ObserveStylusLeave`, `ObserveStylusMove`, `ObserveStylusOutOfRange`, `ObserveStylusSystemGesture`, `ObserveStylusUp`, `ObserveTextInput` |
| `WindowObservables` | `Window` | `ObserveAllowsTransparency`, `ObserveIcon`, `ObserveIsActive`, `ObserveLeft`, `ObserveResizeMode`, `ObserveShowActivated`, `ObserveShowInTaskbar`, `ObserveSizeToContent`, `ObserveTaskbarItemInfo`, `ObserveTitle`, `ObserveTop`, `ObserveTopmost`, `ObserveWindowState`, `ObserveWindowStyle` | `ObserveActivated`, `ObserveClosed`, `ObserveClosing`, `ObserveContentRendered`, `ObserveDeactivated`, `ObserveDpiChanged`, `ObserveLocationChanged`, `ObserveSourceInitialized`, `ObserveStateChanged` |
| `ApplicationObservables` | `Application` | None | `ObserveActivated`, `ObserveDeactivated`, `ObserveDispatcherUnhandledException`, `ObserveExit`, `ObserveFragmentNavigation`, `ObserveLoadCompleted`, `ObserveNavigated`, `ObserveNavigating`, `ObserveNavigationFailed`, `ObserveNavigationProgress`, `ObserveNavigationStopped`, `ObserveSessionEnding`, `ObserveStartup` |
| `FreezableObservables` | `Freezable` | None | `ObserveChanged` |
| `NameScopeObservables` | `NameScope` | Attached: `ObserveNameScope` | None |
| `PresentationSourceObservables` | `PresentationSource` | None | `ObserveContentRendered`<br>Attached: `ObserveSourceChanged` |
| `SystemParametersObservables` | `SystemParameters` | None | Static: `ObserveStaticPropertyChanged` |
| `TextDecorationObservables` | `TextDecoration` | `ObserveLocation`, `ObservePen`, `ObservePenOffset`, `ObservePenOffsetUnit`, `ObservePenThicknessUnit` | None |
| `VisualStateManagerObservables` | `VisualStateManager` | Attached: `ObserveCustomVisualStateManager`, `ObserveVisualStateGroups` | None |
| `VisualStateGroupObservables` | `VisualStateGroup` | None | `ObserveCurrentStateChanged`, `ObserveCurrentStateChanging` |
| `LocalizationObservables` | `Localization` | Attached: `ObserveAttributes`, `ObserveComments` | None |

## Clipboard and drag and drop

These classes add the events for [drag and drop](../platform/drag-and-drop.md) and for copy and paste.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;

// target is an element with AllowDrop set to true.
DragDrop.ObserveDrop(target)
    .Subscribe(_ => status.Text = "Dropped")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `DragDropObservables` | `DragDrop` | None | Attached: `ObserveDragEnter`, `ObserveDragLeave`, `ObserveDragOver`, `ObserveDrop`, `ObserveGiveFeedback`, `ObservePreviewDragEnter`, `ObservePreviewDragLeave`, `ObservePreviewDragOver`, `ObservePreviewDrop`, `ObservePreviewGiveFeedback`, `ObservePreviewQueryContinueDrag`, `ObserveQueryContinueDrag` |
| `DataObjectObservables` | `DataObject` | None | Attached: `ObserveCopying`, `ObservePasting`, `ObserveSettingData` |

## Keyboard, mouse, touch and pen

Most elements already have these events. Use the classes here when you want one event for any object. See [Input](../fundamentals/input.md), [Touch and stylus](../platform/touch-stylus-and-manipulation.md) and [Focus](../fundamentals/focus-and-keyboard-navigation.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Input;

Keyboard.ObserveKeyDown(panel)
    .Subscribe(e => status.Text = e.Key.ToString())
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `KeyboardObservables` | `Keyboard` | None | Attached: `ObserveGotKeyboardFocus`, `ObserveKeyDown`, `ObserveKeyUp`, `ObserveKeyboardInputProviderAcquireFocus`, `ObserveLostKeyboardFocus`, `ObservePreviewGotKeyboardFocus`, `ObservePreviewKeyDown`, `ObservePreviewKeyUp`, `ObservePreviewKeyboardInputProviderAcquireFocus`, `ObservePreviewLostKeyboardFocus` |
| `MouseObservables` | `Mouse` | None | Attached: `ObserveGotMouseCapture`, `ObserveLostMouseCapture`, `ObserveMouseDown`, `ObserveMouseEnter`, `ObserveMouseLeave`, `ObserveMouseMove`, `ObserveMouseUp`, `ObserveMouseWheel`, `ObservePreviewMouseDown`, `ObservePreviewMouseDownOutsideCapturedElement`, `ObservePreviewMouseMove`, `ObservePreviewMouseUp`, `ObservePreviewMouseUpOutsideCapturedElement`, `ObservePreviewMouseWheel`, `ObserveQueryCursor` |
| `StylusObservables` | `Stylus` | Attached: `ObserveIsFlicksEnabled`, `ObserveIsPressAndHoldEnabled`, `ObserveIsTapFeedbackEnabled`, `ObserveIsTouchFeedbackEnabled` | Attached: `ObserveGotStylusCapture`, `ObserveLostStylusCapture`, `ObservePreviewStylusButtonDown`, `ObservePreviewStylusButtonUp`, `ObservePreviewStylusDown`, `ObservePreviewStylusInAirMove`, `ObservePreviewStylusInRange`, `ObservePreviewStylusMove`, `ObservePreviewStylusOutOfRange`, `ObservePreviewStylusSystemGesture`, `ObservePreviewStylusUp`, `ObserveStylusButtonDown`, `ObserveStylusButtonUp`, `ObserveStylusDown`, `ObserveStylusEnter`, `ObserveStylusInAirMove`, `ObserveStylusInRange`, `ObserveStylusLeave`, `ObserveStylusMove`, `ObserveStylusOutOfRange`, `ObserveStylusSystemGesture`, `ObserveStylusUp` |
| `TouchObservables` | `Touch` | None | Static: `ObserveFrameReported` |
| `TouchDeviceObservables` | `TouchDevice` | None | `ObserveActivated`, `ObserveDeactivated`, `ObserveUpdated` |
| `FocusManagerObservables` | `FocusManager` | Attached: `ObserveFocusedElement`, `ObserveIsFocusScope` | Attached: `ObserveGotFocus`, `ObserveLostFocus` |
| `KeyboardNavigationObservables` | `KeyboardNavigation` | Attached: `ObserveAcceptsReturn`, `ObserveControlTabNavigation`, `ObserveDirectionalNavigation`, `ObserveIsTabStop`, `ObserveTabIndex`, `ObserveTabNavigation` | None |
| `AccessKeyManagerObservables` | `AccessKeyManager` | None | Attached: `ObserveAccessKeyPressed` |
| `InputManagerObservables` | `InputManager` | None | `ObserveEnterMenuMode`, `ObserveHitTestInvalidatedAsync`, `ObserveLeaveMenuMode`, `ObservePostNotifyInput`, `ObservePostProcessInput`, `ObservePreNotifyInput`, `ObservePreProcessInput` |
| `InputLanguageManagerObservables` | `InputLanguageManager` | Attached: `ObserveInputLanguage`, `ObserveRestoreInputLanguage` | `ObserveInputLanguageChanged`, `ObserveInputLanguageChanging` |
| `InputMethodObservables` | `InputMethod` | Attached: `ObserveInputScope`, `ObserveIsInputMethodEnabled`, `ObserveIsInputMethodSuspended`, `ObservePreferredImeConversionMode`, `ObservePreferredImeSentenceMode`, `ObservePreferredImeState` | `ObserveStateChanged` |
| `TextCompositionManagerObservables` | `TextCompositionManager` | None | Attached: `ObservePreviewTextInput`, `ObservePreviewTextInputStart`, `ObservePreviewTextInputUpdate`, `ObserveTextInput`, `ObserveTextInputStart`, `ObserveTextInputUpdate` |
| `StylusPointCollectionObservables` | `StylusPointCollection` | None | `ObserveChanged` |
| `IManipulatorObservables` | `IManipulator` | None | `ObserveUpdated` |

## Commands and gestures

See [Commands](../fundamentals/commands.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Input;

// binding is a CommandBinding.
binding.ObserveExecuted()
    .Subscribe(_ => status.Text = "Ran")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `CommandManagerObservables` | `CommandManager` | None | Attached: `ObserveCanExecute`, `ObserveExecuted`, `ObservePreviewCanExecute`, `ObservePreviewExecuted`<br>Static: `ObserveRequerySuggested` |
| `CommandBindingObservables` | `CommandBinding` | None | `ObserveCanExecute`, `ObserveExecuted`, `ObservePreviewCanExecute`, `ObservePreviewExecuted` |
| `RoutedCommandObservables` | `RoutedCommand` | None | `ObserveCanExecuteChanged` |
| `InputBindingObservables` | `InputBinding` | `ObserveCommand`, `ObserveCommandParameter`, `ObserveCommandTarget` | None |
| `KeyBindingObservables` | `KeyBinding` | `ObserveKey`, `ObserveModifiers` | None |
| `MouseBindingObservables` | `MouseBinding` | `ObserveMouseAction` | None |

## Manipulation and ink

See [Manipulation](../platform/touch-stylus-and-manipulation.md), [Ink](../documents/ink.md) and [InkCanvas](../controls/ink-canvas.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Ink;

// strokes is a StrokeCollection.
strokes.ObserveStrokesChanged()
    .Subscribe(e => status.Text = $"{e.Added.Count} added")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `ManipulationProcessor2DObservables` | `ManipulationProcessor2D` | None | `ObserveCompleted`, `ObserveDelta`, `ObserveStarted` |
| `InertiaProcessor2DObservables` | `InertiaProcessor2D` | None | `ObserveCompleted`, `ObserveDelta` |
| `StrokeCollectionObservables` | `StrokeCollection` | None | `ObservePropertyDataChanged`, `ObserveStrokesChanged` |
| `StrokeObservables` | `Stroke` | None | `ObserveDrawingAttributesChanged`, `ObserveDrawingAttributesReplaced`, `ObserveInvalidated`, `ObservePropertyDataChanged`, `ObserveStylusPointsChanged`, `ObserveStylusPointsReplaced` |
| `DrawingAttributesObservables` | `DrawingAttributes` | None | `ObserveAttributeChanged`, `ObservePropertyDataChanged` |
| `IncrementalStrokeHitTesterObservables` | `IncrementalStrokeHitTester` | None | `ObserveStrokeHit` |
| `IncrementalLassoHitTesterObservables` | `IncrementalLassoHitTester` | None | `ObserveSelectionChanged` |

## Dispatcher and timers

See [Threading](../fundamentals/threading.md) and [Scheduling](../reactive/scheduling.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Threading;

var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
timer.ObserveTick()
    .Subscribe(_ => status.Text = DateTime.Now.ToLongTimeString())
    .DisposeWith(_subscriptions);
timer.Start();
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `DispatcherObservables` | `Dispatcher` | None | `ObserveShutdownFinished`, `ObserveShutdownStarted`, `ObserveUnhandledException`, `ObserveUnhandledExceptionFilter` |
| `DispatcherHooksObservables` | `DispatcherHooks` | None | `ObserveDispatcherInactive`, `ObserveOperationAborted`, `ObserveOperationCompleted`, `ObserveOperationPosted`, `ObserveOperationPriorityChanged`, `ObserveOperationStarted` |
| `DispatcherOperationObservables` | `DispatcherOperation` | None | `ObserveAborted`, `ObserveCompleted` |
| `DispatcherTimerObservables` | `DispatcherTimer` | None | `ObserveTick` |

## Windows interop

These classes cover [interop](../platform/interop.md) with the Windows operating system.

> [!IMPORTANT]
> **Limit: Windows messages arrive on Windows only.** `HwndHost.ObserveMessageHook()` watches messages that Windows sends to a native window. Do not rely on it on Linux or macOS.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Interop;

ComponentDispatcher.ObserveThreadIdle()
    .Subscribe(_ => status.Text = "Idle")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `ComponentDispatcherObservables` | `ComponentDispatcher` | None | Static: `ObserveEnterThreadModal`, `ObserveLeaveThreadModal`, `ObserveThreadFilterMessage`, `ObserveThreadIdle`, `ObserveThreadPreprocessMessage` |
| `HwndSourceObservables` | `HwndSource` | None | `ObserveAutoResized`, `ObserveDisposed`, `ObserveDpiChanged`, `ObserveSizeToContentChanged` |
| `HwndHostObservables` | `HwndHost` | None | `ObserveDpiChanged`, `ObserveMessageHook` |
| `D3DImageObservables` | `D3DImage` | `ObserveIsFrontBufferAvailable` | `ObserveIsFrontBufferAvailableChanged` |

Three events here use handlers with more than two parameters or `ref` parameters. Their values are tuples, and you cannot answer the message. See [Observe events](../reactive/observe-events.md#watch-events-with-unusual-handlers).

| Member | Value |
| --- | --- |
| `ComponentDispatcher.ObserveThreadFilterMessage()` | `(MSG Msg, bool Handled)` |
| `ComponentDispatcher.ObserveThreadPreprocessMessage()` | `(MSG Msg, bool Handled)` |
| `host.ObserveMessageHook()` | `(nint Hwnd, int Msg, nint WParam, nint LParam, bool Handled)` |

## See also

- [RPF.Reactive overview](rpf-reactive.md)
- [Control observables](rpf-reactive-controls.md)
- [Documents, data and other observables](rpf-reactive-documents-and-data.md)
