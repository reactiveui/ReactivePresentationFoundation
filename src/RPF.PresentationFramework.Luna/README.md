# RPF.PresentationFramework.Luna

Portable definitions of `Microsoft.Windows.Themes.ScrollGlyph` and `Microsoft.Windows.Themes.ThemeColor` in the canonical `PresentationFramework.Luna` assembly. Their ten literals retain the pinned WPF values: the seven-member `ScrollGlyph` uses gripper values 5 and 6; `ThemeColor` contains `NormalColor = 0`, `Homestead = 1`, and `Metallic = 2`.

This development preview supplies enum contracts only. Theme controls, resources, rendering, and operating-system integration are outside its implemented scope. Package publication and SDK delivery require verification of the final release artifacts.

The physical identity is `PresentationFramework.Luna, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves compatibility identity and provides no Microsoft signature or provenance. Other theme assemblies also declare `ScrollGlyph`; assembly-qualified ownership is significant, and referencing several owners can make a source use ambiguous.

The declarations adapt .NET Foundation source from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13. Attribution is in [NOTICE.txt](NOTICE.txt); the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt), and the repository license is in [LICENSE](LICENSE).
