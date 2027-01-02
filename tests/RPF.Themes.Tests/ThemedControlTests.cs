// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Navigation;

namespace RPF.ThemedControlsAot;

/// <summary>Checks that the built-in controls get their Aero2 theme template and lay out.</summary>
[NotInParallel]
public sealed class ThemedControlTests
{
    /// <summary>The side of the space that a control is given.</summary>
    private const double Extent = 300;

    /// <summary>Half of the side of the space that a control is given.</summary>
    private const double HalfExtent = 150;

    /// <summary>The size of content that needs scroll bars.</summary>
    private const double ScrollExtent = 600;

    /// <summary>The maximum of a range control.</summary>
    private const double RangeMaximum = 10;

    /// <summary>The value of a range control.</summary>
    private const double RangeValue = 3;

    /// <summary>The viewport size of a scroll bar.</summary>
    private const double RangeViewport = 2;

    /// <summary>The name of the part of a text control that hosts its text.</summary>
    private const string ContentHost = "PART_ContentHost";

    /// <summary>The name of the part of a range control that holds its track.</summary>
    private const string Track = "PART_Track";

    /// <summary>The name of the part of a control that holds its popup.</summary>
    private const string PopupPart = "PART_Popup";

    /// <summary>The text measurer that was installed before the test.</summary>
    private ITextMeasurer? _previous;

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

    /// <summary>A button gets the template of the theme and lays out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ButtonGetsItsThemeTemplate() => AssertTemplated(new Button { Content = "Button" });

    /// <summary>A repeat button gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task RepeatButtonGetsItsThemeTemplate() => AssertTemplated(new RepeatButton { Content = "Repeat" });

    /// <summary>A toggle button gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ToggleButtonGetsItsThemeTemplate() => AssertTemplated(new ToggleButton { Content = "Toggle" });

    /// <summary>A check box gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task CheckBoxGetsItsThemeTemplate() => AssertTemplated(new CheckBox { Content = "Check", IsChecked = true });

    /// <summary>A radio button gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task RadioButtonGetsItsThemeTemplate() => AssertTemplated(new RadioButton { Content = "Radio", IsChecked = true });

    /// <summary>A text box gets the template of the theme with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task TextBoxGetsItsThemeTemplate() => AssertTemplated(new TextBox { Text = "Text" }, ContentHost);

    /// <summary>A password box gets the template of the theme with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task PasswordBoxGetsItsThemeTemplate() => AssertTemplated(new PasswordBox(), ContentHost);

    /// <summary>A rich text box gets the template of the theme with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task RichTextBoxGetsItsThemeTemplate() => AssertTemplated(new RichTextBox(), ContentHost);

    /// <summary>A label gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task LabelGetsItsThemeTemplate() => AssertTemplated(new Label { Content = "Label" });

    /// <summary>A combo box with items gets the template of the theme with its popup and the content of the popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComboBoxGetsItsThemeTemplateAndPopupContent()
    {
        var comboBox = new ComboBox { SelectedIndex = 0 };
        _ = comboBox.Items.Add("One");
        _ = comboBox.Items.Add("Two");
        await AssertTemplated(comboBox, PopupPart);
        var popup = (Popup?)comboBox.Template?.FindName(PopupPart, comboBox);
        await Assert.That(popup?.Child).IsNotNull();
    }

    /// <summary>An editable combo box gets the template of the theme with its text box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditableComboBoxGetsItsTextBox()
    {
        var comboBox = new ComboBox { IsEditable = true };
        _ = comboBox.Items.Add("One");
        await AssertTemplated(comboBox, "PART_EditableTextBox", PopupPart);
    }

    /// <summary>A list box with items gets the template of the theme and its item containers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListBoxGetsItsThemeTemplate()
    {
        var listBox = new ListBox();
        _ = listBox.Items.Add("One");
        _ = listBox.Items.Add("Two");
        await AssertTemplated(listBox);
        await Assert.That(listBox.ItemContainerGenerator.ContainerFromIndex(0)).IsNotNull();
    }

