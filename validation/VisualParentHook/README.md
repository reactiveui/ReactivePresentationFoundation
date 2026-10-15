# Visual parent compatibility caller

This C# library uses ordinary Microsoft WPF declarations. It records previous and current physical parents during attachment, replacement and removal, and calls the canonical base method. `OrdinaryParentOverride.cs` is the unchanged strict override used for the compile comparison.

Build with the repository SDK version:

```sh
dotnet build validation/VisualParentHook/ReferenceFixture/VisualParentReferenceFixture.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false -warnaserror
```

The recorded conventional build resolves Microsoft.WindowsDesktop.App.Ref 10.0.13 and passes with zero warnings/errors. Local Directory.Build files isolate this reference-only caller from RPF implementation references and repository analyzers. The runtime proof uses the first frozen direct-C#-compiler build of the same source, SHA-256 `76a66c18694f08d2b74d335479b632334841f9df0a5a6f5b97bca084bdc24436`; the later project build does not replace that actor.

Freeze the first successful caller before comparing products. Use the existing [compatibility runner](../DecoratorRecovery/README.md) with separate complete runtime snapshots, copying the same caller beside the seven coherent RPF products, runner outputs and package dependencies. Hash every runtime file before and after each phase. Set `runtime` and `output` to absolute paths; each invocation needs a fresh output directory:

```sh
timeout --signal=TERM --kill-after=2s 20s \
  dotnet "$runtime/DecoratorRecovery.PortableHost.dll" \
  "$runtime/VisualParentReferenceFixture.dll" VisualParentCompatibility.Entry \
  AttachAndDetach "$output"
```

The three method names are `AttachAndDetach`, `ReplaceAndClear` and `OriginalStrictOverride`. Each returns 31 only when its real callback observations pass. The frozen caller returned 1 for all three methods on the previous RPF build, whose parameterless dispatch never entered these overrides. It returns 31 for all three with the canonical bridge. There was no missing-type exception in that runtime control. Separately, compiling the unchanged override source against the previous RPF declarations failed with CS0115 and now succeeds.

See the [validation record](../../docs/validation/visual-parent-hook/README.md) for metadata, framework, SDK, native-consumer and allocation evidence. Microsoft reference compilation and execution on RPF do not establish native Windows/macOS behavior or native WPF callback timing.
