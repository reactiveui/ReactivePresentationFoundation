// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds a font with independently controlled informational name records.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Identifies the OpenType informational records exposed by GlyphTypeface.</summary>
    internal enum InformationNameId
    {
        /// <summary>The copyright notice.</summary>
        Copyright = 0,

        /// <summary>The trademark notice.</summary>
        Trademark = 7,

        /// <summary>The manufacturer name.</summary>
        Manufacturer = 8,

        /// <summary>The designer name.</summary>
        Designer = 9,

        /// <summary>The font description.</summary>
        Description = 10,

        /// <summary>The vendor URL.</summary>
        VendorUrl = 11,

        /// <summary>The designer URL.</summary>
        DesignerUrl = 12,

        /// <summary>The license description.</summary>
        LicenseDescription = 13,

        /// <summary>The sample text.</summary>
        SampleText = 19,
    }

    /// <summary>Creates a complete font with or without its optional informational names.</summary>
    /// <param name="includeInformation">Whether to include the localized records for all nine informational getters.</param>
    /// <returns>The checksum-adjusted standalone SFNT bytes.</returns>
    internal static byte[] CreateInformationNames(bool includeInformation)
    {
        const int familyNameId = 1;
        const int faceNameId = 2;
        const int licenseUrlId = 14;
        List<FamilyName> names =
        [
            new(familyNameId, "Controlled Information Family"),
            new(faceNameId, "Regular"),
            new(licenseUrlId, "https://example.test/license"),
        ];

        if (includeInformation)
        {
            foreach (var nameId in Enum.GetValues<InformationNameId>())
            {
                var id = (int)nameId;
                names.Add(new(id, $"https://example.test/fr/{id}", Language: 0x040C));
                names.Add(new(id, $"https://example.test/en/{id}"));
                names.Add(new(id, "Ignored invariant record", Language: 0x007F));
                names.Add(new(id, string.Empty, Language: 0x0407));
            }
        }

        return CreateFamilyNames([.. names]);
    }
}
