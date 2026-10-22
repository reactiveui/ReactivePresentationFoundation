# Managed media parity follow-up — 21 October 2026

Environment: Linux, .NET SDK 11.0.100-rc.2.26504.105, net10.0. Product and test additions use C#. Existing SDK/settings migration is unchanged. No new native service is required by these resource and mathematical APIs.

## Easing

Added twelve easing classes (the abstract base and eleven concrete curves) and DoubleAnimation.EasingFunction integration.

- Integrated presentation test build: zero warnings/errors, strict analyzers enabled.
- Easing tests: 13 passed on Linux, covering curve modes, representative values, parameter limits, endpoints, clone/freeze and additive/cumulative interpolation.
- WpfExtensibilityAudit against Microsoft.WindowsDesktop.App.Ref 10.0.13: all twelve classes match class/interface contracts, with no missing accessible declarations or member-contract mismatches. No additional typed clone APIs were invented.

This is declaration and managed behavioral evidence for a bounded cohort, not certification of complete WPF animation or precompiled application compatibility. Native Windows differential execution and macOS execution were not performed. Full solution tests were not run.

## Brush transforms

Added Brush.Transform and RelativeTransform, a cached frozen Transform.Identity, and shader transform composition for linear gradients.

- Presentation and Skia test builds: zero warnings/errors with analyzers enabled.
- Brush resource tests: 3 passed; transform pixel tests: 2 passed; existing linear-gradient raster tests: 11 passed.
- Brush class/interface contract matches the reference, with no missing accessible declarations or member-contract mismatches.
- Tests verify deep copy/freeze/child change propagation, identity caching, offset bounding-box projection and relative-before-absolute composition.

## General transforms

Added GeneralTransformGroup and GeneralTransformCollection; corrected GeneralTransform's interface declaration and abstract Inverse contract.

- Strict product and presentation test builds: zero warnings/errors.
- Four focused tests passed, including nonlinear composition and inverse round-trip tolerance, failure aggregation, collection ownership/deep cloning/freezing, and iterator invalidation.
- All three class/interface contracts match WindowsDesktop10.0.13, with no missing accessible declarations or member-contract mismatches in this cohort.

## Radial gradients

Added RadialGradientBrush and portable elliptical/focal rendering. Shared stop preparation preserves the existing linear-gradient path.

- Strict presentation and Skia builds: zero warnings/errors.
- Resource tests: 3 passed; radial pixel tests: 3 passed; existing linear-gradient pixel tests after refactor: 11 passed.
- RadialGradientBrush class/interface and accessible declarations match reference10.0.13, with no missing declarations or member-contract mismatches.
- Degenerate raster choices and external focal origins lack native WPF comparison; see radial-gradients.md. Normal tested configurations passed on Linux only.

## Double key-frame resources

Added DoubleKeyFrame, DiscreteDoubleKeyFrame, LinearDoubleKeyFrame, SplineDoubleKeyFrame, EasingDoubleKeyFrame and DoubleKeyFrameCollection.

- Strict integrated product and presentation test compilation: zero warnings/errors.
- Five focused resource tests passed.
- All six class/interface contracts match reference10.0.13, with no missing accessible declarations or member-contract mismatches. The collection deliberately retains the canonical nongeneric interfaces and derivability.

## Double key-frame timeline

Added DoubleAnimationUsingKeyFrames with cached time resolution and canonical clone/freeze/markup contracts. Added the missing DoubleKeyFrame interpolation ReadPreamble so short-circuit discrete interpolation enforces resource thread affinity.

- Strict integrated build: zero warnings/errors.
- Timeline tests: 8 passed; expanded resource tests: 6 passed (includes the prior five resource tests).
- Timeline class/interface contract matches reference10.0.13, with no missing accessible declarations or member-contract mismatches. WPF-specific protected override parameter names retain narrowly scoped analyzer suppressions.

## Solid brush serialization follow-up

The absolute transform now participates in SolidColorBrush scalar serialization eligibility. The strict integrated build passed with zero warnings/errors, and the expanded brush resource suite passed all four tests. No public declaration changed.

## DoubleAnimation declaration correction

A supplemental Roslyn metadata check of declared accessible fields, properties and events identified two extra public DoubleAnimation dependency-property identifiers and an extra IsDestinationDefault override. The additive/cumulative identifiers are now private and the property retains canonical inherited declaration ownership and default behavior.

The integrated strict build passed with zero warnings/errors; the expanded easing/identifier suite passed 14 tests. The supplemental check has no remaining field/property/event differences among its currently present media cohort. It excludes custom attributes and nullable annotations; methods and type structure are checked separately by WpfExtensibilityAudit. It is not a whole-product API certification.

