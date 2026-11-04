# Fixed-page materializer validation

`Unmodified` runs alone in a fresh process against the installed WPF 10.0.13
runtime. It records that the first genuine package load fails because
`Schemas_S0.resources` is missing from the runtime's PresentationFramework
resource manifest.

`Genuine` is a separate component-composition oracle. Before each load it
injects schema settings built from the pinned WPF 10.0.13 schema byte arrays
documented in `src/RPF.PresentationFramework/Documents/Schemas/README.md`.
The rest of the object-loading path, including the `PageContent.Source` and
`DocumentReference.Source` fixtures, uses genuine WPF. Its results describe
the seeded composition, not the unmodified shipping loader.

`FocusedTests` runs the shared behavioral fixtures against the RPF internal
materializer. Its caller must register the same package instance in
`PackageStore` and owns the package and registration lifetime. The public
`PageContent.Source` and `DocumentReference.Source` paths support fixed-page and
fixed-document parts respectively in registered packages; other source transports
remain unsupported. The materializer rejects remote `ResourceDictionary.Source` before consulting
the compiled-source registry, and rejects unresolved `Glyphs` rather than
constructing a substitute. The exact XPS namespace metadata follows pinned
WPF `OtherAssemblyAttrs.cs` in WindowsBase, PresentationCore, and
PresentationFramework. These checks do not establish Native AOT or macOS
support.

Source-backed pages retain WPF's weak page cache, inline-child precedence,
logical ownership, source-reference invalidation, and captured dispatcher
request inputs. Only `ApplicationException` and `FileFormatException` become
completion-event errors; other loading errors escape dispatcher execution.
Cancellation before dispatch completes as cancelled, and a retained cached
page completes a non-forced asynchronous request immediately.

Source-backed documents retain their last loaded identity strongly. Changing
`Source` clears an explicitly attached document but keeps that loaded identity
until a forced reload; `SetDocument` clears it. An explicit document takes
precedence even for a forced request. The first source-backed page loads during
document initialization, while later pages remain deferred.

The internal registered-package sequence factory is tested against the seeded
WPF `XpsValidatingLoader` composition. It validates sequence MIME and
relationships and returns the raw object produced by XAML loading. This does
not implement public `XpsDocument.GetFixedDocumentSequence` package opening:
that WPF API separately locates the starting part and enforces its root type,
and its validation behavior differs from this internal loader.

The supported source paths require an existing `PackageStore` registration
and never fall back to network, file, or unrestricted loose-XAML loading.
BAML, non-fixed-page/document MIME types, remote dictionaries, unresolved `Glyphs`,
navigation-service URI context, and WPF's application-level inheritance
boundary remain outside this slice. The public API inventory remains open.
