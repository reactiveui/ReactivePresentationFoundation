// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Navigation;
using BulletChrome = aero::Microsoft.Windows.Themes.BulletChrome;
using ButtonChrome = aero::Microsoft.Windows.Themes.ButtonChrome;
using ScrollChrome = aero::Microsoft.Windows.Themes.ScrollChrome;
using SystemDropShadowChrome = aero::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests that the theme dictionary of PresentationFramework.Aero loads as a resource dictionary source and styles the controls with the Aero chromes.</summary>
[NotInParallel]
public sealed class AeroDictionaryTests
{
    /// <summary>The relative source of the dictionary, as an application merges it.</summary>
    private const string RelativeSource = "/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml";

    /// <summary>The pack source of the dictionary.</summary>
    private const string PackSource = "pack://application:,,,/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml";

    /// <summary>The name of the theme that the system theme tests select.</summary>
    private const string ThemeName = "Aero";

    /// <summary>The color of the theme.</summary>
    private const string ThemeColor = "NormalColor";

    /// <summary>The side of the space that the tests give a control.</summary>
    private const double HostSize = 100;

    /// <summary>The name of the part of a template that tests look for first.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The name the chrome of a button or a scroll bar part has in its template.</summary>
    private const string ChromeName = "Chrome";

    /// <summary>Initializes the packaging URI parser before the tests construct pack URIs.</summary>
    static AeroDictionaryTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>The source of an Aero dictionary loads, with the styles of the XAML.</summary>
    /// <param name="source">The source URI.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RelativeSource)]
    [Arguments(PackSource)]
    public async Task SourceLoadsTheAeroDictionary(string source)
    {
        var dictionary = new ResourceDictionary { Source = new(source, UriKind.RelativeOrAbsolute) };
        await Assert.That(dictionary[typeof(Button)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(CheckBox)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(ComboBox)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(ScrollBar)] is Style).IsTrue();
        await Assert.That(dictionary[typeof(ProgressBar)] is Style).IsTrue();
    }

    /// <summary>A button styled by the dictionary has the Aero button chrome around its content presenter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ButtonHasTheButtonChrome()
    {
        var button = Styled(new Button());
        await Assert.That(Part(button, ChromeName)).IsTypeOf<ButtonChrome>();
        var chrome = Part(button, ChromeName) as ButtonChrome;
        await Assert.That(chrome).IsNotNull();
        await Assert.That(VisualTreeHelper.GetChild(chrome!, 0)).IsTypeOf<ContentPresenter>();
    }

    /// <summary>A check box styled by the dictionary has a bullet decorator with the Aero bullet chrome.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckBoxHasTheBulletChrome()
    {
        var checkBox = Styled(new CheckBox());
        await Assert.That(VisualTreeHelper.GetChild(checkBox, 0)).IsTypeOf<BulletDecorator>();
        await Assert.That(((BulletDecorator)VisualTreeHelper.GetChild(checkBox, 0)).Bullet).IsTypeOf<BulletChrome>();
    }

    /// <summary>A combo box styled by the dictionary has the popup with its drop shadow chrome, and the grid that holds the parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComboBoxHasThePopupAndTheShadowChrome()
    {
        var comboBox = Styled(new ComboBox(), layout: false);
        await Assert.That(Part(comboBox, "MainGrid")).IsTypeOf<Grid>();
        await Assert.That(Part(comboBox, "PART_Popup")).IsTypeOf<Popup>();
        await Assert.That(Part(comboBox, "Shdw")).IsTypeOf<SystemDropShadowChrome>();
    }

    /// <summary>A scroll bar styled by the dictionary has a track whose thumb has the Aero scroll chrome.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBarHasTheTrackWithTheScrollChromeThumb()
    {
        var scrollBar = Styled(new ScrollBar());
        await Assert.That(scrollBar.Template).IsNotNull();
        var track = (Track?)Part(scrollBar, TrackName);
        await Assert.That(track).IsNotNull();
        var thumb = track!.Thumb;
        await Assert.That(thumb).IsNotNull();
        _ = thumb!.ApplyTemplate();
        await Assert.That(Part(thumb, ChromeName)).IsTypeOf<ScrollChrome>();
    }

    /// <summary>A progress bar styled by the dictionary has the track, the indicator and the glow of its template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProgressBarHasTheNamedParts()
    {
        var progressBar = Styled(new ProgressBar());
        await Assert.That(progressBar.Template).IsNotNull();
        await Assert.That(progressBar.Style).IsNotNull();
        await Assert.That(Part(progressBar, TrackName)).IsTypeOf<System.Windows.Shapes.Rectangle>();
        await Assert.That(Part(progressBar, "PART_Indicator")).IsTypeOf<Decorator>();
        await Assert.That(Part(progressBar, "PART_GlowRect")).IsTypeOf<System.Windows.Shapes.Rectangle>();
    }

    /// <summary>While the system theme is Aero, a control without a style of its own takes the Aero style from the assembly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemThemeAeroStylesAButton()
    {
        SetTheme(ThemeName, ThemeColor);
        try
        {
            var button = Host(new Button());
            await Assert.That(button.Template).IsNotNull();
            await Assert.That(Part(button, ChromeName)).IsTypeOf<ButtonChrome>();
        }
        finally
        {
            SetTheme(null, null);
        }
    }

    /// <summary>Finds a named part of the template of a control.</summary>
    /// <param name="control">The control whose template is searched.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part, or null.</returns>
    private static object? Part(Control control, string name) => control.Template?.FindName(name, control);

    /// <summary>Merges the dictionary into the resources of the control and applies its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to style.</param>
    /// <param name="layout">Whether to measure and arrange the control, which needs a text measurer for controls that show text.</param>
    /// <returns>The same control, styled.</returns>
    private static T Styled<T>(T control, bool layout = true)
        where T : Control
    {
        control.Resources.MergedDictionaries.Add(new() { Source = new(RelativeSource, UriKind.Relative) });
        return Host(control, layout);
    }

    /// <summary>Puts a control in a panel and applies its template and layout, as the templates of the framework controls expect.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to put in a panel.</param>
    /// <param name="layout">Whether to measure and arrange the control after its template is applied.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static T Host<T>(T control, bool layout = true)
        where T : Control
    {
        var host = new StackPanel();
        _ = host.Children.Add(control);
        _ = control.ApplyTemplate();
        if (!layout)
        {
            return control;
        }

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
