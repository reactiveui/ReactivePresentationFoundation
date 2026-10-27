# Item serialization query (serialize333)

Adds native public nonvirtual Boolean ItemsControl.ShouldSerializeItems() with zero parameters and EditorBrowsable(Never). The query returns accepted item presence, including nonempty ItemsSource mode; it adds no source-mode exception.

The same C# program was built against Windows WPF and RPF on net10/net11. All four five-row outputs match; SHA256 before Git normalization is F0B6DE64D35F0E4927F19F3ED2D317374CB94E9728E5227C3F9478FA47518A35. Rows cover the declaration and empty/local/source/cleared states. Both probe projects build Release with zero warnings/errors. Rpf.csproj records checkout-specific references; replay with separate output/intermediate paths. No desktop window was shown.

Fresh actual net10/net11 Presentation Release builds use SDK11.0.100-rc.3.26522.148 and the nearest-props-preserving CustomAfterMicrosoftCommonProps=C:/Temp/rpf-owner329-portable-after.props override. TUnit DLL runs use --coverage --coverage-output-format cobertura --report-trx and dedicated C:/Temp/rpf-serialize333-* results. Each target has6064 passing tests, the retained symlink privilege failure1 and expected native-dialog skip1. The new declaration/mode TUnit case passes; MTP confirms ShouldSerializeItems line and branch coverage at100%. The existing symlink privilege failure and native-dialog skip remain; no tests were removed or suppressed.

Broader ItemCollection view/base/notification/null-binding parity, local insertion/filter and reentrant HasItems semantics, native visual-state support, full generator/template APIs and host lifecycle, tree walkers/layout, platform and native AOT cohorts remain incomplete. This five-row increment is not complete ItemsControl or WPF acceptance.
