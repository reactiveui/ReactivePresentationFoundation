# Ribbon string collection converter validation

This harness checks only `System.Windows.Controls.Ribbon.StringCollectionConverter`. `Shared/Scenarios.cs` exercises capability queries, whole-input trimming, empty input, culture and custom separators, preserved spaces and empty entries, joining, null entries, base-converter fallback, argument validation and an empty list separator. `FocusedTests` runs the scenarios as one TUnit test.

`GenuineCaller` compiles those scenarios against genuine WindowsDesktop 10.0.13 reference metadata. `CallerHost` takes exactly two arguments: `<actual-producer-directory> <genuine-reference-caller.dll>`. It loads the caller and replacement Ribbon assembly into an isolated load context, invokes the scenarios, and prints hashes, module identities and actual bindings. This replay executes replacement behavior, not native Windows WPF.

`Metadata` captures complete declared public/protected metadata. Retained comparison evidence reports raw equality and rejection of all 175 leaf mutations; normalization capability does not weaken that raw-equality result. `Guidance` retains official source guidance. `coverage-scope.json` selects the entire product converter file.

The [sealed evidence record](../../docs/validation/ribbon-string-collection-converter-2026-10-17/README.md) records root verification on .NET 10.0.13: focused test and caller children exit zero; 26/26 executable lines and 20/20 branches covered. Strict .NET 8, 9, 10 and 11 logs show zero warnings and errors. These are retained results, not a claim that documentation assembly reran validation or built current HEAD. See the [usage guide](../../docs/ribbon-string-collection-converter.md) for behavior and scope limits.
