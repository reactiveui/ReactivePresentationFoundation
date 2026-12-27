// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Navigation;

namespace RPF.Themes.Tests;

/// <summary>Tests the dictionaries of PresentationFramework.Fluent: their sources, their palettes and the templates they give the controls.</summary>
[NotInParallel]
public sealed class FluentDictionaryTests
{
    /// <summary>The URI prefix of the theme dictionaries, as the theme manager of WPF writes it.</summary>
    private const string ThemePrefix = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/";

    /// <summary>The URI prefix of the color dictionaries.</summary>
    private const string ColorPrefix = "pack://application:,,,/PresentationFramework.Fluent;component/Resources/Theme/";

    /// <summary>The source of the dictionary without colors.</summary>
    private const string StylesSource = $"{ThemePrefix}Fluent.xaml";

    /// <summary>The source of the dictionary with the colors of the high contrast mode.</summary>
    private const string HighContrastSource = $"{ThemePrefix}Fluent.HC.xaml";

    /// <summary>The source of the color dictionary of the light theme.</summary>
    private const string LightColors = $"{ColorPrefix}Light.xaml";

    /// <summary>The source of the color dictionary of the dark theme.</summary>
    private const string DarkColors = $"{ColorPrefix}Dark.xaml";

    /// <summary>The source of the color dictionary of the high contrast mode.</summary>
    private const string HighContrastColors = $"{ColorPrefix}HC.xaml";

    /// <summary>The source of the dictionary with the light colors.</summary>
    private const string LightSource = $"{ThemePrefix}Fluent.Light.xaml";

    /// <summary>The source of the dictionary with the dark colors.</summary>
    private const string DarkSource = $"{ThemePrefix}Fluent.Dark.xaml";

    /// <summary>The key of the foreground color of the text.</summary>
    private const string TextColorKey = "TextFillColorPrimary";

    /// <summary>The key of the background brush of a button.</summary>
    private const string ButtonBackgroundKey = "ButtonBackground";

    /// <summary>The key of the background brush of a disabled button.</summary>
    private const string ButtonDisabledBackgroundKey = "ButtonBackgroundDisabled";

    /// <summary>The name of the content presenter of a template.</summary>
    private const string PresenterName = nameof(ContentPresenter);

    /// <summary>The name of the toggle button part of a template.</summary>
    private const string ToggleName = nameof(ToggleButton);

    /// <summary>The value of the progress bar of the tests.</summary>
    private const double ProgressValue = 40;

    /// <summary>The name of the border of a button.</summary>
    private const string ContentBorder = "ContentBorder";

    /// <summary>The name of the part of a text control that hosts its text.</summary>
    private const string ContentHost = "PART_ContentHost";

    /// <summary>The name of the track of a range control.</summary>
    private const string Track = "PART_Track";

    /// <summary>The side of the space that the tests give a control.</summary>
    private const double HostSize = 100;

    /// <summary>Initializes the packaging URI parser before the tests construct pack URIs.</summary>
    static FluentDictionaryTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>Every source of the theme assembly loads, with the styles or the colors of the XAML.</summary>
    /// <param name="source">The source URI.</param>
    /// <param name="hasStyles">Whether the dictionary holds the styles.</param>
    /// <param name="hasColors">Whether the dictionary holds a color dictionary.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(StylesSource, true, false)]
    [Arguments(LightSource, true, true)]
    [Arguments(DarkSource, true, true)]
    [Arguments(HighContrastSource, true, true)]
    [Arguments(LightColors, false, true)]
    [Arguments(DarkColors, false, true)]
    [Arguments(HighContrastColors, false, true)]
    [Arguments("/PresentationFramework.Fluent;component/themes/fluent.light.xaml", true, true)]
    public async Task SourceLoadsTheDictionary(string source, bool hasStyles, bool hasColors)
    {
        var dictionary = new ResourceDictionary { Source = new(source, UriKind.RelativeOrAbsolute) };
        await Assert.That(dictionary.Contains(typeof(Button))).IsEqualTo(hasStyles);
        await Assert.That(dictionary.Contains("ApplicationBackgroundBrush")).IsEqualTo(hasColors);
    }

    /// <summary>The light and the dark dictionary have the colors of their palettes, with the same keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LightAndDarkHaveTheirOwnColors()
    {
        var light = new ResourceDictionary { Source = new(LightSource, UriKind.Absolute) };
        var dark = new ResourceDictionary { Source = new(DarkSource, UriKind.Absolute) };
        await Assert.That((Color)light[TextColorKey]!).IsEqualTo(Color.FromArgb(0xE4, 0, 0, 0));
        await Assert.That((Color)dark[TextColorKey]!).IsEqualTo(Color.FromRgb(0xFF, 0xFF, 0xFF));
        await Assert.That(((SolidColorBrush)light[ButtonBackgroundKey]!).Color).IsNotEqualTo(((SolidColorBrush)dark[ButtonBackgroundKey]!).Color);
    }

