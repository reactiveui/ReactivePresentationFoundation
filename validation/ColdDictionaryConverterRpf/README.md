# Fresh-process ResourceDictionary converter checks

Build this project, then run `pwsh -File validation/ColdDictionaryConverterRpf/Run.ps1` from the repository root. Each case starts a separate TUnit process. The runner removes each temporary directory after its test process exits, including on failure, and restores the caller's environment variables. The script must be rerun after rebuilding when the implementation changes.

Loose XAML and BAML expectations come from the genuine WPF 10.0.13 oracle in `validation/ColdDictionaryConverterOracle`. The BAML input is XAML text: the diagnostic precedes decoding and does not test valid BAML. The missing-file cases check that opening the source precedes converter selection. Package XAML cases also exercise registered PackageStore parts.

All eight scenarios passed on Windows and on Fedora 45 through WSL using separate TUnit processes. The `net10.0-macos` target cross-compiled on Windows; macOS runtime and Native AOT behavior were not verified. Package BAML and HTML/XBAP converters and warm unsupported-MIME stream-opening behavior remain incomplete.
