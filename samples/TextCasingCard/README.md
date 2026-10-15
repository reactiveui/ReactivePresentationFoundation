# Text entry casing view

`TextCasingView` is a reusable `UserControl` with Normal, Lower and Upper TextBox input. Host it in a desktop application's window or panel. The initial `Text` values preserve their case because they are assigned programmatically. Typing replaces the selection using the chosen casing; the Upper field limits user input to 12 UTF-16 code units without splitting text elements.

This is a library sample and has no application entry point. Resolve an actual `RPF.Sdk` package version through a versioned SDK declaration or the application's `global.json`, then build with:

```sh
dotnet build samples/TextCasingCard/TextCasingCard.csproj -c Release -p:RPFBackend=Portable
```

The same XAML uses standard WPF names for a WindowsWpf build. Linux compiler and managed-input validation do not establish native WPF or physical keyboard execution. See the [CharacterCasing guide](../../docs/textbox-character-casing.md) for behavior and limits.
