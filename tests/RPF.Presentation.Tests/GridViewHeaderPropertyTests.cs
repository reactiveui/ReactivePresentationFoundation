// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies how the column header properties of the grid view and of its columns shape the generated headers, and how they follow changes.</summary>
[NotInParallel]
public sealed class GridViewHeaderPropertyTests
{
    /// <summary>The string format of the grid view.</summary>
    private const string ViewFormat = "[{0}]";

    /// <summary>The string format of a column.</summary>
    private const string ColumnFormat = "<{0}>";

    /// <summary>The tool tip of the grid view.</summary>
    private const string ViewTip = "view tip";

    /// <summary>The tool tip a header sets itself.</summary>
    private const string OwnTip = "own tip";

    /// <summary>The number of columns of the probes.</summary>
    private const int ColumnCount = 2;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The container style of a column wins over the one of the grid view, and the one of the grid view applies when the column has none; both follow changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContainerStyleOfTheColumnWinsOverTheViewStyle()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var header = GridViewTestHost.Headers(listView)[0];
        var viewStyle = new Style(typeof(GridViewColumnHeader));
        var columnStyle = new Style(typeof(GridViewColumnHeader));

        view.ColumnHeaderContainerStyle = viewStyle;
        var fromView = header.Style;
        view.Columns[0].HeaderContainerStyle = columnStyle;
        var fromColumn = header.Style;
        view.Columns[0].HeaderContainerStyle = null;
        var backToView = header.Style;
        view.ColumnHeaderContainerStyle = null;