    /// <summary>A theme dictionary has the entries of the dictionary of the styles and those of its color dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThemeDictionaryHoldsStylesAndColors()
    {
        var styles = new ResourceDictionary { Source = new(StylesSource, UriKind.Absolute) };
        var colors = new ResourceDictionary { Source = new(LightColors, UriKind.Absolute) };
        var light = new ResourceDictionary { Source = new(LightSource, UriKind.Absolute) };
        await Assert.That(light.Count).IsEqualTo(styles.Count + colors.Count);
        foreach (var key in styles.Keys)
        {
            await Assert.That(light.Contains(key)).IsTrue();
        }

        foreach (var key in colors.Keys)
        {
            await Assert.That(light.Contains(key)).IsTrue();
        }
    }

    /// <summary>The original Fluent keys must resolve the border, menu and base style for password controls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PasswordControlResourcesRetainTheirXamlKeys()
    {
        var styles = new ResourceDictionary { Source = new(StylesSource, UriKind.Absolute) };
        await Assert.That((Thickness)styles["PasswordBoxBorderThemeThickness"]!).IsEqualTo(new(1));
        await Assert.That(styles["DefaultPasswordBoxContextMenu"]).IsTypeOf<ContextMenu>();
        var controlStyle = (Style)styles[typeof(PasswordBox)]!;
        await Assert.That(controlStyle.BasedOn).IsSameReferenceAs(styles["DefaultPasswordBoxStyle"]);
        await Assert.That(controlStyle.BasedOn!.TargetType).IsEqualTo(typeof(PasswordBox));
    }

    /// <summary>The accent colors of the dictionaries are the accent colors of the system.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AccentColorsAreTheColorsOfTheSystem()
    {
        var light = new ResourceDictionary { Source = new(LightSource, UriKind.Absolute) };
        await Assert.That((Color)light["SystemAccentColor"]!).IsEqualTo(SystemColors.AccentColor);
        await Assert.That((Color)light["SystemAccentColorLight1"]!).IsEqualTo(SystemColors.AccentColorLight1);
        await Assert.That((Color)light["SystemAccentColorDark3"]!).IsEqualTo(SystemColors.AccentColorDark3);
    }

    /// <summary>A button takes the colors of the dictionary and the colors of its disabled state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ButtonHasTheBorderAndTheColorsOfItsStates()
    {
        var light = new ResourceDictionary { Source = new(LightSource, UriKind.Absolute) };
        var button = Styled(new Button(), LightSource);
        await Assert.That(Part(button, ContentBorder)).IsTypeOf<Border>();
        await Assert.That(Part(button, PresenterName)).IsTypeOf<ContentPresenter>();
        var border = (Border)Part(button, ContentBorder)!;
        await Assert.That(ColorOf(border)).IsEqualTo(((SolidColorBrush)light[ButtonBackgroundKey]!).Color);
        button.IsEnabled = false;
        await Assert.That(ColorOf(border)).IsEqualTo(((SolidColorBrush)light[ButtonDisabledBackgroundKey]!).Color);
    }

    /// <summary>The toggle buttons, check boxes and radio buttons get their templates with the named parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ButtonFamilyHasItsNamedParts()
    {
        await Assert.That(Part(Styled(new ToggleButton(), LightSource), ContentBorder)).IsTypeOf<Border>();
        var checkBox = Styled(new CheckBox { IsChecked = true }, LightSource, layout: false);
        await Assert.That(Part(checkBox, "RootBorder")).IsNotNull();
        await Assert.That(Part(checkBox, "ControlIcon")).IsNotNull();
        await Assert.That(Part(checkBox, PresenterName)).IsTypeOf<ContentPresenter>();
        var radio = Styled(new RadioButton(), LightSource, layout: false);
        await Assert.That(Part(radio, "OuterEllipse")).IsNotNull();
        await Assert.That(Part(radio, "CheckGlyph")).IsNotNull();
    }

    /// <summary>The text controls get their templates with the content host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextControlsHaveTheContentHost()
    {
        await Assert.That(Part(Styled(new TextBox(), LightSource, layout: false), ContentHost)).IsNotNull();
        await Assert.That(Part(Styled(new PasswordBox(), LightSource, layout: false), ContentHost)).IsNotNull();
        await Assert.That(Part(Styled(new RichTextBox(), LightSource, layout: false), ContentHost)).IsNotNull();
        await Assert.That(Styled(new Label(), LightSource, layout: false).Template).IsNotNull();
        await Assert.That(Styled(new ToolTip(), LightSource, layout: false).Template).IsNotNull();
    }

