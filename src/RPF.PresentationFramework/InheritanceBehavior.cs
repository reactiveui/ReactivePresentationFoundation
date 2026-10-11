// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Indicates the current mode of lookup for property value inheritance, resource lookup, and RelativeSource FindAncestor lookup. A RelativeSource FindAncestor lookup occurs when a
/// binding uses a <c>System.Windows.Data.RelativeSource</c> that has its <c>System.Windows.Data.RelativeSource.Mode</c> property set to the
/// <c>System.Windows.Data.RelativeSourceMode.FindAncestor</c> value.</summary>
public enum InheritanceBehavior
{
    /// <summary>Property value inheritance lookup will query the current element and continue walking up the element tree to the page root. A resource lookup will query through the current
    /// element and further.</summary>
    Default = 0,

    /// <summary>Property value inheritance lookup will not query the current element or any further. A resource lookup will not query the current element but will skip over to the application
    /// and then the theme dictionaries, rather than walking up the element tree toward the page root. A RelativeSource FindAncestor lookup will not query the current element or any
    /// further.</summary>
    SkipToAppNow = 1,

    /// <summary>Property value inheritance lookup will query the current element but not any further. A resource lookup will query the current element and will then skip over to the
    /// application and theme dictionaries, rather than walking up the element tree toward the page root.</summary>
    SkipToAppNext = 2,

    /// <summary>Property value inheritance lookup will not query the current element or any further. A resource lookup will not query the current element but will skip over to the theme
    /// dictionaries, rather than walking up the element tree toward the page root, or checking application dictionaries. A RelativeSource FindAncestor lookup will not query the current element
    /// or any further.</summary>
    SkipToThemeNow = 3,

    /// <summary>Property value inheritance lookup will query the current element but not any further. A resource lookup will query the current element and will then skip over to the theme
    /// dictionaries, rather than walking up the element tree toward the page root, or checking application dictionaries.</summary>
    SkipToThemeNext = 4,

    /// <summary>Property value inheritance lookup, resource lookup, or RelativeSource FindAncestor lookup will not query the current element or any further.</summary>
    SkipAllNow = 5,

    /// <summary>Property value inheritance lookup or resource lookup will query the current element but not any further. A resource lookup will query the current element but not any
    /// further.</summary>
    SkipAllNext = 6,
}
