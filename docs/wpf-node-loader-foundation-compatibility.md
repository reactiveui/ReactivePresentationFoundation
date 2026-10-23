# WPF node-loader foundation compatibility

This document describes a **partial, internal WPF XAML loader foundation** in ReactivePresentationFoundation (RPF). The adapted upstream baseline is the pinned `dotnet/wpf` commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/commit/4726a1a94599e1c2aa090f5326e2ca930f016c7d). The loader implementation is in [`WpfXamlLoader.cs`](../src/RPF.PresentationFramework/Markup/WpfXamlLoader.cs) and [`WpfXamlLoaderState.cs`](../src/RPF.PresentationFramework/Markup/WpfXamlLoaderState.cs); exception handling is in [`PresentationXamlErrors.cs`](../src/RPF.PresentationFramework/Markup/PresentationXamlErrors.cs). The companion mapper schema context is in [`XamlTypeMapper.SchemaContext.cs`](../src/RPF.PresentationFramework/Markup/XamlTypeMapper.SchemaContext.cs), and the persistence property is in [`UIElement.PersistId.cs`](../src/RPF.PresentationCore/UIElement.PersistId.cs).

The scope is the transformation of an existing `System.Xaml.XamlReader` node stream through WPF-specific state into an object writer, with a limited set of WPF metadata and directive behaviors. It does **not** establish parity for the full WPF parser surface. The public node-reader loading entry point and shared schema accessor are covered in [the public reader note](wpf-xaml-reader.md). This foundation does not yet provide restrictive-reader security policy, asynchronous loading, BAML loading, or a complete WPF schema-context adapter. The internal journal-member policy is covered in [the journal compatibility note](wpf-journal-loader-compatibility.md). No full-parity claim is made.

## Implemented loader behavior

`WpfXamlLoader.Load(XamlReader, Uri)` creates a `WpfXamlLoaderState`, transforms all nodes, closes its `XamlObjectWriter`, retrieves the result, and attaches the exported XML namespace maps to a dependency-object root. It deliberately does not close or dispose the caller's reader or its underlying input. The state also exposes a one-node stepping operation internally, so a caller with access to the foundation can transform progressively while retaining the same writer and frames.

The state forwards ordinary nodes and tracks object, member, and namespace frames. It applies these WPF-specific behaviors:

- Assigns `UIElement.PersistId` values from 1 in object initialization order through the internal setter.
- Seals and attaches a scoped `XmlnsDictionary` to dependency objects after initialization; nested declarations inherit a copy, preserving prefix shadowing.
- Applies the presentation-options `Freeze` directive to eligible `Freezable` results at object end, and records supported `xml:space` values for dependency objects. As in the pinned loader, final namespace-map assignment is outside the transformation exception handler; a frozen dependency-object root rejects that assignment.
- Rejects an explicit `x:Shared="False"` value in loose XAML. Other values continue through the writer.
- Invokes a supplied `IStyleConnector` for a style's `x:ConnectionId` when an existing root connector is provided.
- Passes line information to the object writer when both reader and writer support it.

`PresentationXamlErrors` leaves critical exceptions and exceptions that should not be rewrapped alone. Otherwise it preserves an existing `XamlParseException`, adding a missing base URI or source coordinates when possible, or constructs a parse exception from XAML/XML/reader line information. This helper does not itself implement public reader overloads or reader construction.

## Mapper namespace-map behavior

`MapperSchemaContext` uses explicit `NamespaceMapEntry` mappings first, then live mapper instructions, before falling back to the base schema context. Assembly resolution uses the mapper's registered assembly-path lookup. When a root dependency object is finalized, the loader exports namespace mappings through `GetNamespaceMapHashList`.

The export is intentionally scoped to mappings the context has captured or observed. Explicit namespace-map entries are cloned with their captured `AssemblyPath`. Processing-instruction entries are cloned using the mapper's registered path for the associated assembly. CLR namespace URIs resolved through the base schema context are recorded; export recognizes canonical `clr-namespace:...;assembly=...` URIs and applies the canonical guard before including a mapping with a nonempty resolved assembly path. Ordinary reflected CLR namespace mappings are therefore omitted from the exported table. The table is not a complete snapshot of every namespace known by WPF's shared schema context.

## PersistId API contract

`UIElement.PersistId` is the exact obsolete, public, read-only `int` API retained by this implementation. Its getter returns the backing value; the property has hidden designer serialization metadata and the canonical obsolete message: “PersistId is an obsolete property and may be removed in a future release.  The value of this property is not defined.” Its default is zero. The internal `SetPersistId(int)` stores the value without validation and is not exposed as a public property setter. The loader's sequential assignment is a parser behavior; consumers must not treat the property's value as defined or serialized state.

## Tests covering this foundation

[`WpfNodeLoaderTests.cs`](../tests/RPF.Presentation.Tests/WpfNodeLoaderTests.cs) exercises real XML reader input for scoped namespace metadata, namespace-map attachment, `xml:space`, root-brush freezing and rejection of final namespace metadata, malformed-freeze source coordinates, loose-XAML `x:Shared`, and equivalence between stepped state and full loading. It also checks that loading leaves the input open and consumed. [`PersistIdTests.cs`](../tests/RPF.Presentation.Tests/PersistIdTests.cs) checks the public getter and its metadata, default and unvalidated setter values, and the absence of a thread-access check. Mapper behavior has related coverage in [`XamlTypeMapperTests.cs`](../tests/RPF.Presentation.Tests/XamlTypeMapperTests.cs) and [`MapperParsingTests.cs`](../tests/RPF.Presentation.Tests/MapperParsingTests.cs).

Local Linux validation passed a strict net10.0 presentation-test build with zero warnings and zero errors, plus 29 focused tests across PersistIdTests, PresentationXamlErrorTests, XamlNamespaceMapExportTests, WpfNodeLoaderTests, XamlWriterContextLocationTests, and XamlTypeMapperTests. See [the retained receipts](compatibility-receipts/wpf-node-loader25/tests.json). These scoped checks do not establish full WPF loader parity.
