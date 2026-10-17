# Generator position

`System.Windows.Controls.Primitives.GeneratorPosition` is a mutable value type in `PresentationFramework`. It describes a position relative to realized elements and nearby unrealized items.

## Components and value semantics

The constructor `GeneratorPosition(int index, int offset)` stores both arguments unchanged. `Index` and `Offset` are independently readable and writable `int` properties. Construction and setters accept the full `Int32` range, including negative values, without validation or normalization. A default instance has both components set to zero. Copying or boxing a position captures its current value; later changes to the original do not change that copy or boxed value.

In the WPF position convention, `Index` is relative to realized elements. The special index `-1` refers to a fictitious element at the beginning or end of the list. `Offset` is relative to nearby unrealized items: zero denotes the indexed element, one the next unrealized item, and minus one the previous item. These conventions describe the value's meaning; the struct itself stores two integers and does not resolve a position against a collection.

## Equality, hashing, and formatting

`==` returns true only when both components match; `!=` is its negation. `Equals(object o)` uses the same component comparison when `o` is a `GeneratorPosition`, and returns false for null or another type.

`GetHashCode()` returns the unchecked sum of the component hash codes, equivalent to `unchecked(Index + Offset)` for integers. Overflow wraps: `(int.MaxValue, 1)` hashes to `int.MinValue`. Different positions can share a hash; for example, `(1, 2)` and `(2, 1)` are unequal but both hash to three.

`ToString()` uses invariant culture and the exact form `GeneratorPosition (index,offset)`, with one space before the opening parenthesis and no space after the comma. For example, `new GeneratorPosition(-1, 0).ToString()` returns `GeneratorPosition (-1,0)`, even when the current culture uses a different negative sign.

## Validation scope

The [GeneratorPosition parity fixture](../validation/GeneratorPositionParityV1455/README.md) contains metadata and runtime checks for this value contract, including a caller compiled against the genuine WindowsDesktop reference assemblies. Accepted .NET 10 verification recorded 4/4 focused tests passing, a passing official-reference-compiled caller on the physical candidate closure, raw public/protected metadata equality, and whole-file coverage of 12/12 executable lines and 6/6 branches. Execution used .NET 10.0.13. See the [accepted evidence dossier](validation/generator-routed-contracts-2026-10-17/README.md). The fixture does not establish item-container generation, collection-to-position mapping, virtualization, layout, rendering, or native platform behavior.
