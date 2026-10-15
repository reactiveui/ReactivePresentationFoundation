# Genuine-reference content markup caller

[ReferenceFixture](ReferenceFixture/PublicCalls.cs) is an ordinary strict `UseWPF` caller compiled against Microsoft.WindowsDesktop.App.Ref **10.0.13**. Its eight entries cover existing content setters and materialized visuals, inherited markup contracts, ordinary `ContentControl`/`UserControl` protected overrides, interface dispatch, and content/text admission. Compilation uses Microsoft reference declarations; execution uses RPF through the real [compatibility runner](../DecoratorRecovery/PortableHost/Program.cs). No Microsoft implementation bodies were inspected.

From the repository root with its required SDK active:

```sh
dotnet build validation/ContentControlMarkup/ReferenceFixture/ContentControlMarkup.ReferenceFixture.csproj \
  -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false \
  -p:WindowsDesktopAppRefPackageVersion=10.0.13 -warnaserror
```

The first successful build had zero warnings/errors. Its resolved references were recorded, including the actual signed WPF 10.0.13 assemblies and no RPF assembly references. The original DLL was frozen with SHA256 `f265e26a7944ff51bd028a1c19a285c046be7c9c939413a76fcc5c03d690a66c` and used unchanged in both phases. Do not replace that frozen actor with a later build when replaying the recorded comparison.

For each phase, form a separate coherent runtime directory containing `DecoratorRecovery.PortableHost`, its dependencies, the frozen fixture, and the selected RPF products. Run each entry in a fresh process, supplying a new output directory:

```sh
timeout --signal=TERM --kill-after=2s 20s dotnet "$runtime/DecoratorRecovery.PortableHost.dll" \
  "$runtime/ContentControlMarkup.ReferenceFixture.dll" ContentControlMarkupFixture.Entry \
  ProbeContentControlOverrides "$newOutput"
```

Repeat for `ProbeUserControlOverrides`, `ProbeInheritedMetadataAndInterface`, `ProbeOccupiedNullClearsContent`, `ProbeSecondNonNullAdmission`, `ProbeExactTextAndNull`, `ProbeExistingContentSetter`, and `ProbeExistingMaterializedVisual`. The host records marker 31, errors, fixture hashes, and the actual private-load-context PresentationFramework path/hash. Preserve runtime and caller inventories before and after every phase; driver completion alone does not establish method success.

The published-hook control passed the two existing setter/materialized-visual checks, returned marker 1 for the missing inherited markup contract, and raised five actual `EntryPointNotFoundException` failures. After the content-markup changes, the **same DLL passed all eight entries with marker 31**, no observer errors or timeouts, and the expected private PresentationFramework identity. All 33 runtime files and the frozen caller remained unchanged during each phase. Selected final declaration comparisons against reference 10.0.13 matched the protected hooks and parameter names, Content/IAddChild oblivious annotations, and declared/inherited interface and content-property contracts. `UserControl` inherits these contracts from `ContentControl`.

Local receipts are under `artifacts/content-control-markup-genuine` and `artifacts/content-control-markup-final`: resolved references, original caller, before/after observations, runtime guards, and selected metadata comparisons. These are bounded source/binary compatibility and RPF behavior checks, not a native WPF runtime comparison. Materialized-visual checks use real `Measure`/`Arrange`/`VisualTreeHelper`; they do not establish pixel output.

The public XML documentation describes one Content object with default null and adding specified objects/text. Occupied-null clearing, rejection of a second nonnull item, and exact empty/whitespace/text/null forwarding through virtual `AddChild` are explicit RPF policies tested here; native WPF null, exception, and callback timing remain unverified. Public Learn requests returned HTTP 403; no bypass or implementation-source fallback was used. `OnContentChanged`, logical adoption, Panel factories, other content attributes, and full type parity remain outside this slice.
