# Logical Content and change notifications

ContentControl and UserControl separate the logical Content object from the visual that presents it. Direct visual content, data templates and text adapters can therefore keep the owning control as their logical context while a presenter controls their displayed position.

## Custom controls

Override the canonical protected hook and call the base implementation to retain default logical ownership:

```csharp
protected override void OnContentChanged(object oldContent, object newContent)
{
    base.OnContentChanged(oldContent, newContent);
    // Update application-specific state from the current Content.
}
```

The base behavior retires the actual previously adopted child and adopts the current content. FrameworkElement and FrameworkContentElement content receive a logical parent; data objects participate in logical enumeration without acquiring an invented parent property. ContentPresenter displays content without taking its logical ownership. Headered controls and TabItem retain ownership of their own Content.

Every certified write that changes the actual Content identity invokes the hook, including a write superseded by a nested change before cleanup. Default adoption and presentation proceed only for the current request. Reassigning the same actual object does not produce another hook.

An override that omits base also omits default adoption: an already owned child remains owned until a later authorized base call replaces it. The logical enumerator exposes the actual adopted identity. Repeated base calls in one current callback are idempotent; a delayed call after callback completion or a superseded outer callback cannot change ownership. These are scoped RPF lifecycle rules. Native WPF callback ordering and unusual delayed-base behavior remain unverified.

## Reentry and errors

The lifecycle runs after a certified effective storage write and public property-publication cleanup. Early reactive-store observers can see the newly written Content before logical reconciliation. A nested committed change supersedes the older request; an attempted nested change that fails before writing does not invalidate a successful outer request.

Logical adoption precedes physical presentation. A new FrameworkElement can raise Initialized when its logical parent is established, before it receives a visual parent. Initialization handlers can inspect Content and logical Parent and can replace Content; the later presentation phase retains the newer winner. This ordering is scoped RPF behavior and has not been compared on native WPF.

Logical adoption and displayed-content cleanup preserve the first exception while completing independent current work. Revision checks prevent an obsolete factory result or outer callback from replacing a newer winner. An exception does not authorize rewriting a newer Content value or its binding.

Default admission checks a proposed logical parent and cycles before retiring existing membership. If that check rejects the value, the previous logical membership and the foreign child's parent remain intact; Content has already been written, and presentation cleanup can still run. Clearing Content or assigning valid content can recover the control. Native WPF failed-set state has not been compared.

## Nonvisual context

FrameworkContentElement supplies its canonical DataContext property and DataContextChanged event. Inherited context follows the nearest logical parent unless a local or style value takes precedence. The event uses DependencyPropertyChangedEventHandler with the effective old/new values. Event and binding-update order is not guaranteed. The existing FrameworkElement event declaration and general nonvisual binding-target support are separate compatibility gaps.

The subsequent [framework metadata increment](framework-property-metadata.md) preserves inheritance when a derived element overrides only a coercion callback, while respecting an explicit `Inherits = false`. The historical subscription reentry tests in this increment use explicit `FrameworkPropertyMetadataOptions.Inherits`; their original omitted-flag failures are retained as controls for the later fix.

The subsequent [generated-page name increment](generated-page-names.md) registers page aliases so FindName resolves logically owned content before it enters the visual tree. The shared example now uses actual FindName checks before layout. The original fallback and failed lookup remain in this increment's historical evidence; broader runtime namescope behavior remains partial.

## Local verification and memory cost

The [validation record](validation/content-logical-ownership/README.md) records 2,099 passing unit tests on Linux/.NET 10, twelve unchanged Microsoft-WPF-reference binary callers, selected public metadata checks, and the shared sample and dashboard. The native Rust/X11 sample renders the same 720×720 image as the software capture and closes on its owner thread. Dashboard binding edits change the two focused content regions. Microsoft WPF Page/BAML compilation uses the shared source; native Windows and macOS execution remain pending.

Five unchanged C# observers cover allocation, callback counts, dedicated foreign-thread rejection and weak-reference lifetime. Warmed content writes and inherited-context pairs measure zero allocation in the bounded cases. A measured 128-byte context-pair regression was removed for exact built-in ContentControl/UserControl types; custom derived logical enumerators retain their dispatch and disposal behavior.

Untouched CC/UC construction remains 1,832 bytes. The first content or template write adds 56 bytes per fresh control relative to the prior implementation, including after clearing it. The [measurement projects](../benchmarks/ContentControlLogical.Measurements/README.md) retain aggregate results and reproducible commands. These measurements do not establish native WPF performance or a universal speed ranking. Both controls remain Partial in the compatibility inventory.
