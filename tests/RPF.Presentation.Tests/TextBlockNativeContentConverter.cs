// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Converts a distinctive content token for a custom hidden member.</summary>
public sealed class TextBlockNativeContentConverter : StringConverter
{
    /// <summary>The source content token.</summary>
    internal const string Token = "hidden-content-token";

    /// <summary>The text produced only by the custom conversion.</summary>
    internal const string ConvertedText = "converted hidden content";

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text && text == Token ? ConvertedText : base.ConvertFrom(context, culture, value);
}
