# Managed animation follow-up — 21 October 2026

This section adds 29 public WPF types: the point and color animation cores, point path animation, point/color key-frame resources and timelines, and object/string discrete resources and timelines. The comparison cohort also includes the repaired DoubleAnimationUsingKeyFrames, for 30 types. SDK/settings-only migration remains unchanged. All product and test additions are C#; these mathematical/resource operations require no native platform bridge.

## Declaration evidence

The reference is Microsoft.WindowsDesktop.App.Ref 10.0.13. The metadata-only WpfExtensibilityAudit compares class/interface contracts and accessible method declarations/slots. The supplemental [C# probe](SurfaceAudit.cs) compares declared accessible fields, properties and events, including accessors and virtual/sealed shapes. Reports are restricted to the selected cohort. Empty mismatch files mean no findings in that comparison, rather than universal WPF compatibility.

The probe takes three arguments: the .NET framework-reference directory, a candidate assembly-path list and a WindowsDesktop reference-path list. The candidate assemblies are PresentationCore, WindowsBase, System.Xaml and PresentationFramework. The reference set contains 50 assemblies. [Assembly hashes](audited-assemblies.sha256) identify the evaluated candidate outputs.

The 30 selected class/interface contracts match. There are zero missing accessible method declarations, zero method-contract mismatches and zero declared accessible field/property/event differences in the saved reports.

Custom attributes, nullable annotations, physical assembly identity/forwarding, arbitrary prebuilt WPF binding and full behavioral equivalence are outside this comparison. The historical inventory counts are unchanged; these reports do not certify complete API parity.

## Behavior and validation

Strict integrated net10.0 production/test compilation is performed on Linux with .NET SDK 11.0.100-rc.2.26504.105. Ordinary analyzer findings are corrected. Narrow inherited parameter-name suppressions retain canonical WPF frozen-copy hooks.

Focused tests cover endpoint modes, scRGB arithmetic, easing, repetitions, transformed path sampling, discrete/null values, collection ownership, cloning/freezing, foreign-thread affinity, absolute/percentage/uniform/paced timing, stable duplicate ordering, cache invalidation and custom interpolation. Integer tick division and exact-boundary dispatch have shared double/point regression tests. A full solution test run and macOS verification are not included.

The final `*Animation*` selection passes 93 tests, the `*KeyFrame*` selection passes 60, and AnimationFoundationTests separately passes 17. The selections overlap; these counts must not be summed as unique tests. The integrated build reports zero warnings and zero errors.

The behavior follows the existing managed clock/Freezable implementation and WPF's [AnimatedTypeHelpers](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AnimatedTypeHelpers.cs) and generated key-frame timelines. Object pacing assigns every transition distance one; string pacing assigns equal values distance zero; point pacing uses Euclidean distance; color pacing sums absolute scRGB channel differences. Color values retain nonfinite channels.

Remaining work includes other numeric/geometry/3D animation families, wider timing integration and the substantial framework/native API debt tracked in the [worklist](../../api-parity-worklist.md). No arbitrary WPF application or precompiled library compatibility claim follows from this bounded delivery.
