# WPF theme enum contracts

The theme projects supply seven public `System.Int32` enum declarations and 51 named literals in `Microsoft.Windows.Themes`, split across six physical assembly owners. These pure declarations have successful project builds for `net8.0`, `net9.0`, `net10.0` and `net11.0`. All seven `net10.0` contracts match both pinned genuine WPF 10.0.13 reference and implementation metadata. All six owners are registered in the 33-package SDK catalog. Actual validation passes 11 SDK evaluation tests, 42 focused ten-owner package/loader/policy cases and genuine-reference-compiled binding for all seven theme enums; the [theme SDK admission record](validation/theme-sdk-admission-2026-10-18/README.md) retains the evidence and limits.

| Project/package identity | Physical assembly | Enum declarations | Literals |
| --- | --- | --- | ---: |
| `RPF.PresentationFramework.Aero` | `PresentationFramework.Aero` | `ScrollGlyph` | 7 |
| `RPF.PresentationFramework.Aero2` | `PresentationFramework.Aero2` | `ScrollGlyph` | 7 |
| `RPF.PresentationFramework.AeroLite` | `PresentationFramework.AeroLite` | `ScrollGlyph` | 3 |
| `RPF.PresentationFramework.Classic` | `PresentationFramework.Classic` | `ClassicBorderStyle` | 17 |
| `RPF.PresentationFramework.Luna` | `PresentationFramework.Luna` | `ScrollGlyph`, `ThemeColor` | 10 |
| `RPF.PresentationFramework.Royale` | `PresentationFramework.Royale` | `ScrollGlyph` | 7 |

The repeated full name `Microsoft.Windows.Themes.ScrollGlyph` denotes five distinct assembly-owned types. Preserve the physical owner when selecting a reference or comparing metadata. Consumers referencing multiple owners may need explicit reference aliases to disambiguate the same full type name. The passing genuine-reference caller uses aliases for all six owners and checks 51 literals, parsing and roundtrips on standalone .NET 10.0.13.

For portable WPF Library and Exe consumers, SDK evaluation tests verify selection of all six packages at `RPFVersion`, using `VersionOverride` when central package management is enabled. Source-backed selection additionally requires `RPF_SOURCE_VERSION` and each individual project to exist. No separate theme opt-in is required. A full 33-package feed, installed-SDK consumer and separate missing-project scenarios remain unverified.

For Aero, Aero2, Luna and Royale, `ScrollGlyph` declares `None = 0`, `LeftArrow = 1`, `RightArrow = 2`, `UpArrow = 3`, `DownArrow = 4`, `VerticalGripper = 5`, and `HorizontalGripper = 6`. AeroLite declares only `None = 0`, `VerticalGripper = 1`, and `HorizontalGripper = 2`; numeric gripper values differ by owner.

Classic's `ClassicBorderStyle` values are consecutive from zero in this order: `None`, `Raised`, `RaisedPressed`, `RaisedFocused`, `Sunken`, `Etched`, `HorizontalLine`, `VerticalLine`, `TabRight`, `TabTop`, `TabLeft`, `TabBottom`, `ThinRaised`, `ThinPressed`, `AltRaised`, `AltPressed`, `RadioButton` (16). Luna's `ThemeColor` declares `NormalColor = 0`, `Homestead = 1`, and `Metallic = 2`.

These declarations provide enum contracts only. Theme rendering, chrome controls, styles, resources, backend integration and Windows behavior are outside the validated scope. Exact `net10.0` metadata comparison includes assembly identity, enum/field attributes, backing type, constants and symbolic type identities. Each candidate assembly contains zero MethodDefs and zero executable bodies, making executable line/branch coverage N/A. The [validation packet](validation/theme-enums-2026-10-18/README.md) retains source, full licensing and actual evidence, with remaining gates listed explicitly.
