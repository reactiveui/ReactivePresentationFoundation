# Fixed-page materializer validation

`Unmodified` runs alone in a fresh process against the installed WPF 10.0.13
runtime. It records that the first genuine package load fails because
`Schemas_S0.resources` is missing from the runtime's PresentationFramework
resource manifest.

`Genuine` is a separate component-composition oracle. Before each load it
injects schema settings built from the pinned WPF 10.0.13 schema byte arrays
documented in `src/RPF.PresentationFramework/Documents/Schemas/README.md`.
The rest of the object-loading path, including the `PageContent.Source`
fixtures, uses genuine WPF. Its results describe the seeded composition, not
the unmodified shipping loader.

`FocusedTests` runs the shared behavioral fixtures against the RPF internal
materializer. Its caller must register the same package instance in
`PackageStore` and owns the package and registration lifetime. The public
`PageContent.Source` path supports fixed-page parts in registered packages;
other source transports remain unsupported. `DocumentReference.Source` is not
connected. The materializer rejects remote `ResourceDictionary.Source` before consulting
the compiled-source registry, and rejects unresolved `Glyphs` rather than
constructing a substitute. The exact XPS namespace metadata follows pinned
WPF `OtherAssemblyAttrs.cs` in WindowsBase, PresentationCore, and
PresentationFramework. These checks do not establish Native AOT or macOS
support.
