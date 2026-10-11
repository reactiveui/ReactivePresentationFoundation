# Managed input scopes on Linux

RPF now provides the `PresentationCore` input-hint objects `System.Windows.Input.InputScope`, `InputScopeName`, `InputScopePhrase`, and both name/scope converters. The initial `InputMethod` surface provides the canonical `InputScopeProperty`, `GetInputScope` and `SetInputScope` members. `FrameworkElement` and `FrameworkContentElement` expose that same dependency-property identity with inherited metadata.

This removes a managed API and XAML blocker for WPF forms that declare input hints:

```xml
<TextBox InputScope="EmailSmtpAddress" />
<TextBox InputMethod.InputScope="Number" />
<TextBox>
  <TextBox.InputScope>
    <InputScope RegularExpression="[0-9]+">
      <InputScope.Names>
        <InputScopeName NameValue="Digits" />
      </InputScope.Names>
      <InputScope.PhraseList>
        <InputScopePhrase Name="123" />
      </InputScope.PhraseList>
    </InputScope>
  </TextBox.InputScope>
</TextBox>
```

These forms use the ordinary WPF presentation XML namespace. Runtime `System.Xaml.XamlServices` loading and the RPF compiled-XAML path both support them. Compiled template assignments use the template value layer. Existing application C# and XAML need no RPF-specific input-scope types.

The scope owns mutable, type-checked `IList` collections. Pattern setters reject null; phrase property assignment accepts null, while the phrase constructor and `AddText` reject it. Category assignment validates the existing enum; the category constructor retains an undefined numeric value, matching WPF's distinct constructor behavior. Converters preserve qualified names, empty/default input, case sensitivity, and the distinction between advertised string-conversion capabilities and direct conversion. `AddChild` throws `NotImplementedException` on the two text carriers because that is the WPF contract, rather than an unfinished child handler.

Inherited scopes update after ancestor replacement, local override/clear, detach and reparent operations. Document content participates through its existing logical context. An input scope is a suggestion to an input processor; it does not validate or filter `TextBox.Text`.

## Validation and limits

The focused fixtures are in [validation/InputScope](../validation/COHORTS.md). They exercise the public carriers, converters, collection type safety, canonical owners, dependency-property identity, visual/document inheritance, runtime XAML and compiled-XAML generation. `GenuineCaller` compiles against the official WPF 10.0.13 reference assemblies; its unchanged DLL is exercised on the RPF Linux runtime. This is binary-caller verification, not execution on genuine Windows WPF.

Fedora 45 verification on 21 October 2026 passed the complete solution build with zero warnings/errors, the focused .NET 8–11 matrix (29 test executions, including the .NET 10 binary caller), all 10 compiler tests, and all nine independent package-consumer tests. The eight complete new production files cover 75/75 executable lines and 20/20 branch paths; the official-reference caller and SDK view cover every executable line and have zero branch points. All eight packaged owner DLLs across .NET 8–11 and the packaged compiler byte-match their verified build outputs. The same view's unchanged C# and XAML fail with pre-fix SDK `0.1.0-preview.0.912` and build and execute with the new local package set.

Broader verification accounts for 4,745 passing .NET 10 cases and three Windows-only skips, plus all 36 fixed-.NET 11 build-task tests. The initial broad invocation omitted smoke environment variables and the isolated-X11 opt-in, and incorrectly forced the fixed-.NET 11 project to .NET 10. The affected checks passed using isolated X11, the correct fixed framework and freshly republished smoke fixtures. The final packaged sample matrix passes 20/20 on .NET 8–11. Raw initial and recovery logs are retained locally in `artifacts/input-scope-validation`; the initial invocation itself did not pass.

Reference behavior was checked against [WPF v10.0.13 InputScope](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputScope.cs), [scope converter](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputScopeConverter.cs), [name converter](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputScopeNameConverter.cs), and [InputMethod](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputMethod.cs).

Native IME, speech/handwriting services, virtual-keyboard layout selection, and the remaining `InputMethod` API are not implemented by this slice. Input-scope diagnostic localization and broader compiled-XAML forms such as independently keyed scope resources remain follow-up work. No Windows or macOS execution, full `InputMethod` completeness, or arbitrary-application SDK-only compatibility is claimed. Historical parity inventory counts are unchanged.