## Spline default and assignment correction

A behavioral review of WPF's spline key-frame registration corrected the initial per-owner spline factory assumption: the canonical metadata default is a shared frozen KeySpline. Explicitly assigned mutable splines still copy and freeze as owned children. The CLR property/constructor reject null, while direct dependency-property assignment has no added validator.

The strict integrated build passed with zero warnings/errors. Seven key-frame resource tests and eight timeline tests passed after the correction. The separate existing AnimationFoundationTests suite passed all 17 tests after the DoubleAnimation declaration correction.

## Double path animation

Added DoubleAnimationUsingPath, using managed path-length/tangent sampling and cached cumulative displacement. The strict integrated build passed with zero warnings/errors. Four focused tests passed. The class contract and accessible method declarations match reference10.0.13 without missing declarations or member-contract mismatches.

## Generic Shape layout

Added managed stretching for Path/Line/Polygon/Polyline/custom defining geometries, source-transform composition, unscaled ink measurement and zero-extent axis handling. Rectangle/Ellipse keep their existing specialized layout path, now with canonical Fill defaults. Shape localization and Rectangle radius converter metadata were corrected.

- Strict integrated presentation and Skia builds: zero warnings/errors.
- Shape tests: 27 passed (includes six new layout/metadata checks).
- Rectangle tests: 9 passed; Ellipse tests: 7 passed.
- New Shape stretch raster test: 1 passed; existing geometry raster tests: 11 passed.
- Specialized rectangle/ellipse stretch and stroke-inset behavior, full cap/dash stroke geometry, nonfinite layout extremes and native differential execution remain open.

## Final scoped declaration evidence

This run added 23 class identities. The 33 selected classes also include ten existing types whose declarations or behavior were changed or checked. No whole-product inventory totals were regenerated.

- `class-contracts.json`: all 33 class/interface contracts match the installed WindowsDesktop10.0.13 reference metadata.
- `method-differences.json`: no missing accessible method declarations or member-contract mismatches in the cohort. Generated by the repository's WpfExtensibilityAudit over the four core candidate DLLs and the installed reference pack.
- `fields-properties-events.json`: no missing/extra declared accessible fields, properties or events in the same 33-type cohort. The supplemental Roslyn metadata probe is preserved as `SurfaceAudit.cs`; it reads metadata only and never invokes candidate or WPF methods.
- `audited-assemblies.sha256`: exact candidate artifacts inspected. These are the build artifacts inspected before the final local checkpoint; their hashes identify the evidence independently of later rebuilds.

To reproduce the supplemental probe, use a standalone net11.0 C# console project with implicit usings and references to Microsoft.CodeAnalysis.dll/Microsoft.CodeAnalysis.CSharp.dll from the SDK's Roslyn/bincore directory. Pass the pinned net10.0 framework reference directory, a file listing the four candidate DLL paths, and a file listing the Windows Desktop reference DLL paths. The captured run used Microsoft.NETCore.App.Ref10.0.13 and Microsoft.WindowsDesktop.App.Ref10.0.13.

Both declaration checks exclude full custom-attribute/nullable equivalence, dependency-property runtime metadata, assembly strong-name/version binding, native rendering equivalence and behavioral certification. The focused tests supply bounded managed/raster evidence, not proof that every prebuilt WPF library or arbitrary WPF application runs unchanged. Only Linux was exercised. The implementation changes are C#; no new native functionality was required. All checkpoints are local, with no push/pull or authentication attempt.


## Specialized Rectangle/Ellipse follow-up

The next local section addresses the specialized layout gap recorded in the generic layout checkpoint. Rectangle and Ellipse now cache stroke-inset bounds, construct fitting/covering squares for the uniform modes, preserve identity geometry transforms and unscaled corner radii, and measure their natural stroke footprint. Cover measurement resolves unbounded axes to finite square constraints.

- Strict integrated presentation and Skia builds: zero warnings/errors.
- Shape suite: 40 passed, including 13 new specialized cases and the prior 27 checks.
- Existing Rectangle/Ellipse suites: 9 and 7 passed.
- Shape raster suite: 3 passed, including inside-outline checks for both specialized shapes.
- Existing geometry raster suite: 11 passed.
- Refreshed class/method and field/property/event reports remain clean for all 33 selected types. Artifact hashes were refreshed after these builds.

Nonfinite/degenerate extremes, native WPF differential execution and wider framework behavior remain outside this evidence. The previously documented normal rectangle/ellipse stretch and stroke-inset gap is addressed by this follow-up; no whole-WPF completion claim is made.
