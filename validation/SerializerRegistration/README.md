# Serializer descriptor registration bridge

This packet tests the internal `SerializerCatalogRegistration` bridge. It exports a descriptor's captured metadata in WPF's ten registry-value order, captures `CurrentUICulture.Name` at export time, and composes registration/removal with an explicitly supplied catalog. It does not implement `SerializerProvider`, hydrate persisted descriptors, activate factories, supply the built-in XPS serializer, or establish Native AOT support. Both serializer inventory entries remain open.

Removal accepts only a registration key at the storage boundary. It derives that key from the descriptor's current identity and does not read unrelated metadata; a null captured manufacturer website therefore does not prevent removal. Original persisted keys remain available for future culture refresh, but are not substituted for a descriptor's current registration identity.

Registration supplies a lazy, ordered metadata writer to the catalog. Windows checks for a duplicate and opens/creates the target subkey before evaluating any metadata. It passes each value directly to `RegistryKey.SetValue`, including the original URI object. A null value therefore fails at the same write as WPF, retains earlier writes and leaves later existing values intact. Overwrite does not replace the subkey or delete unrelated registry values. No machine-wide registry writes occur in validation.

The tests run against RPF's shipping descriptor and source-linked shipping bridge. The genuine WPF project at `../SerializerCatalog/Genuine/Genuine.csproj` runs the same behavior tests against the genuine WPF 10.0.13 descriptor. Its registry oracle compares all ten exported strings with WPF's own private registry writer, including relative/escaped websites, empty metadata and French UI culture. Additional oracle cases compare each possible captured-null failure against WPF's exception and complete post-failure registry contents, for both new registrations and overwrites. Registry tests use isolated HKCU test keys.

The authority is [dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Serialization/SerializerDescriptor.cs). The genuine project pins WindowsDesktop runtime 10.0.13 and disables roll-forward.

`Export` is an explicit snapshot operation; registration does not call it. Portable registration checks identity before evaluating the same ordered values and rejects null values with parameter name `value`. Portable persistence deliberately stages those writes and commits atomically: a failure creates no new registration and leaves an existing file unchanged, including when migration was pending. It preserves untouched existing metadata and extension XML on successful overwrites. This differs from Windows' immediate partial registry writes.

Portable format version 2 stores each key and each known metadata value as Base64 of manually packed little-endian UTF-16 code units. It preserves NUL, isolated surrogates, CR, LF and tab without text-encoding replacement or XML normalization. Version 1 remains readable and is upgraded in memory; only a successful mutation persists the upgrade. Incomplete records and unknown XML are retained. Invalid Base64, odd byte counts, nested/duplicate known fields, duplicate identities, unknown versions and missing/unknown version-2 encoding markers fail closed before mutation. Previously persisted version-1 XML normalization cannot be undone. Older version-1-only binaries reject the upgraded version-2 file.

Legacy documents already using the newly reserved root `encoding` attribute also fail closed rather than losing that unknown attribute during migration. Field comments and processing instructions survive both migration and replacement.

Registry hydration retains the previously documented unsupported reflection-only loading dependency. Provider completion and Native AOT activation remain separate work.

Run focused validation with:

```powershell
dotnet run --project validation/SerializerRegistration/SerializerRegistration.csproj -- --report-trx
dotnet run --project validation/SerializerCatalog/SerializerCatalog.csproj -- --report-trx
dotnet run --project validation/SerializerCatalog/Genuine/Genuine.csproj -- --report-trx
```

On Windows, 13 bridge tests, 24 catalog tests, and 27 genuine WPF oracle cases passed. On Fedora 45 through WSL, 13 bridge tests and 24 catalog tests passed using the freshly built portable test assemblies. The registry-specific catalog case returns without accessing the registry on Linux. macOS runtime verification remains pending.
