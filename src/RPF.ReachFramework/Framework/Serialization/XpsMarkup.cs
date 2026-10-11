// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Serialization;

/// <summary>Holds the element and attribute names of fixed page markup that have no matching type or member name.</summary>
internal static class XpsMarkup
{
    /// <summary>The namespace of the keys of a resource dictionary.</summary>
    internal const string ResourceDictionaryKeyNamespace = "http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key";

    /// <summary>The language of a page that names none.</summary>
    internal const string DefaultLanguage = "en-US";

    /// <summary>The root element of a page.</summary>
    internal const string FixedPage = "FixedPage";

    /// <summary>The element that groups page content.</summary>
    internal const string Canvas = "Canvas";

    /// <summary>The element that draws a geometry.</summary>
    internal const string Path = "Path";

    /// <summary>The attribute that holds a geometry in the abbreviated syntax.</summary>
    internal const string Data = "Data";

    /// <summary>The attribute that holds the clip geometry of an element.</summary>
    internal const string Clip = "Clip";

    /// <summary>The attribute that holds the transform of an element.</summary>
    internal const string RenderTransform = "RenderTransform";

    /// <summary>The attribute that holds the opacity of an element or a brush.</summary>
    internal const string Opacity = "Opacity";

    /// <summary>The property that holds the opacity mask of an element.</summary>
    internal const string OpacityMask = "OpacityMask";

    /// <summary>The attribute that holds the name of an element.</summary>
    internal const string Name = "Name";

    /// <summary>The attribute that holds the URI an element navigates to.</summary>
    internal const string NavigateUri = "FixedPage.NavigateUri";

    /// <summary>The attribute that turns anti-aliasing off for an element.</summary>
    internal const string EdgeMode = "RenderOptions.EdgeMode";

    /// <summary>The value of the edge mode attribute.</summary>
    internal const string Aliased = "Aliased";

    /// <summary>The attribute that holds the fill of a path.</summary>
    internal const string Fill = "Fill";

    /// <summary>The attribute that holds the stroke of a path.</summary>
    internal const string Stroke = "Stroke";

    /// <summary>The attribute that holds the transform of a brush or a geometry.</summary>
    internal const string Transform = "Transform";

    /// <summary>The value that marks brush coordinates as page units.</summary>
    internal const string Absolute = "Absolute";

    /// <summary>The attribute that holds the width of a page.</summary>
    internal const string Width = "Width";

    /// <summary>The attribute that holds the height of a page.</summary>
    internal const string Height = "Height";
}
