# XamlXmlWriter parity validation

Large generated JSON records are retained losslessly as `.json.gz`. Before replaying frozen-evidence commands after a fresh checkout, run `dotnet run --project validation/XamlXmlWriterParity/Restore/Restore.csproj -c Release -- /workspace/ReactivePresentationFoundation` from the repository root. The C# helper verifies the hashes in `compressed-evidence.sha256` and preserves existing bytes.

This fixture checks `System.Xaml.XamlXmlWriter` behavior against the genuine Microsoft `System.Xaml` 10.0.12 runtime. Its callers compile against Microsoft Windows Desktop reference metadata 10.0.13 and are then run unchanged against the genuine runtime and the composed RPF actor. The reference package establishes declarations; the genuine 10.0.12 runtime is the behavior oracle.

## Latest actual run

The latest recorded composed-actor run is v183. It passed all 265 public behavioral cases with zero stable differences: the original 246 cases plus 19 cases from SupplementV167. The supplement preserves its prior 16 cases and adds three nested-generic and namespace scenarios. Exact error comparison retains exception types, stable messages, parameter/coordinate data, HRESULT and recursive inner-exception data; only raw exception and stack-trace diagnostic fields are excluded.

Independent metadata comparison reports PASS for all 19 selected public/protected rows on `XamlXmlWriter`, with an empty difference list and `sourceDeclaredOwnerExempt: false`. The writer's declared type count is not used to claim repository-wide API completion.

The actual v183 coverage gate passed. All executable lines and branches in the five selected files were covered: `XamlXmlWriter.cs` 44/44 lines, 18/18 branches; `XamlXmlWriter.Objects.cs` 74/74, 46/46; `XamlXmlWriter.Members.cs` 81/81, 84/84; `XamlXmlWriter.Namespaces.cs` 47/47, 34/34; and `XmlObjectFrame.cs` 26/26, 0/0. The aggregate was 272/272 lines and 182/182 branches. Coverage denominators include reported executable code only.

The v183 root review used the composed actor at `artifacts/xaml-writer-composed-v180/actor`. The retained detailed metadata and coverage gates are in [`records/actual-v183`](records/actual-v183/). Its `evidence/` directory preserves losslessly compressed full observations, diagnostic differences, runtime audit, prelaunch manifest, restoration receipt, test output and the single unfiltered Cobertura report. [`records/product-build-v180`](records/product-build-v180/) preserves matching product DLL/PDB bytes, strict build logs and source/dependency/input/inventory guards. Historical HANDOFF and REPRODUCE files preserve earlier investigation and reproduction context; use this README for the current accepted result.

The focused scope includes six constructor overloads across Stream, TextWriter and XmlWriter; settings snapshot and ownership behavior; incremental node transitions; namespace and prefix selection; scalar attributes and property elements; collection retrieval frames; nested generic type-argument formatting; whitespace preservation; exception behavior; and disposal. It establishes behavior only for the frozen cases and actor snapshot. It is not a claim of full XAML or WPF serializer compatibility.

For the consumer-facing behavior overview, see [XAML XML writer](../../docs/xaml-xml-writer.md). To reproduce the genuine-runtime fixture, see [REPRODUCE.md](REPRODUCE.md). The original investigation handoff remains at [DESIGN-HANDOFF.md](DESIGN-HANDOFF.md).
