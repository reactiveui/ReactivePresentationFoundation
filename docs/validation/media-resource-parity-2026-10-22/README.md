# Media resource compatibility — 22 October 2026

This delivery adds eleven public WPF types: TransformConverter, TransformValueSerializer, CacheMode, BitmapCache, CacheModeConverter, CacheModeValueSerializer, Drawing, GeometryDrawing, GuidelineSet, DrawingCollection and its nested Enumerator. It repairs formatting and converter discovery on GeneralTransform, Transform and MatrixTransform. Implementation and tests use C#; SDK/settings-only migration remains unchanged.

## Declaration comparison

The selected fourteen types have matching declared symbol contracts under the saved [C# probe](SurfaceAudit.cs). The comparison includes accessible methods, fields, properties, events, explicit-interface declarations, parameter names, params/default projections, readonly method projections, and nested enumerator methods. Every missing/extra array is empty. The class audit covers thirteen classes with zero class/interface differences, missing or extra accessible methods, or method-contract mismatches.

The target is Microsoft.WindowsDesktop.App.Ref 10.0.13 with .NET 10 framework references. Candidate/reference path lists and SHA-256 hashes identify the inspected artifacts. Run the probe with the framework reference directory, candidate-path list and reference-path list. The audit reads metadata without executing either implementation. Custom attributes beyond the listed projections, recursive nullable annotations, physical assembly identity and complete behavior are excluded. Converter discovery attributes have focused behavioral coverage.

## Linux checks

The strict integrated net10.0 build passes with zero warnings/errors on SDK 11.0.100-rc.2.26504.105. Four new class selections pass 21 tests: five transform markup, six bitmap cache, four geometry/guideline and six drawing collection cases. Broader transform and geometry selections pass 23 and 40 tests respectively. These selections overlap; they are not additive unique test counts. Text receipts preserve the commands' summaries.

Cases cover culture and conversion contexts, scalar serialization eligibility, frozen/animated transforms, exact cache tokens, unvalidated double values, nullable drawing resources, bounds visibility, child mutations, independent default collections, Freezable copies/freeze, duplicate ownership, versioned enumeration and array validation.

Reproduce the build with `dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore -v:q`. Run the built test DLL with `--treenode-filter '/*/*/CLASS/*' --progress off --no-ansi`, replacing CLASS with TransformMarkupParityTests, BitmapCacheTests, GeometryDrawingGuidelineSetTests or DrawingCollectionTests. The broader selections use `*Transform*` and `*Geometry*` as CLASS. Use distinct results directories for concurrent test processes.

## Limits and implementation lessons

Only MatrixTransform can produce scalar matrix markup, and only when CanFreeze succeeds. Structured transforms preserve their full object type names. Cache modes deliberately have no scalar serializer output; contextless converter formatting does not roundtrip. Preserve these rules instead of making conversion more permissive.

Guideline defaults use a shared frozen prototype with separate per-owner/per-axis mutable values. Keep that prototype initialized before dependency-property registration. WPF collection setters remain writable and explicit implementation parameter names remain canonical; narrow analyzer suppressions explain those conflicts. Ordinary style diagnostics are corrected.

Drawing bounds check brush presence, including transparent brushes, before delegating to existing geometry bounds. Geometric approximation limits remain inherited. Native bitmap caching, visual cache attachment, DrawingContext playback, compositor callbacks and renderer guideline application are not implemented by these resource additions. Complete WPF API parity, arbitrary prebuilt-library binding, macOS execution and native equivalence remain separate work. Historical inventory totals are unchanged.

See [resource contracts](../../media-resource-contracts.md) and the [worklist](../../api-parity-worklist.md). Local feature commits are `92b6ffc0`, `fc01cefd`, `df7d4759` and `973bb909`. Each section was published separately through the GitHub app with matching local/published tree hashes and an expected-head lease. Remote commit IDs differ because app publication preserves the remote parent history.
