# Geometry hit-test results

> **Status:** The passive managed `GeometryHitTestResult` carrier is bounded accepted from exact successor-validation base `ac35b3e6b0ae8e1a242b8ece4bb033e7770b6874`. The complete technical matrix ran on predecessor `421dd8b83bdb28a09133781ee5dcf46c3522e36d`; successor admission preserved all 24 non-navigation postimages and reconstructed the single overlapping navigation file without deleting current content.

`System.Windows.Media.GeometryHitTestResult` is the `PresentationCore.dll` result carrier for a two-dimensional geometry hit. It retains a `Visual` reference and an `IntersectionDetail` value:

```csharp
using System.Windows.Media;

Visual visual = new DrawingVisual();
var result = new GeometryHitTestResult(visual, IntersectionDetail.Intersects);

Console.WriteLine(ReferenceEquals(visual, result.VisualHit)); // True
Console.WriteLine(result.IntersectionDetail);                 // Intersects
```

## Stored values

The constructor stores both inputs directly. `IntersectionDetail` returns the exact enum bit pattern supplied by the caller, including undefined values and the full signed `Int32` range. The strongly typed `VisualHit` property and the inherited `HitTestResult.VisualHit` property expose the same retained object reference.

The WPF contract is nullable-oblivious. At runtime, passing a null visual does not throw in the constructor; both property views return the retained null. This describes compatibility behavior rather than recommended application input.

The carrier is public, concrete, unsealed, and nongeneric. It derives directly from `HitTestResult`, implements no interfaces, and declares one public constructor plus two getter-only properties. Its selected WPF 10.0.13 runtime shape contains one mutable private `IntersectionDetail` field. The `VisualHit` getter hides the base property with the narrower `Visual` return type; it does not override it.

## Base construction seam

Canonical WPF construction passes the visual to an internal `HitTestResult(DependencyObject visualHit)` constructor. The implementation slice adds that internal nullable-oblivious overload and retains the repository's existing internal parameterless constructor for current result types. The overload initializes the existing base storage and introduces no public or protected `HitTestResult` member.

## Validation

The exact-421 technical admission records strict zero-warning Release owner and focused-project builds for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. All five focused tests pass on every target with no skip. They cover canonical and undefined enum values, object identity through both property views, direct and reflected null construction, both internal base-constructor paths, exact selected type/member/field/nullability metadata, and zero public/protected base-surface drift.

The two changed product files reach 7/7 executable lines (100%) with no branch points. Official WPF 10.0.13 reference and runtime metadata pass their exact selected comparisons; the pinned WPF source independently agrees with the storage and getter bodies. Four candidate actors pass, the metadata verifier self-test passes 140/140 cases, and the official-reference caller compiles ordinary calls to every selected public row. The accepted package contains one matching `PresentationCore.dll` for each of the four target frameworks.

## Scope

This slice supplies the result carrier and its internal base-construction seam. It does not add geometry traversal, a hit-test producer, rendering behavior, native calls, dispatcher or thread affinity, or Windows runtime execution evidence. Direct carrier construction exercises the complete retained behavior without invoking a WPF hit-testing engine.

The [validation dossier](validation/geometry-hit-test-result-2026-10-19/README.md) records the exact authority, product-path domain, hashes, technical gates, successor composition, replay boundary, and accepted admission.
