# CornerRadius value parity V1307

The bounded product change restores the WPF `CornerRadius.GetHashCode()` and `ToString()` contracts. Public metadata, additive `Deconstruct`, and existing NaN-aware component equality remain intact.

Canonical source was fetched from the published dotnet/wpf `v10.0.0` tag on 2026-10-17. `Guidance/CornerRadius.cs` lines 93–104 establish four-double XOR hashing and `CornerRadiusConverter.ToString(this, CultureInfo.InvariantCulture)`. `Guidance/CornerRadiusConverter.cs` lines 147–151 establish four clockwise components with the invariant comma separator; uniform values are not abbreviated. The retained files are source guidance, not Windows runtime execution evidence.

Source URLs:

- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/CornerRadius.cs
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/CornerRadiusConverter.cs
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT

SHA-256:

```text
49d8ef69924cec1d716e860bccb2957d458d69d6623e4bd6939354c7e6cab60c  Guidance/CornerRadius.cs
c7064b8e44583e26525b6fc0d650dd5107c1d9d992bb2ef78089e502d75ba1ff  Guidance/CornerRadiusConverter.cs
ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b  Guidance/LICENSE.TXT
```

`GenuineCaller` compiles exclusively against the official Windows Desktop 10.0.13 reference assemblies. Its methods exercise constructors, mutation, formatting and hashing through that reference contract when loaded against the candidate. `FocusedTests` checks fixed expected output, culture independence, NaN and infinities, signed zero, all four mutations, copied values, hash identity, XOR cancellation, permutation invariance and a fixed hash example. These algebraic checks detect record hash combination without simply reproducing its implementation.

Measured verification on 2026-10-17: the official Windows Desktop 10.0.13 reference caller library compiled with zero warnings/errors, and its methods executed inside four passing focused candidate tests (zero failures/skips). There is no standalone caller executable or separate caller execution receipt. Changed-method coverage is 2/2 executable lines (100%): complete GetHashCode() line 72 and ToString() line 76. Both methods have zero source branches, so branch coverage is N/A. Unchanged compiler-generated record members and public metadata are outside this bounded acceptance.

The first focused compilation failed with CS0101 because the test class collided with a generated TUnit namespace; renaming it to CornerRadiusValueContracts yielded a successful second build with zero warnings/errors. Both logs are retained in the [dated acceptance archive](../../docs/validation/corner-radius-values-2026-10-17/README.md), together with measured coverage, receipts and frozen sources. See the [value guide](../../docs/corner-radius-values.md) for the supported contract and scope. CandidateDir remains configurable; its default is artifacts/corner-radius-value-v1307/actor beneath the repository root. No builds or tests were rerun for documentation acceptance.
