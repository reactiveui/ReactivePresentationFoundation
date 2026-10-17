# GeneralTransform3DGroup

`GeneralTransform3DGroup` composes its `Children` in collection order. Each child receives the previous child's result, so changing the order can change the answer. For example, this group scales a point before translating it:

```csharp
var group = new GeneralTransform3DGroup();
group.Children.Add(new ScaleTransform3D(2, 2, 2));
group.Children.Add(new TranslateTransform3D(10, 0, 0));
Point3D result = group.Transform(new Point3D(1, 2, 3));
// result: (12, 4, 6)
```

`TryTransform` stops at the first child that returns `false` and returns that child's output through `result`. An empty group, or a group whose `Children` is explicitly `null`, returns `false` with the original point. The inherited `Transform` method throws when `TryTransform` fails. `TransformBounds` applies each child's bounds operation in order; empty or null children leave the bounds unchanged.

`Inverse` builds a new group from the children's inverses in reverse order. It returns `null` for empty or null children, or when any child has no inverse, including a singular matrix transform.

Every mutable group starts with its own mutable empty children collection. Repeated reads return the same collection, and the first mutation establishes the local dependency-property value. The public metadata default remains a frozen empty prototype. Replacement and clearing use the ordinary dependency-property rules. This behavior uses the existing internal [Freezable default factory](freezable-default-values.md).

`Clone` and `CloneCurrentValue` return mutable group copies and copy their child graph through the Freezable infrastructure. Freezing includes cached default children. Mutable groups obey thread affinity; frozen groups can be read from another thread. Live cyclic transform graphs can recurse during transformation; the group adds no cycle rejection.

The declared public/protected surface matches the genuine WPF reference metadata, including nullability and the protected `CreateInstanceCore` hook. Behavior is guided by the retained dotnet/wpf v10.0.0 source and focused tests against the built RPF assemblies. No native Windows behavioral capture was obtained for this group. The existing base class's internal affine-transform capability is outside this declared public/protected comparison.

See the [validation record](validation/general-transform3d-group-2026-10-17/README.md) for retained authority, raw comparisons, tests, coverage, and build evidence.

Current root validation passes all five focused tests on .NET 10.0.13 and covers every reported executable line and branch in the group file. A genuine-reference-compiled caller also executes successfully against the product. The validation record retains the earlier test-harness thread-affinity failure and its correction, plus positive and negative metadata-comparer controls.
