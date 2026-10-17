# RPF.Ribbon

Portable implementations of `System.Windows.Controls.Ribbon.RibbonControlLength`, `RibbonControlLengthConverter`, and `RibbonControlLengthUnitType`, with canonical assembly ownership in `System.Windows.Controls.Ribbon`.

The package currently supplies these three value and conversion contracts. Ribbon controls, Ribbon layout, rendering, resources, themes, and the rest of the desktop Ribbon API are outside its implemented scope.

RPF is a development preview. Obtain the matching package set from a verified release artifact or a local feed and keep all RPF package versions aligned.

Add `<PackageReference Include="RPF.Ribbon" Version="YOUR_ARTIFACT_VERSION" />` to a portable-only or headless project. In an `RPF.Sdk` project that selects between portable and native Windows WPF backends, use `RPFPortablePackageReference` instead so the portable assembly is selected only for the portable backend. The SDK does not add this optional package automatically.

The assembly version is `10.0.0.0` with public-key token `b77a5c561934e089`; public signing preserves compatibility identity and does not represent a Microsoft signature or provenance. The three contracts require no presentation project dependencies.

Adapted .NET Foundation source is covered by the accompanying MIT license and notice. The package also includes the repository MIT LICENSE and RPF product icon.
