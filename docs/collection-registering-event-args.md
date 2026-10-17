# Collection registration event arguments

`System.Windows.Data.CollectionRegisteringEventArgs` is a public, unsealed
`EventArgs` subclass in PresentationFramework. It exposes two read-only payload
properties: `Collection` (`IEnumerable`) and `Parent` (`object`). Neither property
has a setter.

The internal constructor accepts `collection` and an optional `parent` whose
default is null. It stores both references unchanged, including null values.
It does not enumerate, copy, validate, or wrap the collection. Repeated property
reads return the supplied references; later mutations of the collection remain
visible through that reference. External callers cannot construct this type
directly.

Consumers can inspect an argument supplied to them without enumerating its
collection:

```csharp
using System.Collections;
using System.Windows.Data;

static void Inspect(CollectionRegisteringEventArgs args)
{
    IEnumerable collection = args.Collection; // May be null.
    object parent = args.Parent;              // May be null.
}
```

The recovery-v1383 evidence records matching raw and semantic declared
public/protected metadata against the official WindowsDesktop 10.0.13 SDK,
including rejection of 88 leaf mutation controls. The unchanged official-SDK
caller passed on .NET 10.0.13 against the physical product assemblies, reading
the public getters of reflectively constructed instances and checking nulls and
lazy-collection identity. Constructor accessibility, parameter metadata, and
optional-parent behavior are checked separately through reflection; the internal
constructor is outside the public/protected metadata comparison.

The strict PresentationFramework build passed with zero warnings and errors,
and six-module PDB/source verification covered 1,061 source documents. All five
focused cases passed. Whole-class coverage passed with 6/6 executable lines;
there are no executable branches (N/A). These results establish
the payload contract only; they do not establish collection-registration service
behavior, `BindingOperations` integration, Windows WPF runtime execution, or
whole-WPF parity.
