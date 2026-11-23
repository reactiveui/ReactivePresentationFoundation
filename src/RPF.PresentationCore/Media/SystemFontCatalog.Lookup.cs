// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FamilyCollection.cs.
namespace System.Windows.Media;

/// <summary>Family lookup by name.</summary>
internal sealed partial class SystemFontCatalog
{
    /// <summary>The character that separates the words of a family name and a trailing face name.</summary>
    private const char WordSeparator = ' ';

    /// <summary>Finds a family by name, accepting a face name appended to the family name.</summary>
    /// <param name="familyName">The family name, such as "Arial" or "Arial Bold", compared in any localized form without regard to case.</param>
    /// <param name="style">The requested style, replaced by the style of an appended face name.</param>
    /// <param name="weight">The requested weight, replaced by the weight of an appended face name.</param>
    /// <param name="stretch">The requested stretch, replaced by the stretch of an appended face name.</param>
    /// <returns>The match, which is empty when no family has the name.</returns>
    internal SystemFontMatch LookupFamily(string familyName, ref FontStyle style, ref FontWeight weight, ref FontStretch stretch)
    {
        if (string.IsNullOrEmpty(familyName))
        {
            return default;
        }

        var original = familyName.Trim();
        if (_includesComposites && SystemCompositeFont.Find(original) is { } composite)
        {
            return new(null, composite);
        }

        if (_byName.TryGetValue(original, out var family))
        {
            return new(family, null);
        }

        if (FindFileComposite(original) is { } fileComposite)
        {
            return new(null, fileComposite);
        }

        // WPF removes trailing words until a family is found, then reads the removed words as a face name.
        var name = original;
        int separator;
        while ((separator = name.LastIndexOf(WordSeparator)) >= 0)
        {
            name = name[..separator];
            if (!_byName.TryGetValue(name, out family))
            {
                continue;
            }

            if (FindFaceByTrailingName(family, original.AsSpan(name.Length + 1)) is { } face)
            {
                style = face.Style;
                weight = face.Weight;
                stretch = face.Stretch;
            }

            return new(family, null);
        }

        return default;
    }

    /// <summary>Finds the face a trailing name denotes, shortening the name by trailing words until a face matches.</summary>
    /// <param name="family">The family.</param>
    /// <param name="faceName">The words that followed the family name.</param>
    /// <returns>The face, or null when no leading part of the words names a face.</returns>
    private static SystemFontFace? FindFaceByTrailingName(SystemFontFamily family, ReadOnlySpan<char> faceName)
    {
        if (family.FindFaceByName(faceName) is { } exact)
        {
            return exact;
        }

        var separator = faceName.LastIndexOf(WordSeparator);
        while (separator > 0)
        {
            faceName = faceName[..separator];
            if (family.FindFaceByName(faceName) is { } face)
            {
                return face;
            }

            separator = faceName.LastIndexOf(WordSeparator);
        }

        return null;
    }

    /// <summary>Finds a composite font of a <c>.compositefont</c> file by a family name in any language.</summary>
    /// <param name="name">The family name, compared without regard to case.</param>
    /// <returns>The composite font, or null when no file has a font with the name.</returns>
    private SystemCompositeFont? FindFileComposite(string name)
    {
        foreach (var composite in _fileComposites)
        {
            if (composite.HasName(name))
            {
                return composite;
            }
        }

        return null;
    }
}
