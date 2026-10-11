// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlConst.cs.
namespace MS.Internal.Globalization;

/// <summary>Defines the constants of the BAML localization that are not localizable.</summary>
internal static class BamlConst
{
    /// <summary>The property name of the content of an element.</summary>
    internal const string ContentSuffix = "$Content";

    /// <summary>The property name of the literal content of an element.</summary>
    internal const string LiteralContentSuffix = "$LiteralContent";

    /// <summary>The name of the x:Uid directive.</summary>
    internal const string DefinitionUid = "Uid";

    /// <summary>The character that opens a placeholder of a child element in content.</summary>
    internal const char ChildStart = '#';

    /// <summary>The character that closes a placeholder of a child element in content.</summary>
    internal const char ChildEnd = ';';

    /// <summary>The character that escapes the characters that have a meaning in content.</summary>
    internal const char EscapeChar = '\\';
}
