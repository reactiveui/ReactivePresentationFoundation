# Markup object and property contracts

`System.Windows.Markup.Primitives.MarkupObject` and `MarkupProperty` describe
an object and its serializable properties. Both are public abstract classes
defined directly in `WindowsBase`. In RPF their source belongs to
`src/RPF.WindowsBase.Facade/Markup/Primitives`; the facade project's output
owns these definitions directly.

A consumer can inspect instances supplied by a host through these public
contracts. Neither class has a public or protected constructor. Their internal
constructors prevent ordinary C# callers outside the defining assembly from
constructing subclasses, and `MarkupObject` also retains an internal abstract
`GetProperties(bool mapToConstructorArgs)` slot. Public abstract visibility
therefore does not provide an external C# extension point.

These definitions provide an abstract read model and concrete default member
behavior. This unit supplies no public instance factory or `MarkupWriter`, and
establishes no end-to-end XAML serialization pipeline.

## Reading an object

`MarkupObject.ObjectType` describes the represented type; `Instance` supplies
the represented object. The instance's runtime type need not equal
`ObjectType`, for example when the instance represents a factory.
`Attributes` exposes the associated `AttributeCollection`.

The public virtual `Properties` getter returns the result of the internal
abstract `GetProperties` call with `mapToConstructorArgs: true`. Its base
implementation does not materialize, filter or cache that enumeration. The
concrete implementation supplies the properties and their ordering, including
any properties marked as constructor arguments or dictionary keys.

`AssignRootContext(IValueSerializerContext context)` is abstract. It lets the
concrete implementation receive the root context used for value conversion;
these base definitions supply no context storage or conversion engine.

## Reading a property

`MarkupProperty` exposes abstract getters for `Name`, `PropertyType`, `Value`,
`StringValue`, `TypeReferences`, `Items` and `Attributes`. `Name` is suitable
for diagnostics. Associated CLR or dependency-property identity is exposed
separately through `PropertyDescriptor` and `DependencyProperty`.

The default virtual getters have these concrete results:

| Member | Base result |
| --- | --- |
| `PropertyDescriptor` | `null` |
| `DependencyProperty` | `null` |
| `IsAttached` | `false` |
| `IsConstructorArgument` | `false` |
| `IsValueAsString` | `false` |
| `IsContent` | `false` |
| `IsKey` | `false` |
| `IsComposite` | `false` |

Concrete implementations can override those virtual defaults. `IsComposite`
describes whether the property is represented through `Items` rather than its
scalar `Value` and `StringValue`. `TypeReferences` describes types referenced
by a string representation. These abstract getters provide no default value
or enumeration. The reference-type contract retains WPF's nullable-oblivious
annotations; callers must account for null descriptor defaults.

## Implementation and validation

The retained internal members are part of the implementation contract.
`MarkupProperty.IsCollectionProperty` tests whether `PropertyType` is
assignable to `IList`, assignable to `IDictionary`, or an array, in that
short-circuit order. The internal virtual `VerifyOnlySerializableTypes()` has
an empty base body. Their accessibility is preserved alongside both internal
constructors and the internal abstract property-enumeration slot.

The [contract validation proposal](../validation/MarkupPrimitivesContractParityV1859/README.md)
retains official WPF v10.0.0 source and Microsoft WindowsDesktop 10.0.13 reference
metadata. The canonical owner is `WindowsBase, Version=10.0.0.0,
Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

The proposed developer fixture emits subclasses of the real production types
solely to exercise their internal constructors and inherited concrete bodies.
Test-only access-check support stays in the fixture. A caller compiled against
genuine Microsoft SDK references accepts these host-supplied instances and
reads the public contracts. This technique does not make external C# derivation
or construction available to application code. Separate negative compilation
cases check that external C# derivation remains rejected against both official
and candidate references.

Across both complete production files there are 25 method rows: 12 abstract
slots and 13 concrete bodies, including both constructors. Only the abstract
slots have no IL body (RVA zero) and individually receive coverage N/A. Both
whole files require measured line and branch coverage of at least 98%, with
nothing inside those files excluded. The concrete default getters, collection
predicate, internal no-op and constructors remain in that coverage scope.

## Recorded verification

The strict v1880 production facade and framework builds completed with zero
warnings and zero errors. Fresh v1884 exact raw public/protected metadata
comparison passed without attribute or nullability normalization: MarkupObject
rejected 209 leaf mutations and 113 cardinality mutations; MarkupProperty
rejected 652 leaf mutations and 338 cardinality mutations.

The byte-pinned genuine-SDK caller ran successfully in the v1886 candidate
host with its sealed eight-assembly closure. The primitive host was rebuilt
successfully in v1887. The v1890 plain focused run passed both tests (2/2);
the v1895 covered run selected the Contracts test and passed (1/1).
The v1895 whole-file gate selected both production files with no line ranges:
18/18 executable source lines and 4/4 branches, both 100%, passing the 98%
minimum. These counts describe the selected complete files, not assembly-wide
or repository-wide coverage.

The v1899 metadata verifier build succeeded with zero warnings and zero errors.
Its candidate PE audit is retained in
`/tmp/markup-contracts-v1899-primitives-pe.json`, for WindowsBase SHA-256
`2e4a70be07742a665952d424ea873087e495b39a379b1ebc31c376cc8918e346`.
It reports 25 method rows: MarkupObject has 5 abstract slots and 2 concrete
bodies; MarkupProperty has 7 abstract slots and 11 concrete bodies.
Only the 12 abstract RVA-zero slots receive individual coverage N/A.
The 13 concrete bodies, including both constructors, remain covered production
code. The audit also checks the complete 20-property table.

The verifier's exact expected method-flag sets now include
`MethodAttributes.CheckAccessOnOverride` for internal abstract
`MarkupObject.GetProperties(bool)` and internal virtual
`MarkupProperty.VerifyOnlySerializableTypes()`. This is an exact verifier
expectation correction to match the emitted candidate PE; it does not change
production accessibility. The internal constructors, internal abstract
enumeration boundary, internal collection getter and internal verification
virtual remain internal. Test-only emitted subclasses do not establish an
external C# construction or derivation API.

Both genuine-reference and candidate external derivation compilations failed
with CS1729 for the internal constructors. Thirteen named MarkupObject and
twelve MarkupProperty metadata mutations were rejected; both whitespace controls
passed. Fifteen damaged-closure cases were rejected, the pristine guard passed,
and original DLL/PDB hashes remained unchanged. The
[retained evidence](validation/markup-primitives-2026-10-18/README.md) binds these
results to the frozen candidate. These receipts establish this bounded contract fixture;
they do not establish a public factory, MarkupWriter, end-to-end XAML
serialization, package publication, or a broad consumer pipeline.
