# Collection serializers parity V974

Official reference caller uses Microsoft.WindowsDesktop.App.Ref 10.0.13. Guidance snapshots are pinned dotnet/wpf v10.0.0, implementation guidance only. No genuine runtime observations are claimed by these snapshots. Candidate projects consume actual CandidateDir assemblies; no source mirror is used.

From this directory:

```sh
dotnet build GenuineCaller/GenuineCaller.csproj -c Release
dotnet build CallerHost/CallerHost.csproj -c Release -p:CandidateDir=/absolute/candidate
dotnet run --project CallerHost -c Release --no-build -- candidate.json
dotnet build FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir=/absolute/candidate
dotnet run --project FocusedTests -c Release --no-build -- --coverage --coverage-output-format cobertura
```

On genuine Windows .NET 10 WPF, run `dotnet run --project validation/CollectionValueSerializersParityV974/Genuine/Genuine.csproj -c Release` from the repository root. This writes `validation/CollectionValueSerializersParityV974/Genuine/genuine.json`; append `-- <output-path>` to select another path. Set COLLECTION_SERIALIZERS_GENUINE to that JSON for focused replay, and COLLECTION_SERIALIZERS_RECORDS for candidate observations. Missing genuine runtime execution leaves genuine runtime acceptance HOLD. Tests independently enforce behavior and preserve exact exception type identity, including strict punctuation errors, null serializer fallback, foreign culture, discovery, and mutable/frozen thread access.

Metadata reuses the full V945 engine, including all declared public/protected members, parameters, attributes and effective nullability:

```sh
dotnet run --project Metadata -- extract /absolute/PresentationCore.dll System.Windows.Media.Converters.PointCollectionValueSerializer > point.json
dotnet run --project Metadata -- extract /absolute/PresentationCore.dll System.Windows.Media.Media3D.Converters.Point3DCollectionValueSerializer > point3d.json
dotnet run --project Metadata -- extract /absolute/PresentationCore.dll System.Windows.Media.Media3D.Converters.Vector3DCollectionValueSerializer > vector3d.json
dotnet run --project Metadata -- compare genuine.json candidate.json
```

Extract independently for the official 10.0.13 reference and candidate. Also extract each collection to check discovery attributes. Compare serializer contracts in full; collection contracts may have pre-existing unrelated differences. Run `control` modes from V945 for comparator negative controls.

Coverage acceptance requires at least 98% lines and branches for the entirety of the three new serializers, MediaCollectionTokens, and all three changed Parse blocks. Inspect the Cobertura report with those exact scopes; broad whole-collection coverage cannot substitute. Retained execution and metadata results are documented below.

Tokenizer diagnostic replay now adds separate JSON diagnostic rows containing exact
exception type, Message and ParamName for malformed separators and missing required
components, through both Parse and serializer entry points. This scope runs under
neutral UI culture and all 13 official satellite cultures with French CurrentCulture;
both cultures are restored afterwards. The existing type rows remain available.
Exact localized message comparisons are limited to collection tokenizer failures;
framework numeric conversion and thread-affinity wording retain type-only checks.
Retained official resources and hashes are in Guidance/TokenizerResources. This
change includes retained product runtime checks; genuine Windows diagnostic replay remains
required, and older observation JSON must be regenerated for the additional rows.

## Retained verification, 2026-10-17

The actual .NET 10.0.13 focused child passed one TUnit test. The exact scoped gate passed at 75/75 lines and 58/58 branches: all three serializers, the entire shared tokenizer and all three complete changed Parse blocks. Resource-only localized declarations are coverage N/A. The three complete serializer metadata comparisons against the official 10.0.13 reference are raw-exact; discovery is separately checked. Complete collection API equality is not claimed. 

See the [consumer guide](../../docs/collection-value-serializers.md) and [raw evidence dossier](../../docs/validation/collection-value-serializers-2026-10-17/README.md). The frozen actor is mapped to its producer snapshot by a seven-module, 1,027-document identity/source receipt. This does not prove the current repository HEAD or genuine Windows runtime parity. Direct Parse(null) returns empty; serializer ConvertFromString(null) follows base behavior and throws NotSupportedException.

Strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings and errors. The dossier retains the exact PresentationFramework logs with PresentationCore dependency closure for net8.0, net9.0 and net11.0, and the separate strict PresentationCore net10.0 log. These later build checks do not change the frozen actor identity or establish genuine Windows runtime parity.
