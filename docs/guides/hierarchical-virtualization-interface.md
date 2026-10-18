Current validation: [actual managed results](../validation/managed-contracts-2026-10-18/README.md) retain passing builds, 63 focused tests, whole-file coverage and exact runtime metadata. XmlAttributeProperties retains its reference-only BeforeFieldInit mismatch; genuine Windows behavior remains unverified. The source-preparation narrative below is historical where it describes pending checks.

# Hierarchical virtualization interface

The proposed `System.Windows.Controls.Primitives.IHierarchicalVirtualizationAndScrollInfo` declaration describes communication between a virtualizing panel and an element with a header and items host. Application code can implement this contract and access its members through the interface. The declaration supplies no layout or virtualization implementation.

| Property | Type | Access |
| --- | --- | --- |
| `Constraints` | `HierarchicalVirtualizationConstraints` | get/set |
| `HeaderDesiredSizes` | `HierarchicalVirtualizationHeaderDesiredSizes` | get |
| `ItemDesiredSizes` | `HierarchicalVirtualizationItemDesiredSizes` | get/set |
| `ItemsHost` | `Panel` | get |
| `MustDisableVirtualization` | `bool` | get/set |
| `InBackgroundLayout` | `bool` | get/set |

The six properties have ten abstract accessor methods, giving sixteen public member rows when properties and accessors are counted separately. Setter parameters are named `value`. The interface inherits no other interface and adds no constructor, event, field or default method body. `ItemsHost` retains the genuine nullable-oblivious reference contract; it is not newly annotated as non-null or nullable.

A caller can use an implementation supplied by the application:

```csharp
using System.Windows.Controls.Primitives;

static void RequestForegroundLayout(IHierarchicalVirtualizationAndScrollInfo host)
{
    host.InBackgroundLayout = false;
    var constraints = host.Constraints;
    var itemsHost = host.ItemsHost;
    // The application implementation decides how these values affect layout.
}
```

The existing constraint/desired-size value types and `Panel` remain dependencies. This declaration does not connect existing controls or panels to the interface. The proposed private test implementer only stores property values; it is not a real virtualizer, a scrolling implementation, or evidence of control integration. Realization, recycling, caching, viewport processing, background scheduling, end-to-end layout and native Windows/macOS behavior remain outside this scope.

Nine focused test cases are proposed: one interface-shape case, six parameterized property checks, one oblivious-nullability check and one fixture caller exercising every accessor. Root build/test execution and genuine-metadata comparison are **PENDING**. The product declaration has zero executable lines and zero executable branches, so line and branch coverage are **N/A**, not 100%.

See the [dated scope and validation dossier](../validation/hierarchical-virtualization-interface-2026-10-18/README.md) for source authority and evidence status.