        await Assert.That(fromView).IsSameReferenceAs(viewStyle);
        await Assert.That(fromColumn).IsSameReferenceAs(columnStyle);
        await Assert.That(backToView).IsSameReferenceAs(viewStyle);
        await Assert.That(header.Style).IsNotSameReferenceAs(viewStyle);
    }

    /// <summary>The template, the template selector and the string format of a column win over those of the grid view and follow changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateSelectorAndStringFormatFollowColumnThenView()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var header = GridViewTestHost.Headers(listView)[0];
        var viewTemplate = new DataTemplate { VisualTree = new(typeof(Border)) };
        var columnTemplate = new DataTemplate { VisualTree = new(typeof(Border)) };
        var viewSelector = new FixedSelector(viewTemplate);
        var columnSelector = new FixedSelector(columnTemplate);

        view.ColumnHeaderTemplate = viewTemplate;
        view.ColumnHeaderTemplateSelector = viewSelector;
        view.ColumnHeaderStringFormat = ViewFormat;
        var fromView = (header.ContentTemplate, header.ContentTemplateSelector, header.ContentStringFormat);
        view.Columns[0].HeaderTemplate = columnTemplate;
        view.Columns[0].HeaderTemplateSelector = columnSelector;
        view.Columns[0].HeaderStringFormat = ColumnFormat;
        var fromColumn = (header.ContentTemplate, header.ContentTemplateSelector, header.ContentStringFormat);
        view.Columns[0].HeaderTemplate = null;
        view.Columns[0].HeaderTemplateSelector = null;
        view.Columns[0].HeaderStringFormat = null;
        var backToView = (header.ContentTemplate, header.ContentTemplateSelector, header.ContentStringFormat);

        await Assert.That(fromView.ContentTemplate).IsSameReferenceAs(viewTemplate);
        await Assert.That(fromView.ContentTemplateSelector).IsSameReferenceAs(viewSelector);
        await Assert.That(fromView.ContentStringFormat).IsEqualTo(ViewFormat);
        await Assert.That(fromColumn.ContentTemplate).IsSameReferenceAs(columnTemplate);
        await Assert.That(fromColumn.ContentTemplateSelector).IsSameReferenceAs(columnSelector);
        await Assert.That(fromColumn.ContentStringFormat).IsEqualTo(ColumnFormat);
        await Assert.That(backToView.ContentTemplate).IsSameReferenceAs(viewTemplate);
        await Assert.That(backToView.ContentTemplateSelector).IsSameReferenceAs(viewSelector);
        await Assert.That(backToView.ContentStringFormat).IsEqualTo(ViewFormat);
    }

    /// <summary>The context menu and the tool tip of the grid view reach every column header and the padding header, and follow changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContextMenuAndToolTipReachAllHeadersIncludingPadding()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var menu = new ContextMenu();

        view.ColumnHeaderContextMenu = menu;
        view.ColumnHeaderToolTip = ViewTip;
        var padding = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Padding);
        var second = GridViewTestHost.Headers(listView)[1];
        var shown = (HeaderTip: second.ToolTip, HeaderMenu: second.ContextMenu, PaddingTip: padding.ToolTip, PaddingMenu: padding.ContextMenu);
        view.ColumnHeaderToolTip = null;
        view.ColumnHeaderContextMenu = null;

        await Assert.That(shown.HeaderTip).IsEqualTo(ViewTip);
        await Assert.That(shown.HeaderMenu).IsSameReferenceAs(menu);
        await Assert.That(shown.PaddingTip).IsEqualTo(ViewTip);
        await Assert.That(shown.PaddingMenu).IsSameReferenceAs(menu);
        await Assert.That(GridViewTestHost.Headers(listView)[1].ToolTip).IsNull();
        await Assert.That(padding.ContextMenu).IsNull();
    }

    /// <summary>A header that the application supplies as the header of a column takes the values of the grid view, unless the application set the property itself.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SuppliedHeaderKeepsValuesTheApplicationSetAndTakesTheOthers()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var plain = new GridViewColumnHeader { Content = "plain" };
        var own = new GridViewColumnHeader { Content = "own", ToolTip = OwnTip };

        view.Columns[0].Header = plain;
        view.Columns[1].Header = own;
        view.ColumnHeaderToolTip = ViewTip;
        GridViewTestHost.Layout(listView);

        await Assert.That(GridViewTestHost.Headers(listView)[0]).IsSameReferenceAs(plain);
        await Assert.That(GridViewTestHost.Headers(listView)[1]).IsSameReferenceAs(own);
        await Assert.That(plain.ToolTip).IsEqualTo(ViewTip);
        await Assert.That(own.ToolTip).IsEqualTo(OwnTip);
        view.ColumnHeaderToolTip = null;
        await Assert.That(plain.ToolTip).IsNull();
        await Assert.That(own.ToolTip).IsEqualTo(OwnTip);
    }

    /// <summary>Changing the header of a column at run time changes the content of the generated header and keeps the header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChangingTheColumnHeaderUpdatesTheContent()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var header = GridViewTestHost.Headers(listView)[0];

        view.Columns[0].Header = "Z";
        GridViewTestHost.Layout(listView);

        await Assert.That(GridViewTestHost.Headers(listView)[0]).IsSameReferenceAs(header);
        await Assert.That(header.Content).IsEqualTo("Z");
    }

    /// <summary>Adding and removing columns adds and removes headers without disturbing the others.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AddingAndRemovingColumnsKeepsTheOtherHeaders()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var first = GridViewTestHost.Headers(listView)[0];
        view.ColumnHeaderToolTip = ViewTip;

        view.Columns.Add(new GridViewColumn { Header = "C", Width = GridViewTestHost.ColumnWidth });
        GridViewTestHost.Layout(listView);
        var added = GridViewTestHost.Headers(listView);
        view.Columns.RemoveAt(1);
        GridViewTestHost.Layout(listView);
        var removed = GridViewTestHost.Headers(listView);

        await Assert.That(added.Count).IsEqualTo(ColumnCount + 1);
        await Assert.That(added[2].ToolTip).IsEqualTo(ViewTip);
        await Assert.That(removed.Count).IsEqualTo(ColumnCount);
        await Assert.That(removed[0]).IsSameReferenceAs(first);
        await Assert.That(removed[1].Content).IsEqualTo("C");
    }

    /// <summary>A selector that always picks the same template.</summary>
    private sealed class FixedSelector : DataTemplateSelector
    {
        /// <summary>The template that is picked.</summary>
        private readonly DataTemplate _template;

        /// <summary>Initializes a new instance of the <see cref="FixedSelector"/> class.</summary>
        /// <param name="template">The template that is picked.</param>
        internal FixedSelector(DataTemplate template) => _template = template;

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object? item, DependencyObject container) => _template;
    }
}
