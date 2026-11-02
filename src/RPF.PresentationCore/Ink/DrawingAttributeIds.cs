// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

/// <summary>Identifies the built-in drawing attributes of a stroke.</summary>
public static class DrawingAttributeIds
{
    /// <summary>Identifies the color attribute.</summary>
    public static readonly Guid Color = new("5329cda5-fa5b-4ed2-bb32-834601724428");

    /// <summary>Identifies the drawing flags attribute.</summary>
    public static readonly Guid DrawingFlags = new("5c0b730a-f394-4961-a933-37c434f4b7eb");

    /// <summary>Identifies the highlighter attribute.</summary>
    public static readonly Guid IsHighlighter = new("ce305e1a-0e08-45e3-8cdc-e40bb4506f21");

    /// <summary>Identifies the stylus height attribute.</summary>
    public static readonly Guid StylusHeight = new("9d32b7ca-1213-4f54-b7e4-c9050ee17a38");

    /// <summary>Identifies the stylus tip attribute.</summary>
    public static readonly Guid StylusTip = new("3526c731-ee79-4988-b93e-70d92f8907ed");

    /// <summary>Identifies the stylus tip transform attribute.</summary>
    public static readonly Guid StylusTipTransform = new("4b63bc16-7bc4-4fd2-95da-acff4775732d");

    /// <summary>Identifies the stylus width attribute.</summary>
    public static readonly Guid StylusWidth = new("002df9af-dd8c-4949-ba46-d65e107d1a8a");
}
