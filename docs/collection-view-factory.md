# ICollectionViewFactory interface

`System.ComponentModel.ICollectionViewFactory` lets an implementing collection
create a view of its data. The declaration belongs directly to the
WindowsBase facade assembly, whose canonical assembly identity is `WindowsBase`.
It adds no factory forwarder.

The interface has one member, `ICollectionView CreateView()`, with no parameters.
An application can consume an implementation supplied to it:

```csharp
using System.ComponentModel;

static ICollectionView CreateCollectionView(ICollectionViewFactory factory)
{
    return factory.CreateView();
}
```

The implementing collection supplies the view and decides its behavior. The
contract describes creating a new view; the interface supplies no method body,
storage, caching, filtering, sorting, grouping, or currency behavior. Its
reference-type return retains WPF's nullable-oblivious annotation context,
which does not express a non-null guarantee.

The canonical description says that a platform view manager normally calls
`CreateView`. This declaration alone does not implement that manager, automatic
factory discovery, a `CollectionView` engine, default views, or
`CollectionViewSource` integration. Calling `CreateView` on an application-owned
implementation demonstrates that implementation's behavior only.

The return type is the existing
[`ICollectionView` contract](collection-view-interface.md). Its physical
definition remains in `RPF.WindowsBase` behind an existing WindowsBase forwarder.
Defining the new factory directly in canonical WindowsBase does not resolve
that pre-existing return-type ownership difference.

The [joint validation record](validation/collection-view-contracts-2026-10-18/README.md)
documents the strict build with zero warnings or errors, full raw metadata
comparison with 22 leaf and 17 cardinality controls, and exact factory metadata
and PE checks. The factory has one abstract method with RVA zero.

An unchanged caller compiled using the genuine WindowsDesktop 10.0.13 WPF SDK
passed against the candidate assemblies. Its consumer-owned implementation
returns null and exercises direct interface and bound delegate invocation. The
host verifies paths, assembly identities, and hashes for all eight sealed
candidate inputs; six manifest/input negative controls were rejected and the
positive control passed. A genuine-SDK call to the unsupported `CreateView(0)`
overload failed with CS1501 as expected. The independent RPF source-SDK caller
was not run.

The declaration adds zero product executable bodies, lines, or branches, so
executable coverage is N/A. These checks establish the declaration and consumer
dispatch scope; they do not establish a collection-view factory service or view
manager implementation.
