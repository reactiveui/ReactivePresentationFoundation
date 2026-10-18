# RPF.PresentationFramework.AeroLite

Portable definition of `Microsoft.Windows.Themes.ScrollGlyph` in the canonical `PresentationFramework.AeroLite` assembly. Its three literals retain the pinned WPF values: `None = 0`, `VerticalGripper = 1`, and `HorizontalGripper = 2`.

This development preview supplies enum contracts only. Theme controls, resources, rendering, and operating-system integration are outside its implemented scope. Package publication and SDK delivery require verification of the final release artifacts.

The physical identity is `PresentationFramework.AeroLite, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves compatibility identity and provides no Microsoft signature or provenance. Other theme assemblies also declare `ScrollGlyph` with different shapes and values; assembly-qualified ownership is significant, and referencing several owners can make a source use ambiguous.

The declaration adapts .NET Foundation source from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13. Attribution is in [NOTICE.txt](NOTICE.txt); the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt), and the repository license is in [LICENSE](LICENSE).
