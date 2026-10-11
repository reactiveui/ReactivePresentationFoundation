// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>The order in which offered MIME types are read, lowest first.</summary>
internal enum MimeRank
{
    /// <summary>The application's own encoded bitmap.</summary>
    EncodedBitmap,

    /// <summary>UTF-8 plain text.</summary>
    Utf8Text,

    /// <summary>Rich Text Format.</summary>
    RichText,

    /// <summary>HTML markup text.</summary>
    Html,

    /// <summary>Comma-separated values.</summary>
    Csv,

    /// <summary>XAML markup.</summary>
    Xaml,

    /// <summary>A XAML package.</summary>
    XamlPackage,

    /// <summary>A list of file URIs.</summary>
    FileList,

    /// <summary>A standard image type.</summary>
    Image,

    /// <summary>Legacy plain text.</summary>
    LegacyText,

    /// <summary>Anything else.</summary>
    Other,
}
