# Compiled component connector contract

`System.Windows.Markup.IComponentConnector.Connect(int connectionId, object target)` now accepts the same nullable source calls as WPF. Its `target` parameter has the canonical oblivious (`Unknown`) nullable metadata. Ordinary WPF callers need no source changes, including projects that treat nullable warnings as errors.

The change is limited to this existing interface declaration. The CLR signature, parameter names, `InitializeComponent`, existing BAML loader, implementations, method bodies and object storage are preserved. Annotation analysis is restored immediately after the declaration; nullable warnings remain enabled.

The same physical caller compiles against genuine WindowsDesktop 10.0.13 references. Before the repair, compiling it through the RPF SDK failed with one `CS8604` at a nullable `target` forwarding call. It now compiles with zero warnings and errors. The original genuine-reference binary and the RPF SDK binary both execute successfully on RPF.

The operational check also loads the existing genuine compiled BAML fixture through RPF's actual `BamlComponentLoader`. It verifies the two constructed children, expected text, connector target identity and registered name identity. This behavior already passed before the annotation repair and remains unchanged afterward.

The [validation fixtures](../validation/ComponentConnectorContracts) include the unchanged C# caller, genuine-reference and RPF SDK projects, public metadata reader, own-assembly body audit and BAML observer. The [receipts](validation/component-connector-contracts/summary.json) pin the tested source, products and outcomes. Public Microsoft references were read as metadata only; they were not executed or inspected for implementation bodies.

To build the caller using independently built RPF products:

```sh
dotnet build validation/ComponentConnectorContracts/SourceSdk/SourceSdk.csproj -c Release \
  -p:CandidateRuntimeDirectory=/absolute/path/to/products -warnaserror
```

Build the repository's full `RPF.Xaml.Compiler.dll` first; the fixture resolves it from this repository by default. Genuine-reference validation requires the WindowsDesktop reference pack and `EnableWindowsTargeting`; the fixture enables the latter. Audit tools require explicit installed reference-pack, compatible `MetadataLoadContext` or Mono.Cecil paths, as indicated by their command arguments/project properties. The BAML observer additionally needs the compatibility shim, real runtime dependencies and the repository's existing BAML fixture; it is not a general XAML reader implementation.

This is a source compatibility repair on Linux with managed runtime checks. It does not certify native Windows/macOS behavior or full WPF coverage. No allocation benchmark is needed for a declaration-only change whose executable bodies and storage are unchanged.
