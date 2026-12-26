# System.Windows.Automation

[Docs](../README.md) > [API reference](README.md) > System.Windows.Automation

These namespaces hold [UI Automation](../platform/accessibility.md). The [Accessibility](../platform/accessibility.md) page teaches how to name controls and use it.

The page covers `System.Windows.Automation`, `System.Windows.Automation.Provider`, `System.Windows.Automation.Text` and `RPF.UiaCore`. Most apps only need `AutomationProperties`. Automation peers have [their own page](system-windows-automation-peers.md). [Member conventions](member-conventions.md) explains the members that follow a naming pattern.

There are two sides:

- A **provider** is your app's side. It describes a control and performs actions on it.
- A **client** is the reader's side. A test or tool uses it to find controls and operate them.

> [!IMPORTANT]
> **Limit: the portable client sees only your own process.** On the `Portable` backend, `AutomationElement` cannot inspect other programs.

## Name elements

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AutomationProperties` | static class | Extra values on an element that describe it to tools. | `SetName`, `SetLabeledBy`, `SetHelpText`, `SetAutomationId`, `SetLiveSetting`, `SetHeadingLevel` |
| `AutomationHeadingLevel` | enum | Marks an element as a heading, so a user can jump between headings. | Values: `None`, `Level1`, `Level2`, `Level3`, `Level4`, `Level5`, `Level6`, `Level7`, `Level8`, `Level9` |
| `AutomationLiveSetting` | enum | Says how urgently a screen reader reads a changed element. | Values: `Off`, `Polite`, `Assertive` |
| `IsOffscreenBehavior` | enum | Overrides how an element reports that it is off the screen. | Values: `Default`, `Onscreen`, `Offscreen`, `FromClip` |

Each property in `AutomationProperties` has a `Get` method, a `Set` method and a dependency property. `Polite` waits for the screen reader to finish. `Assertive` interrupts it. Every `Get` and `Set` method throws `ArgumentNullException` for a `null` element.

<details>
<summary><code>AutomationProperties</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetName`, `SetName` | attached property | `string` on `DependencyObject` | The name a screen reader reads. Default `""`. |
| `GetAutomationId`, `SetAutomationId` | attached property | `string` on `DependencyObject` | A stable ID for tests. Default `""`. |
| `GetHelpText`, `SetHelpText` | attached property | `string` on `DependencyObject` | A longer hint. Default `""`. |
| `GetAcceleratorKey`, `SetAcceleratorKey` | attached property | `string` on `DependencyObject` | The text of the shortcut that runs the control, such as `Ctrl+S`. It only describes the key. Default `""`. |
| `GetAccessKey`, `SetAccessKey` | attached property | `string` on `DependencyObject` | The text of the access key. Default `""`. |
| `GetItemStatus`, `SetItemStatus` | attached property | `string` on `DependencyObject` | A short state of an item, such as `Busy`. Default `""`. |
| `GetItemType`, `SetItemType` | attached property | `string` on `DependencyObject` | The kind of item, in your own words. Default `""`. |
| `GetLabeledBy`, `SetLabeledBy` | attached property | `UIElement?` on `DependencyObject` | The element whose text labels this one. Default `null`. |
| `GetLiveSetting`, `SetLiveSetting` | attached property | `AutomationLiveSetting` on `DependencyObject` | How urgently a screen reader reads changes. Default `Off`. |
| `GetHeadingLevel`, `SetHeadingLevel` | attached property | `AutomationHeadingLevel` on `DependencyObject` | The heading level. Default `None`. |
| `GetIsDialog`, `SetIsDialog` | attached property | `bool` on `DependencyObject` | Says that the element is a dialog. Default `false`. |
| `GetIsRequiredForForm`, `SetIsRequiredForForm` | attached property | `bool` on `DependencyObject` | Says that the user must fill in this field. Default `false`. |
| `GetIsOffscreenBehavior`, `SetIsOffscreenBehavior` | attached property | `IsOffscreenBehavior` on `DependencyObject` | Overrides how the element reports being off screen. Default `Default`. |
| `GetPositionInSet`, `SetPositionInSet` | attached property | `int` on `DependencyObject` | The position of an item among its siblings, starting at 1. Default `-1`, which means not set. |
| `GetSizeOfSet`, `SetSizeOfSet` | attached property | `int` on `DependencyObject` | The number of items in the set. Default `-1`, which means not set. |
| `GetIsColumnHeader`, `SetIsColumnHeader` | attached property | `bool` on `DependencyObject` | Marks a column header. Default `false`. Limit: no built-in peer reads it. |
| `GetIsRowHeader`, `SetIsRowHeader` | attached property | `bool` on `DependencyObject` | Marks a row header. Default `false`. Limit: no built-in peer reads it. |
| `GetCulture`, `SetCulture` | attached property | `CultureInfo?` on `DependencyObject` | The culture of the content. Default `null`. Limit: no built-in peer reads it. |

</details>

The identifier fields are:

- `NameProperty`, `AutomationIdProperty`, `HelpTextProperty`, `AcceleratorKeyProperty`, `AccessKeyProperty`
- `ItemStatusProperty`, `ItemTypeProperty`, `LabeledByProperty`, `LiveSettingProperty`, `HeadingLevelProperty`
- `IsDialogProperty`, `IsRequiredForFormProperty`, `IsOffscreenBehaviorProperty`, `PositionInSetProperty`, `SizeOfSetProperty`
- `IsColumnHeaderProperty`, `IsRowHeaderProperty`, `CultureProperty`

## Find and read elements (client)

