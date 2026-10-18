# Item container storage contract

`System.Windows.Controls.Primitives.IContainItemStorage` describes how a layout
panel communicates with a host about dependency property values associated with
items whose containers are being virtualized. The declaration belongs
directly to the `PresentationFramework` assembly and has five methods:

```csharp
void StoreItemValue(object item, DependencyProperty dp, object value);
object ReadItemValue(object item, DependencyProperty dp);
void ClearItemValue(object item, DependencyProperty dp);
void ClearValue(DependencyProperty dp);
void Clear();
```

`DependencyProperty` is `System.Windows.DependencyProperty`. `StoreItemValue`
associates a value with an item and property; `ReadItemValue` retrieves that
association; `ClearItemValue` clears it. `ClearValue` describes clearing a
property from the current element and nested storage bags, while `Clear`
describes clearing the current element's item storage entirely.

These are abstract interface members. An implementing host supplies the storage
and determines runtime behavior, including missing values, null handling and
item identity. The reference-type parameters and return retain WPF's
nullable-oblivious metadata; the declaration does not express a non-null
guarantee or prescribe a missing-value sentinel.

An application can call an implementation supplied to it:

```csharp
using System.Windows;
using System.Windows.Controls.Primitives;

static object ReadStoredValue(
    IContainItemStorage host, object item, DependencyProperty property)
{
    return host.ReadItemValue(item: item, dp: property);
}
```

The interface addition supplies no item-storage engine, container state,
virtualization or recycling behavior. It does not add automatic integration
with `ItemsControl`, `GroupItem` or a layout panel. Calls to an application-owned
implementation demonstrate that implementation's dispatch and behavior only.

The [validation fixture](../validation/ItemStorageContractParityV1860/README.md) and [source-bound evidence record](validation/item-storage-2026-10-18/README.md) retain WindowsDesktop 10.0.13 reference metadata and WPF v10.0.0 source pinned to commit `72ca82c7a0f57eb8d0168246468b9cc1a6c14a5a`. Exact raw metadata equality passes, with 174 leaf and 81 cardinality mutations rejected. Eleven named semantic negatives and whitespace positive pass. The guarded genuine consumer dispatches all five calls; five manifest negatives and both CS7036 compiler negatives pass. The strict PresentationFramework build has zero warnings and errors. The simple SDK candidate consumer compiles with zero warnings and errors; it does not import RPF.Sdk and was not separately executed. Two isolated missing/altered physical assembly controls reject, and original DLL/PDB checks pass afterward.

Executable production line and branch coverage is N/A for this declaration-only
scope. Candidate and official PE inspections establish exactly five abstract methods, each with
RVA zero, and no executable production bodies; a consumer-owned implementation
does not supply product coverage. These checks establish the declaration
contract, without establishing a working item-storage or virtualization engine.

The linked record accepts the observed five-method declaration contract against
the frozen candidate actor after root sealing. Its fresh extraction checks bind
the evidence to retained source; they do not establish an exact rebuild of
current main.
