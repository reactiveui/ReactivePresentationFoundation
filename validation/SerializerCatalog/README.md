# Serializer catalog foundations

This packet verifies internal metadata storage foundations. It does **not** implement `SerializerProvider`, remove its inventory entry, or claim provider/XPS/Native AOT parity. The storage classes perform no descriptor hydration, URI/version parsing, assembly loading, or factory activation.

The user selected WPF behavior on Windows and a persistent portable catalog on Linux/macOS. The Windows backend accepts a registry root and path; a future provider must use `Registry.LocalMachine` and `SOFTWARE\Microsoft\WinFX Serializers`. Tests use unique keys under `HKCU\SOFTWARE\RPF.Tests` and clean up only those keys. Registration keys and the ten string values follow WPF; duplicate and missing-registration exceptions retain WPF's literal unformatted resource text and registration key parameter name. Missing/non-string values are skipped; empty strings are preserved.

The portable backend is an additive RPF design. Its default is `LocalApplicationData/RPF/Serializers/catalog.xml`, with a fixed filename independent of display names or assembly metadata. XML format version 2 encodes each registration key and known metadata value as Base64 of raw UTF-16LE code units, preserving every .NET string without replacement of unpaired surrogates or XML normalization. Version 1 remains readable and migrates only on a successful mutation. Incomplete records and unknown XML remain intact; malformed encodings, ambiguous duplicate identities/fields, unsupported versions and DTDs fail closed. Older version-1-only binaries cannot read a migrated file. A path-derived named mutex covers each complete read or read-modify-write transaction across instances/processes using the same normalized path. Symbolic-link aliases and differently cased paths on case-insensitive macOS volumes can identify the same file with different mutexes, so concurrent use through such aliases is not protected. Updates flush a uniquely named file in the same directory before replacing the catalog; malformed files are not overwritten. Its location is per user, unlike the machine-wide Windows catalog. The internal `SerializerCatalog.CreateDefault()` factory selects the canonical machine-wide Windows backend or this portable backend without reading or writing registrations. These are internal foundations pending public provider integration.

The internal descriptor bridge now supplies ordered lazy writes: Windows duplicate-checks and creates/opens the registry key before metadata evaluation, preserves WPF's immediate partial-write behavior on failure, and retains unrelated values during overwrite. Portable writes deliberately remain atomic, including pending format migrations: null or failing metadata does not create or partially replace a registration. See `../SerializerRegistration/README.md` for the focused bridge packet and current verification status.

## Authority

WPF 10.0.13 is pinned to dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

- [SerializerDescriptor.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Serialization/SerializerDescriptor.cs)
- [SerializerProvider.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Serialization/SerializerProvider.cs)
- [XpsSerializerFactory.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/ReachFramework/SerializerFactory/XpsSerializerFactory.cs)
- [XpsSerializerWriter.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/ReachFramework/SerializerFactory/XpsSerializerWriter.cs)

The genuine oracle project pins WindowsDesktop runtime 10.0.13 with roll-forward disabled. It checks every stored registry value and value kind against genuine WPF's registry writer and verifies that genuine registry hydration of a complete entry throws `PlatformNotSupportedException` through its unsupported `Assembly.ReflectionOnlyLoadFrom` call. The oracle invokes private WPF registry methods solely to isolate storage from the public provider's machine-wide writes.

## Remaining dependency closure

`SerializerProvider` always exposes a built-in `XpsSerializerFactory` descriptor before reading registrations. The factory belongs to ReachFramework, and its assembly identity/location are observable descriptor properties. A fake factory in PresentationFramework would change that contract. The genuine factory constructs `XpsSerializerWriter`, which opens an OPC `Package` and `XpsDocument`, creates `XpsDocumentWriter`, delegates all writer/collator operations, and forwards events. RPF currently lacks those writer/packaging implementations.

A real implementation needs to resolve the current assembly dependency direction (PresentationFramework already references ReachFramework) and implement the canonical ReachFramework public XPS packaging/writer APIs with the existing document/visual model, including document/sequence relationships, resources/fonts/images, print tickets, synchronous/asynchronous writing, cancellation, progress and collator lifecycle. It then needs genuine WPF oracle tests for built-in descriptor identity and writer behavior. Descriptor hydration must separately preserve the selected Windows reflection-only failure behavior while defining portable loadability/version checks and culture refresh. Dynamic plug-in activation requires standard C# and makes no Native AOT claim.

## Reproduction

```powershell
dotnet run --project validation/SerializerCatalog/SerializerCatalog.csproj -- --report-trx
dotnet run --project validation/SerializerCatalog/Genuine/Genuine.csproj -- --report-trx
dotnet run --project validation/SerializerCatalog/SerializerCatalog.csproj -- --coverage --coverage-settings C:/Projects/GitHub/ReactiveUI/RPF/validation/SerializerCatalog/coverage.runsettings --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```

The validation-only storage project links the shipping source into an independent library so coverage instruments production logic separately from the TUnit executable. No public API or friend access is added to the shipping assemblies.

## Storage verification

On Windows, 24 focused tests and 27 genuine WPF 10.0.13 oracle cases pass. On Fedora 45 through WSL, 24 focused tests pass using the Windows-built portable test assembly; the Windows registry test returns before accessing the registry there. macOS was not available and runtime behavior was not verified.

The MCP test server's Windows Cobertura query reports 96.34% line coverage (184/191) and 90.00% branch coverage (54/60) for the storage library. The platform-routing factory's portable branch also runs in the Linux test suite; Linux coverage was not collected. No coverage exclusion or analyzer suppression was added. The tests exercise concurrency between multiple catalog instances on multiple threads; independent processes and abandoned-mutex recovery were not executed. The cross-process mechanism is present, but those scenarios remain a verification gap.

Read-only review found no blocking correctness issue within this internal-storage scope. Future public registration/removal must compute its key from the current descriptor metadata as WPF does; the retained storage key exists for in-place culture refresh and must not silently replace the public key computation.
