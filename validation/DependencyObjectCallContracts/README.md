# DependencyObject call contracts

`Shared/Caller.cs` is one physical unchanged WPF source file consumed by both Genuine and SourceSdk. It exercises `dp:`, `key:` and `value:` across the eight existing overloads. `DerivedShared/Caller.cs` independently exercises named calls typed as Freezable, FrameworkElement, FrameworkContentElement and TextElement. Both genuine projects use public Microsoft.WindowsDesktop.App.Ref10.0.13 declarations. No Microsoft implementation bodies are inspected or executed.

```sh
dotnet build validation/DependencyObjectCallContracts/Genuine/DependencyObjectCalls.Genuine.csproj -c Release -warnaserror
dotnet build validation/DependencyObjectCallContracts/DerivedGenuine/DependencyObjectCalls.DerivedGenuine.csproj -c Release -warnaserror

dotnet build validation/DependencyObjectCallContracts/SourceSdk/DependencyObjectCalls.SourceSdk.csproj -c Release -p:RpfRuntimeDirectory=/absolute/frozen/products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll -warnaserror
dotnet build validation/DependencyObjectCallContracts/DerivedSourceSdk/DependencyObjectCalls.DerivedSourceSdk.csproj -c Release -p:RpfRuntimeDirectory=/absolute/frozen/products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll -warnaserror
```

The SDK projects import the actual source RPF SDK, retain UseWPF/net10.0-windows in their input, and produce portable net10.0 libraries. Frozen local references replace package delivery for this validation. `resolved-references.txt` records the actual selected assembly paths. No warning suppression or annotation changes occur in either shared caller.

The runner uses the existing `RPF.Wpf.Compatibility.WpfCompatibilityHost`. Stage its dependencies and the unchanged fixture beside all18 actual six-family product files, then run one fixture per process:

```sh
dotnet build validation/DependencyObjectCallContracts/Runner/DependencyObjectCalls.Runner.csproj -c Release -p:CompatibilityHostPath=/absolute/RPF.Wpf.Compatibility.dll -warnaserror
dotnet /absolute/staged/DependencyObjectCalls.Runner.dll /absolute/staged /absolute/staged/DependencyObjectCalls.Genuine.dll dp
```

Use `dependencyProperty` instead of `dp` only when intentionally observing the preserved old baseline. Success requires marker31, the actual supplied WindowsBase implementation in a nondefault context and all eight null-parameter checks. The existing context is unnamed, so its Name appears null in JSON; selection explicitly rejects the default context. Execute the second genuine and both SourceSdk fixtures identically. These are managed RPF checks, not native Microsoft WPF or platform certification.

The body audit accepts only own RPF PE files:

```sh
dotnet build validation/DependencyObjectCallContracts/BodyAudit/BodyAudit.csproj -c Release -warnaserror
dotnet validation/DependencyObjectCallContracts/BodyAudit/bin/Release/net11.0/BodyAudit.dll /absolute/before/RPF.WindowsBase.dll /absolute/after/RPF.WindowsBase.dll /new/body-report.json
```

It compares method identities, decoded instructions, exception regions, local-signature headers and supporting token-header tables. User-string heap offsets are decoded to values. Exactly six CallerArgumentExpression strings may change from dependencyProperty to dp in the six selected DependencyObject methods. An unchanged bad baseline is a negative control and must fail because it contains none of the six required corrections. This is deliberately a narrow regression check, not a general IL-equivalence verifier. It does not compare PDB bytes, assembly attributes, nullable annotations or all behavioral contracts.

Product edits and the five existing test overrides were independently reproduced from preserved own source using Roslyn parameter-symbol binding: only the selected declaration names, bound identifier references and XML parameter names change. Existing runtime behavior is retained except for the six intentional null-property parameter strings.
