# Transform identity compatibility

Geometry serialization uses WPF's internal transform identity contract rather
than only comparing the resulting matrix with identity. The source authority is
`dotnet/wpf` v10.0.13, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`Transform`, its six concrete types and `Geometry.ShouldSerializeTransform`.

Matrix, translate, rotate, scale and skew transforms require their canonical
identity parameters and `CanFreeze`. Rotation and skew angles must be zero;
a complete turn is not the canonical zero-angle identity. Identity predicates
ignore center coordinates. A group is identity only when every child is identity;
a null or empty child collection is identity. Opposing translations therefore
remain nonidentity for serialization even when their matrix product is identity.

These internal predicates affect `Geometry.ShouldSerializeTransform` and stream
scalar conversion eligibility. They do not change matrix multiplication or the
public API. This is a scoped source-derived contract; native rendering and full
WPF parity are not established here.

The exact unit-scale comparison has a property-scoped `SST1473` suppression.
Approximate comparison would change WPF's predicate and could discard a
nonidentity transform. No other analyzer suppression was introduced.

The later [collection lifecycle section](transform-collection-compatibility.md)
adds recursive child freezing and validates frozen populated-group reads across
threads. The identity predicates and their validation remain scoped here.

Local Linux validation passed 29 selected cases across the new identity tests,
existing transform and markup tests, and stream scalar conversion tests. The
strict build completed with zero warnings or errors. See the
[validation receipts](validation/transform-identity-2026-10-23/tests.json).
