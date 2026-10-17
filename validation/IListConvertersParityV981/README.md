# IList converter parity V981

Scope: the public abstract BaseIListConverter and sealed CharIListConverter, BoolIListConverter, DoubleIListConverter, UShortIListConverter, and PointIListConverter in System.Windows.Media.Converters.

Build the genuine caller against the official 10.0.13 reference pack, then execute CallerHost against the actual candidate assembly directory. FocusedTests references that same CandidateDir; it never compiles product source. The shared scenario matrix covers all new product paths, culture/null capability checks, Unicode characters, scalar parser failures, literal ASCII separators, null and non-string destinations, localization, and IList<char>.CopyTo dispatch.

Metadata uses the full V945 MetadataLoadContext utility. Extract each of the six contracts from reference and candidate PresentationCore.dll, then compare each pair. The comparator includes all public/protected flags, parameters, attributes, effective nullability, constructors, and return metadata; only nullable attribute encoding is normalized, with rejected leaf-mutation controls.

Example commands (root runs builds and tests):

```sh
dotnet build validation/IListConvertersParityV981/GenuineCaller -c Release
dotnet build validation/IListConvertersParityV981/CallerHost -c Release -p:CandidateDir=/absolute/candidate
dotnet run --project validation/IListConvertersParityV981/CallerHost -c Release --no-build -- /absolute/records/reference-caller.json
dotnet run --project validation/IListConvertersParityV981/FocusedTests -c Release -p:CandidateDir=/absolute/candidate -- --coverage --coverage-output-format cobertura
dotnet run --project validation/IListConvertersParityV981/Metadata -c Release -- extract /absolute/candidate/PresentationCore.dll System.Windows.Media.Converters.BaseIListConverter
```

For real Windows differential observations, run Genuine on a Windows .NET 10 WPF runtime with an output JSON argument. Set ILIST_CONVERTERS_GENUINE to that file when executing focused tests. ILIST_CONVERTERS_RECORDS controls the candidate observation directory. No SourceModule fixture participates in acceptance. A reference-compiled caller running on the candidate establishes linkage; it is not a genuine runtime comparison.

Acceptance requires the root's metadata comparisons, actual-candidate test execution, and at least 98% line and branch coverage across all seven new product source files, including IListConverterTokens. No builds or tests were run by the implementation agent.

## Retained verification, 2026-10-17

The [dossier](../../docs/validation/ilist-converters-2026-10-17/README.md) records root execution against actual assemblies: six raw-exact public contracts, one passing focused TUnit test on .NET 10.0.13, and 100/100 lines plus 62/62 branches across all seven complete product C# files. The abstract base's internal abstract methods prevent external concrete implementations. Character conversion uses UTF-16 and `IList<char>.CopyTo`; numeric tokenization retains ASCII-space quirks; point parsing is invariant while formatting is culture-sensitive. `ConvertTo` accepts any non-null destination type for compatible typed lists despite string-only capability reporting. Resource authority covers two keys in neutral plus 13 cultures; resource coverage is N/A. The retained caller is compiled against genuine references and executes the candidate; it is not a native Windows differential oracle. Scope excludes GlyphRun and MultiBinding.

Root also confirmed strict .NET 8/9/10/11 builds with zero warnings and errors. The dossier retains the .NET 8/9/11 framework/facade/Ribbon matrix logs including PresentationCore dependencies and the original .NET 10 core build log. These scoped results do not establish exact-current-HEAD acceptance.
