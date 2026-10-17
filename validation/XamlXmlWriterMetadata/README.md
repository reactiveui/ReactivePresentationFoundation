# XML writer canonical metadata gate

This isolated utility has one immutable metadata scope: `System.Xaml.XamlXmlWriter`, exactly one type and 19 declared public/protected member rows (6 constructors, 11 methods including accessors, 2 properties; no events or fields). Its inherited `IDisposable` interface mapping is retained. It reads Microsoft WindowsDesktop **10.0.13** reference metadata using `MetadataLoadContext` and PE metadata tables. It does not execute Microsoft code, read method bodies/IL or private state, build the product, or establish product writer behavior or parity.

Run these commands from the repository root:

```bash
/workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterMetadata/Metadata.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll > /absolute/path/to/canonical-writer.json
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll /absolute/path/to/real-source/System.Xaml.dll > /absolute/path/to/source-writer.json
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll --compare-source /absolute/path/to/canonical-writer.json /absolute/path/to/source-writer.json
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll /absolute/path/to/actual/System.Xaml.dll > /absolute/path/to/actual-writer.json
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll --compare /absolute/path/to/canonical-writer.json /absolute/path/to/actual-writer.json
```

The separate C# utility verifier reproduces canonical extraction and comparator controls. Build it and give it a **new, nonexistent evidence directory** each run; it refuses to overwrite an existing directory. For example:

```bash
/workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterMetadata/Verifier/Verifier.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/Verifier/bin/Release/net10.0/Verifier.dll validation/XamlXmlWriterMetadata/records-root-v138-rerun-2
```

The retained `records-root-v138/reproduction-receipt.json` records a passing run of this independent utility verifier: eight negative controls, five immutable-scope argument rejections, and 203 guarded historical files. This verifies the metadata helper and its comparator controls only. It does not verify the product writer or establish writer behavior/parity; acceptance remains HOLD pending separately supplied real-source and actual `System.Xaml.dll` artifacts.

The optional prefix `--profile xml-writer` selects this same single immutable scope. There are no arbitrary `--types`, `--scope`, or broader profiles. Authoritative and retained scope files must both match the hard-coded SHA256, exact unique type inventory and member total. Output validation requires exact type names, declared owner identities, profile and row count.

The canonical assembly is `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll`. Only reference dependencies from the corresponding 10.0.13 Desktop/Core packs resolve canonical extraction. Candidate extraction may resolve colocated dependencies. Reflection identities and raw signature AssemblyRefs, custom attributes, parameter defaults, nullability, accessor associations, generic constraints and interface MethodImpl/inherited mappings remain present. `engine-preservation.json` proves byte-identical serialization, comparison and PE signature sections cloned from `XamlConcreteReaderMetadata/Program.cs`.

`--compare` never exempts owner identities, including for a foreign-name probe. `--compare-source` only rewrites a declared owner when the candidate assembly name differs from the canonical name; this is the explicit foreign-name source probe boundary. Real source and actual product named `System.Xaml` receive **no owner exemption**. Coherent same-name assembly-version and raw AssemblyRef-version mutations reject in both modes.

Retained canonical/self/control evidence is in `records-v116`. To reproduce helper controls and independently re-extract and re-invoke each fixture, use a fresh output folder for the verifier:

```bash
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll --compare validation/XamlXmlWriterMetadata/records-v116/canonical.json validation/XamlXmlWriterMetadata/records-v116/canonical.json
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/bin/Release/net10.0/Metadata.dll --negative-fixtures validation/XamlXmlWriterMetadata/records-v116/canonical.json /absolute/path/to/writer-controls
/workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterMetadata/Verifier/Verifier.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/XamlXmlWriterMetadata/Verifier/bin/Release/net10.0/Verifier.dll validation/XamlXmlWriterMetadata/records-root-v138-rerun
```

Eight controls mutate a constructor parameter default, accessor method attributes, inherited interface mapping, missing row, repeated row, coherent declared assembly version, interface nullness and raw signature AssemblyRef version. Each value control deep-asserts its sole intended mutation path before requiring rejection. The assembly-version control permits only coherent version leaves. Missing/repeated rows must hit the exact uniqueness/count guard. All eight use genuine canonical metadata; none requires a synthetic baseline. The source probe additionally verifies foreign owner exemption only for `--compare-source`, rejection in `--compare`, and same-name version failures in both modes.

The independent verifier checks canonical byte identity, eight separate comparator invocations, five unsupported scope/profile argument rejections, scope hash/inventory, engine section byte identity and 203 existing files in the original 21-type, pipeline four-type and concrete-reader tools/scopes/records. The before/after guard manifests exclude build output. Its reproduction receipt records counts, hashes and limitations. This is utility validation only; it makes no claim about product writer behavior. Product source/producer/tests have not been validated by these records.

Canonical SHA256: `396a75fbe6f7ed4088e7a0eff15ed577df722ca85012999256439ce88b710807`.
Scope SHA256: `32a7ae896993fbcaba1c42c0e0ca74dd7c2185a3211a2cbeb9f07453420eb427`.

No source/actual acceptance or product behavior/parity is claimed by these preparation records. Those acceptance steps require separately supplied real source and actual `System.Xaml.dll` artifacts.

The independent verifier is C# in `Verifier/Program.cs`, with an isolated project. Pass a fresh output directory as its first argument to write new evidence, including `reproduction-receipt.json`; it rejects existing directories. Historical preparation records remain unchanged. The former JavaScript verifier has been removed. Only the isolated C# Verifier project was compiled for this reproduction. The metadata helper project excludes the nested verifier source from its compile inventory.

Acceptance remains **HOLD**: canonical/comparator preparation passes, but no real-source/actual product acceptance or product parity has been established.
