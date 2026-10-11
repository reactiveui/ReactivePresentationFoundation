// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;
extern alias aero2;
extern alias aerolite;
extern alias classic;
extern alias luna;
extern alias royale;

using System.Windows.Controls;

namespace RPF.Themes.Tests;

/// <summary>
/// Tests the entry points that make a theme assembly part of a Native AOT application: each one registers the dictionaries of its assembly
/// so that they are found without loading the assembly by name, and calling it again changes nothing.
/// </summary>
[NotInParallel]
public sealed class ThemeRegistrationEntryPointTests
{
    /// <summary>The source of the Aero dictionary.</summary>
    private const string AeroSource = "/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml";

    /// <summary>The source of the AeroLite dictionary.</summary>
    private const string AeroLiteSource = "/PresentationFramework.AeroLite;component/themes/AeroLite.NormalColor.xaml";

    /// <summary>The source of the Classic dictionary.</summary>
    private const string ClassicSource = "/PresentationFramework.Classic;component/themes/Classic.xaml";

    /// <summary>The source of the Luna dictionary of the normal color.</summary>
    private const string LunaNormalSource = "/PresentationFramework.Luna;component/themes/Luna.NormalColor.xaml";

    /// <summary>The source of the Luna dictionary of the home stead color.</summary>
    private const string LunaHomesteadSource = "/PresentationFramework.Luna;component/themes/Luna.HomeStead.xaml";

    /// <summary>The source of the Luna dictionary of the metallic color.</summary>
    private const string LunaMetallicSource = "/PresentationFramework.Luna;component/themes/Luna.Metallic.xaml";

    /// <summary>The source of the Royale dictionary.</summary>
    private const string RoyaleSource = "/PresentationFramework.Royale;component/themes/Royale.NormalColor.xaml";

    /// <summary>The Aero entry point registers the dictionary of its assembly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AeroRegisterMakesTheDictionaryAvailable()
    {
        aero::RPF.Themes.AeroTheme.Register();
        aero::RPF.Themes.AeroTheme.Register();
        await AssertSourceHasButtonStyle(AeroSource);
    }

    /// <summary>The AeroLite entry point registers the dictionary of its assembly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AeroLiteRegisterMakesTheDictionaryAvailable()
    {
        aerolite::RPF.Themes.AeroLiteTheme.Register();
        await AssertSourceHasButtonStyle(AeroLiteSource);
    }

    /// <summary>The Classic entry point registers the dictionary of its assembly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClassicRegisterMakesTheDictionaryAvailable()
    {
        classic::RPF.Themes.ClassicTheme.Register();
        await AssertSourceHasButtonStyle(ClassicSource);
    }

    /// <summary>The Luna entry point registers the dictionaries of all three colors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LunaRegisterMakesAllThreeDictionariesAvailable()
    {
        luna::RPF.Themes.LunaTheme.Register();
        await AssertSourceHasButtonStyle(LunaNormalSource);
        await AssertSourceHasButtonStyle(LunaHomesteadSource);
        await AssertSourceHasButtonStyle(LunaMetallicSource);
    }

    /// <summary>The Royale entry point registers the dictionary of its assembly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RoyaleRegisterMakesTheDictionaryAvailable()
    {
        royale::RPF.Themes.RoyaleTheme.Register();
        await AssertSourceHasButtonStyle(RoyaleSource);
    }

    /// <summary>The Aero2 entry point registers the dictionary that gives a button its template while the system theme is the default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Aero2RegisterMakesTheDefaultThemeAvailable()
    {
        aero2::RPF.Themes.Aero2Theme.Register();
        aero2::RPF.Themes.Aero2Theme.Register();
        var button = new Button();
        var host = new StackPanel();
        _ = host.Children.Add(button);
        _ = button.ApplyTemplate();
        await Assert.That(button.Template).IsNotNull();
    }

    /// <summary>Checks that a dictionary source loads and has the style of a button.</summary>
    /// <param name="source">The source URI.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    private static async Task AssertSourceHasButtonStyle(string source)
    {
        var dictionary = new ResourceDictionary { Source = new(source, UriKind.Relative) };
        await Assert.That(dictionary[typeof(Button)] is Style).IsTrue();
    }
}
