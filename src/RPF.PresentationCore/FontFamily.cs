// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Identifies a font family by its source name.</summary>
[System.ComponentModel.TypeConverter(typeof(FontFamilyConverter))]
[System.Windows.Markup.ValueSerializer(typeof(FontFamilyValueSerializer))]
public class FontFamily
{
    /// <summary>The shared empty map collection for named physical families.</summary>
    private static readonly FontFamilyMapCollection EmptyFamilyMaps = new();

    /// <summary>The source family name.</summary>
    private readonly string _source;

    /// <summary>The optional base URI.</summary>
    private readonly Uri _baseUri;

    /// <summary>The composite font family maps, or the empty read-only named-family collection.</summary>
    private readonly FontFamilyMapCollection _familyMaps;

    /// <summary>The mutable names of an anonymous family.</summary>
    private readonly LanguageSpecificStringDictionary _familyNames;

    /// <summary>The mutable typefaces of an anonymous family.</summary>
    private readonly FamilyTypefaceCollection _familyTypefaces;

    /// <summary>The resolved names of a supported physical family.</summary>
    private Dictionary<XmlLanguage, string> _physicalNames;

    /// <summary>Initializes a new instance of the <see cref="FontFamily"/> class as an anonymous font family.</summary>
    public FontFamily()
    {
        _familyMaps = new(new object());
        _familyNames = new(new Dictionary<XmlLanguage, string>());
        _familyTypefaces = new();
    }

    /// <summary>Initializes a new instance of the <see cref = "FontFamily"/> class.</summary>
    /// <param name = "familyName">The familyName value.</param>
    public FontFamily(string familyName)
        : this(null, familyName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFamily"/> class with a base URI.</summary>
    /// <param name="baseUri">The optional base URI for relative font references.</param>
    /// <param name="familyName">The family source name.</param>
    public FontFamily(Uri baseUri, string familyName)
    {
        ArgumentNullException.ThrowIfNull(familyName);
        if (baseUri?.IsAbsoluteUri == false)
        {
            throw new ArgumentException("URI must be absolute.", nameof(baseUri));
        }

        _baseUri = baseUri;
        _source = familyName;
    }

    /// <summary>Gets the base URI used to resolve relative font references.</summary>
    public Uri BaseUri => _baseUri;

    /// <summary>Gets the font family maps.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Content)]
    public FontFamilyMapCollection FamilyMaps => _familyMaps ?? EmptyFamilyMaps;

    /// <summary>Gets the family names indexed by language.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Content)]
    [SuppressMessage("Style", "SST1443", Justification = "The accessor keeps WPF's anonymous and physical-family paths together.")]
    public LanguageSpecificStringDictionary FamilyNames
    {
        get
        {
            if (_familyNames is not null)
            {
                return _familyNames;
            }

            if (_physicalNames is null)
            {
                var names = Fonts.ResolvePhysicalFamilyNames(Source, BaseUri);
                var localized = new Dictionary<XmlLanguage, string>();
                foreach (var entry in names)
                {
                    _ = localized.TryAdd(XmlLanguage.GetLanguage(entry.Key.Name), entry.Value);
                }

                _physicalNames = localized;
            }

            return new(_physicalNames);
        }
    }

    /// <summary>Gets the typeface definitions of an anonymous family.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Content)]
    public FamilyTypefaceCollection FamilyTypefaces => _familyTypefaces
        ?? throw new NotSupportedException("Named-family typeface definitions are not yet supported.");

    /// <summary>Gets the family source name.</summary>
    public string Source => _source;

    /// <summary>Gets the typefaces in the font family.</summary>
    /// <returns>The family typefaces.</returns>
#pragma warning disable CS3021 // Preserve WPF's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public ICollection<Typeface> GetTypefaces() => Source is null
        ? new CompositeTypefaceCollection(new FontFamily(), _familyTypefaces)
        : Fonts.ResolvePhysicalTypefaces(this);
#pragma warning restore CS3021

    /// <inheritdoc/>
    /// <param name="o">The object to compare.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names this public parameter o.")]
    [SuppressMessage("Naming", "SST1318", Justification = "WPF names this public parameter o.")]
    public override bool Equals(object o) => Source is null
        ? ReferenceEquals(this, o)
        : o is FontFamily family && FontFamilyIdentity.Equals(Source, BaseUri, family.Source ?? string.Empty, family.BaseUri);

    /// <inheritdoc/>
    [SuppressMessage("Correctness", "SST2481", Justification = "WPF hashes anonymous families by object identity, including its asymmetric comparison with empty named families.")]
    public override int GetHashCode() => Source is null ? base.GetHashCode() : FontFamilyIdentity.GetHashCode(Source, BaseUri);

    /// <inheritdoc/>
    public override string ToString() => Source ?? string.Empty;
}
