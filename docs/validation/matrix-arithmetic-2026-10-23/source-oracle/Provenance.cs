// Independent same-host managed numerical oracle for RPF Matrix.
// Source: https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d
// OriginalMatrix.txt: src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Media/Matrix.cs
// OriginalUtil.txt: src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/MatrixUtil.cs
// OriginalDoubleUtil.txt: src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/DoubleUtil.cs
// Snapshots obtained using git show from independently pinned WPF checkout.
// Original MIT/.NET Foundation license notices retained in snapshots/generated files.
// PortableTypes.cs supplies storage-only Point and Vector structs and public X/Y getters.
// Archived snapshots/generated source normalize line endings and trailing whitespace.
// CanonicalMath.cs uses source-extracted IsZero and DBL_EPSILON; SR only substitutes exception text.
// No numerical algorithm is implemented by the harness: all canonical arithmetic bodies
// are verbatim source, with namespace rename and nonnumeric formatting interface removed.
// MatrixUtil TransformRect removed via Roslyn to avoid irrelevant Rect/native dependencies.
// Run extraction: dotnet run --project oracle.csproj -c Release -- <this-directory>
// Run comparison: dotnet run --project compare.csproj -c Release -- <fresh-product-WindowsBase.dll>
// Product assembly is loaded in isolated AssemblyLoadContext to avoid WindowsBase identity collision.
// This validates source-derived managed arithmetic on the current Linux/.NET host;
// it is not evidence of executing Windows WPF binaries, native code, or cross-runtime bit identity.
// All coefficients except NaNs compare bitwise, including signed zero. Any two NaNs compare equal.
// Seed 24023: 12 type/history flavors, 3,000 five-step mutation histories, 40,000
// products, 3,000 mutations after products, inverse/exception checks, Point/Vector transforms.
// Log results.txt records fresh RPF net10.0 Debug comparison on 2026-10-23.
