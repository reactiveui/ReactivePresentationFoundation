// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlResourceContent.cs.
namespace MS.Internal.Globalization;

/// <summary>A part of localizable content: a text, or the placeholder of a child element.</summary>
/// <param name="Type">The kind of the part.</param>
/// <param name="Value">The text, or the Uid of the child element.</param>
internal readonly record struct BamlStringToken(BamlStringToken.TokenType Type, string Value)
{
    /// <summary>The kinds of parts of content.</summary>
    internal enum TokenType
    {
        /// <summary>A text.</summary>
        Text,

        /// <summary>The placeholder of a child element.</summary>
        ChildPlaceHolder,
    }
}
