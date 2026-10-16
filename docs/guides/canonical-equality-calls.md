# Canonical equality argument names

RPF preserves WPF's named arguments for the equality methods below. Ordinary
WPF source can use these calls without changing argument names:

| Type | Instance call |
| --- | --- |
| `Rect` | `rect.Equals(o: otherObject)` |
| `Matrix` | `matrix.Equals(o: otherObject)` |
| `Duration` | `duration.Equals(duration: otherDuration)` and `duration.Equals(value: otherObject)` |
| `RepeatBehavior` | `repeat.Equals(repeatBehavior: otherRepeat)` and `repeat.Equals(value: otherObject)` |

`RepeatBehavior` equality/inequality operators retain the public metadata names
`repeatBehavior1` and `repeatBehavior2`. Static `RepeatBehavior.Equals` uses the
same names. Changing parameter names affects source that supplies named
arguments; it does not change positional calls or existing compiled method
references.

`Rect` also retains WPF's mutable method metadata. Its public declared methods
and the struct itself expose no `IsReadOnlyAttribute`; the earlier extra
readonly method attributes have been removed.

## Validation

The [C# caller](../../validation/CanonicalEqualityCalls/Program.cs) compiles
unchanged against genuine Microsoft WindowsDesktop references and the actual
RPF products. It exercises the named calls, checks equal and unequal values,
verifies operator argument names through public reflection and requires zero
extra Rect readonly attributes. The genuine-reference compiled caller then runs
unchanged on the same RPF products.

A separate metadata-only reader compares the selected equality argument names
and Rect readonly attributes directly against the public reference assemblies.
See the [validation instructions](../../validation/CanonicalEqualityCalls/README.md)
for reproducible commands and retained receipts.

Both caller builds and the metadata-reader build pass with zero warnings or
errors. The source-compiled caller and unchanged genuine-reference binary pass
all 12 value assertions on RPF and produce byte-identical results. Both operator
parameter-name checks pass; reference and candidate metadata agree on all ten
selected equality signatures and zero Rect readonly attributes.

This check establishes scoped source/binary call compatibility and metadata.
It does not certify every equality implementation or native Windows/macOS
behavior. Official PresentationCore runtime execution on Linux was blocked by
its `DirectWriteForwarder` module-initialization prerequisite; no native
dependency was supplied to bypass that boundary.
