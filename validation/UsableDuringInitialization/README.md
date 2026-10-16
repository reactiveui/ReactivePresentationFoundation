# UsableDuringInitializationAttribute validation

Genuine and SourceSdk link the same physical Shared/Calls.cs. Genuine reads pinned public Microsoft reference headers10.0.13 only. Set PublicReferenceRoot to a package directory containing microsoft.netcore.app.ref and microsoft.windowsdesktop.app.ref. SourceSdk imports actual RPF SDK props/targets: set RpfRepositoryRoot to the complete checkout, RpfRuntimeDirectory to a coherent frozen18-product directory and RPFCompilerPath to the full existing compiler DLL path. Dependency copies are disabled; fixture libraries run through the existing WpfCompatibilityHost/portable observer with private System.Xaml required.

On the recorded before closure, Control passes and Operations fails TypeLoadException; the unchanged actual SDK source produces4 CS0246 diagnostics. After the normal product build both methods pass with exact private System.Xaml ownership and the actual SDK builds with0 warnings/errors. NegativeGenuine/NegativeSourceSdk share NegativeShared/Calls.cs; both produce exactly CS0579 for duplicate class metadata and CS0592 for a property target. Missing-type diagnostics before availability are a separate baseline.

Reproduce selected metadata without executing target methods:

```text
dotnet run --project Metadata/Metadata.csproj -- PUBLIC_DESKTOP_REF CORE_REF CANDIDATE_PRODUCTS NEW_JSON
```

MetadataLoadContextPath can override the helper's default SDK10 reader path. BodyAudit compares only RPF System.Xaml implementation files; CecilPath can override its pinned Mono.Cecil reference. It rejects reference assemblies and reports all existing type/member/attribute/field and symbolic-IL changes, plus raw token renumbering separately. These helpers are proof tools; the product and permanent tests use ordinary repository analyzer settings.

Measure is a library deliberately run through the real private compatibility host. Freeze its compiled DLL, then invoke UsableInitializationMeasurements.RetainedApi unchanged against the before/after18 products, and NewApi against after. The same host used by other validation fixtures accepts fixture, entry type, method, new output directory and required owner `System.Xaml`. Each measurement entry returns31 and emits a line prefixed `USABLE_ALLOCATIONS:` with valid operations, bytes and diagnostic ticks. Check private owner/hash and actual numeric exit; no CPU or native WPF comparison is implied.

The permanent six tests use actual reflection/TypeDescriptor inheritance and replacement, canonical usage flags, bounded background-thread reads, and weak release versus a deliberately held positive control. The normal current composition passed387 fresh WB +1672 retained PF +164 retained Skia cases. The first PF/Skia replay used symlinked main assemblies and therefore resolved the older application directory; it is preserved as historical/unverified candidate evidence. Corrected runs use regular actor files and current products. [Detailed receipts](../../docs/validation/usable-initialization/README.md) retain this and other setup qualifications.
