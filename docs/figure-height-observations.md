# Figure height and fragmentation observations

On 23 December 2026, a scratch TUnit 1.95.10 fixture compared native Windows WPF 11.0.0 with RPF source commit `51137aa83a29946cc1da5f93d0502b764bd7257e`. The native receipt identifies `Microsoft.WindowsDesktop.App/11.0.0/PresentationFramework.dll`; roll forward was disabled.

The document has a 200 by 56 page, zero page padding, one column, Consolas 12, line height 14, and a paragraph containing a 60-pixel-wide figure followed by 160 `x` characters. The figure has ten zero-margin paragraphs containing `abc`, zero margin and padding, ParagraphTop anchoring and CanDelayPlacement false. Two cases use Height 560 and Auto. The measured positions are ContentStart, ContentEnd minus three symbols, and the following Run.ContentStart.

| Implementation | Height | Pages | Figure start page | Figure end minus three page | Following text start page |
| --- | --- | ---: | ---: | ---: | ---: |
| Windows WPF 11 | 560 | 3 | 0 | -1 | 1 |
| Windows WPF 11 | Auto | 3 | 0 | -1 | 1 |
| RPF Windows | 560 / Auto | 2 | 0 | 0 | 0 |
| RPF Fedora WSL | 560 / Auto | 2 | 0 | 0 | 0 |

RPF used an explicit deterministic text measurer returning width 7.2 per UTF-16 unit and height 14. Native WPF used its installed font metrics. Exact page counts and following text placement therefore need a font-controlled comparison before attributing their difference to figure placement. The clipped final figure position mapping to page -1 in WPF and page 0 in RPF is an unresolved position-mapping difference; these observations do not establish full parity or diagnose a production fix.

Validation: the scratch fixture passed one test on each platform (assertions check no exception and more than one page, not equality between implementations). Existing `FlowFigureTallTests` passed 7/7 with no skips on Windows and Fedora using the Release net11.0 assembly built from the same source commit. macOS was not verified. No production behavior changed, so no performance comparison is claimed.
