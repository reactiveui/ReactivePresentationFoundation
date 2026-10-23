# Scalar transform compatibility

The declared public and protected reference slots on `MatrixTransform`,
`TranslateTransform`, `ScaleTransform`, `RotateTransform` and `SkewTransform`
follow the oblivious nullable metadata in WPF v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Nullable warnings remain enabled;
this section changes annotation emission without changing the API names or
numeric behavior.

The scoped audit covers declared accessible symbols, explicit interfaces and
top-level reference annotations. It excludes most raw custom attributes,
recursive annotations, assembly identity and native runtime behavior. Source
comparison confirms that these transforms' numeric dependency properties have
no finite-value validation callbacks; nonfinite values remain accepted.

Matrix composition state is covered by the later
[arithmetic foundation](matrix-arithmetic-compatibility.md). Transform bounds and
the larger WPF markup loader remain separate work. Matching these declarations
does not establish complete WPF parity.

Local Linux validation on 23 October 2026 passed 25 selected cases. Strict
compilation completed with zero warnings or errors. All 29 examined reference
annotation entries match the pinned reference, and the declared-symbol audit has
no missing or extra entries for these five types. See the
[validation receipts](validation/scalar-transform-2026-10-23/tests.json).
