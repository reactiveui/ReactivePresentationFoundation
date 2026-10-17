# Text and font enum contracts

PresentationCore declares 20 text and font enums in this cohort: eleven in `System.Windows`, six in `System.Windows.Media`, and three in `System.Windows.Media.TextFormatting`. Together they expose 125 public field rows: 105 named constants and one `value__` field for each enum. Every enum uses `System.Int32`. Only `StyleSimulations` and `InvertAxes` carry `[Flags]`.

The public names and values are:

| Enum | Named values |
|---|---|
| `System.Windows.BaselineAlignment` | `Top=0`, `Center=1`, `Bottom=2`, `Baseline=3`, `TextTop=4`, `TextBottom=5`, `Subscript=6`, `Superscript=7` |
| `System.Windows.FontCapitals` | `Normal=0`, `AllSmallCaps=1`, `SmallCaps=2`, `AllPetiteCaps=3`, `PetiteCaps=4`, `Unicase=5`, `Titling=6` |
| `System.Windows.FontEastAsianLanguage` | `Normal=0`, `Jis78=1`, `Jis83=2`, `Jis90=3`, `Jis04=4`, `HojoKanji=5`, `NlcKanji=6`, `Simplified=7`, `Traditional=8`, `TraditionalNames=9` |
| `System.Windows.FontEastAsianWidths` | `Normal=0`, `Proportional=1`, `Full=2`, `Half=3`, `Third=4`, `Quarter=5` |
| `System.Windows.FontFraction` | `Normal=0`, `Slashed=1`, `Stacked=2` |
| `System.Windows.FontNumeralAlignment` | `Normal=0`, `Proportional=1`, `Tabular=2` |
| `System.Windows.FontNumeralStyle` | `Normal=0`, `Lining=1`, `OldStyle=2` |
| `System.Windows.FontVariants` | `Normal=0`, `Superscript=1`, `Subscript=2`, `Ordinal=3`, `Inferior=4`, `Ruby=5` |
| `System.Windows.LineBreakCondition` | `BreakDesired=0`, `BreakPossible=1`, `BreakRestrained=2`, `BreakAlways=3` |
| `System.Windows.TextDecorationUnit` | `FontRecommended=0`, `FontRenderingEmSize=1`, `Pixel=2` |
| `System.Windows.TextMarkerStyle` | `None=0`, `Disc=1`, `Circle=2`, `Square=3`, `Box=4`, `LowerRoman=5`, `UpperRoman=6`, `LowerLatin=7`, `UpperLatin=8`, `Decimal=9` |
| `System.Windows.Media.FontEmbeddingRight` | `Installable=0`, `InstallableButNoSubsetting=1`, `InstallableButWithBitmapsOnly=2`, `InstallableButNoSubsettingAndWithBitmapsOnly=3`, `RestrictedLicense=4`, `PreviewAndPrint=5`, `PreviewAndPrintButNoSubsetting=6`, `PreviewAndPrintButWithBitmapsOnly=7`, `PreviewAndPrintButNoSubsettingAndWithBitmapsOnly=8`, `Editable=9`, `EditableButNoSubsetting=10`, `EditableButWithBitmapsOnly=11`, `EditableButNoSubsettingAndWithBitmapsOnly=12` |
| `System.Windows.Media.NumberCultureSource` | `Text=0`, `User=1`, `Override=2` |
| `System.Windows.Media.NumberSubstitutionMethod` | `AsCulture=0`, `Context=1`, `European=2`, `NativeNational=3`, `Traditional=4` |
| `System.Windows.Media.StyleSimulations` `[Flags]` | `None=0`, `BoldSimulation=1`, `ItalicSimulation=2`, `BoldItalicSimulation=3` (named composite of `BoldSimulation \| ItalicSimulation`) |
| `System.Windows.Media.TextHintingMode` | `Auto=0`, `Fixed=1`, `Animated=2` |
| `System.Windows.Media.TextRenderingMode` | `Auto=0`, `Aliased=1`, `Grayscale=2`, `ClearType=3` |
| `System.Windows.Media.TextFormatting.InvertAxes` `[Flags]` | `None=0`, `Horizontal=1`, `Vertical=2`, `Both=3` (named composite of `Horizontal \| Vertical`) |
| `System.Windows.Media.TextFormatting.TextCollapsingStyle` | `TrailingCharacter=0`, `TrailingWord=1` |
| `System.Windows.Media.TextFormatting.TextTabAlignment` | `Left=0`, `Center=1`, `Right=2`, `Character=3` |

`FontEmbeddingRight` contains 13 ordinal values and deliberately has no `[Flags]` attribute; its names do not define bitwise combinations. The two flags enums retain their named composites at value 3. The enum declarations define symbolic API values only. They do not establish font shaping, rendering, text layout, or support for every consuming API or flags combination.

## Verification

The strict Release PresentationCore build for the composed v189 candidate succeeded in 33.62 seconds with zero warnings and zero errors. The actual assembly comparison passed for all 20 enum types and 125 public field rows, with no owner exemptions. Source, dependency, build-input, generated-source, and inventory guards passed. `TextMarkerStyle.Decimal` retains its canonical name; its field-level conditional analyzer suppression is absent from Release metadata. See [the parity validation record](../validation/TextEnumContractsParity/README.md).

The canonical WindowsDesktop 10.0.13 reference extraction was independently reproduced byte for byte, and all 19 retained negative controls passed. The evidence establishes declaration metadata parity without executing Microsoft code. Historical repository-wide baselines remain unchanged.

Coverage is **N/A for this 20-enum declaration-only cohort**. The actual PE has zero MethodDef rows for these enums, and its matching portable PDB has zero source sequence points for their declaration files. PE/PDB pairing checks the CodeView GUID, stamp, and age 1. The proof is tied to candidate MVID `e27071ab-aa85-4553-8137-bd801c1af4e3`. It does not claim 100% runtime coverage or assign a coverage percentage to PresentationCore as a whole. Details are in [the declaration proof README](../validation/TextEnumDeclarationProof/README.md).
