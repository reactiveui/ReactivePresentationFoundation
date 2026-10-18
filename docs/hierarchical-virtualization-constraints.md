# Hierarchical virtualization constraints

`System.Windows.Controls.HierarchicalVirtualizationConstraints` is a mutable struct in `PresentationFramework` holding a cache length, its unit and a viewport. Its three public properties have getters only.

```csharp
using System.Windows;
using System.Windows.Controls;

var constraints = new HierarchicalVirtualizationConstraints(
    new VirtualizationCacheLength(1, 3),
    VirtualizationCacheLengthUnit.Item,
    new Rect(0, 0, 640, 480));
```

The constructor parameters are `cacheLength`, `cacheLengthUnit` and `viewport`. It stores them without extra validation or normalization, including undefined unit values. Component constructors remain responsible for their own validation. `CacheLength`, `CacheLengthUnit` and `Viewport` return stored copies; changing a returned `Rect` does not change the constraints. Construct a replacement value to change public components. A default value has zero cache lengths, `Pixel` units and a zero viewport. See [virtualization cache lengths](virtualization-cache-length.md).

## Equality compatibility caveat

The preserved WPF 10.0.13 `==` expression compares caches and units, then compares the second viewport with itself:

```csharp
constraints2.Viewport == constraints2.Viewport
```

`!=` compares actual operands' viewports. Both `Equals` overloads follow `==`; boxed equality returns false for null or another type. The struct has no `IEquatable<HierarchicalVirtualizationConstraints>` interface.

With matching caches and units, differing finite viewports can produce both `== true` and `!= true` in either order. Finite-to-NaN equality is false, NaN-to-finite equality is true, and NaN-to-NaN equality is false; inequality is true in all three cases. These follow the pinned source and were observed again in fresh genuine Microsoft implementation IL execution on Linux (v3043/v3050). No Windows execution is claimed.

Hashing XORs the cache, unit and actual viewport hashes. Values considered equal can therefore have different hashes when viewports differ. Avoid dictionary or set identity in that situation, and do not persist hashes. The historical bounded comparison normalized hash-equality relationships only; it establishes no absolute hash-number compatibility.

Internal mutable `ScrollGeneration` starts at zero and does not affect equality or hashing. Focused tests exercise both accessors through reflection without adding public API.

The [18 October dossier](validation/hierarchical-virtualization-constraints-2026-10-18/README.md) records exact REF/runtime metadata, whole-file coverage of 19/19 lines and 10/10 branches, fresh bounded oracle replay, strict integrated build 3060 and 24 passing integrated cases 3063. The pinned shared archive passed independent extraction review 3073; Publication is recorded in Git history. This value contract establishes no virtualizing panel, realization, layout or rendering integration.
