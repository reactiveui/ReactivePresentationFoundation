// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlReader.cs.
namespace MS.Internal.Globalization;

/// <summary>Identifies the kind of a node of the BAML tree.</summary>
internal enum BamlNodeType
{
    /// <summary>The start of the document.</summary>
    StartDocument,

    /// <summary>The end of the document.</summary>
    EndDocument,

    /// <summary>The start of an element.</summary>
    StartElement,

    /// <summary>The end of an element.</summary>
    EndElement,

    /// <summary>A property of an element.</summary>
    Property,

    /// <summary>The content property of an element.</summary>
    ContentProperty,

    /// <summary>The start of a complex property.</summary>
    StartComplexProperty,

    /// <summary>The end of a complex property.</summary>
    EndComplexProperty,

    /// <summary>Literal content.</summary>
    LiteralContent,

    /// <summary>A text of the document.</summary>
    Text,

    /// <summary>A definition attribute such as x:Uid.</summary>
    DefAttribute,

    /// <summary>A record that the localization does not interpret and writes back unchanged.</summary>
    Record,
}
