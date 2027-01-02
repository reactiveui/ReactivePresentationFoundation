// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Navigation;

namespace RPF.ThemedControlsAot;

/// <summary>
/// Checks that the dictionaries of the Fluent theme load by their source, and that controls with a Fluent dictionary in their
/// resources get the Fluent template and lay out. The theme manager of <c>Application.ThemeMode</c> loads the same sources.
/// </summary>
[NotInParallel]
public sealed class FluentThemedControlTests
{
    /// <summary>The URI prefix of the theme dictionaries, as the theme manager writes it.</summary>
    private const string ThemePrefix = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/";

    /// <summary>The URI prefix of the color dictionaries.</summary>
    private const string ColorPrefix = "pack://application:,,,/PresentationFramework.Fluent;component/Resources/Theme/";

    /// <summary>The source of the light theme dictionary.</summary>
    private const string LightSource = $"{ThemePrefix}Fluent.Light.xaml";

    /// <summary>The maximum of a range control.</summary>
    private const double RangeMaximum = 10;

    /// <summary>The value of a range control.</summary>
    private const double RangeValue = 3;

    /// <summary>The size of content that needs scroll bars.</summary>
    private const double ScrollExtent = 600;

    /// <summary>The name of the content presenter part.</summary>
    private const string PresenterName = nameof(ContentPresenter);

    /// <summary>The side of the space that a control is given.</summary>
    private const double Extent = 300;

    /// <summary>The name of the part of a text control that hosts its text.</summary>
    private const string ContentHost = "PART_ContentHost";

    /// <summary>The name of the part of a range control that holds its track.</summary>
    private const string Track = "PART_Track";

    /// <summary>The text measurer that was installed before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Registers the pack URI scheme before a test builds the URI of a source.</summary>
    static FluentThemedControlTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>Installs a measurer, as layout of text needs one.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new RPF.Presentation.Tests.ContentPointerTextMeasurer();
    }

    /// <summary>Restores the measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Every dictionary of the theme assembly loads by its source, without loading the assembly by name.</summary>
    /// <param name="source">The source.</param>
    /// <param name="hasStyles">Whether the dictionary holds the styles.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments($"{ThemePrefix}Fluent.xaml", true)]
    [Arguments(LightSource, true)]
    [Arguments($"{ThemePrefix}Fluent.Dark.xaml", true)]
    [Arguments($"{ThemePrefix}Fluent.HC.xaml", true)]
    [Arguments($"{ColorPrefix}Light.xaml", false)]
    [Arguments($"{ColorPrefix}Dark.xaml", false)]
    [Arguments($"{ColorPrefix}HC.xaml", false)]
    public async Task DictionaryLoadsBySource(string source, bool hasStyles)
    {
        var dictionary = new ResourceDictionary { Source = new(source, UriKind.Absolute) };
        await Assert.That(dictionary.Contains(typeof(Button))).IsEqualTo(hasStyles);
        await Assert.That(dictionary.Count).IsGreaterThan(0);
    }

    /// <summary>A button gets the Fluent template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ButtonGetsTheFluentTemplate() => AssertTemplated(new Button { Content = "Button" }, "ContentBorder", PresenterName);

    /// <summary>A check box gets the Fluent template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task CheckBoxGetsTheFluentTemplate() => AssertTemplated(new CheckBox { Content = "Check", IsChecked = true }, "RootBorder");

    /// <summary>A text box gets the Fluent template with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task TextBoxGetsTheFluentTemplate() => AssertTemplated(new TextBox { Text = "text" }, ContentHost);

    /// <summary>A combo box gets the Fluent template with its popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ComboBoxGetsTheFluentTemplate() => AssertTemplated(new ComboBox { ItemsSource = new[] { "one", "two" }, SelectedIndex = 0 }, "PART_Popup");

    /// <summary>A list box gets the Fluent template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ListBoxGetsTheFluentTemplate() => AssertTemplated(new ListBox { ItemsSource = new[] { "one", "two" } });

    /// <summary>A scroll viewer gets the Fluent template with its scroll bars.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ScrollViewerGetsTheFluentTemplate() =>
        AssertTemplated(new ScrollViewer { Content = new Border { Width = ScrollExtent, Height = ScrollExtent } }, "PART_ScrollContentPresenter", "PART_VerticalScrollBar");

    /// <summary>A slider gets the Fluent template with its track.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task SliderGetsTheFluentTemplate() => AssertTemplated(new Slider { Maximum = RangeMaximum, Value = RangeValue }, Track);

    /// <summary>A progress bar gets the Fluent template with its indicator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ProgressBarGetsTheFluentTemplate() => AssertTemplated(new ProgressBar { Maximum = RangeMaximum, Value = RangeValue }, "PART_Indicator");

    /// <summary>A tab control gets the Fluent template with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task TabControlGetsTheFluentTemplate() =>
        AssertTemplated(new TabControl { Items = { new TabItem { Header = "one", Content = new Border() } } }, "PART_SelectedContentHost");

    /// <summary>A menu gets the Fluent template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task MenuGetsTheFluentTemplate() => AssertTemplated(new Menu { Items = { new MenuItem { Header = "File" } } });

    /// <summary>A data grid gets the Fluent template with its scroll viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataGridGetsTheFluentTemplate()
    {
        var grid = new DataGrid { AutoGenerateColumns = false };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name" });
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Done" });
        _ = grid.Items.Add("One");
        _ = grid.Items.Add("Two");
        await AssertTemplated(grid, "DG_ScrollViewer");
    }

    /// <summary>A window gets the Fluent template and the style of the window, which a theme manager sets, lays out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowGetsTheFluentTemplate()
    {
        var window = new Window { Width = Extent, Height = Extent, Content = new Border() };
        window.Resources.MergedDictionaries.Add(new() { Source = new(LightSource, UriKind.Absolute) });
        window.SetResourceReference(FrameworkElement.StyleProperty, typeof(Window));
        _ = window.ApplyTemplate();
        window.Measure(new(Extent, Extent));
        window.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(window.Template).IsNotNull();
        await Assert.That(window.Template?.FindName(PresenterName, window)).IsNotNull();
    }

    /// <summary>A navigation window gets a template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationWindowGetsTheFluentTemplate()
    {
        var window = new NavigationWindow { Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        window.Resources.MergedDictionaries.Add(new() { Source = new(LightSource, UriKind.Absolute) });
        window.SetResourceReference(FrameworkElement.StyleProperty, typeof(NavigationWindow));
        window.BeginInit();
        window.EndInit();
        _ = window.ApplyTemplate();
        window.Measure(new(Extent, Extent));
        window.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(window.Template).IsNotNull();
    }

    /// <summary>Puts a control with the Fluent light dictionary in a fixed size host, applies its template, lays it out, and checks the template root and the named parts.</summary>
    /// <param name="control">The control.</param>
    /// <param name="parts">The names of the template parts that the control looks up.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTemplated(Control control, params string[] parts)
    {
        control.Resources.MergedDictionaries.Add(new() { Source = new(LightSource, UriKind.Absolute) });
        var host = new Grid { Width = Extent, Height = Extent };
        _ = host.Children.Add(control);
        _ = control.ApplyTemplate();
        host.Measure(new(Extent, Extent));
        host.Arrange(new(0, 0, Extent, Extent));
        host.UpdateLayout();
        await Assert.That(control.Template).IsNotNull();
        await Assert.That(control.Template?.VisualTree).IsNotNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(control)).IsGreaterThan(0);
        foreach (var part in parts)
        {
            await Assert.That(control.Template?.FindName(part, control)).IsNotNull();
        }
    }
}