    /// <summary>A list view with a grid view gets the template of the theme with its scroll parts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListViewWithGridViewGetsItsThemeTemplate()
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "Name", Width = HalfExtent });
        var listView = new ListView { View = view };
        _ = listView.Items.Add("One");
        _ = listView.Items.Add("Two");
        await AssertTemplated(listView);
    }

    /// <summary>A tree view with items gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeViewGetsItsThemeTemplate()
    {
        var root = new TreeViewItem { Header = "Root", IsExpanded = true };
        _ = root.Items.Add(new TreeViewItem { Header = "Child" });
        var treeView = new TreeView();
        _ = treeView.Items.Add(root);
        await AssertTemplated(treeView);
        await Assert.That(root.Template).IsNotNull();
    }

    /// <summary>A tab control with tabs gets the template of the theme with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabControlGetsItsThemeTemplate()
    {
        var tabControl = new TabControl();
        _ = tabControl.Items.Add(new TabItem { Header = "First", Content = "One" });
        _ = tabControl.Items.Add(new TabItem { Header = "Second", Content = "Two" });
        await AssertTemplated(tabControl, "PART_SelectedContentHost");
    }

    /// <summary>A menu with a menu item that has a sub item gets the template of the theme with the popup of the item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuAndMenuItemGetTheirThemeTemplates()
    {
        var item = new MenuItem { Header = "File" };
        _ = item.Items.Add(new MenuItem { Header = "Open" });
        var menu = new Menu();
        _ = menu.Items.Add(item);
        await AssertTemplated(menu);
        await Assert.That(item.Template).IsNotNull();
        await Assert.That(item.Template?.FindName(PopupPart, item)).IsNotNull();
    }

    /// <summary>A context menu gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextMenuGetsItsThemeTemplate()
    {
        var menu = new ContextMenu();
        _ = menu.Items.Add(new MenuItem { Header = "Copy" });
        await AssertTemplated(menu);
    }

    /// <summary>A tool bar gets the template of the theme with its panels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToolBarGetsItsThemeTemplate()
    {
        var toolBar = new ToolBar();
        _ = toolBar.Items.Add(new Button { Content = "Run" });
        await AssertTemplated(toolBar, "PART_ToolBarPanel", "PART_ToolBarOverflowPanel");
    }

    /// <summary>A status bar gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StatusBarGetsItsThemeTemplate()
    {
        var statusBar = new StatusBar();
        _ = statusBar.Items.Add(new StatusBarItem { Content = "Ready" });
        await AssertTemplated(statusBar);
    }

    /// <summary>A scroll viewer gets the template of the theme with its scroll bars and content presenter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ScrollViewerGetsItsThemeTemplate() => AssertTemplated(
        new ScrollViewer { Content = new Border { Width = ScrollExtent, Height = ScrollExtent } },
        "PART_ScrollContentPresenter",
        "PART_VerticalScrollBar",
        "PART_HorizontalScrollBar");

    /// <summary>A scroll bar gets the template of the theme with its track.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ScrollBarGetsItsThemeTemplate() => AssertTemplated(new ScrollBar { Maximum = RangeMaximum, ViewportSize = RangeViewport }, Track);

    /// <summary>A slider gets the template of the theme with its track.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task SliderGetsItsThemeTemplate() => AssertTemplated(new Slider { Maximum = RangeMaximum, Value = RangeValue }, Track);

    /// <summary>A progress bar gets the template of the theme with its track and indicator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ProgressBarGetsItsThemeTemplate() => AssertTemplated(new ProgressBar { Maximum = RangeMaximum, Value = RangeValue }, Track, "PART_Indicator");

    /// <summary>An expander gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ExpanderGetsItsThemeTemplate() => AssertTemplated(new Expander { Header = "Header", Content = "Body", IsExpanded = true });

    /// <summary>A group box gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task GroupBoxGetsItsThemeTemplate() => AssertTemplated(new GroupBox { Header = "Header", Content = "Body" });

    /// <summary>A tool tip gets the template of the theme.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ToolTipGetsItsThemeTemplate() => AssertTemplated(new ToolTip { Content = "Tip" });

    /// <summary>A calendar gets the template of the theme with its calendar item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task CalendarGetsItsThemeTemplate() => AssertTemplated(new Calendar(), "PART_CalendarItem");

    /// <summary>A date picker gets the template of the theme with its text box, button and popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task DatePickerGetsItsThemeTemplate() => AssertTemplated(new DatePicker(), "PART_Root", "PART_TextBox", "PART_Button", PopupPart);

    /// <summary>A data grid with columns and rows gets the template of the theme with its scroll viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataGridGetsItsThemeTemplate()
    {
        var grid = new DataGrid { AutoGenerateColumns = false };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name" });
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Done" });
        _ = grid.Items.Add("One");
        _ = grid.Items.Add("Two");
        await AssertTemplated(grid, "DG_ScrollViewer");
    }

    /// <summary>A document viewer gets the template of the theme with its content host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task DocumentViewerGetsItsThemeTemplate() => AssertTemplated(new DocumentViewer(), ContentHost);

    /// <summary>A flow document reader gets a template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task FlowDocumentReaderGetsItsThemeTemplate() => AssertTemplated(new FlowDocumentReader());

    /// <summary>A frame gets the template of the theme with its content presenter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task FrameGetsItsThemeTemplate() => AssertTemplated(new Frame(), "PART_FrameCP");

    /// <summary>A window gets the template of the theme and lays out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowGetsItsThemeTemplate()
    {
        var window = new Window { Width = Extent, Height = Extent, Content = new Border() };
        _ = window.ApplyTemplate();
        window.Measure(new(Extent, Extent));
        window.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(window.Template).IsNotNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(window)).IsGreaterThan(0);
    }

    /// <summary>A navigation window gets the template of the theme with its content presenter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationWindowGetsItsThemeTemplate()
    {
        var window = new NavigationWindow { Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        window.BeginInit();
        window.EndInit();
        _ = window.ApplyTemplate();
        window.Measure(new(Extent, Extent));
        window.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(window.Template).IsNotNull();
        await Assert.That(window.Template?.FindName("PART_NavWinCP", window)).IsNotNull();
    }

    /// <summary>Puts a control in a fixed size host, applies its template, lays it out, and checks the template root and the named parts.</summary>
    /// <param name="control">The control.</param>
    /// <param name="parts">The names of the template parts that the control looks up.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTemplated(Control control, params string[] parts)
    {
        var host = new Grid { Width = Extent, Height = Extent };
        _ = host.Children.Add(control);
        _ = control.ApplyTemplate();
        host.Measure(new(Extent, Extent));
        host.Arrange(new(0, 0, Extent, Extent));
        host.UpdateLayout();
        await Assert.That(control.Template).IsNotNull();
        await Assert.That(control.Template?.VisualTree).IsNotNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(control)).IsGreaterThan(0);
        await Assert.That(control.ActualWidth).IsGreaterThan(0);
        foreach (var part in parts)
        {
            await Assert.That(control.Template?.FindName(part, control)).IsNotNull();
        }
    }
}
