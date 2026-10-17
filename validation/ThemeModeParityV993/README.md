# ThemeMode parity harness

Selected APIs are `System.Windows.ThemeMode` and `System.Windows.ThemeModeConverter`. See [usage](../../docs/theme-mode.md) and the [retained verification record](../../docs/validation/theme-mode-2026-10-17/README.md).

`FocusedTests` contains three TUnit tests covering values/equality/hashing, converter capabilities, and conversion/exception behavior. `Genuine/Caller.cs` supplies shared scenarios, including null/default versus explicit None hashing, arbitrary names, direct object conversion, missing automatic converter registration and the non-invokable constructor descriptor quirk.

`Genuine` compiles against genuine desktop reference assemblies; `CallerHost` replays the compiled caller against the replacement actor. Reference assemblies are not executed. `Metadata` inspects complete declared public/protected metadata and scalar mutation controls. `OfficialSource` retains licensed WPF v10.0.0 source with provenance and checksums.

Verification uses a frozen actor and retained source snapshot, with byte comparisons for these two product source files. It does not establish Application/Window theme activation, rendering, native Windows behavior or whole-framework parity, and does not claim a build of current HEAD. Documentation assembly performed no builds, tests or Git operations.
