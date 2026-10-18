# Text run typography properties

`System.Windows.Media.TextFormatting.TextRunTypographyProperties` is an abstract contract through which a derived class supplies typography choices for a text run. The PresentationCore addition supplies its complete public/protected surface and typed internal feature-cache representation. Actual-product behavior, exact public metadata, a 107-check genuine-reference consumer replay and whole new-file executable coverage passed. The [dated dossier](validation/text-run-typography-properties-2026-10-18/README.md) records the executed cohort and its limits.

A concrete subclass must override all 43 getter-only properties. The base class has a protected parameterless constructor and the protected, nonvirtual `void OnPropertiesChanged()` hook; it cannot be instantiated directly. It declares no `Equals`, `GetHashCode` or equality-operator overrides. Object equality and hashing remain inherited identity behavior.

The 32 Boolean properties describe ligatures, alternates, kerning, capital spacing, case-sensitive forms, twenty stylistic sets, slashed zero, mathematical Greek and East Asian expert forms. Four integer properties select `StandardSwashes`, `ContextualSwashes`, `StylisticAlternates` and `AnnotationAlternates`. Seven enum properties select `Variants`, `Capitals`, `Fraction`, `NumeralStyle`, `NumeralAlignment`, `EastAsianWidths` and `EastAsianLanguage`, using the existing `System.Windows` font enums. These are choices supplied by the subclass, not defaults assigned by this base class.

A mutable subclass can call the protected hook after changing its own storage. This deliberately abstract example implements only one property and leaves the other 42 abstract, so it is a base for a further subclass rather than an instantiable configuration:

```csharp
using System.Windows.Media.TextFormatting;

public abstract class MutableKerningTypography : TextRunTypographyProperties
{
    private bool _kerning = true;

    public override bool Kerning => _kerning;

    public void SetKerning(bool value)
    {
        _kerning = value;
        OnPropertiesChanged();
    }
}
```

The canonical hook unconditionally clears the internal cached feature array, including on repeated calls. It does not raise a public change event, read the abstract getters, validate choices or schedule layout. Construction also does not evaluate the getters. The base class imposes no integer range checks or enum-value normalization on values returned by a subclass; exceptions or other behavior of those getters belong to that subclass.

The cache is internal and typed as `DWriteFontFeature[]`; it starts null, retains array identity when assigned and is reset to null by the hook. Its supporting internal struct has two mutable fields, a feature tag and a UInt32 parameter. The complete feature-tag enum has 79 named Int32 constants. These details expose no public cache API and establish no feature-production pipeline. The internal types are owned by PresentationCore here, rather than genuine DirectWriteForwarder; the C# enum also omits the genuine C++/CLI enum's `BeforeFieldInit` flag. Exact private metadata parity is unclaimed.

This addition supplies no font-feature production, text shaping, measurement, rendering or native DirectWrite bridge. A feature choice does not establish font support or that any formatter consumes it. Completing this prerequisite also does not complete `TextRunProperties` or the text-formatting engine. The descriptions above come from pinned WPF source and retained genuine public metadata; they are not observations from running Windows WPF.
