# ItemPropertyInfo

`System.ComponentModel.ItemPropertyInfo` is available through the WindowsBase
facade as a small carrier for the name, property type and descriptor supplied
by its caller:

```csharp
using System.ComponentModel;

var descriptor = new object();
var info = new ItemPropertyInfo("Price", typeof(decimal), descriptor);
Console.WriteLine(info.Name);
```

The constructor stores the supplied values directly. A null name, type or
descriptor is accepted, and the getters return the same values, including the
same object references, without validation or conversion.

This is the bounded `ItemPropertyInfo` contract. It does not implement
collection-view behavior, discover item properties, or provide a collection
view engine. In the normal assembly layout the canonical type belongs to
WindowsBase; RPF exposes it through its WindowsBase facade. The implementation
is in [ItemPropertyInfo.cs](../src/RPF.WindowsBase/ComponentModel/ItemPropertyInfo.cs).

The validation record compares the complete public metadata contract against
the canonical metadata and exercises null acceptance and reference identity
against the actual product assembly. See
[the parity validation record](../validation/ItemPropertyInfoParity/README.md).
