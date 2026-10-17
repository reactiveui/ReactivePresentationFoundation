# Media3D scalar serializer parity harness

This harness covers the seven Media3D scalar `ValueSerializer` classes and their seven struct discovery attributes. `GenuineCaller` compiles against Microsoft.WindowsDesktop.App.Ref 10.0.13, not product declarations. `CallerHost` loads that unchanged caller against a separately frozen product actor. `FocusedTests` invokes the caller as one TUnit test. The caller checks all seven types, cultures, context/null paths, parsing failures, formatting, special values and serializer discovery.

`Metadata` uses `MetadataLoadContext` to compare declared serializer metadata and struct discovery attributes with the genuine reference; its controls include discovery mutation rejection. Full raw class metadata is independently inspected by the shared utility in `validation/ContentMetadataAttributesParityV945/Metadata/{Program,FullMetadata}.cs`.

See [recipe.txt](recipe.txt) for command shapes and the [dated dossier](../../docs/validation/media3d-value-serializers-2026-10-17/README.md) for actual results. Compilation against genuine references is not execution of Windows WPF. Actor binaries and SDK/runtime dependencies must be supplied separately when reproducing.

The final V944 genuine-reference declaration/discovery comparison passed, as did its formatting positive and six mutation negatives. Final strict builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors. The focused .NET 10.0.13 run passed its one test and covered 42/42 executable serializer lines and 28/28 branches. Actor and PDB/source identity evidence is retained in the dossier; broader module certification remains outside this harness scope.
