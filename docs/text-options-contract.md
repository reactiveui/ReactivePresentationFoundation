# TextOptions contract

`TextOptions` retains WPF's three attached dependency properties and six accessors. Its nine top-level reference annotations now match the nullable-oblivious WPF API. Nullable diagnostics remain enabled for implementation code; only annotation emission is disabled in this contract file.

The existing registrations already matched WPF 10.0.13: formatting defaults to `Ideal` and inherits with measure/render invalidation; rendering defaults to `Auto` and inherits with render invalidation; hinting adds ownership of the PresentationCore property with `Auto`, `UIPropertyMetadata` and no inheritance. Enum validators accept precisely the defined modes. All six accessors reject null with `ArgumentNullException` naming `element`.

The source comparison uses [WPF TextOptions.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Media/TextOptions.cs) and the genuine 10.0.13 reference assembly. The [declaration and caller audit](validation/text-options-nullability-2026-10-22/declarations.json) has no missing/extra declarations and compiles the same nullable-enabled caller with warnings as errors against both assemblies. The caller checks source compatibility only; its null calls are not executed. Separate tests check the runtime exceptions.

This section verifies the settings API and dependency-property behavior. It does not certify rendered text equivalence or supply the missing formatter/font engine. SDK/settings-only migration is unchanged.

Local net10.0 builds passed with zero warnings/errors. All eight selected cases passed: two contract tests, five existing property tests and one XAML integration test. Raw results are retained with the validation evidence.
