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
fixed-document parts respectively in registered packages. They also support
restricted local `.xaml` sources, covered separately in
`validation/XpsLocalFileSource`. The materializer rejects unresolved `Glyphs`
rather than constructing a substitute. The exact XPS namespace metadata follows pinned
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

An external dictionary referenced during a packaged page load must be a
declared required resource. An unsafe-provenance dictionary then uses the
restrictive generic XAML path without invoking a compiled-source factory. Its
later source assignments retain the package base and containment but do not
retain the original page's required-resource set. Nested dictionary contents
use the generic loading path rather than the page's XPS schema validator, and
non-cyclic source chains are allowed. The supported package converters accept
dictionary, XAML, fixed-page, fixed-document and fixed-document-sequence MIME
types, including their parameters. File, HTTP, BAML, HTML and image converter
fallbacks are not implemented for this dictionary path, and ordinary default
dictionaries retain their existing Source behavior. Shared entry and
merged-collection behavior is covered in `validation/XpsDictionaryAlias`.
The user selected explicit cycle rejection and restoration after failed resource
loads for RPF; the active source chain and package origin unwind on failure.
Cycle tests are isolated in `validation/XpsDictionaryCycle`.

Package source paths require an existing `PackageStore` registration. HTTP,
BAML, unsupported MIME types, loose dictionary sources, unresolved `Glyphs`,
navigation-service URI context, and WPF's application-level inheritance
boundary remain outside this slice. The public API inventory remains open.

The current analyzer-enabled packaged suite passes 66/66 cases against the
seeded WPF composition and 80/80 cases against RPF on both Windows and Linux.
The separate isolated alias test passes on WPF, Windows RPF and Linux RPF; the
three RPF cycle tests pass on Windows and Linux. These results do not establish
macOS or Native AOT support.
ICC profile family limitations remain as documented by the color validation;
the missing-profile exception tested here does not establish general ICC parity.
