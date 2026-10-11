// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>A parsed XAML item that remembers its source position.</summary>
internal class XamlNode
{
    /// <summary>Gets the one-based source line, or zero when unknown.</summary>
    internal int LineNumber { get; init; }

    /// <summary>Gets the one-based source column, or zero when unknown.</summary>
    internal int LinePosition { get; init; }

    /// <summary>Gets or sets the element that directly contains this item.</summary>
    internal XamlElement? Parent { get; set; }
}
