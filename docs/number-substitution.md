# Number substitution

`System.Windows.Media.NumberSubstitution` holds a mutable number-culture policy and substitution method. PresentationCore supplies its attached dependency properties; the supporting browsability attributes are real canonical WindowsBase definitions. The [original dossier](validation/number-substitution-2026-10-18/README.md) retains actual-product behavior, 128 genuine-reference consumer checks, whole-file coverage and nine foundation-owner raw metadata differences for its frozen actor. The later [foundation candidate](foundation-ownership.md) closes all nine differences: its complete NumberSubstitution raw contract equals the pinned genuine contract, with 631 leaf and 301 cardinality mutations rejected. Strict four-TFM builds, the fresh eight-package graph, all 16 runtimes and all 16 SDK evaluations pass; actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. The complete 22-package native release, Windows execution and full WPF parity remain pending.

Repository project-based consumers use the separate [project runtime identity repair](project-runtime-identity.md) when the SDK emits missing or zero runtime versions for a project whose filename differs from its assembly identity. Its original correction restored 8/8 NumberSubstitution tests and 6/6 browsability tests without changing that actor's nine raw metadata differences. The subsequent foundation candidate changes physical ownership and supplies the new exact raw-contract result.

For direct NumberSubstitution use, reference `RPF.PresentationCore` at the matching package version. The foundation candidate makes Facade dependency-only through the legacy shim, which depends on canonical WindowsBase and PresentationFramework. The old six-package facade-only CS0234 result belongs to the original actor and does not describe this new graph. The [foundation dossier](validation/foundation-ownership-2026-10-18/README.md) records the fresh `0.0.0-preview.2669` eight-ID feed and 16 positive build/reference/deps/publish inventories plus four expected canonical-only PF negatives. Those inventories cover CanonicalOnly, LegacyOnly, FacadeOnly and CompatibilityOnly across .NET 8–11; fresh package runtime and SDK evaluation checks pass.

The parameterless constructor initializes `CultureSource` to `NumberCultureSource.Text`, `CultureOverride` to `null`, and `Substitution` to `NumberSubstitutionMethod.AsCulture`. The other constructor takes three required parameters with these exact names and order:

```csharp
using System.Globalization;
using System.Windows.Media;

var policy = new NumberSubstitution(
    source: NumberCultureSource.Override,
    cultureOverride: CultureInfo.GetCultureInfo("ar-SA"),
    substitution: NumberSubstitutionMethod.NativeNational);
```

`NumberCultureSource` supplies `Text = 0`, `User = 1` and `Override = 2`. These describe taking the number culture from the text, the current thread, or `CultureOverride`. Under the canonical policy, a null override denotes US English when the source is `Override`; the override is ignored for other sources. `NumberSubstitutionMethod` supplies `AsCulture = 0`, `Context = 1`, `European = 2`, `NativeNational = 3` and `Traditional = 4`. These are policy values; storing them does not render or transform digits.

All three CLR properties are mutable. Constructor validation intentionally differs from setter validation:

| Entry point | Validation |
| --- | --- |
| Three-argument constructor | Validates `cultureOverride`; stores arbitrary enum integers for `source` and `substitution`. |
| `CultureSource` setter | Accepts 0 through 2; otherwise throws `InvalidEnumArgumentException` with argument name `CultureSource`. |
| `Substitution` setter | Accepts 0 through 4; otherwise throws `InvalidEnumArgumentException` with argument name `Substitution`. |
| `CultureOverride` setter | Accepts null and specific cultures; rejects neutral and invariant cultures with `ArgumentException` and no parameter name. |

Failed setters preserve the previous value. Culture validation first accepts null, then checks `IsNeutralCulture`, then compares against `CultureInfo.InvariantCulture` through the supplied culture's `Equals` method. It does not require reference identity with the invariant singleton. `CultureOverride` carries `CultureInfoIetfLanguageTagConverter` metadata. Rejected CLR cultures use the canonical English `SpecificNumberCultureRequired` diagnostic text; localized diagnostic parity is unclaimed.

The static readonly fields `CultureSourceProperty`, `CultureOverrideProperty` and `SubstitutionProperty` identify three attached dependency properties. Use `SetCultureSource(DependencyObject target, NumberCultureSource value)` and `GetCultureSource(DependencyObject target)`, with corresponding `SetCultureOverride`/`GetCultureOverride` and `SetSubstitution`/`GetSubstitution` methods. Every accessor rejects a null `target` with `ArgumentNullException` before accessing the property engine. The attached values belong to each target, independently of any `NumberSubstitution` instance's CLR fields:

```csharp
var target = new System.Windows.DependencyObject();
NumberSubstitution.SetCultureSource(target, NumberCultureSource.Override);
NumberSubstitution.SetCultureOverride(target, CultureInfo.GetCultureInfo("ar-SA"));
NumberSubstitution.SetSubstitution(target, NumberSubstitutionMethod.NativeNational);
var method = NumberSubstitution.GetSubstitution(target);
```

The enum attached properties are registered without explicit metadata or enum-validation callbacks. Their type defaults are `Text` and `AsCulture`, and their setters accept undefined enum integers. Only `CultureOverrideProperty` supplies the culture-validation callback; its default is null, and invalid culture values are rejected by the dependency-property engine. The three getters carry `AttachedPropertyBrowsableForType(typeof(DependencyObject))`; `GetCultureOverride` also carries the culture converter attribute.

`Equals(object obj)` compares source, substitution and culture structurally, accepting derived `NumberSubstitution` instances. A present culture is compared through its `Equals`; its `GetHashCode` participates in hashing. Hash accumulation uses unchecked Int32 arithmetic: multiply source by 101 and add substitution; if culture is present, multiply that result by 101 and add the culture hash. Scramble with `unchecked((uint)(314159269 * hash)) % 1000000007`. Mutating a policy can change its equality and hash, so avoid changing it while it is a dictionary key.

`AttachedPropertyBrowsableAttribute` is an abstract attribute with a protected parameterless constructor and an internal browsability contract. The sealed `AttachedPropertyBrowsableForTypeAttribute(Type targetType)` rejects null, exposes `TargetType`, returns itself from `TypeId`, and compares/hashes by target type. Its method-only usage allows multiple attributes. Internally it combines instances of its own type with OR semantics, validates both `d` and `dp` before consulting its cache, and caches successful and unsuccessful `DependencyObjectType` conversions. A successful match includes subclasses. A plain interface or unrelated non-dependency-object type produces no match under the actual conversion algorithm, despite the canonical introductory comment mentioning interfaces. This section supplies that attribute contract; complete designer discovery behavior requires separate integration evidence.

The original frozen actor physically owned `DependencyObject` and `DependencyProperty` in RPF.WindowsBase, causing differences at six accessor target types and three dependency-property field types. In the foundation candidate those are real canonical WindowsBase definitions alongside the browsability attributes. Its exact NumberSubstitution raw-contract equality supersedes that bounded owner mismatch for the new actor only; it establishes no rendering, formatter integration or full-WPF metadata parity.

This bounded addition supplies policy storage, validation, attached-property access, equality, hashing and supporting attribute behavior. It supplies no text measurement, digit substitution engine, shaping, native text rendering or formatter integration. The genuine-reference caller executes against the RPF candidate; Windows WPF runtime behavior and whole-WPF parity are unclaimed.
