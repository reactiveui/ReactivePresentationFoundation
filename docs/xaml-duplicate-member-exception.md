# XamlDuplicateMemberException

`System.Xaml.XamlDuplicateMemberException` records a repeated assignment to a
XAML member. It derives from [XamlException](xaml-exception.md), so applications
can catch it specifically or handle it with other XAML errors.

```csharp
using System.Xaml;

var schema = new XamlSchemaContext();
var type = schema.GetXamlType(typeof(Customer));
var member = type.GetMember(nameof(Customer.Name));
var error = new XamlDuplicateMemberException(member, type);

Console.WriteLine(error.Message);
// 'Name' property has already been set on 'Customer'.
Console.WriteLine(ReferenceEquals(error.DuplicateMember, member)); // True
Console.WriteLine(ReferenceEquals(error.ParentType, type));        // True

public sealed class Customer
{
    public string Name { get; set; } = "";
}
```

## Construction and stored values

The four public constructors are:

```csharp
new XamlDuplicateMemberException();
new XamlDuplicateMemberException(message);
new XamlDuplicateMemberException(message, innerException);
new XamlDuplicateMemberException(member, type);
```

The message constructors preserve an explicitly empty message and the supplied
inner exception. A null message uses the standard exception message. The
default `HResult` is `-2146233088`.

The member/type constructor uses each argument's `Name` and keeps both original
object references. It accepts null arguments: a null member contributes an
empty member name, a null type contributes an empty type name, and two nulls
produce `'' property has already been set on ''.`. Unknown members, directives,
unknown types, and a member paired with a different type are retained without
additional relationship checks.

`DuplicateMember` and `ParentType` have public getters and setters. They can be
replaced independently or set to null. Changing them does not regenerate the
message created by the constructor. `LineNumber`, `LinePosition`, and the
coordinate suffix on `Message` follow the inherited `XamlException` contract;
derived classes can assign the protected coordinate setters.

## Serialization contract

The protected constructor accepts `(SerializationInfo info, StreamingContext
context)`, and `GetObjectData` is a public override. Direct calls write
`DuplicateMember`, then `ParentType`, then the inherited `XamlException` and
`Exception` entries. The record stores the current member/type references.
The protected constructor restores base data before reading the two derived
entries and preserves valid member/type identities.

A null `info` produces `ArgumentNullException`. Missing required entries
produce `SerializationException`; the tested incompatible member/type values
produce `InvalidCastException`. An entry-name collision produces
`SerializationException`; entries
written before that collision remain in the supplied record.

The reference contract has no declared public `Serializable` or `Obsolete`
attributes on this type's surface. Its serialization members remain present.
Validation uses direct `SerializationInfo` calls and protected-constructor
invocation; it does not use `BinaryFormatter` or deserialize payloads.

## Verified scope

The actual product assembly matches the Windows Desktop 10.0.13 reference
metadata for this one type and its 12 declared public/protected member rows,
including its `XamlException` base identity. All 45 unchanged genuine-runtime
observation rows match, covering constructors, messages, identities, mutation,
coordinates, serialization ordering, collisions, and invalid records. The
genuine managed runtime is identified by its retained DLL hash and file
version `10.0.1226.42308`; those observations use invariant culture on Linux
.NET 10. Historical runtime attributes differ from the reference and do not
relax the product metadata comparison.

The strict actual product build passed with zero warnings and errors.
The entire product source file has 23/23 executable lines and 4/4 branches
covered (100%) in one unfiltered Cobertura report, exceeding the 98% gates
without exclusions or source ranges. Loaded-binding, source/PE/PDB, immutable
inventory, and post-collection restoration checks also passed. See the
[validation record](../validation/XamlDuplicateMemberParity/README.md) for
retained receipts and reproduction instructions.

This evidence covers the exception contract. It does not establish complete
XAML reader/writer behavior, duplicate-assignment detection in every writer,
native Windows execution, or localized message resources.
