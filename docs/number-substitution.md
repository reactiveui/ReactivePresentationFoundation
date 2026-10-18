# Number substitution

`System.Windows.Media.NumberSubstitution` holds a mutable number-culture policy and substitution method. The PresentationCore implementation supplies its attached dependency properties; the supporting `System.Windows.AttachedPropertyBrowsableAttribute` and `AttachedPropertyBrowsableForTypeAttribute` are defined directly in canonical WindowsBase. Actual-product behavior, a 128-check genuine-reference consumer replay and whole-file coverage passed. NumberSubstitution's strict raw metadata comparison remains **HOLD/FAIL** for nine existing foundation-owner differences; both attribute contracts pass exact raw comparison. The [dated dossier](validation/number-substitution-2026-10-18/README.md) records these distinct results and source-only evidence retention.

Repository project-based consumers use the separate [project runtime identity repair](project-runtime-identity.md) when the SDK emits missing or zero runtime versions for a project whose filename differs from its assembly identity. After that repair regenerated their dependency files, the existing main-project filters passed 8/8 NumberSubstitution tests and 6/6 browsability tests. This later build-policy correction is separate from the frozen v2425 actor and its original behavior, coverage and metadata evidence; it leaves the nine-owner strict metadata failure unchanged.

Consumers referencing only `RPF.WindowsBase.Facade` must add an explicit `RPF.PresentationCore` reference at the matching package version to use NumberSubstitution, `System.Windows.UIElement` or other PresentationCore APIs. The facade previously exposed PresentationCore transitively; its dependency graph now contains the foundation and System.Xaml without PresentationCore. `RPF.Wpf.Compatibility` explicitly references both, and the portable RPF SDK supplies the application graph. Fresh ordinary NuGet consumers verified this dependency change on net8.0, net9.0, net10.0 and net11.0: facade-only UIElement use fails with CS0234, while adding PresentationCore succeeds. Facade-only, PresentationCore-only and Compatibility-only runtime probes all pass on those four TFMs, including Compatibility's separate host context. This evidence covers six packages; installed `RPF.Sdk` consumption, other PresentationFramework TFMs and Windows runtime behavior are untested here.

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

The actual candidate's `DependencyObject` and `DependencyProperty` remain physically owned by `RPF.WindowsBase`. That existing ownership differs from genuine WindowsBase at the six accessor target types and three dependency-property field types. The three getter attributes are canonically owned by WindowsBase, and their `TargetType` resolves to the actual candidate dependency-object type. Passing behavior and this bounded ownership diagnosis do not establish exact NumberSubstitution metadata parity.

This bounded addition supplies policy storage, validation, attached-property access, equality, hashing and supporting attribute behavior. It supplies no text measurement, digit substitution engine, shaping, native text rendering or formatter integration. The genuine-reference caller executes against the RPF candidate; Windows WPF runtime behavior and whole-WPF parity are unclaimed.
