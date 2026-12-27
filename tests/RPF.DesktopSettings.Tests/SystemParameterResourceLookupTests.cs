// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Tests that resource lookup ends with the system parameters and the system fonts, as in WPF: a key resolves to the value of its property.</summary>
public sealed class SystemParameterResourceLookupTests
{
    /// <summary>The keys of styles a theme supplies, which stand for no property of the system parameters.</summary>
    private static readonly string[] StyleKeys =
    [
        nameof(SystemParameters.FocusVisualStyleKey),
        nameof(SystemParameters.NavigationChromeStyleKey),
        nameof(SystemParameters.NavigationChromeDownLevelStyleKey),
    ];

    /// <summary>Verifies an element outside any tree and application finds the value a system parameter key or a system font key stands for.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemKeysResolveWithoutTreeOrApplication()
    {
        var element = new Border();
        var content = new FrameworkContentElement();

        await Assert.That(element.FindResource(SystemParameters.VerticalScrollBarWidthKey)).IsEqualTo(SystemParameters.VerticalScrollBarWidth);
        await Assert.That(element.TryFindResource(SystemParameters.MenuPopupAnimationKey)).IsEqualTo(SystemParameters.MenuPopupAnimation);
        await Assert.That(element.TryFindResource(SystemParameters.DropShadowKey)).IsEqualTo(SystemParameters.DropShadow);
        await Assert.That(element.TryFindResource(SystemParameters.WorkAreaKey)).IsEqualTo(SystemParameters.WorkArea);
        await Assert.That(content.TryFindResource(SystemParameters.BorderKey)).IsEqualTo(SystemParameters.Border);
        await Assert.That(element.FindResource(SystemFonts.MessageFontFamilyKey)).IsSameReferenceAs(SystemFonts.MessageFontFamily);
        await Assert.That(content.TryFindResource(SystemFonts.MenuFontSizeKey)).IsEqualTo(SystemFonts.MenuFontSize);
        await Assert.That(element.TryFindResource(SystemFonts.CaptionFontWeightKey)).IsEqualTo(SystemFonts.CaptionFontWeight);
    }

    /// <summary>Verifies a resource reference to a system key gives the property the system value, and a resource in the tree with the same key wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceReferencesFollowSystemKeysUnlessTheTreeOverrides()
    {
        const double Wide = 40;
        var plain = new Border();
        plain.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        var text = new TextBlock();
        text.SetResourceReference(TextBlock.FontFamilyProperty, SystemFonts.MessageFontFamilyKey);
        var parent = new Border();
        parent.Resources[SystemParameters.VerticalScrollBarWidthKey] = Wide;
        var child = new Border();
        parent.Child = child;
        child.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);

        await Assert.That(plain.Width).IsEqualTo(SystemParameters.VerticalScrollBarWidth);
        await Assert.That(text.FontFamily).IsSameReferenceAs(SystemFonts.MessageFontFamily);
        await Assert.That(child.Width).IsEqualTo(Wide);
    }

    /// <summary>Verifies every key of the system parameters and of the system fonts resolves to the value of the property it is named after.</summary>
    /// <param name="owner">The type that declares the keys.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(SystemParameters))]
    [Arguments(typeof(SystemFonts))]
    public async Task EveryKeyResolves(Type owner)
    {
        var element = new Border();
        var keys = 0;
        var resolved = 0;
        foreach (var property in owner.GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            if (property.GetValue(null) is not ResourceKey key || StyleKeys.Contains(property.Name))
            {
                continue;
            }

            keys++;
            var expected = owner.GetProperty(property.Name[..^"Key".Length])?.GetValue(null);
            var actual = element.TryFindResource(key);
            resolved += expected is not null && Equals(actual, expected) ? 1 : 0;
        }

        await Assert.That(keys).IsGreaterThan(0);
        await Assert.That(resolved).IsEqualTo(keys);
    }

    /// <summary>Verifies the keys of styles a theme supplies stand for no value of the system: they resolve to the navigation window styles of the Aero2 theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleKeysAreLeftToTheTheme()
    {
        var element = new Border();

        await Assert.That(((Style)element.TryFindResource(SystemParameters.NavigationChromeStyleKey)!).TargetType).IsEqualTo(typeof(NavigationWindow));
        await Assert.That(((Style)element.TryFindResource(SystemParameters.NavigationChromeDownLevelStyleKey)!).TargetType).IsEqualTo(typeof(NavigationWindow));
    }
}
