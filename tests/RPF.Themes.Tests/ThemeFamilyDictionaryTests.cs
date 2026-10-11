// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Navigation;

namespace RPF.Themes.Tests;

/// <summary>Tests that the theme dictionaries of PresentationFramework.AeroLite, Classic, Luna and Royale load as resource dictionary sources and style the controls with their parts.</summary>
[NotInParallel]
public sealed class ThemeFamilyDictionaryTests
{
    /// <summary>The name of the assembly of AeroLite.</summary>
    private const string AeroLite = "PresentationFramework.AeroLite";

    /// <summary>The name of the assembly of Classic.</summary>
    private const string Classic = "PresentationFramework.Classic";

    /// <summary>The name of the assembly of Luna.</summary>
    private const string Luna = "PresentationFramework.Luna";

    /// <summary>The name of the assembly of Royale.</summary>
    private const string Royale = "PresentationFramework.Royale";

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

    /// <summary>The prefix that turns a relative source into the pack form.</summary>
    private const string PackPrefix = "pack://application:,,,";

    /// <summary>The name of the track part of a scroll bar.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The name of the chrome of a button in the Luna and Royale templates.</summary>
    private const string ChromeName = "Chrome";

    /// <summary>The name of the type of the chrome of a button in the Luna and Royale templates.</summary>
    private const string ButtonChromeType = "ButtonChrome";

    /// <summary>The side of the space that the tests give a control.</summary>
    private const double HostSize = 100;

    /// <summary>Initializes the packaging URI parser before the tests construct pack URIs.</summary>
    static ThemeFamilyDictionaryTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>Every dictionary loads from its relative source, with the styles of the XAML.</summary>
    /// <param name="source">The relative source.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AeroLiteSource)]
    [Arguments(ClassicSource)]
    [Arguments(LunaNormalSource)]
    [Arguments(LunaHomesteadSource)]
    [Arguments(LunaMetallicSource)]
    [Arguments(RoyaleSource)]
    public async Task RelativeSourceLoadsTheDictionary(string source)
    {
        var dictionary = new ResourceDictionary { Source = new(source, UriKind.Relative) };
        await Assert.That(dictionary[typeof(Button)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(CheckBox)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(ScrollBar)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(ProgressBar)] is Style).IsTrue();
    }

    /// <summary>Every dictionary loads from its pack source too.</summary>
    /// <param name="source">The relative source, which the pack source extends.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AeroLiteSource)]
    [Arguments(ClassicSource)]
    [Arguments(LunaNormalSource)]
    [Arguments(RoyaleSource)]
    public async Task PackSourceLoadsTheDictionary(string source)
    {
        var dictionary = new ResourceDictionary { Source = new(PackPrefix + source, UriKind.Absolute) };
        await Assert.That(dictionary[typeof(Button)] is Style).IsTrue();
    }

