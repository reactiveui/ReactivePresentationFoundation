# DispatcherObject contract compatibility

RPF preserves WPF's abstract, extensible `System.Windows.Threading.DispatcherObject` base class and its protected parameterless constructor. `Dispatcher`, `CheckAccess()` and `VerifyAccess()` keep their canonical nonvirtual signatures. Ordinary WPF subclasses and Application/FrameworkElement inheritance require no source changes.

This section corrects one nullable return position and three design-time attributes against the public Windows Desktop 10.0.13 reference pack:

| Declaration | Canonical contract |
| --- | --- |
| `Dispatcher` getter | Legacy unannotated (`Unknown`) reference return |
| `Dispatcher` property | `EditorBrowsable(Advanced)` |
| `CheckAccess()` | `EditorBrowsable(Never)` |
| `VerifyAccess()` | `EditorBrowsable(Never)` |

The private dispatcher field, construction, thread checks, frozen-object detachment and object layout are unchanged. Nullable analysis remains enabled for private state and execution bodies. No new constructor, virtual hook, field or runtime algorithm is introduced.

The same C# caller compiles with warnings as errors against genuine WPF references and the local RPF SDK before and after this repair. Its ordinary derivation/access checks already passed; a separate reflection check exposes the old metadata mismatch and passes after repair. The exact original genuine-reference binary also runs unchanged through RPF's compatibility loader.

The [original proof receipt](validation/dispatcher-object-contracts/README.md) preserves its 1,850-test source epoch. The [current integration](validation/dispatcher-object-annotations-root/README.md) rebuilds the later composed products and rechecks unchanged callers, metadata and guarded Linux regression actors. Public metadata, private field/layout metadata and seven normalized execution/initializer token entries are compared separately. See the [reusable C# fixture](../validation/DispatcherObjectContracts/README.md).

This bounded declaration repair does not certify every DispatcherObject behavior or descendant API. Separate audited gaps include Application's `IQueryAmbient`, Visual's abstract modifier and UIElement's `IAnimatable`; native Windows/macOS execution remains unverified here.
