// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

#nullable disable

/// <summary>Specifies the culture and digit substitution used to display numbers in text.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "The canonical WPF class supports public derivation.")]
public class NumberSubstitution
{
    /// <summary>Identifies the attached culture source property.</summary>
    public static readonly DependencyProperty CultureSourceProperty = DependencyProperty.RegisterAttached(nameof(CultureSource), typeof(NumberCultureSource), typeof(NumberSubstitution));

    /// <summary>Identifies the attached culture override property.</summary>
    public static readonly DependencyProperty CultureOverrideProperty = DependencyProperty.RegisterAttached(
        nameof(CultureOverride),
        typeof(CultureInfo),
        typeof(NumberSubstitution),
        null,
        IsValidCultureOverrideValue);

    /// <summary>Identifies the attached substitution method property.</summary>
    public static readonly DependencyProperty SubstitutionProperty = DependencyProperty.RegisterAttached(nameof(Substitution), typeof(NumberSubstitutionMethod), typeof(NumberSubstitution));

    /// <summary>Stores the culture selection method.</summary>
    private NumberCultureSource _source;

    /// <summary>Stores the optional specific culture.</summary>
    private CultureInfo _cultureOverride;

    /// <summary>Stores the digit substitution method.</summary>
    private NumberSubstitutionMethod _substitution;

    /// <summary>Initializes a new instance of the <see cref="NumberSubstitution"/> class with default values.</summary>
    public NumberSubstitution()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NumberSubstitution"/> class with explicit values.</summary>
    /// <param name="source">The source of the number culture.</param>
    /// <param name="cultureOverride">The specific culture used when the source is Override.</param>
    /// <param name="substitution">The digit substitution method.</param>
    public NumberSubstitution(NumberCultureSource source, CultureInfo cultureOverride, NumberSubstitutionMethod substitution)
    {
        _source = source;
        _cultureOverride = ThrowIfInvalidCultureOverride(cultureOverride);
        _substitution = substitution;
    }

    /// <summary>Gets or sets the source of the culture used for numbers.</summary>
    public NumberCultureSource CultureSource
    {
        get => _source;
        set
        {
            if ((uint)value > (uint)NumberCultureSource.Override)
            {
                throw new InvalidEnumArgumentException(nameof(CultureSource), (int)value, typeof(NumberCultureSource));
            }

            _source = value;
        }
    }

    /// <summary>Gets or sets the specific culture used when the culture source is Override.</summary>
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo CultureOverride
    {
        get => _cultureOverride;
        set => _cultureOverride = ThrowIfInvalidCultureOverride(value);
    }

    /// <summary>Gets or sets the digit substitution method.</summary>
    public NumberSubstitutionMethod Substitution
    {
        get => _substitution;
        set
        {
            if ((uint)value > (uint)NumberSubstitutionMethod.Traditional)
            {
                throw new InvalidEnumArgumentException(nameof(Substitution), (int)value, typeof(NumberSubstitutionMethod));
            }

            _substitution = value;
        }
    }

    /// <summary>Sets the attached culture source.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="value">The culture source.</param>
    public static void SetCultureSource(DependencyObject target, NumberCultureSource value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CultureSourceProperty, value);
    }

    /// <summary>Gets the attached culture source.</summary>
    /// <param name="target">The target object.</param>
    /// <returns>The culture source.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static NumberCultureSource GetCultureSource(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (NumberCultureSource)target.GetValue(CultureSourceProperty);
    }

    /// <summary>Sets the attached culture override.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="value">The specific culture or null.</param>
    public static void SetCultureOverride(DependencyObject target, CultureInfo value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CultureOverrideProperty, value);
    }

    /// <summary>Gets the attached culture override.</summary>
    /// <param name="target">The target object.</param>
    /// <returns>The specific culture or null.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public static CultureInfo GetCultureOverride(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (CultureInfo)target.GetValue(CultureOverrideProperty);
    }

    /// <summary>Sets the attached substitution method.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="value">The substitution method.</param>
    public static void SetSubstitution(DependencyObject target, NumberSubstitutionMethod value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(SubstitutionProperty, value);
    }

    /// <summary>Gets the attached substitution method.</summary>
    /// <param name="target">The target object.</param>
    /// <returns>The substitution method.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static NumberSubstitutionMethod GetSubstitution(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (NumberSubstitutionMethod)target.GetValue(SubstitutionProperty);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "Preserves WPF's mutable value-based hash contract.")]
    public override int GetHashCode()
    {
        var hash = unchecked(((int)_source * 101) + (int)_substitution);
        if (_cultureOverride is not null)
        {
            hash = unchecked((hash * 101) + _cultureOverride.GetHashCode());
        }

        return (int)(unchecked((uint)(314_159_269 * hash)) % 1_000_000_007U);
    }

    /// <inheritdoc/>
    public override bool Equals(object obj) =>
        obj is NumberSubstitution sub && _source == sub._source && _substitution == sub._substitution &&
        (_cultureOverride is null ? sub._cultureOverride is null : _cultureOverride.Equals(sub._cultureOverride));

    /// <summary>Checks and returns the culture override.</summary>
    /// <param name="culture">The proposed culture.</param>
    /// <returns>The valid culture or null.</returns>
    private static CultureInfo ThrowIfInvalidCultureOverride(CultureInfo culture)
    {
        if (!IsValidCultureOverride(culture))
        {
            throw new ArgumentException("The CultureInfo object used for number substitution must be a specific culture, not a neutral culture or InvariantCulture.");
        }

        return culture;
    }

    /// <summary>Checks whether the culture is null or specific and non-invariant.</summary>
    /// <param name="culture">The proposed culture.</param>
    /// <returns>Whether the culture is valid.</returns>
    private static bool IsValidCultureOverride(CultureInfo culture) =>
        culture is null || !(culture.IsNeutralCulture || culture.Equals(CultureInfo.InvariantCulture));

    /// <summary>Validates a culture supplied by the dependency property engine.</summary>
    /// <param name="value">The culture to validate.</param>
    /// <returns>Whether the culture is valid.</returns>
    private static bool IsValidCultureOverrideValue(object value) => IsValidCultureOverride((CultureInfo)value);
}
