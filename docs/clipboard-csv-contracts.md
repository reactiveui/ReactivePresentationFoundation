# Clipboard CSV contracts

`System.Windows.TextDataFormat` uses the canonical values `Text = 0`, `UnicodeText = 1`, `Rtf = 2`, `Html = 3`, `CommaSeparatedValue = 4`, and `Xaml = 5`. `DataFormats.CommaSeparatedValue` is a public static readonly string field with value `"Csv"`, physically owned by `PresentationCore`.

`Clipboard.GetText`, `SetText`, and `ContainsText` map `TextDataFormat.CommaSeparatedValue` to that CSV format. An undefined `TextDataFormat` is rejected with `InvalidEnumArgumentException`. The Rust clipboard backend treats CSV as a string representation, rather than returning its payload as `byte[]`.

## Migration

Earlier RPF builds assigned `TextDataFormat.Xaml` the numeric value `4`. That value now means CSV; XAML is `5`. Recompile external consumers that inlined enum constants. Applications that persisted numeric values must migrate them using the original application's intent and version: an old XAML `4` must become `5`. There is no compatibility alias that can preserve both meanings of `4`.

## Validation boundary

The [17 October retained receipt](validation/clipboard-csv-2026-10-17/README.md) records one passing, unfiltered TUnit test on real Linux Xorg, including independent native clipboard write/read actors, actor identity and restoration checks. Its selected changed executable spans have 13/13 covered lines and 17/17 covered branches. These percentages apply only to those spans.

The original 71 genuine Windows Clipboard calls were blocked on Linux with `BadImageFormatException`. Source tests, RPF native tests, and declaration checks do not establish genuine WPF Clipboard behavioral parity. Broader `autoConvert` and copy/persistence semantics remain pending, as does the full 19-package external consumer validation. See the receipt for immutable evidence and provenance limits.

The separate [V738 Windows diagnostic receipt](validation/dashboard-clipboard-diagnostics-v738/README.md) records 25 injected Rust passes and selected-source coverage gates. It adds final-Open diagnostics and repairs an unused import. Actual Windows dashboard Open/5 remains OPEN, with unchanged 11-attempt/100 ms requested-wait policy. This evidence is separate from the CSV/Xorg results above.
