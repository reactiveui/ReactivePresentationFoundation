# DataObject attached event registration

Verification status: **raw nine-member metadata, final focused verification,
whole-source coverage and genuine-reference caller PASS; archive seal ACCEPTED**. The final actor's six modules and 1,103 PDB source
documents passed identity and source verification. Acceptance is limited to the
three event fields and six typed helpers below; it does not cover the full
`DataObject` API.

`System.Windows.DataObject` declares three public static readonly routed-event
fields and six public static typed Add/Remove helpers. Each event is registered
directly with `EventManager.RegisterRoutedEvent`, with `DataObject` as its
original owner and `RoutingStrategy.Bubble`.

| Identifier | Handler type | Add helper | Remove helper |
| --- | --- | --- | --- |
| `CopyingEvent` | `DataObjectCopyingEventHandler` | `AddCopyingHandler` | `RemoveCopyingHandler` |
| `PastingEvent` | `DataObjectPastingEventHandler` | `AddPastingHandler` | `RemovePastingHandler` |
| `SettingDataEvent` | `DataObjectSettingDataEventHandler` | `AddSettingDataHandler` | `RemoveSettingDataHandler` |

All six helpers take a `DependencyObject element` and the corresponding typed
`handler`. They dispatch to the element's instance `AddHandler` or
`RemoveHandler` for the selected event. Supported elements are `UIElement` and
`ContentElement`, including their derived types.

```csharp
DataObjectCopyingEventHandler handler = (sender, args) => { };
DataObject.AddCopyingHandler(element, handler);
// Delivery requires a producer to raise the event on the element.
DataObject.RemoveCopyingHandler(element, handler);
```

The private dispatch helpers check the element before dispatching. A null
element throws `ArgumentNullException` with parameter name `d`, including when
the handler is also null. An unsupported non-null `DependencyObject` throws
`ArgumentException` without a parameter name, including when the handler is
null; the current message is `The type '{d.GetType()}' is not an input element.`
For a supported element, handler validation belongs to its instance method;
a null handler throws `ArgumentNullException` with parameter name `handler`.
The attached helpers introduce no separate handler store or event producer.

## Compatibility scope

The retained canonical WPF v10.0.0 `DataObject` source delegates its attached
helpers to internal `UIElement` dispatch helpers. RPF follows their
`UIElement`/`ContentElement` dispatch and null/unsupported-element ordering.
Canonical dispatch also includes `UIElement3D`; that type is absent here, and
no `UIElement3D` support is claimed. Canonical source provenance supplies dispatch guidance. The strict raw metadata
comparison separately passed for the nine selected owner members.

The focused fixture selects exactly these nine declared public members.
Its checks cover owner identity, Bubble registration, typed helper metadata,
explicit event raises, multicast delegates, duplicate add/remove, nulls and
unsupported elements. Final focused verification passed all three tests with
zero skipped tests. Whole-source coverage of `DataObject.Events.cs` passed at
37/37 executable lines and 8/8 branches (100% for both). The separate caller
compiled against official WindowsDesktop 10.0.13 references also passed against
the physical candidate assembly closure.

The implementation lives in `src/RPF.PresentationCore/DataObject.Events.cs`.
The existing `src/RPF.PresentationFramework/DataObject.cs` edits add `partial`
and a blank line; its original nullable reference annotations are restored.
The new event file uses `#nullable enable annotations`. The official reference
declares `NullableContext(1)` and `NullableAttribute(0)` on the `DataObject`
class. The selected event fields and helper parameters are `NotNull`, with no
individual nullable attributes. The earlier raw comparison failed for all
nine owner members because the candidate reported `Unknown` instead of
`NotNull`; the corrected nullable context passed the strict raw recheck, including all
251 rejected leaf mutations. The initial failure remains retained evidence.
The initial focused run passed 2/3 tests because its registration assertion
incorrectly expected `Unknown` nullability. Official raw metadata establishes
`NotNull`; the corrected assertion passes in the final run. That failed run is
retained history, not final acceptance evidence.
These declaration and nullable-context edits change no runtime logic. Existing
data formats, constructors and the full `DataObject` API remain outside this slice.
Event registration does not establish editor clipboard integration or a native
clipboard engine. Neither those behaviors nor full API completeness is accepted.

The fixture is `validation/DataObjectEventOwnerParityV1544`; its README records
the final verification receipts, accepted archive seal and retained canonical guidance.

Durable accepted evidence: [sealed archive](validation/dataobject-events-2026-10-17/evidence.tar.gz), [SHA-256 manifest](validation/dataobject-events-2026-10-17/SHA256SUMS), and [root dossier](validation/dataobject-events-2026-10-17/README.md). Receipts listed above are retained inside the archive under `results/final/`; `/tmp` paths identify their original execution locations. The independent seal verified the outer archive checksum, every inner checksum, actor/runner/tool binary pins, and all nine selected production-source comparisons.
