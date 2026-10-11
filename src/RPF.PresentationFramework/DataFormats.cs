// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Names the portable clipboard representations.</summary>
public static partial class DataFormats
{
    /// <summary>Plain text format.</summary>
    public static readonly string Text = "Text";

    /// <summary>Unicode text format.</summary>
    public static readonly string UnicodeText = "UnicodeText";

    /// <summary>Rich text format.</summary>
    public static readonly string Rtf = "Rich Text Format";

    /// <summary>HTML fragment format.</summary>
    public static readonly string Html = "HTML Format";

    /// <summary>Comma-separated value format.</summary>
    public static readonly string CommaSeparatedValue = "Csv";

    /// <summary>XAML document format.</summary>
    public static readonly string Xaml = "Xaml";

    /// <summary>XAML package format.</summary>
    public static readonly string XamlPackage = "XamlPackage";

    /// <summary>Bitmap format, transported as encoded PNG bytes.</summary>
    public static readonly string Bitmap = "Bitmap";
}