    /// <summary>A button styled by a dictionary has the part its template names, of the type the theme uses.</summary>
    /// <param name="source">The relative source.</param>
    /// <param name="assembly">The name of the assembly the part type is in.</param>
    /// <param name="part">The name of the part.</param>
    /// <param name="typeName">The name of the type of the part.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AeroLiteSource, "PresentationFramework", "border", "Border")]
    [Arguments(ClassicSource, Classic, "ContentContainer", "ClassicBorderDecorator")]
    [Arguments(LunaNormalSource, Luna, ChromeName, ButtonChromeType)]
    [Arguments(LunaHomesteadSource, Luna, ChromeName, ButtonChromeType)]
    [Arguments(LunaMetallicSource, Luna, ChromeName, ButtonChromeType)]
    [Arguments(RoyaleSource, Royale, ChromeName, ButtonChromeType)]
    public async Task ButtonHasThePartsOfTheTheme(string source, string assembly, string part, string typeName)
    {
        var button = Styled(new Button(), source);
        var found = button.Template?.FindName(part, button);
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.GetType().Name).IsEqualTo(typeName);
        await Assert.That(found.GetType().Assembly.GetName().Name).IsEqualTo(assembly);
        await Assert.That(VisualTreeHelper.GetChildrenCount(button)).IsEqualTo(1);
    }

    /// <summary>A check box styled by a dictionary has a template tree.</summary>
    /// <param name="source">The relative source.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AeroLiteSource)]
    [Arguments(ClassicSource)]
    [Arguments(LunaNormalSource)]
    [Arguments(RoyaleSource)]
    public async Task CheckBoxHasATemplateTree(string source)
    {
        var checkBox = Styled(new CheckBox(), source);
        await Assert.That(VisualTreeHelper.GetChildrenCount(checkBox)).IsEqualTo(1);
    }

    /// <summary>A check box of Luna and Royale has a bullet decorator with the bullet chrome of the theme.</summary>
    /// <param name="source">The relative source.</param>
    /// <param name="assembly">The name of the assembly of the chrome.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(LunaNormalSource, Luna)]
    [Arguments(RoyaleSource, Royale)]
    public async Task CheckBoxHasTheBulletChromeOfTheTheme(string source, string assembly)
    {
        var checkBox = Styled(new CheckBox(), source);
        var decorator = VisualTreeHelper.GetChild(checkBox, 0) as BulletDecorator;
        await Assert.That(decorator).IsNotNull();
        await Assert.That(decorator!.Bullet).IsNotNull();
        await Assert.That(decorator.Bullet!.GetType().Name).IsEqualTo("BulletChrome");
        await Assert.That(decorator.Bullet.GetType().Assembly.GetName().Name).IsEqualTo(assembly);
    }

    /// <summary>A scroll bar styled by a dictionary has the track part, with a thumb.</summary>
    /// <param name="source">The relative source.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AeroLiteSource)]
    [Arguments(ClassicSource)]
    [Arguments(LunaNormalSource)]
    [Arguments(RoyaleSource)]
    public async Task ScrollBarHasTheTrackWithAThumb(string source)
    {
        var scrollBar = Styled(new ScrollBar(), source);
        var track = scrollBar.Template?.FindName(TrackName, scrollBar) as Track;
        await Assert.That(track).IsNotNull();
        await Assert.That(track!.Thumb).IsNotNull();
    }

    /// <summary>While the system theme is one of these, a button without a style of its own takes the style from the assembly of the theme.</summary>
    /// <param name="theme">The name of the theme.</param>
    /// <param name="color">The color of the theme.</param>
    /// <param name="part">The name of the part that the button template of the theme has.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Luna", "NormalColor", ChromeName)]
    [Arguments("Luna", "HomeStead", ChromeName)]
    [Arguments("Luna", "Metallic", ChromeName)]
    [Arguments("Royale", "NormalColor", ChromeName)]
    public async Task SystemThemeStylesAButton(string theme, string color, string part)
    {
        SetTheme(theme, color);
        try
        {
            var button = Host(new Button());
            await Assert.That(button.Template?.FindName(part, button)).IsNotNull();
        }
        finally
        {
            SetTheme(null, null);
        }
    }

    /// <summary>Merges a dictionary into the resources of a control, and applies its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to style.</param>
    /// <param name="source">The relative source of the dictionary.</param>
    /// <returns>The same control, styled.</returns>
    private static T Styled<T>(T control, string source)
        where T : Control
    {
        control.Resources.MergedDictionaries.Add(new() { Source = new(source, UriKind.Relative) });
        return Host(control);
    }

    /// <summary>Puts a control in a panel and applies its template and layout.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to put in a panel.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static T Host<T>(T control)
        where T : Control
    {
        var host = new StackPanel();
        _ = host.Children.Add(control);
        _ = control.ApplyTemplate();
        control.Measure(new(HostSize, HostSize));
        control.Arrange(new(0, 0, HostSize, HostSize));
        return control;
    }

    /// <summary>Selects the system theme through the internal wrapper, as a change of the system theme does.</summary>
    /// <param name="name">The theme name, or null for the default.</param>
    /// <param name="color">The theme color, or null for the default.</param>
    private static void SetTheme(string? name, string? color)
    {
        var wrapper = typeof(FrameworkElement).Assembly.GetType("System.Windows.UxThemeWrapper", throwOnError: true)!;
        _ = wrapper.GetMethod("SetThemeOverride", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [name, color]);
    }
}
