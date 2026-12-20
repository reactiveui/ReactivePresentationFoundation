// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace System.Windows.Markup;

#nullable disable

/// <summary>Represents an RFC 3066 language tag for use in XML markup.</summary>
[TypeConverter(typeof(XmlLanguageConverter))]
[SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF type is not sealed.")]
public class XmlLanguage
{
    /// <summary>Caches the unique instance for each normalized tag.</summary>
    private static readonly ConcurrentDictionary<string, XmlLanguage> _cache = new(StringComparer.Ordinal);

    /// <summary>Stores the equivalent culture failure format.</summary>
    private static readonly CompositeFormat _equivalentCultureFailureFormat = CompositeFormat.Parse("There is no registered CultureInfo with the IetfLanguageTag '{0}'.");

    /// <summary>Stores the specific culture failure format.</summary>
    private static readonly CompositeFormat _specificCultureFailureFormat = CompositeFormat.Parse("Cannot find non-neutral culture related to '{0}'.");

    /// <summary>Stores the malformed language failure format.</summary>
    private static readonly CompositeFormat _malformedFormat = CompositeFormat.Parse("'{0}' language tag must be empty or must conform to grammar defined in IETF RFC 3066.");

    /// <summary>Stores the normalized language tag.</summary>
    private readonly string _lowerCaseTag;

    /// <summary>Caches the equivalent culture.</summary>
    private CultureInfo _equivalentCulture;

    /// <summary>Caches the specific culture.</summary>
    private CultureInfo _specificCulture;

    /// <summary>Caches the longest registered prefix culture.</summary>
    private CultureInfo _compatibleCulture;

    /// <summary>Records a failed equivalent lookup until an equivalent culture becomes available.</summary>
    private bool _equivalentCultureFailed;

    /// <summary>Initializes a new instance of the <see cref="XmlLanguage"/> class.</summary>
    /// <param name="lowercase">The normalized tag.</param>
    private XmlLanguage(string lowercase) => _lowerCaseTag = lowercase;

    /// <summary>Gets the language corresponding to the empty string.</summary>
    public static XmlLanguage Empty => GetLanguage(string.Empty);

    /// <summary>Gets the normalized RFC 3066 language tag.</summary>
    public string IetfLanguageTag => _lowerCaseTag;

    /// <summary>Gets the cached language for an RFC 3066 language tag.</summary>
    /// <param name="ietfLanguageTag">An empty string or a well-formed RFC 3066 tag.</param>
    /// <returns>The unique language instance for the normalized tag.</returns>
    public static XmlLanguage GetLanguage(string ietfLanguageTag)
    {
        ArgumentNullException.ThrowIfNull(ietfLanguageTag);
        const int maximumAscii = 127;
        foreach (var character in ietfLanguageTag)
        {
            if (character > maximumAscii)
            {
                throw Malformed(ietfLanguageTag);
            }
        }

        var lowercase = ietfLanguageTag.ToLowerInvariant();
        if (_cache.TryGetValue(lowercase, out var language))
        {
            return language;
        }

        Validate(lowercase);
        return _cache.GetOrAdd(lowercase, static tag => new XmlLanguage(tag));
    }

    /// <summary>Returns the normalized RFC 3066 language tag.</summary>
    /// <returns>The normalized language tag.</returns>
    public override string ToString() => IetfLanguageTag;

    /// <summary>Gets the registered culture corresponding to this language.</summary>
    /// <returns>The equivalent read-only culture.</returns>
    public CultureInfo GetEquivalentCulture()
    {
        if (_equivalentCulture is null)
        {
            var tag = string.Equals(_lowerCaseTag, "und", StringComparison.Ordinal) ? string.Empty : _lowerCaseTag;
            _equivalentCulture = ResolveCulture(tag, createSpecific: false, tag);
        }

        return _equivalentCulture;
    }

    /// <summary>Gets the most closely related registered culture that is not neutral.</summary>
    /// <returns>A related specific culture, or the invariant culture for an empty or undetermined language.</returns>
    public CultureInfo GetSpecificCulture()
    {
        if (_specificCulture is not null)
        {
            return _specificCulture;
        }

        if (_lowerCaseTag.Length == 0 || string.Equals(_lowerCaseTag, "und", StringComparison.Ordinal))
        {
            _specificCulture = GetEquivalentCulture();
        }
        else
        {
            var culture = GetCompatibleCulture();
            if (culture.IetfLanguageTag.Length == 0)
            {
                throw SpecificCultureFailure();
            }

            if (!culture.IsNeutralCulture)
            {
                _specificCulture = culture;
            }
            else
            {
                _specificCulture = ResolveCulture(culture.Name, createSpecific: true, _lowerCaseTag);
            }
        }

        return _specificCulture;
    }

    /// <summary>Finds the culture for the longest registered prefix.</summary>
    /// <returns>The compatible culture.</returns>
    internal CultureInfo GetCompatibleCulture()
    {
        if (_compatibleCulture is null)
        {
            if (!TryGetEquivalentCulture(out var culture))
            {
                var tag = _lowerCaseTag;
                do
                {
                    var separator = tag.LastIndexOf('-');
                    tag = separator < 0 ? string.Empty : tag[..separator];
                    try
                    {
                        culture = CultureInfo.GetCultureInfoByIetfLanguageTag(tag);
                    }
                    catch (ArgumentException)
                    {
                        // Continue with the next shorter prefix.
                    }
                }
                while (culture is null);
            }

            _compatibleCulture = culture;
        }

        return _compatibleCulture;
    }

    /// <summary>Validates a normalized language tag.</summary>
    /// <param name="tag">The normalized tag.</param>
    private static void Validate(string tag)
    {
        if (tag.Length == 0)
        {
            return;
        }

        var subtags = tag.Split('-');
        for (var index = 0; index < subtags.Length; index++)
        {
            ValidateSubtag(tag, subtags[index], index == 0);
        }
    }

    /// <summary>Validates one primary or subsequent subtag.</summary>
    /// <param name="tag">The complete tag.</param>
    /// <param name="subtag">The subtag to validate.</param>
    /// <param name="primary">Whether this is the primary subtag.</param>
    private static void ValidateSubtag(string tag, string subtag, bool primary)
    {
        const int maximumSubtagLength = 8;
        if (subtag.Length is 0 or > maximumSubtagLength)
        {
            throw Malformed(tag);
        }

        foreach (var character in subtag)
        {
            var letter = character is >= 'a' and <= 'z';
            var digit = character is >= '0' and <= '9';
            if (!letter && (primary || !digit))
            {
                throw Malformed(tag);
            }
        }
    }

    /// <summary>Creates the canonical malformed language exception.</summary>
    /// <param name="ietfLanguageTag">The invalid tag.</param>
    /// <returns>The parse exception.</returns>
    private static ArgumentException Malformed(string ietfLanguageTag) => new(
        string.Format(CultureInfo.CurrentCulture, _malformedFormat, ietfLanguageTag),
        nameof(ietfLanguageTag));

    /// <summary>Resolves a registered culture and translates platform argument failures.</summary>
    /// <param name="tag">The culture name or language tag to resolve.</param>
    /// <param name="createSpecific">Whether to map a neutral culture name to a specific culture first.</param>
    /// <param name="failureTag">The language tag to include in a failure message.</param>
    /// <returns>The resolved read-only culture.</returns>
    private CultureInfo ResolveCulture(string tag, bool createSpecific, string failureTag)
    {
        try
        {
            if (createSpecific)
            {
                tag = CultureInfo.CreateSpecificCulture(tag).IetfLanguageTag;
            }

            return CultureInfo.GetCultureInfoByIetfLanguageTag(tag);
        }
        catch (ArgumentException error)
        {
            throw createSpecific ? SpecificCultureFailure(error) : EquivalentCultureFailure(failureTag, error);
        }
    }

    /// <summary>Records an equivalent lookup failure and creates its culture exception.</summary>
    /// <param name="tag">The normalized equivalent language tag.</param>
    /// <param name="inner">The underlying culture failure.</param>
    /// <returns>The culture exception.</returns>
    private InvalidOperationException EquivalentCultureFailure(string tag, ArgumentException inner)
    {
        _equivalentCultureFailed = true;
        return new(string.Format(CultureInfo.CurrentCulture, _equivalentCultureFailureFormat, tag), inner);
    }

    /// <summary>Creates the canonical specific culture exception.</summary>
    /// <param name="inner">The underlying culture failure, or null for a missing related culture.</param>
    /// <returns>The culture exception.</returns>
    private InvalidOperationException SpecificCultureFailure(Exception inner = null) => new(string.Format(CultureInfo.CurrentCulture, _specificCultureFailureFormat, _lowerCaseTag), inner);

    /// <summary>Tries the equivalent culture once before compatible-prefix resolution.</summary>
    /// <param name="culture">The cached equivalent culture, or null when unavailable.</param>
    /// <returns>Whether an equivalent culture is available.</returns>
    private bool TryGetEquivalentCulture(out CultureInfo culture)
    {
        if (_equivalentCulture is null && !_equivalentCultureFailed)
        {
            try
            {
                _ = GetEquivalentCulture();
            }
            catch (InvalidOperationException)
            {
                // A failed equivalent lookup falls back to shorter registered prefixes.
            }
        }

        culture = _equivalentCulture;
        return culture is not null;
    }
}
