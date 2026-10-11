// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using OperationsDashboard.Controls;

namespace RPF.Dashboard.Content.Tests;

/// <summary>Checks the catalog's forward name binding around content ownership and layout.</summary>
[NotInParallel]
public sealed class DashboardForwardBindingTests
{
    /// <summary>The first source update.</summary>
    private const string FirstUpdate = "forward source updated";

    /// <summary>The second owner's source value.</summary>
    private const string SecondOwner = "second owner";

    /// <summary>The registered source name.</summary>
    private const string SourceName = "namedSource";

    /// <summary>The layout width.</summary>
    private const int LayoutWidth = 900;

    /// <summary>The layout height.</summary>
    private const int LayoutHeight = 1700;

    /// <summary>A later named source remains observable through the assembled visual tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForwardNamedTextFollowsSource()
    {
        var catalog = new ControlCatalog();
        var source = (TextBlock)catalog.FindName("CatalogUserControlContext")!;
        var target = (TextBlock)catalog.FindName("CatalogDecoratorContext")!;
        source.Text = FirstUpdate;
        var actual = target.Text;
        source.Text = "second source update";
        var observed = target.Text;
        var previous = System.Windows.Media.TextServices.Measurer;
        string afterLayout;
        bool templateMaterialized;
        try
        {
            System.Windows.Media.TextServices.Measurer = new TestMeasurer();
            catalog.Measure(new(LayoutWidth, LayoutHeight));
            catalog.Arrange(new(0, 0, LayoutWidth, LayoutHeight));
            catalog.UpdateLayout();
            var content = (System.Windows.Media.Visual)catalog.FindName("CatalogGrid")!;
            var presenter = System.Windows.Media.VisualTreeHelper.GetParent(content) as System.Windows.FrameworkElement;
            templateMaterialized = ReferenceEquals(presenter?.TemplatedParent, catalog);
            source.Text = "after template layout";
            afterLayout = target.Text;
        }
        finally
        {
            System.Windows.Media.TextServices.Measurer = previous;
        }

        await Assert.That(actual).IsEqualTo(FirstUpdate);
        await Assert.That(observed).IsEqualTo("second source update");
        await Assert.That(templateMaterialized).IsTrue();
        await Assert.That(afterLayout).IsEqualTo("after template layout");
    }

    /// <summary>Changing a detached content root's logical owner refreshes its named binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentOwnerChangesRefreshNamedBinding()
    {
        var first = new ContentControl();
        var second = new ContentControl();
        System.Windows.NameScope.SetNameScope(first, new System.Windows.NameScope());
        System.Windows.NameScope.SetNameScope(second, new System.Windows.NameScope());
        var firstSource = new TextBlock { Text = "first owner" };
        var secondSource = new TextBlock { Text = SecondOwner };
        first.RegisterName(SourceName, firstSource);
        second.RegisterName(SourceName, secondSource);
        var target = new TextBlock();
        var panel = new StackPanel();
        _ = panel.Children.Add(target);
        _ = target.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Text") { ElementName = SourceName });
        first.Content = panel;
        var firstResult = target.Text;
        first.Content = null;
        second.Content = panel;
        var secondResult = target.Text;
        firstSource.Text = "stale owner";
        var afterOldChange = target.Text;
        secondSource.Text = "current owner";
        var afterNewChange = target.Text;
        await Assert.That(firstResult).IsEqualTo("first owner");
        await Assert.That(secondResult).IsEqualTo(SecondOwner);
        await Assert.That(afterOldChange).IsEqualTo(SecondOwner);
        await Assert.That(afterNewChange).IsEqualTo("current owner");
    }

    /// <summary>Provides deterministic text dimensions for the layout transition.</summary>
    private sealed class TestMeasurer : System.Windows.Media.ITextMeasurer
    {
        /// <inheritdoc />
        public System.Windows.Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
