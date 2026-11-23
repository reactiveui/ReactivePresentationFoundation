// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the helpers of the key tips.</content>
internal static partial class RibbonHelper
{
    /// <summary>The name of the culture that stands in for a language that has no specific culture.</summary>
    private const string FallbackCultureName = "en-US";

    /// <summary>Gets or sets the action that plays the sound for a key that was not accepted; the default plays the beep of Windows and does nothing elsewhere.</summary>
    internal static Action BeepAction { get; set; } = PlatformBeep;

    /// <summary>Checks whether an element is another one or one of its ancestors, in the visual tree and then the logical tree.</summary>
    /// <param name="ancestor">The possible ancestor.</param>
    /// <param name="element">The element.</param>
    /// <returns>True when the ancestor is found from the element upwards.</returns>
    internal static bool IsAncestorOf(DependencyObject ancestor, DependencyObject element) =>
        ancestor is not null && element is not null && TreeHelper.FindAncestor(element, candidate => ReferenceEquals(candidate, ancestor)) is not null;

    /// <summary>Gets the presentation source a visual is shown in.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The presentation source; null without a visual or when the visual is not shown.</returns>
    internal static PresentationSource GetPresentationSourceFromVisual(Visual visual) => visual is null ? null : PresentationSource.FromVisual(visual);

    /// <summary>Plays the beep of the system through <see cref="BeepAction"/>, to tell the user that a key was not accepted.</summary>
    internal static void Beep() => BeepAction?.Invoke();

    /// <summary>Gets the culture of the language of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The specific culture of the language; United States English for a language that has none.</returns>
    internal static CultureInfo GetCultureInfo(DependencyObject element)
    {
        var language = (XmlLanguage)element.GetValue(FrameworkElement.LanguageProperty);
        try
        {
            return language.GetSpecificCulture();
        }
        catch (InvalidOperationException)
        {
            return CultureInfo.GetCultureInfo(FallbackCultureName);
        }
    }

    /// <summary>Gets the element that shows a dependency object: the object itself, or for content the element that contains it.</summary>
    /// <param name="element">The element or the content element.</param>
    /// <returns>The element; null when there is none.</returns>
    internal static UIElement GetContainingUIElement(DependencyObject element)
    {
        for (var current = element; current is not null;)
        {
            if (current is UIElement uie)
            {
                return uie;
            }

            if (current is not ContentElement content)
            {
                return null;
            }

            current = ContentOperations.GetParent(content) ?? LogicalTreeHelper.GetParent(content);
        }

        return null;
    }

    /// <summary>Plays the default beep of Windows; the other desktops have no sound an application can ask for, and nothing happens there.</summary>
    private static void PlatformBeep()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        // Whether the sound was played is of no importance.
        _ = NativeMethods.MessageBeep(0);
    }
}
