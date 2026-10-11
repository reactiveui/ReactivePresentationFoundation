// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/MarkupExtensionParser.cs.
namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>A token of the arguments of a markup extension: a text, or a comma or an equal sign.</summary>
/// <param name="Text">The text, or null for a delimiter.</param>
/// <param name="Delimiter">The delimiter when there is no text.</param>
internal readonly record struct BamlExtensionToken(string Text, char Delimiter)
{
    /// <summary>Gets a value indicating whether the token is a comma or an equal sign.</summary>
    internal bool IsDelimiter => Text is null;
}

#nullable restore annotations
