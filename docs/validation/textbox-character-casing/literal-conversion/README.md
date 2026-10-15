# CharacterCasing literal conversion audit

The C# fixture reads only public cached .NET 10 Windows Desktop reference declaration metadata, then calls the public BCL TypeDescriptor/EnumConverter on the independently authored RPF CharacterCasing enum. Both the reference enum and TextBox.CharacterCasing property have empty custom-attribute lists, so neither declares a custom TypeConverterAttribute. This is not native WPF execution and uses no WPF implementation source.

`final-observed.json` contains all 25 actual input outcomes, the exact reference file SHA-256, actual executed RPF enum assembly path/SHA-256 and the BCL converter identity. Both the descriptor-selected converter and an explicit BCL EnumConverter give the same observed outcomes. Lowercase names, surrounding whitespace, signed/zero-padded numeric values and comma-separated combinations are accepted by that converter. Some results are undefined enum values: `3`, `-1`, `Lower, Upper` and `1, 2` convert numerically but require rejection by the property's defined-value validation. Empty/unknown/overflowing values fail conversion itself.

The compiler now delegates grammar to that same public BCL EnumConverter using a private compiler-only enum with the documented Normal=0, Lower=1 and Upper=2 values. It validates the result is one of those three and emits a canonical public CharacterCasing name. No private enum enters application state or the public ABI. The compiler's existing source-diagnostic path handles converter failures and undefined results. Added compiler arguments independently specify expected emitted names, including successful comma forms and invalid combined values; style/template emission is also exercised with normalized input.

The strict audit fixture build passed with zero warnings/errors and its execution exited successfully; exact logs, project and source accompany the observed JSON. Compiler changes and their tests are staged for root's combined SDK verification; this audit alone does not claim that gate passed.

```sh
dotnet build EnumConversionAudit.csproj -c Release -p:RpfRuntimeDirectory=/absolute/path/to/completed/RPF/net10/runtime
dotnet bin/Release/net10.0/EnumConversionAudit.dll /absolute/path/to/windowsdesktop/ref/PresentationFramework.dll observation.json
```
