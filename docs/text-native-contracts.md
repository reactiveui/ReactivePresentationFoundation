# Text native contracts

Windows x64 probe on the installed Microsoft.WindowsDesktop.App 11.0.0 confirmed
`PresentationCore, Version=11.0.0.0`. Arial, invariant culture, left-to-right,
12 DIP, pixels-per-DIP 1 produced:

| Input | Width | Width including trailing whitespace | Height | Baseline |
| --- | ---: | ---: | ---: | ---: |
| empty | 0 | 0 | 0 | 0 |
| a | 6.673333333333334 | 6.673333333333334 | 13.8 | 11.06 |
| a followed by space | 6.673333333333334 | 10.006666666666668 | 13.8 | 11.06 |
| a followed by LF | 6.673333333333334 | 6.673333333333334 | 13.8 | 11.06 |
| a followed by CRLF | 6.673333333333334 | 6.673333333333334 | 13.8 | 11.06 |
| a LF b | 6.673333333333334 | 6.673333333333334 | 27.6 | 11.06 |

`FormattedTextFormatterMetricsTests` checks the same relationships using a controlled TrueType family on all platforms. Empty input returns zero metrics without requiring a registered measurer or installed font. The terminal break checks cover LF and CRLF. The whitespace test compares both widths. Glyph drawing, complex shaping and other DPI settings remain outside this comparison.
