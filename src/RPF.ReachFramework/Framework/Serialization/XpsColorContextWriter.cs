// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

/// <summary>Writes the color profiles a document uses as parts. A profile is written once for a document and related to each page that uses it.</summary>
/// <param name="policy">The packaging policy the parts are written through.</param>
internal sealed class XpsColorContextWriter(BasePackagingPolicy policy)
{
    /// <summary>The part names of the profiles written for the current document.</summary>
    private readonly Dictionary<ColorContext, Uri> _documentProfiles = [];

    /// <summary>The profile parts the current page is related to.</summary>
    private readonly HashSet<Uri> _pageProfiles = [];

    /// <summary>Formats a color that has a color profile as a context color: the profile, the alpha value and the values of the color channels.</summary>
    /// <param name="color">The color.</param>
    /// <param name="profileUri">The escaped URI of the profile.</param>
    /// <param name="provider">The format of the numbers, or null for the current culture.</param>
    /// <returns>The text.</returns>
    internal static string ContextColorText(Color color, string profileUri, IFormatProvider? provider)
    {
        // A culture that writes decimals with a comma separates the values with a semicolon.
        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        var text = new StringBuilder("ContextColor ").Append(profileUri).Append(' ').Append(color.ScA.ToString("R", provider));
        foreach (var value in color.GetNativeColorValues())
        {
            _ = text.Append(separator).Append(value.ToString("R", provider));
        }

        return text.ToString();
    }

    /// <summary>Escapes a URI the way markup writes it.</summary>
    /// <param name="uri">The URI.</param>
    /// <returns>The escaped text.</returns>
    internal static string EscapedText(Uri uri)
    {
        var unescaped = uri.GetComponents(UriComponents.SerializationInfoString, UriFormat.SafeUnescaped);
        return new Uri(unescaped, uri.IsAbsoluteUri ? UriKind.Absolute : UriKind.Relative).GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
    }

    /// <summary>Forgets the profiles of the previous document.</summary>
    internal void BeginDocument() => _documentProfiles.Clear();

    /// <summary>Forgets the profile parts of the previous page.</summary>
    internal void BeginPage() => _pageProfiles.Clear();

    /// <summary>Gets the part name of a color profile, writing the profile when the document does not hold it yet.</summary>
    /// <param name="colorContext">The color profile.</param>
    /// <returns>The part name of the profile.</returns>
    internal Uri GetUri(ColorContext colorContext)
    {
        ref var uri = ref CollectionsMarshal.GetValueRefOrAddDefault(_documentProfiles, colorContext, out _);
        uri ??= Write(colorContext);
        if (_pageProfiles.Add(uri))
        {
            policy.RelateResourceToCurrentPage(uri, XpsNames.ResourceRelationship);
        }

        return uri;
    }

    /// <summary>Writes a color profile as a part of the current page.</summary>
    /// <param name="colorContext">The color profile.</param>
    /// <returns>The part name of the profile.</returns>
    private Uri Write(ColorContext colorContext)
    {
        var resource = policy.AcquireResourceStreamForXpsColorContext(XpsNames.ColorContextContentType);
        var uri = resource.Uri;
        using (var profile = colorContext.OpenProfileStream())
        {
            profile.CopyTo(resource.Stream);
        }

        policy.ReleaseResourceStreamForXpsColorContext();
        return uri;
    }
}