Start at `AutomationElement.RootElement`, then search with a condition. See the example in [Accessibility](../platform/accessibility.md#read-another-part-of-your-ui-from-code).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AutomationElement` | sealed class | One control in the tree. | `RootElement`, `FocusedElement`, `FindFirst`, `FindAll`, `FromHandle`, `FromPoint`, `Current`, `TryGetCurrentPattern`, `SetFocus` |
| `AutomationElementCollection` | class | The list of elements that `FindAll` returns. | `Count`, indexer, `CopyTo` |
| `TreeWalker` | sealed class | Steps through the tree one element at a time. | `GetParent`, `GetFirstChild`, `GetNextSibling`, `ControlViewWalker`, `RawViewWalker` |
| `TreeScope` | enum | Says how far a search or event reaches. | Values: `Element`, `Children`, `Descendants`, `Parent`, `Ancestors`, `Subtree` |
| `Condition` | abstract class | A filter for a search. | `TrueCondition`, `FalseCondition` |
| `PropertyCondition` | class | Matches elements whose property has a value. Its constructor throws `ArgumentException` for an unknown property, a value of the wrong type, or `IgnoreCase` with a non-string value. | `Property`, `Value`, `Flags` |
| `PropertyConditionFlags` | enum | Changes how a property condition compares. | Values: `None`, `IgnoreCase` |
| `AndCondition` | class | Matches when all its conditions match. Its constructor throws `ArgumentException` with fewer than two conditions. | `GetConditions` |
| `OrCondition` | class | Matches when any of its conditions matches. Its constructor throws `ArgumentException` with fewer than two conditions. | `GetConditions` |
| `NotCondition` | class | Matches when its condition does not. | `Condition` |
| `Automation` | static class | Adds and removes event handlers, and names properties. | `AddAutomationEventHandler`, `AddAutomationPropertyChangedEventHandler`, `AddStructureChangedEventHandler`, `RemoveAllEventHandlers`, `Compare` |
| `CacheRequest` | sealed class | Reads many properties in one step and keeps them. | `Add`, `Activate`, `TreeScope`, `TreeFilter` |
| `AutomationElementMode` | enum | Says whether cached elements stay connected to the control. | Values: `None`, `Full` |

`AutomationElement` also repeats every identifier of [`AutomationElementIdentifiers`](#identifiers).

<details>
<summary><code>AutomationElement</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RootElement` | property | static `AutomationElement`, get | The desktop. Its children are the top-level windows of your process. |
| `FocusedElement` | property | static `AutomationElement`, get | The element with keyboard focus. It is `RootElement` when no window has focus. |
| `Current` | property | `AutomationElementInformation`, get | Reads `Name`, `ControlType`, `IsEnabled`, `BoundingRectangle` and other values now. Throws `InvalidOperationException` when the element was returned in the mode `None`. |
| `Cached` | property | `AutomationElementInformation`, get | Reads the same values from the cache. Throws `InvalidOperationException` without a cache request. |
| `CachedChildren` | property | `AutomationElementCollection`, get | The children a cache request stored. Throws `InvalidOperationException` when they were not cached. |
| `CachedParent` | property | `AutomationElement`, get | The parent a cache request stored. Throws `InvalidOperationException` when it was not cached. |
| `FindFirst` | method | `(TreeScope scope, Condition condition)` → `AutomationElement` | Returns the first match, or `null`. Throws `ArgumentNullException` for a `null` condition and `ArgumentException` for an invalid scope. Throws `InvalidOperationException` on an element returned in the mode `None`. |
| `FindAll` | method | `(TreeScope scope, Condition condition)` → `AutomationElementCollection` | Returns every match in tree order, or an empty collection. Throws the same exceptions as `FindFirst`. So it throws `ArgumentException` for an invalid scope and `InvalidOperationException` in the mode `None`. |
| `FromHandle` | method | static `(nint hwnd)` → `AutomationElement` | Finds the element of a window handle in your process. Throws `ArgumentException` for zero and `ElementNotAvailableException` when nothing matches. |
| `FromPoint` | method | static `(Point pt)` → `AutomationElement` | Returns the deepest element at a screen point, or `RootElement`. |
| `FromLocalProvider` | method | static `(IRawElementProviderSimple localImpl)` → `AutomationElement` | Wraps a provider of your own. Throws `ArgumentNullException` for `null`. |
| `TryGetCurrentPattern` | method | `(AutomationPattern pattern, out object patternObject)` → `bool` | Returns `false` when the element does not support the pattern. Throws `ArgumentNullException` for `null`. Throws `InvalidOperationException` on an element returned in the mode `None`. |
| `GetCurrentPattern` | method | `(AutomationPattern pattern)` → `object` | The same, but throws `InvalidOperationException` when the pattern is not supported. |
| `TryGetCachedPattern` | method | `(AutomationPattern pattern, out object patternObject)` → `bool` | Returns `false` when the pattern was not cached. Throws `InvalidOperationException` without a cache request. |
| `GetCachedPattern` | method | `(AutomationPattern pattern)` → `object` | The same, but throws `InvalidOperationException` when the pattern was not cached. |
| `GetCurrentPropertyValue` | method | `(AutomationProperty property)` → `object`<br>`(AutomationProperty property, bool ignoreDefaultValue)` → `object` | Reads one property now. An unsupported property gives its default, or `NotSupported` when you pass `true`. Throws `ArgumentException` for a property the client does not know. Throws `InvalidOperationException` on an element returned in the mode `None`. |
| `GetCachedPropertyValue` | method | `(AutomationProperty property)` → `object`<br>`(AutomationProperty property, bool ignoreDefaultValue)` → `object` | Reads one cached property. Throws `InvalidOperationException` when it was not cached. |
| `GetSupportedPatterns` | method | `()` → `AutomationPattern[]` | Lists the patterns the provider offers. Throws `InvalidOperationException` on an element returned in the mode `None`. |
| `GetSupportedProperties` | method | `()` → `AutomationProperty[]` | Lists the properties that have a value now. Throws `InvalidOperationException` on an element returned in the mode `None`. Throws `ArgumentException` when the provider gives bounds with a negative width or height. |
| `GetUpdatedCache` | method | `(CacheRequest request)` → `AutomationElement` | Returns a new element with freshly cached values. Throws `ArgumentNullException` for `null`. Throws `InvalidOperationException` on an element returned in the mode `None`. |
| `GetRuntimeId` | method | `()` → `int[]` | An array that identifies the element while it lives. In the mode `None`, it throws `InvalidOperationException` when the identifier was not cached. |
| `SetFocus` | method | `()` → `void` | Moves focus to the element. Throws `InvalidOperationException` when it cannot take focus. |
| `TryGetClickablePoint` | method | `(out Point pt)` → `bool` | Gives a point where a click reaches the element, or `false`. It uses the center of the bounds when the provider gives no point. Throws `InvalidOperationException` on an element returned in the mode `None`. Throws `ArgumentException` when the provider gives bounds with a negative width or height. |
| `GetClickablePoint` | method | `()` → `Point` | The same, but throws `NoClickablePointException` when there is no point. Throws `InvalidOperationException` on an element returned in the mode `None`. Throws `ArgumentException` when the provider gives bounds with a negative width or height. |

</details>

<details>
<summary><code>TreeWalker</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Condition` | property | `Condition`, get | The filter that defines the view. |
| `GetParent` | method | `(AutomationElement element)` → `AutomationElement`<br>`(AutomationElement element, CacheRequest request)` → `AutomationElement` | The parent in the view, or `null`. Each `Get` method throws `ArgumentNullException` for `null`. |
| `GetFirstChild` | method | `(AutomationElement element)` → `AutomationElement`<br>`(AutomationElement element, CacheRequest request)` → `AutomationElement` | The first child in the view, or `null`. |
| `GetLastChild` | method | `(AutomationElement element)` → `AutomationElement`<br>`(AutomationElement element, CacheRequest request)` → `AutomationElement` | The last child in the view, or `null`. |
| `GetNextSibling` | method | `(AutomationElement element)` → `AutomationElement`<br>`(AutomationElement element, CacheRequest request)` → `AutomationElement` | The next sibling in the view, or `null`. |
| `GetPreviousSibling` | method | `(AutomationElement element)` → `AutomationElement`<br>`(AutomationElement element, CacheRequest request)` → `AutomationElement` | The previous sibling in the view, or `null`. |
| `Normalize` | method | `(AutomationElement element)` → `AutomationElement`<br>`(AutomationElement element, CacheRequest request)` → `AutomationElement` | The element if it is in the view, else its nearest ancestor that is. Returns `null` when none is. |
| `ControlViewWalker` | field | static `TreeWalker` | A walker over the control view. |
| `ContentViewWalker` | field | static `TreeWalker` | A walker over the content view. |
| `RawViewWalker` | field | static `TreeWalker` | A walker over every element. |

</details>

<details>
<summary><code>Automation</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddAutomationEventHandler` | method | static `(AutomationEvent eventId, AutomationElement element, TreeScope scope, AutomationEventHandler eventHandler)` → `void` | Calls your handler when the event happens in the scope. Handlers run on the thread that raised the event. Throws `ArgumentException` for focus, structure or property-changed events, or an invalid scope. |
| `RemoveAutomationEventHandler` | method | static `(AutomationEvent eventId, AutomationElement element, AutomationEventHandler eventHandler)` → `void` | Removes such a handler. Throws `ArgumentNullException` for `null`. |
| `AddAutomationFocusChangedEventHandler` | method | static `(AutomationFocusChangedEventHandler eventHandler)` → `void` | Calls your handler when focus moves. Throws `ArgumentNullException` for `null`. |
| `RemoveAutomationFocusChangedEventHandler` | method | static `(AutomationFocusChangedEventHandler eventHandler)` → `void` | Removes such a handler. |
| `AddAutomationPropertyChangedEventHandler` | method | static `(AutomationElement element, TreeScope scope, AutomationPropertyChangedEventHandler eventHandler, params AutomationProperty[] properties)` → `void` | Calls your handler when a listed property changes. Throws `ArgumentException` for an empty list or an invalid scope. |
| `RemoveAutomationPropertyChangedEventHandler` | method | static `(AutomationElement element, AutomationPropertyChangedEventHandler eventHandler)` → `void` | Removes such a handler. |
| `AddStructureChangedEventHandler` | method | static `(AutomationElement element, TreeScope scope, StructureChangedEventHandler eventHandler)` → `void` | Calls your handler when the tree changes. Throws `ArgumentException` for an invalid scope. |
| `RemoveStructureChangedEventHandler` | method | static `(AutomationElement element, StructureChangedEventHandler eventHandler)` → `void` | Removes such a handler. |
| `RemoveAllEventHandlers` | method | static `()` → `void` | Removes every handler your client added. |
| `Compare` | method | static `(AutomationElement el1, AutomationElement el2)` → `bool`<br>static `(int[] runtimeId1, int[] runtimeId2)` → `bool` | Says whether two elements, or two runtime IDs, are the same. Throws `ArgumentNullException` for `null`. |
| `PatternName` | method | static `(AutomationPattern pattern)` → `string` | Returns the short name of a pattern, such as `Invoke`. |
| `PropertyName` | method | static `(AutomationProperty property)` → `string` | Returns the short name of a property, such as `Name`. |
| `RawViewCondition` | field | static `Condition` | Matches every element. |
| `ControlViewCondition` | field | static `Condition` | Matches control elements. |
| `ContentViewCondition` | field | static `Condition` | Matches elements that are both control and content elements. |

</details>

<details>
<summary><code>CacheRequest</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add` | method | `(AutomationPattern pattern)` → `void`<br>`(AutomationProperty property)` → `void` | Adds a property or pattern to cache. Throws `InvalidOperationException` while the request is active. |
| `Activate` | method | `()` → `IDisposable` | Makes the request current on this thread until you dispose the result. |
| `Push` | method | `()` → `void` | Makes the request current on this thread. |
| `Pop` | method | `()` → `void` | Ends the request. Throws `InvalidOperationException` when it is not the last one pushed. |
| `Current` | property | static `CacheRequest`, get | The request in force on this thread. |
| `Clone` | method | `()` → `CacheRequest` | Makes a copy you can change. |
| `TreeScope` | property | `TreeScope`, get and set | The part of the tree to cache. Default `Element`. Throws `ArgumentException` for zero, `Parent` or `Ancestors`. Setting it throws `InvalidOperationException` while the request is active. |
| `TreeFilter` | property | `Condition`, get and set | The view used for cached children. Default `Automation.ControlViewCondition`. Setting it throws `InvalidOperationException` while the request is active. |
| `AutomationElementMode` | property | `AutomationElementMode`, get and set | `None` returns elements that only hold cached data. Default `Full`. Setting it throws `InvalidOperationException` while the request is active. |

</details>

The **control view** holds only controls a user can act on. The **content view** holds only elements that carry information. The **raw view** holds everything.

### Client-side providers

A client-side provider describes a native window that has no provider of its own. A native window is a window that the operating system owns, outside RPF's drawing.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ClientSettings` | static class | Registers client-side providers. | `RegisterClientSideProviders`, `RegisterClientSideProviderAssembly` |
| `ClientSideProviderDescription` | struct | Says which windows a factory handles. | `ClientSideProviderFactoryCallback`, `ClassName`, `ImageName`, `Flags` |
| `ClientSideProviderFactoryCallback` | delegate | Creates a provider for a window handle. | Takes the handle, child ID and object ID. Returns a provider. |
| `ClientSideProviderMatchIndicator` | enum | Changes how a class name matches. | Values: `None`, `AllowSubstringMatch`, `DisallowBaseClassNameMatch` |

> [!IMPORTANT]
> **Limit: client-side providers are restricted.** RPF does not load the assembly you register. It keeps a description with a class name or image name, but never matches it. Register a description with neither.

## Control patterns

A client gets a [pattern](../platform/accessibility.md) from `AutomationElement`, then calls its methods.

```csharp
if (element.TryGetCurrentPattern(TogglePattern.Pattern, out var pattern))
{
    ((TogglePattern)pattern).Toggle();
}
```

Most pattern classes have two ways to read values. `Current` reads the control now. `Cached` reads what a `CacheRequest` stored.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BasePattern` | class | The base of all client patterns. | Shared only |
| `InvokePattern` | class | Clicks a control. | `Invoke` |
| `TogglePattern` | class | Switches a control between states. | `Toggle`, `Current.ToggleState` |
| `ValuePattern` | class | Reads or sets a text value. | `SetValue`, `Current.Value`, `Current.IsReadOnly` |
| `RangeValuePattern` | class | Reads or sets a number between limits. | `SetValue`, `Current.Minimum`, `Current.Maximum` |
| `ExpandCollapsePattern` | class | Opens or closes a control. | `Expand`, `Collapse` |
| `SelectionPattern` | class | Reads what is selected in a list. | `Current.GetSelection`, `Current.CanSelectMultiple` |
| `SelectionItemPattern` | class | Selects one item. | `Select`, `AddToSelection`, `RemoveFromSelection` |
| `ScrollPattern` | class | Scrolls a container. | `Scroll`, `ScrollHorizontal`, `ScrollVertical`, `SetScrollPercent`, `NoScroll` |
| `ScrollItemPattern` | class | Scrolls one item into view. | `ScrollIntoView` |
| `ItemContainerPattern` | class | Finds an item in a long list, even one not yet created. | `FindItemByProperty` |
| `VirtualizedItemPattern` | class | Creates the control for an item that is scrolled out of view. | `Realize` |
| `GridPattern` | class | Reads a table by row and column. | `GetItem`, `Current.RowCount`, `Current.ColumnCount` |
| `GridItemPattern` | class | Reads where one cell is. | `Current.Row`, `Current.Column` |
| `TablePattern` | class | A grid that also has headers. | `Current.GetRowHeaders`, `Current.GetColumnHeaders` |
| `TableItemPattern` | class | A cell that knows its headers. | `Current.GetRowHeaderItems`, `Current.GetColumnHeaderItems` |
| `MultipleViewPattern` | class | Switches between views of the same data. | `GetViewName`, `SetCurrentView` |
| `DockPattern` | class | Moves a control to a side of its container. | `SetDockPosition` |
| `TransformPattern` | class | Moves, resizes or rotates a control. | `Move`, `Resize`, `Rotate` |
| `WindowPattern` | class | Controls a window. | `SetWindowVisualState`, `Close`, `WaitForInputIdle` |
| `SynchronizedInputPattern` | class | Waits to see which element gets the next input. | `StartListening`, `Cancel` |
| `TextPattern` | class | Reads the text of a document or text box. | `DocumentRange`, `GetSelection`, `GetVisibleRanges`, `RangeFromChild`, `RangeFromPoint` |

**What the calls throw.** Calls that act or read `Current` throw `InvalidOperationException` on a pattern from the cache. `Cached` throws it on a live pattern. `SetScrollPercent` throws `ArgumentOutOfRangeException` outside 0 to 100, except `NoScroll`.

> [!WARNING]
> **Watch out: waiting for a window.** On portable windows, `WaitForInputIdle` returns `true` at once. Do not use it to wait for your app to finish work. Wait for the element or value you need instead.

<details>
<summary><code>TextPattern</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DocumentRange` | property | `TextPatternRange`, get | The range of all the text. |
| `SupportedTextSelection` | property | `SupportedTextSelection`, get | How many ranges the user can select. |
| `GetSelection` | method | `()` → `TextPatternRange[]` | The selected ranges. |
| `GetVisibleRanges` | method | `()` → `TextPatternRange[]` | The ranges you can see now. |
| `RangeFromChild` | method | `(AutomationElement childElement)` → `TextPatternRange` | The range that holds a child element. Throws `ArgumentNullException` for `null`. |
| `RangeFromPoint` | method | `(Point screenLocation)` → `TextPatternRange` | The range closest to a screen point. |
| `TextChangedEvent` | field | static `AutomationEvent` | Raised when the text changes. |
| `TextSelectionChangedEvent` | field | static `AutomationEvent` | Raised when the selection changes. |
| `Pattern` | field | static `AutomationPattern` | The identifier you pass to `TryGetCurrentPattern`. |
| `MixedAttributeValue` | field | static `object` | Returned when a range has more than one value of an attribute. |

</details>

<details>
<summary><code>GridPattern</code> and <code>WindowPattern</code> calls that check their arguments</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GridPattern.GetItem` | method | `(int row, int column)` → `AutomationElement` | Gets one cell. Throws `ArgumentOutOfRangeException` for a negative index and `InvalidOperationException` when the element has no grid pattern. |
| `WindowPattern.WaitForInputIdle` | method | `(int milliseconds)` → `bool` | Waits for the window to be idle. Throws `ArgumentOutOfRangeException` when the time is negative. |

</details>

<details>
<summary><code>TextPattern</code> text attributes</summary>

**Character attributes**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FontNameAttribute` | field | static `AutomationTextAttribute` | A `string` with the font family. |
| `FontSizeAttribute` | field | static `AutomationTextAttribute` | A `double` in points. |
| `FontWeightAttribute` | field | static `AutomationTextAttribute` | An `int` weight, such as 400 for normal. |
| `ForegroundColorAttribute` | field | static `AutomationTextAttribute` | An `int` as `0xRRGGBB`. A brush that is not a solid color gives black. |
| `BackgroundColorAttribute` | field | static `AutomationTextAttribute` | An `int` as `0xRRGGBB`. |
| `IsItalicAttribute` | field | static `AutomationTextAttribute` | A `bool`. |
| `IsSubscriptAttribute` | field | static `AutomationTextAttribute` | A `bool`. |
| `IsSuperscriptAttribute` | field | static `AutomationTextAttribute` | A `bool`. |
| `IsHiddenAttribute` | field | static `AutomationTextAttribute` | A `bool`. Limit: always `false`. |
| `IsReadOnlyAttribute` | field | static `AutomationTextAttribute` | A `bool`. |
| `CultureAttribute` | field | static `AutomationTextAttribute` | A `CultureInfo`. |
| `CapStyleAttribute` | field | static `AutomationTextAttribute` | A `CapStyle` value. |
| `AnimationStyleAttribute` | field | static `AutomationTextAttribute` | An `AnimationStyle`. Limit: only `None`, or `Other` when the text has effects. |
| `OutlineStylesAttribute` | field | static `AutomationTextAttribute` | An `OutlineStyles`. Limit: always `None`. |

**Lines on the text**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `UnderlineStyleAttribute` | field | static `AutomationTextAttribute` | A `TextDecorationLineStyle`. Limit: only `None`, `Single`, `Dash` or `Other`. |
| `UnderlineColorAttribute` | field | static `AutomationTextAttribute` | An `int` color, 0 when there is no underline pen. |
| `OverlineStyleAttribute` | field | static `AutomationTextAttribute` | A `TextDecorationLineStyle` for the line above, with the same limit. |
| `OverlineColorAttribute` | field | static `AutomationTextAttribute` | An `int` color. |
| `StrikethroughStyleAttribute` | field | static `AutomationTextAttribute` | A `TextDecorationLineStyle`, with the same limit. |
| `StrikethroughColorAttribute` | field | static `AutomationTextAttribute` | An `int` color. |

**Paragraph attributes**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HorizontalTextAlignmentAttribute` | field | static `AutomationTextAttribute` | A `HorizontalTextAlignment`. |
| `TextFlowDirectionsAttribute` | field | static `AutomationTextAttribute` | A `FlowDirections`. Limit: only `Default` or `RightToLeft`. |
| `BulletStyleAttribute` | field | static `AutomationTextAttribute` | A `BulletStyle` for the list that holds the text. |
| `IndentationFirstLineAttribute` | field | static `AutomationTextAttribute` | A `double`, the first line indent in points. |
| `IndentationLeadingAttribute` | field | static `AutomationTextAttribute` | A `double`, the left padding in points. |
| `IndentationTrailingAttribute` | field | static `AutomationTextAttribute` | A `double`, the right padding in points. |
| `MarginTopAttribute` | field | static `AutomationTextAttribute` | A `double` in points. |
| `MarginBottomAttribute` | field | static `AutomationTextAttribute` | A `double` in points. |
| `MarginLeadingAttribute` | field | static `AutomationTextAttribute` | A `double`, the left margin in points. |
| `MarginTrailingAttribute` | field | static `AutomationTextAttribute` | A `double`, the right margin in points. |
| `TabsAttribute` | field | static `AutomationTextAttribute` | The tab stops. Limit: the built-in text providers answer `NotSupported`. |

</details>

**Members by pattern.** The client pattern class and its `Identifiers` class hold the same static fields. A field ending in `Property` is an `AutomationProperty`. A field ending in `Event` is an `AutomationEvent`.

| Types | Properties | Events |
| --- | --- | --- |
| `GridItemPattern`, `GridItemPatternIdentifiers` | `RowSpanProperty`, `ColumnSpanProperty`, `ContainingGridProperty` | |
| `MultipleViewPattern`, `MultipleViewPatternIdentifiers` | `SupportedViewsProperty` | |
| `RangeValuePattern`, `RangeValuePatternIdentifiers` | `MinimumProperty`, `SmallChangeProperty`, `LargeChangeProperty`, `IsReadOnlyProperty` | |
| `ScrollPattern`, `ScrollPatternIdentifiers` | `HorizontalScrollPercentProperty`, `HorizontalViewSizeProperty`, `HorizontallyScrollableProperty`, `VerticalViewSizeProperty`, `VerticallyScrollableProperty` | |
| `SelectionPattern`, `SelectionPatternIdentifiers` | `CanSelectMultipleProperty`, `IsSelectionRequiredProperty` | |
| `SelectionItemPattern`, `SelectionItemPatternIdentifiers` | `SelectionContainerProperty` | `ElementAddedToSelectionEvent`, `ElementRemovedFromSelectionEvent` |
| `SynchronizedInputPattern`, `SynchronizedInputPatternIdentifiers` | | `InputReachedOtherElementEvent`, `InputDiscardedEvent` |
| `TablePattern`, `TablePatternIdentifiers` | `ColumnHeadersProperty`, `RowOrColumnMajorProperty` | |
| `TableItemPattern`, `TableItemPatternIdentifiers` | `ColumnHeaderItemsProperty` | |
| `TransformPattern`, `TransformPatternIdentifiers` | `CanResizeProperty`, `CanRotateProperty` | |
| `ValuePattern`, `ValuePatternIdentifiers` | `IsReadOnlyProperty` | |
| `WindowPattern`, `WindowPatternIdentifiers` | `CanMaximizeProperty`, `CanMinimizeProperty`, `IsModalProperty`, `IsTopmostProperty`, `WindowInteractionStateProperty`, `WindowVisualStateProperty` | |

`TextPatternIdentifiers` holds every text attribute field and `TextSelectionChangedEvent`, as listed for `TextPattern`.

## Text ranges

A text range is a stretch of text with a start and an end. Get one from a `TextPattern`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextPatternRange` | class | The client's view of a text range. | `GetText`, `Move`, `Select`, `FindText`, `GetAttributeValue`, `ExpandToEnclosingUnit` |
| `TextUnit` | enum | Says how big a step is. | Values: `Character`, `Format`, `Word`, `Line`, `Paragraph`, `Page`, `Document` |
| `TextPatternRangeEndpoint` | enum | Picks one end of a range. | Values: `Start`, `End` |
| `SupportedTextSelection` | enum | Says how many ranges a user can select. | Values: `None`, `Single`, `Multiple` |

<details>
<summary><code>TextPatternRange</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextPattern` | property | `TextPattern`, get | The pattern that made this range. |
| `GetText` | method | `(int maxLength)` → `string` | The text, cut at `maxLength`. Pass -1 for all. Throws `ArgumentOutOfRangeException` below -1. |
| `Move` | method | `(TextUnit unit, int count)` → `int` | Moves the range by units and returns how far it moved. |
| `ExpandToEnclosingUnit` | method | `(TextUnit unit)` → `void` | Grows the range to a whole word, line or other unit. |
| `MoveEndpointByUnit` | method | `(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)` → `int` | Moves one end by units and returns how far it moved. |
| `MoveEndpointByRange` | method | `(TextPatternRangeEndpoint endpoint, TextPatternRange targetRange, TextPatternRangeEndpoint targetEndpoint)` → `void` | Moves one end to an end of another range. Throws `ArgumentNullException` for `null`. |
| `CompareEndpoints` | method | `(TextPatternRangeEndpoint endpoint, TextPatternRange targetRange, TextPatternRangeEndpoint targetEndpoint)` → `int` | Returns a negative number, zero or a positive number for the order of two ends. |
| `Compare` | method | `(TextPatternRange range)` → `bool` | Says whether two ranges cover the same text. |
| `Clone` | method | `()` → `TextPatternRange` | Makes a copy of the range. |
| `FindText` | method | `(string text, bool backward, bool ignoreCase)` → `TextPatternRange` | Returns the found range, or `null`. Throws `ArgumentNullException` for `null`. |
| `FindAttribute` | method | `(AutomationTextAttribute attribute, object value, bool backward)` → `TextPatternRange` | Returns the range with that attribute value, or `null`. Throws `ArgumentNullException` for `null`. |
| `GetAttributeValue` | method | `(AutomationTextAttribute attribute)` → `object` | The value of one attribute. Throws `ArgumentNullException` for `null`. |
| `GetBoundingRectangles` | method | `()` → `Rect[]` | The screen rectangles of the text, or an empty array. |
| `GetChildren` | method | `()` → `AutomationElement[]` | The elements inside the range. |
| `GetEnclosingElement` | method | `()` → `AutomationElement` | The smallest element that holds the range. |
| `Select` | method | `()` → `void` | Makes the range the selection. |
| `AddToSelection` | method | `()` → `void` | Adds the range to the selection. |
| `RemoveFromSelection` | method | `()` → `void` | Removes the range from the selection. |
| `ScrollIntoView` | method | `(bool alignToTop)` → `void` | Scrolls so the range shows, at the top or bottom. |

</details>

You read formatting with `GetAttributeValue` and a `TextPattern` attribute, such as `TextPattern.FontSizeAttribute`. These enums are the answers.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AnimationStyle` | enum | The animation on text. | Values: `None`, `LasVegasLights`, `BlinkingBackground`, `SparkleText`, `MarchingBlackAnts`, `MarchingRedAnts`, `Shimmer`, `Other` |
| `BulletStyle` | enum | The bullet of a list. | Values: `None`, `HollowRoundBullet`, `FilledRoundBullet`, `HollowSquareBullet`, `FilledSquareBullet`, `DashBullet`, `Other` |
| `CapStyle` | enum | The capital letter style. | Values: `None`, `SmallCap`, `AllCap`, `AllPetiteCaps`, `PetiteCaps`, `Unicase`, `Titling`, `Other` |
| `FlowDirections` | enum | The direction text flows. | Values: `Default`, `RightToLeft`, `BottomToTop`, `Vertical` |
| `HorizontalTextAlignment` | enum | How text lines up sideways. | Values: `Left`, `Centered`, `Right`, `Justified` |
| `OutlineStyles` | enum | The outline effect. | Values: `None`, `Outline`, `Shadow`, `Engraved`, `Embossed` |
| `TextDecorationLineStyle` | enum | The style of an underline or strikethrough. | See the values below. |

<details>
<summary><code>TextDecorationLineStyle</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `None` | value | `0` | No line. |
| `Single` | value | `1` | One thin line. |
| `WordsOnly` | value | `2` | A line under words, not spaces. |
| `Double` | value | `3` | Two thin lines. |
| `Dot` | value | `4` | A dotted line. |
| `Dash` | value | `5` | A dashed line. |
| `DashDot` | value | `6` | Dashes and single dots. |
| `DashDotDot` | value | `7` | Dashes and pairs of dots. |
| `Wavy` | value | `8` | A wavy line. |
| `ThickSingle` | value | `9` | One thick line. |
| `DoubleWavy` | value | `11` | Two wavy lines. |
| `ThickWavy` | value | `12` | A thick wavy line. |
| `LongDash` | value | `13` | Long dashes. |
| `ThickDash` | value | `14` | Thick dashes. |
| `ThickDashDot` | value | `15` | Thick dashes and dots. |
| `ThickDashDotDot` | value | `16` | Thick dashes and pairs of dots. |
| `ThickDot` | value | `17` | Thick dots. |
| `ThickLongDash` | value | `18` | Thick long dashes. |
| `Other` | value | `-1` | A style not in this list. |

</details>

## Provider interfaces

A control's automation peer implements these to perform actions. [Automation peers](system-windows-automation-peers.md) shows which built-in peers use each pattern.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IInvokeProvider` | interface | Performs a click. | `Invoke` |
| `IToggleProvider` | interface | Switches states. | `Toggle`, `ToggleState` |
| `IValueProvider` | interface | Holds a text value. | `Value`, `SetValue`, `IsReadOnly` |
| `IRangeValueProvider` | interface | Holds a number between limits. | `Value`, `SetValue`, `Minimum`, `Maximum`, `SmallChange`, `LargeChange`, `IsReadOnly` |
| `IExpandCollapseProvider` | interface | Opens and closes. | `Expand`, `Collapse`, `ExpandCollapseState` |
| `ISelectionProvider` | interface | Reports the selected items. | `GetSelection`, `CanSelectMultiple`, `IsSelectionRequired` |
| `ISelectionItemProvider` | interface | Selects one item. | `Select`, `IsSelected`, `SelectionContainer` |
| `IScrollProvider` | interface | Scrolls a container. | `Scroll`, `SetScrollPercent`, `HorizontalScrollPercent`, `VerticalScrollPercent`, `HorizontalViewSize`, `VerticalViewSize`, `HorizontallyScrollable`, `VerticallyScrollable` |
| `IScrollItemProvider` | interface | Scrolls one item into view. | `ScrollIntoView` |
| `IItemContainerProvider` | interface | Finds an item by property. | `FindItemByProperty` |
| `IVirtualizedItemProvider` | interface | Creates the control for a hidden item. | `Realize` |
| `IGridProvider` | interface | Describes a grid. | `GetItem`, `RowCount`, `ColumnCount` |
| `IGridItemProvider` | interface | Describes one cell. | `Row`, `Column`, `RowSpan`, `ColumnSpan`, `ContainingGrid` |
| `ITableProvider` | interface | A grid with headers. | `GetRowHeaders`, `GetColumnHeaders`, `RowOrColumnMajor` |
| `ITableItemProvider` | interface | A cell that knows its headers. | `GetRowHeaderItems`, `GetColumnHeaderItems` |
| `IMultipleViewProvider` | interface | Switches views. | `SetCurrentView`, `GetViewName`, `GetSupportedViews`, `CurrentView` |
| `IDockProvider` | interface | Docks to a side. | `SetDockPosition`, `DockPosition` |
| `ITransformProvider` | interface | Moves, resizes and rotates. | `Move`, `Resize`, `Rotate`, `CanMove`, `CanResize`, `CanRotate` |
| `IWindowProvider` | interface | Controls a window. | `SetVisualState`, `Close`, `InteractionState`, `VisualState`, `IsModal`, `IsTopmost`, `Maximizable`, `Minimizable` |
| `ISynchronizedInputProvider` | interface | Reports where the next input goes. | `StartListening`, `Cancel` |
| `ITextProvider` | interface | Offers the text of a control. | `DocumentRange`, `GetSelection`, `GetVisibleRanges`, `RangeFromChild`, `RangeFromPoint` |
| `ITextRangeProvider` | interface | One text range inside that text. | `GetText`, `Move`, `Select`, `GetBoundingRectangles`, `CompareEndpoints`, `MoveEndpointByUnit`, `MoveEndpointByRange`, `FindAttribute`, `GetChildren`, `GetEnclosingElement` |

## Providers without a peer

A peer is the easiest way to provide automation. Use these interfaces only when you draw your own tree of items.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IRawElementProviderSimple` | interface | The smallest provider: properties and patterns. | `GetPropertyValue`, `GetPatternProvider`, `ProviderOptions`, `HostRawElementProvider` |
| `IRawElementProviderFragment` | interface | A provider that is part of a tree. | `Navigate`, `BoundingRectangle`, `SetFocus`, `GetRuntimeId`, `FragmentRoot`, `GetEmbeddedFragmentRoots` |
| `IRawElementProviderFragmentRoot` | interface | The top of such a tree. | `ElementProviderFromPoint`, `GetFocus` |
| `IRawElementProviderAdviseEvents` | interface | Tells a provider when a client starts or stops listening. | `AdviseEventAdded`, `AdviseEventRemoved` |
| `IRawElementProviderHwndOverride` | interface | Replaces the provider of a child native window. | `GetOverrideProviderForHwnd` |
| `NavigateDirection` | enum | Picks which neighbor `Navigate` returns. | Values: `Parent`, `NextSibling`, `PreviousSibling`, `FirstChild`, `LastChild` |
| `ProviderOptions` | enum | Says what kind of provider this is. | Values: `ClientSideProvider`, `ServerSideProvider`, `NonClientAreaProvider`, `OverrideProvider`, `ProviderOwnsSetFocus`, `UseComThreading` |
| `AutomationInteropProvider` | static class | Raises events for your provider and finds the provider of a window. | `ClientsAreListening`, `RaiseAutomationEvent`, `RaiseAutomationPropertyChangedEvent`, `RaiseStructureChangedEvent`, `HostProviderFromHandle`, `ReturnRawElementProvider` |

When a Windows client requests text, the provider bridge exposes document ranges, selections and screen rectangles. The optional Text2 interfaces supply caret and annotation ranges. Item-container searches accept a starting provider and a property value, including a string name or an integer control type.

Check `ClientsAreListening` before you build event data. `ReturnRawElementProvider` returns zero when the system has no native request to answer.

<details>
<summary><code>AutomationInteropProvider</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ClientsAreListening` | property | static `bool`, get | Whether any client listens. Check it before you build event data. |
| `RaiseAutomationEvent` | method | static `(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e)` → `void` | Sends an event. Throws `ArgumentNullException` for `null`, and `ArgumentException` when the data type does not fit the event. |
| `RaiseAutomationPropertyChangedEvent` | method | static `(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e)` → `void` | Sends a changed property. Throws `ArgumentNullException` for `null`. |
| `RaiseStructureChangedEvent` | method | static `(IRawElementProviderSimple provider, StructureChangedEventArgs e)` → `void` | Sends a tree change. Throws `ArgumentNullException` for `null`. |
| `HostProviderFromHandle` | method | static `(nint hwnd)` → `IRawElementProviderSimple` | Finds the provider of a window, or `null`. Throws `ArgumentException` for zero. |
| `ReturnRawElementProvider` | method | static `(nint hwnd, nint wParam, nint lParam, IRawElementProviderSimple el)` → `nint` | Answers a native request for a provider. Returns zero when no system connection exists. Throws `ArgumentException` for a zero handle and `ArgumentNullException` for a `null` provider. |
| `AppendRuntimeId` | field | const `int = 3` | The first number of a runtime ID that the system should complete. |
| `RootObjectId` | field | const `int = -25` | The object ID that asks for the root provider. |
| `InvalidateLimit` | field | const `int = 20` | The number of child changes that WPF reports one by one before it reports them all. |
| `ItemsInvalidateLimit` | field | const `int = 5` | The same limit for items. |

</details>

## Identifiers

An identifier is a fixed object that names a property, event, pattern or attribute. The same object works on the client side and the provider side.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AutomationIdentifier` | class | The base of all identifiers. | `Id`, `ProgrammaticName`, `CompareTo` (orders by hash code, so the order has no meaning) |
| `AutomationProperty` | class | Names a property. | `LookupById` |
| `AutomationEvent` | class | Names an event. | `LookupById` |
| `AutomationPattern` | class | Names a pattern. | `LookupById` |
| `AutomationTextAttribute` | class | Names a text attribute. | `LookupById` |
| `ControlType` | class | Names the kind of control, such as a button. | `Button`, `CheckBox`, `Edit`, `List`, `Window`, `Custom`, `LocalizedControlType` |
| `AutomationElementIdentifiers` | static class | The properties and events of every element. | `NameProperty`, `ControlTypeProperty`, `AutomationFocusChangedEvent`, `StructureChangedEvent`, `NotSupported` |

<details>
<summary><code>ControlType</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `LocalizedControlType` | property | `string`, get | The name of the kind in the user's language. |
| `LookupById` | method | static `(int id)` → `ControlType` | Returns the control type for a number, or `null`. |
| `GetRequiredPatternSets` | method | `()` → `AutomationPattern[][]` | Lists the sets of patterns. A control of this kind must support one set. |
| `GetNeverSupportedPatterns` | method | `()` → `AutomationPattern[]` | Lists patterns this kind must not support. |
| `GetRequiredProperties` | method | `()` → `AutomationProperty[]` | Limit: always returns an empty array. |
| `Button` | field | static `ControlType` | A button. Needs `Invoke`. |
| `Calendar` | field | static `ControlType` | A calendar. Needs `Grid`, `Value` and `Selection`. |
| `CheckBox` | field | static `ControlType` | A check box. Needs `Toggle`. |
| `ComboBox` | field | static `ControlType` | A drop-down list. Needs `Selection` and `ExpandCollapse`. |
| `Edit` | field | static `ControlType` | A text box. Needs `Value`. |
| `Hyperlink` | field | static `ControlType` | A link. Needs `Invoke`. |
| `Image` | field | static `ControlType` | A picture. |
| `ListItem` | field | static `ControlType` | A list entry. Needs `SelectionItem`. |
| `List` | field | static `ControlType` | A list. Needs `Selection`, `Table`, `Grid` and `MultipleView`. |
| `Menu` | field | static `ControlType` | A menu. |
| `MenuBar` | field | static `ControlType` | A menu bar. |
| `MenuItem` | field | static `ControlType` | A menu entry. Needs `Invoke`, `ExpandCollapse` or `Toggle`. |
| `ProgressBar` | field | static `ControlType` | A progress bar. Needs `Value`. |
| `RadioButton` | field | static `ControlType` | A radio button. |
| `ScrollBar` | field | static `ControlType` | A scroll bar. |
| `Slider` | field | static `ControlType` | A slider. Needs `RangeValue` or `Selection`. |
| `Spinner` | field | static `ControlType` | A number box with up and down arrows. Needs `RangeValue` or `Selection`. |
| `StatusBar` | field | static `ControlType` | A status bar. |
| `Tab` | field | static `ControlType` | A tab control. |
| `TabItem` | field | static `ControlType` | One tab. |
| `Text` | field | static `ControlType` | Static text. |
| `ToolBar` | field | static `ControlType` | A toolbar. |
| `ToolTip` | field | static `ControlType` | A hint box. |
| `Tree` | field | static `ControlType` | A tree view. |
| `TreeItem` | field | static `ControlType` | A tree node. |
| `Custom` | field | static `ControlType` | None of the others. |
| `Group` | field | static `ControlType` | A group of controls. |
| `Thumb` | field | static `ControlType` | A part you drag. |
| `DataGrid` | field | static `ControlType` | A data grid. Needs `Grid`, `Selection` or `Table`. |
| `DataItem` | field | static `ControlType` | A row of data. Needs `SelectionItem`. |
| `Document` | field | static `ControlType` | A document. Needs `Scroll` or `Text`. Never supports `Value`. |
| `SplitButton` | field | static `ControlType` | A button with a menu arrow. Needs `Invoke` or `ExpandCollapse`. |
| `Window` | field | static `ControlType` | A window. Needs `Transform` or `Window`. |
| `Pane` | field | static `ControlType` | A region. Needs `Transform`. |
| `Header` | field | static `ControlType` | A header row or column. |
| `HeaderItem` | field | static `ControlType` | One header. |
| `Table` | field | static `ControlType` | A table. Needs `Grid`, `Selection` or `Table`. |
| `TitleBar` | field | static `ControlType` | A title bar. |
| `Separator` | field | static `ControlType` | A divider. |

</details>

<details>
<summary><code>AutomationElementIdentifiers</code> members</summary>

**Properties that describe the element**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `NameProperty` | field | static `AutomationProperty` | The name. Default `""`. |
| `AutomationIdProperty` | field | static `AutomationProperty` | The stable ID. Default `""`. |
| `ClassNameProperty` | field | static `AutomationProperty` | The class name. Default `""`. |
| `ControlTypeProperty` | field | static `AutomationProperty` | The kind of control. Default `ControlType.Custom`. |
| `LocalizedControlTypeProperty` | field | static `AutomationProperty` | The kind, as words for the user. Default comes from the control type. |
| `HelpTextProperty` | field | static `AutomationProperty` | A longer hint. Default `""`. |
| `AcceleratorKeyProperty` | field | static `AutomationProperty` | The shortcut key text. Default `""`. |
| `AccessKeyProperty` | field | static `AutomationProperty` | The access key text. Default `""`. |
| `LabeledByProperty` | field | static `AutomationProperty` | The labeling element. Default `null`. |
| `ItemStatusProperty` | field | static `AutomationProperty` | The item state. Default `""`. |
| `ItemTypeProperty` | field | static `AutomationProperty` | The item kind. Default `""`. |
| `FrameworkIdProperty` | field | static `AutomationProperty` | The name of the UI framework. Default `""`. |
| `CultureProperty` | field | static `AutomationProperty` | The culture. Default `null`. |
| `HeadingLevelProperty` | field | static `AutomationProperty` | The heading level as a number. Default `0`. |
| `PositionInSetProperty` | field | static `AutomationProperty` | The position in a set. Default `-1`. |
| `SizeOfSetProperty` | field | static `AutomationProperty` | The size of the set. Default `-1`. |
| `LiveSettingProperty` | field | static `AutomationProperty` | How urgently to read changes. Limit: the client cannot read it and throws `ArgumentException`. |
| `ControllerForProperty` | field | static `AutomationProperty` | The elements this one controls. Limit: the client cannot read it and throws `ArgumentException`. |

**Properties that report state and place**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BoundingRectangleProperty` | field | static `AutomationProperty` | The place on screen. Default `Rect.Empty`. |
| `ClickablePointProperty` | field | static `AutomationProperty` | A point to click. Default `null`. |
| `OrientationProperty` | field | static `AutomationProperty` | The direction of the control. Default `None`. |
| `IsEnabledProperty` | field | static `AutomationProperty` | Whether it accepts input. Default `false`. |
| `IsKeyboardFocusableProperty` | field | static `AutomationProperty` | Whether it can take focus. Default `false`. |
| `HasKeyboardFocusProperty` | field | static `AutomationProperty` | Whether it has focus. Default `false`. |
| `IsOffscreenProperty` | field | static `AutomationProperty` | Whether it is scrolled or clipped away. Default `false`. |
| `IsControlElementProperty` | field | static `AutomationProperty` | Whether it is in the control view. Default `true`. |
| `IsContentElementProperty` | field | static `AutomationProperty` | Whether it is in the content view. Default `true`. |
| `IsPasswordProperty` | field | static `AutomationProperty` | Whether it holds a password. Default `false`. |
| `IsRequiredForFormProperty` | field | static `AutomationProperty` | Whether a form needs it. Default `false`. |
| `IsDialogProperty` | field | static `AutomationProperty` | Whether it is a dialog. Default `false`. |
| `ProcessIdProperty` | field | static `AutomationProperty` | The process ID. Default `0`. |
| `NativeWindowHandleProperty` | field | static `AutomationProperty` | The window handle. Default `0`. |
| `RuntimeIdProperty` | field | static `AutomationProperty` | The array that identifies the element. |

**Properties that say which patterns work (all default `false`)**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsInvokePatternAvailableProperty` | field | static `AutomationProperty` | Invoke works. |
| `IsTogglePatternAvailableProperty` | field | static `AutomationProperty` | Toggle works. |
| `IsValuePatternAvailableProperty` | field | static `AutomationProperty` | Value works. |
| `IsRangeValuePatternAvailableProperty` | field | static `AutomationProperty` | Range value works. |
| `IsExpandCollapsePatternAvailableProperty` | field | static `AutomationProperty` | Expand and collapse works. |
| `IsSelectionPatternAvailableProperty` | field | static `AutomationProperty` | Selection works. |
| `IsSelectionItemPatternAvailableProperty` | field | static `AutomationProperty` | Selection item works. |
| `IsScrollPatternAvailableProperty` | field | static `AutomationProperty` | Scroll works. |
| `IsScrollItemPatternAvailableProperty` | field | static `AutomationProperty` | Scroll item works. |
| `IsItemContainerPatternAvailableProperty` | field | static `AutomationProperty` | Item container works. |
| `IsVirtualizedItemPatternAvailableProperty` | field | static `AutomationProperty` | Virtualized item works. |
| `IsGridPatternAvailableProperty` | field | static `AutomationProperty` | Grid works. |
| `IsGridItemPatternAvailableProperty` | field | static `AutomationProperty` | Grid item works. |
| `IsTablePatternAvailableProperty` | field | static `AutomationProperty` | Table works. |
| `IsTableItemPatternAvailableProperty` | field | static `AutomationProperty` | Table item works. |
| `IsMultipleViewPatternAvailableProperty` | field | static `AutomationProperty` | Multiple view works. |
| `IsDockPatternAvailableProperty` | field | static `AutomationProperty` | Dock works. |
| `IsTransformPatternAvailableProperty` | field | static `AutomationProperty` | Transform works. |
| `IsWindowPatternAvailableProperty` | field | static `AutomationProperty` | Window works. |
| `IsTextPatternAvailableProperty` | field | static `AutomationProperty` | Text works. |
| `IsSynchronizedInputPatternAvailableProperty` | field | static `AutomationProperty` | Synchronized input works. |

**Events**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AutomationFocusChangedEvent` | field | static `AutomationEvent` | Focus moved. |
| `AutomationPropertyChangedEvent` | field | static `AutomationEvent` | A property changed. |
| `StructureChangedEvent` | field | static `AutomationEvent` | The tree changed. |
| `AsyncContentLoadedEvent` | field | static `AutomationEvent` | Content that loads later moved on. |
| `NotificationEvent` | field | static `AutomationEvent` | A message to read aloud. |
| `ActiveTextPositionChangedEvent` | field | static `AutomationEvent` | The place being read in text jumped. |
| `LayoutInvalidatedEvent` | field | static `AutomationEvent` | The layout changed. |
| `LiveRegionChangedEvent` | field | static `AutomationEvent` | A live region changed. |
| `MenuOpenedEvent` | field | static `AutomationEvent` | A menu opened. |
| `MenuClosedEvent` | field | static `AutomationEvent` | A menu closed. |
| `ToolTipOpenedEvent` | field | static `AutomationEvent` | A tool tip opened. |
| `ToolTipClosedEvent` | field | static `AutomationEvent` | A tool tip closed. |
| `InputReachedTargetEvent` | field | static `AutomationEvent` | The awaited input reached its element. |
| `InputReachedOtherElementEvent` | field | static `AutomationEvent` | The input went to another element. |
| `InputDiscardedEvent` | field | static `AutomationEvent` | The input was thrown away. |

**Other**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `NotSupported` | field | static `object` | The object a provider returns for a property it does not have. |

</details>

Each pattern has a static class with its identifiers. A client pattern class repeats them, so you seldom use these classes directly.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DockPatternIdentifiers` | static class | Identifiers for docking. | `Pattern`, `DockPositionProperty` |
| `ExpandCollapsePatternIdentifiers` | static class | Identifiers for expand and collapse. | `Pattern`, `ExpandCollapseStateProperty` |
| `GridItemPatternIdentifiers` | static class | Identifiers for a grid cell. | `Pattern`, `RowProperty`, `ColumnProperty` |
| `GridPatternIdentifiers` | static class | Identifiers for a grid. | `Pattern`, `RowCountProperty`, `ColumnCountProperty` |
| `InvokePatternIdentifiers` | static class | Identifiers for invoke. | `Pattern`, `InvokedEvent` |
| `ItemContainerPatternIdentifiers` | static class | Identifiers for item containers. | `Pattern` |
| `MultipleViewPatternIdentifiers` | static class | Identifiers for multiple views. | `Pattern`, `CurrentViewProperty` |
| `RangeValuePatternIdentifiers` | static class | Identifiers for range values. | `Pattern`, `ValueProperty`, `MaximumProperty` |
| `ScrollItemPatternIdentifiers` | static class | Identifiers for scroll item. | `Pattern` |
| `ScrollPatternIdentifiers` | static class | Identifiers for scrolling. | `Pattern`, `NoScroll`, `VerticalScrollPercentProperty` |
| `SelectionItemPatternIdentifiers` | static class | Identifiers for one selectable item. | `Pattern`, `IsSelectedProperty`, `ElementSelectedEvent` |
| `SelectionPatternIdentifiers` | static class | Identifiers for selection. | `Pattern`, `SelectionProperty`, `InvalidatedEvent` |
| `SynchronizedInputPatternIdentifiers` | static class | Identifiers for synchronized input. | `Pattern`, `InputReachedTargetEvent` |
| `TableItemPatternIdentifiers` | static class | Identifiers for a table cell. | `Pattern`, `RowHeaderItemsProperty` |
| `TablePatternIdentifiers` | static class | Identifiers for a table. | `Pattern`, `RowHeadersProperty` |
| `TextPatternIdentifiers` | static class | Identifiers for text. | `Pattern`, `TextChangedEvent`, `FontNameAttribute`, `MixedAttributeValue` |
| `TogglePatternIdentifiers` | static class | Identifiers for toggling. | `Pattern`, `ToggleStateProperty` |
| `TransformPatternIdentifiers` | static class | Identifiers for moving and resizing. | `Pattern`, `CanMoveProperty` |
| `ValuePatternIdentifiers` | static class | Identifiers for text values. | `Pattern`, `ValueProperty` |
| `VirtualizedItemPatternIdentifiers` | static class | Identifiers for virtualized items. | `Pattern` |
| `WindowPatternIdentifiers` | static class | Identifiers for windows. | `Pattern`, `WindowOpenedEvent`, `WindowClosedEvent` |

## State values

These enums are the values that properties return.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ToggleState` | enum | The state of a toggle. | Values: `Off`, `On`, `Indeterminate` |
| `ExpandCollapseState` | enum | Whether a control is open. | Values: `Collapsed`, `Expanded`, `PartiallyExpanded`, `LeafNode` |
| `DockPosition` | enum | The side a control is docked to. | Values: `Top`, `Left`, `Bottom`, `Right`, `Fill`, `None` |
| `OrientationType` | enum | Which way a control lies. | Values: `None`, `Horizontal`, `Vertical` |
| `RowOrColumnMajor` | enum | Whether to read a table by rows or columns. | Values: `RowMajor`, `ColumnMajor`, `Indeterminate` |
| `ScrollAmount` | enum | How far to scroll. | Values: `LargeDecrement`, `SmallDecrement`, `NoAmount`, `LargeIncrement`, `SmallIncrement` |
| `WindowVisualState` | enum | The size state of a window. | Values: `Normal`, `Maximized`, `Minimized` |
| `WindowInteractionState` | enum | Whether a window can take input. | Values: `Running`, `Closing`, `ReadyForUserInteraction`, `BlockedByModalWindow`, `NotResponding` |
| `SynchronizedInputType` | enum | The input to wait for. | Values: `KeyUp`, `KeyDown`, `MouseLeftButtonUp`, `MouseLeftButtonDown`, `MouseRightButtonUp`, `MouseRightButtonDown` |
| `StructureChangeType` | enum | How the tree changed. | Values: `ChildAdded`, `ChildRemoved`, `ChildrenInvalidated`, `ChildrenBulkAdded`, `ChildrenBulkRemoved`, `ChildrenReordered` |
| `AsyncContentLoadedState` | enum | How far loading has come. | Values: `Beginning`, `Progress`, `Completed` |
| `AutomationNotificationKind` | enum | What a notification reports. | Values: `ItemAdded`, `ItemRemoved`, `ActionCompleted`, `ActionAborted`, `Other` |
| `AutomationNotificationProcessing` | enum | How a screen reader queues a notification. | Values: `ImportantAll`, `ImportantMostRecent`, `All`, `MostRecent`, `CurrentThenMostRecent` |

## Events

A client passes one of these delegates to `Automation` to hear changes. Each gets a sender and the event data.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AutomationEventHandler` | delegate | Handles a general event. | Sender and `AutomationEventArgs` |
| `AutomationPropertyChangedEventHandler` | delegate | Handles a changed property. | Sender and `AutomationPropertyChangedEventArgs` |
| `AutomationFocusChangedEventHandler` | delegate | Handles a focus move. | Sender and `AutomationFocusChangedEventArgs` |
| `StructureChangedEventHandler` | delegate | Handles a change to the tree. | Sender and `StructureChangedEventArgs` |
| `AutomationEventArgs` | class | The base event data. | `EventId` |
| `AutomationPropertyChangedEventArgs` | sealed class | Data for a changed property. | `Property`, `OldValue`, `NewValue` |
| `AutomationFocusChangedEventArgs` | class | Data for a focus move. | `ObjectId`, `ChildId` |
| `StructureChangedEventArgs` | sealed class | Data for a tree change. | `StructureChangeType`, `GetRuntimeId` |
| `AsyncContentLoadedEventArgs` | sealed class | Data for content that loads later. | `AsyncContentLoadedState`, `PercentComplete` |
| `NotificationEventArgs` | sealed class | Data for a message to read aloud. | `DisplayString`, `NotificationKind`, `NotificationProcessing`, `ActivityId` |
| `ActiveTextPositionChangedEventArgs` | sealed class | Data for a jump to a new place in text. | `TextRange` |
| `WindowClosedEventArgs` | sealed class | Data for a closed window. | `GetRuntimeId` |

```csharp
Automation.AddAutomationEventHandler(
    InvokePattern.InvokedEvent,
    element,
    TreeScope.Element,
    static (_, e) => Console.WriteLine(e.EventId.ProgrammaticName));
```

## Exceptions

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ElementNotAvailableException` | class | The control no longer exists, or no element matches a handle. | Standard exception members |
| `ElementNotEnabledException` | class | You tried to act on a disabled control. | Standard exception members |
| `NoClickablePointException` | class | `GetClickablePoint` found no point to click. | Standard exception members |
| `ProxyAssemblyNotLoadedException` | class | Kept so that WPF code compiles. RPF does not throw it. | Standard exception members |

Use `TryGetClickablePoint` to avoid the exception.

## Extra text features (`RPF.UiaCore`)

RPF adds these types. WPF has no matching managed API. An app seldom needs them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ITextCaretProvider` | interface | Reports where the [caret](../documents/rich-text-editing.md) is. | `GetCaretRange` |
| `ITextAnnotationProvider` | interface | Finds the text that a comment or other annotation belongs to. | `RangeFromAnnotation` |
| `ITextRangeContextMenuProvider` | interface | Opens the context menu for a text range. | `ShowContextMenu` |
| `TextEditChangeType` | enum | Says why text changed. | Values: `None`, `AutoCorrect`, `Composition`, `CompositionFinalized`, `AutoComplete` |
| `AutomationInteropCore` | static class | Holds the system's accessibility connection. RPF installs it. | `Current`, `Install`, `RaiseTextEditTextChangedEvent` |
| `IAutomationInteropCore` | interface | The connection that a system backend supplies. | `ClientsAreListening`, `IsEventAdvised`, `RaiseAutomationEvent`, `ReturnRawElementProvider` |

`Composition` is text that an input method is still building, such as while typing Japanese.

> [!IMPORTANT]
> **Limit: Windows only on the portable backend.** RPF installs an `AutomationInteropCore` only on Windows. On Linux and macOS, `RaiseTextEditTextChangedEvent` does nothing.
