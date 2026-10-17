# DpiScale parity validation

The bounded contract is `System.Windows.DpiScale`, physically owned by PresentationCore. The mutable sequential struct stores two readonly double fields. Its constructor preserves both inputs without validation; five getter-only properties expose X, Y, Y as PixelsPerDip, and each axis multiplied by 96 as pixels per inch. The canonical accessors are not marked readonly. There are no interfaces or public equality/formatting operators. The retained internal equality helper compares the axes using double `==`.

The [user guide](../../docs/dpi-scale.md) describes the standalone value contract. The [complete upstream source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DpiScale.cs) and its [MIT license](Guidance/LICENSE.TXT) are retained under [Guidance](Guidance/DpiScale.cs.txt). The inline `96.0` constant corresponds to canonical [DpiUtil.DefaultPixelsPerInch](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/DpiUtil/DpiUtil.cs).

Directory.Build.props pins .NET 10.0.13 and disables runtime roll-forward. GenuineCaller compiles exclusively against official WindowsDesktop reference assemblies supplied as OfficialReferenceDirectory. CallerHost and FocusedTests load that caller against six physical candidate assemblies, checking their locations and printing SHA-256 hashes. Metadata uses the shared full-metadata comparator, including its leaf mutation controls; compare the exact public/protected contract against Microsoft.WindowsDesktop.App.Ref 10.0.13.

The scope excludes visual DPI propagation, monitor discovery, rendering, layout, text integration, and Windows-runtime replay.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 7/7 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `DpiScale`: 243. Selected whole-source executable coverage passed at 9/9 lines (100%); branches 2/2 (100%). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](../../docs/validation/navigation-dpi-contracts-2026-10-17/README.md).

The seven focused cases cover physical closure, metadata shape, default values, raw values, value/boxed/array copies, culture independence, and internal equality short-circuit outcomes. The raw-value case checks 400 cross-axis pairs by raw double bits; those loop iterations are not separate tests.
