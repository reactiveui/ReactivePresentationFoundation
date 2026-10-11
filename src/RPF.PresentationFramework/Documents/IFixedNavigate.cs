// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedHyperlink.cs.
namespace System.Windows.Documents;

/// <summary>Finds named elements in a fixed document and navigates to them.</summary>
internal interface IFixedNavigate
{
    /// <summary>Finds the element with the given name in this document context.</summary>
    /// <param name="elementID">The name of the element.</param>
    /// <param name="rootFixedPage">The page that contains the element.</param>
    /// <returns>The element, or null.</returns>
    UIElement? FindElementByID(string elementID, out FixedPage rootFixedPage);

    /// <summary>Brings the element with the given name into view.</summary>
    /// <param name="elementID">The name of the element.</param>
    void Navigate(string elementID);
}
