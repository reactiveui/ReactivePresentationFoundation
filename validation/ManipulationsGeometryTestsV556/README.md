# Internal geometry unit profile (V556)

V495 now explicitly compiles this source into its focused runner. Build, execution, coverage and metadata verification of the new integration remain pending. This capsule makes no V482 product source or public metadata change.

`GeometryValueContracts.cs` has an explicit Compile include in the V495 Focused project. It adds four TUnit cases (two equality argument cases, arithmetic, normalization/angles). Integration runs these in the same coverage collector process as the unchanged complete genuine corpora (7,476 inertia, 4,128 manipulation and 80 supplement rows). Report that coverage as a **mixed genuine-replay plus RPF-internal-unit profile**. The genuine oracle receipts alone establish behavioral parity; these unit cases supply no genuine Microsoft expectations and must never be counted as additional parity rows. Record the selected tests, process identity, genuine receipts, and raw coverage report together when executed.

The reflection target comes only from the already referenced candidate `Manipulator2D` assembly. Reflection constructs actual RPF internal geometry values and invokes their real members, without copied product implementations, private Microsoft calls, product hooks, friend assemblies or public API changes. No numeric hash value is predicted: hash assertions are equality laws and hash collection lookup within one process.

| Whole owner / paths | Prepared contract cases |
| --- | --- |
| PointF constructor, X/Y, subtraction | Arithmetic difference (4,6)-(1,2)=(3,4), resulting vector coordinates and conversion back to point |
| PointF typed Equals and object Equals | Both components equal; x mismatch short circuit; x equal/y mismatch; null and wrong type; same type true/false; symmetry/reflexivity/transitivity |
| PointF GetHashCode | Equal independent values and equivalent zero/NaN representations hash equally; HashSet lookup |
| VectorF constructor, X/Y get/set, Length, LengthSquared, conversion, addition, dot product | 3-4-5 magnitude; additive inverse; orthogonal dot product; point conversion; independent value mutation and stored key retention |
| VectorF typed/object Equals and GetHashCode | Same matrix and hash laws as PointF; finite values, infinities, signed zeros, distinct NaN payloads |
| VectorF Normalize | Non-unit finite vector, four unit axes, zero yielding NaN; direction/magnitude and copy preservation |
| VectorF AngleBetween | Equal axes, clockwise/counterclockwise right angles; wrap above +pi and below -pi; undefined zero direction; unchanged input values |

The equality matrix uses documented `Single.Equals` semantics as an independent native scalar contract, including NaN equality and signed zero equality. Angles use geometric axis/diagonal identities, not a second implementation of the algorithm. This mapping intends to exercise both outcomes of all geometry conditionals, including the previously uncovered negative-angle wrap. It is not a measured coverage claim: the existing whole-file 98% line-and-branch gate must measure all twenty owners unchanged after integration. Preserve the existing 171 public metadata records.
