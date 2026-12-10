# RPF.Ribbon

Portable implementations of `System.Windows.Controls.Ribbon.RibbonControlLength`, `RibbonControlLengthConverter`, `RibbonControlLengthUnitType`, `KeyTipAccessedEventArgs`, and `KeyTipAccessedEventHandler`, with canonical assembly ownership in `System.Windows.Controls.Ribbon`.

The package supplies the three value and conversion contracts plus the passive key-tip event carrier and its typed delegate. The carrier stores the next `DependencyObject` scope and preserves WPF's routed dispatch adapter; it does not implement `KeyTipService`, Ribbon controls, layout, rendering, resources, or themes.

RPF is a development preview. Obtain the matching package set from a verified release artifact or a local feed and keep all RPF package versions aligned.

Add `<PackageReference Include="RPF.Ribbon" Version="YOUR_ARTIFACT_VERSION" />` to a portable-only or headless project. In an `ReactiveUI.RPF.Sdk` project that selects between portable and native Windows WPF backends, use `RPFPortablePackageReference` instead so the portable assembly is selected only for the portable backend. The SDK does not add this optional package automatically.

The assembly version is `10.0.0.0` with public-key token `b77a5c561934e089`; public signing preserves compatibility identity and does not represent a Microsoft signature or provenance. The key-tip carrier requires `RPF.PresentationCore` for `RoutedEventArgs`; that package supplies the existing transitive `RPF.WindowsBase` dependency that owns `DependencyObject`.

Adapted .NET Foundation source is covered by the accompanying MIT license and notice. The package also includes the repository MIT LICENSE and RPF product icon.