    /// <summary>The scroll bar and the scroll viewer get the parts that their code looks up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollingControlsHaveTheirParts()
    {
        var scrollBar = Styled(new ScrollBar(), LightSource, layout: false);
        await Assert.That(Part(scrollBar, Track)).IsTypeOf<Track>();
        var scrollViewer = Styled(new ScrollViewer(), LightSource, layout: false);
        await Assert.That(Part(scrollViewer, "PART_ScrollContentPresenter")).IsNotNull();
        await Assert.That(Part(scrollViewer, "PART_VerticalScrollBar")).IsTypeOf<ScrollBar>();
        await Assert.That(Part(scrollViewer, "PART_HorizontalScrollBar")).IsTypeOf<ScrollBar>();
    }

    /// <summary>The range controls get the track of their template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RangeControlsHaveTheirTrack()
    {
        await Assert.That(Part(Styled(new Slider(), LightSource), Track)).IsTypeOf<Track>();
        var progressBar = Styled(new ProgressBar { Value = ProgressValue }, LightSource);
        await Assert.That(Part(progressBar, Track)).IsNotNull();
        await Assert.That(Part(progressBar, "PART_Indicator")).IsNotNull();
    }

    /// <summary>The selector controls get their templates with the parts that their code looks up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectorsHaveTheirParts()
    {
        var comboBox = Styled(new ComboBox(), LightSource, layout: false);
        await Assert.That(Part(comboBox, "PART_Popup")).IsTypeOf<Popup>();
        await Assert.That(Part(comboBox, ToggleName)).IsTypeOf<ToggleButton>();
        await Assert.That(Part(Styled(new ListBox(), LightSource, layout: false), ContentHost)).IsNotNull();
        await Assert.That(Styled(new ListView(), LightSource, layout: false).Template).IsNotNull();
        await Assert.That(Styled(new TreeView(), LightSource, layout: false).Template).IsNotNull();
        var tabControl = Styled(new TabControl(), LightSource, layout: false);
        await Assert.That(Part(tabControl, "PART_SelectedContentHost")).IsNotNull();
        await Assert.That(Part(tabControl, "HeaderPanel")).IsTypeOf<TabPanel>();
    }

    /// <summary>The menus, the expander and the bars get their templates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContainersHaveTheirTemplates()
    {
        await Assert.That(Styled(new Expander(), LightSource, layout: false).Template).IsNotNull();
        await Assert.That(Styled(new GroupBox(), LightSource, layout: false).Template).IsNotNull();
        await Assert.That(Styled(new StatusBar(), LightSource, layout: false).Template).IsNotNull();
        var toolBar = Styled(new ToolBar(), LightSource, layout: false);
        await Assert.That(Part(toolBar, "PART_ToolBarPanel")).IsNotNull();
        await Assert.That(Part(toolBar, "PART_ToolBarOverflowPanel")).IsNotNull();
        await Assert.That(Styled(new Menu(), LightSource, layout: false).Template).IsNotNull();
        await Assert.That(Styled(new ContextMenu(), LightSource, layout: false).Template).IsNotNull();
    }

    /// <summary>The calendar, the date picker and the data grid get the parts that their code looks up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DateAndGridControlsHaveTheirParts()
    {
        await Assert.That(Part(Styled(new Calendar(), LightSource, layout: false), "PART_Root")).IsNotNull();
        var datePicker = Styled(new DatePicker(), LightSource, layout: false);
        await Assert.That(Part(datePicker, "PART_Popup")).IsTypeOf<Popup>();
        await Assert.That(Part(datePicker, "PART_Button")).IsNotNull();
        await Assert.That(Part(Styled(new DataGrid(), LightSource, layout: false), "DG_ScrollViewer")).IsTypeOf<ScrollViewer>();
    }

    /// <summary>The window and the navigation window get their templates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowsHaveTheirTemplates()
    {
        var window = Styled(new Window(), LightSource, layout: false);
        await Assert.That(window.Template).IsNotNull();
        await Assert.That(window.Template.FindName(PresenterName, window)).IsTypeOf<ContentPresenter>();
        var navigationWindow = Styled(new NavigationWindow(), LightSource, layout: false);
        await Assert.That(navigationWindow.Template).IsNotNull();
    }

    /// <summary>Gets the color of the background of a border.</summary>
    /// <param name="border">The border.</param>
    /// <returns>The color of its solid color brush.</returns>
    private static Color ColorOf(Border border) => border.Background is SolidColorBrush brush ? brush.Color : default;

    /// <summary>Finds a named part of the template of a control.</summary>
    /// <param name="control">The control whose template is searched.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part, or null.</returns>
    private static object? Part(Control control, string name) => control.Template?.FindName(name, control);

    /// <summary>Merges a dictionary into the resources of the control and applies its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to style.</param>
    /// <param name="source">The source of the dictionary.</param>
    /// <param name="layout">Whether to measure and arrange the control, which needs a text measurer for controls that show text.</param>
    /// <returns>The same control, styled.</returns>
    private static T Styled<T>(T control, string source, bool layout = true)
        where T : Control
    {
        control.Resources.MergedDictionaries.Add(new() { Source = new(source, UriKind.Absolute) });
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
}
