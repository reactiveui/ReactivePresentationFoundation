// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a panel enumerating <c>InternalChildren</c> sees the same children as <c>Children</c>.</summary>
public sealed class PanelInternalChildrenTests
{
    /// <summary>The number of children added in each scenario.</summary>
    private const int ChildCount = 3;

    /// <summary>The number of children created by the template factory.</summary>
    private const int TemplateChildCount = 2;

    /// <summary>The height of each child.</summary>
    private const double ChildHeight = 10;

    /// <summary>The available measure size.</summary>
    private const double AvailableSize = 100;

    /// <summary>Verifies a panel used directly with Children enumerates its children through InternalChildren.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InternalChildrenIsTheChildrenCollectionOfAPlainPanel()
    {
        var panel = new InternalChildrenPanel();
        for (var index = 0; index < ChildCount; index++)
        {
            _ = panel.Children.Add(new Border { Height = ChildHeight });
        }

        await Assert.That(panel.Exposed).IsSameReferenceAs(panel.Children);
        await Assert.That(panel.Exposed.Count).IsEqualTo(ChildCount);

        panel.Measure(new(AvailableSize, AvailableSize));
        panel.Arrange(new(0, 0, AvailableSize, AvailableSize));

        await Assert.That(panel.MeasuredChildren).IsEqualTo(ChildCount);
        await Assert.That(panel.ArrangedChildren).IsEqualTo(ChildCount);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(ChildCount * ChildHeight);
    }

    /// <summary>Verifies a panel enumerating InternalChildren sees children added before the panel is attached to a parent.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InternalChildrenSeesChildrenOfPanelNestedInAContentControl()
    {
        var panel = new InternalChildrenPanel();
        _ = panel.Children.Add(new Border { Height = ChildHeight });
        var host = new ContentControl { Content = panel };

        host.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(panel.MeasuredChildren).IsEqualTo(1);
        await Assert.That(panel.Exposed.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a panel created by a template factory with child factories enumerates its children through InternalChildren.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InternalChildrenSeesChildrenCreatedByATemplateFactory()
    {
        var root = new FrameworkElementFactory(typeof(InternalChildrenPanel));
        root.AppendChild(new(typeof(Border)));
        root.AppendChild(new(typeof(Border)));
        var control = new Control { Template = new ControlTemplate { VisualTree = root } };

        control.Measure(new(AvailableSize, AvailableSize));

        var panel = (InternalChildrenPanel)control.VisualChildren[0];
        await Assert.That(panel.Exposed.Count).IsEqualTo(TemplateChildCount);
        await Assert.That(panel.MeasuredChildren).IsEqualTo(TemplateChildCount);
    }

    /// <summary>Verifies an items host panel enumerates its generated children through InternalChildren.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InternalChildrenOfAnItemsHostIsTheGeneratedChildren()
    {
        var items = new ItemsControl
        {
            ItemsPanel = new(new FrameworkElementFactory(typeof(InternalChildrenPanel))),
            ItemTemplate = new() { Factory = static _ => new Border() },
            ItemsSource = new[] { "a", "b", "c" },
        };

        items.Measure(new(AvailableSize, AvailableSize));

        var panel = (InternalChildrenPanel)items.VisualChildren[0];
        await Assert.That(panel.Exposed.Count).IsEqualTo(ChildCount);
        await Assert.That(panel.Exposed).IsSameReferenceAs(panel.Children);
        await Assert.That(panel.MeasuredChildren).IsEqualTo(ChildCount);
    }

    /// <summary>A panel that lays out through <c>InternalChildren</c> as WPF panels do.</summary>
    private sealed class InternalChildrenPanel : Panel
    {
        /// <summary>Gets the number of children seen by the last measure.</summary>
        internal int MeasuredChildren { get; private set; }

        /// <summary>Gets the number of children seen by the last arrange.</summary>
        internal int ArrangedChildren { get; private set; }

        /// <summary>Gets the protected children collection.</summary>
        internal UIElementCollection Exposed => InternalChildren;

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            MeasuredChildren = 0;
            var height = 0.0;
            foreach (UIElement child in InternalChildren)
            {
                child.Measure(availableSize);
                height += child.DesiredSize.Height;
                MeasuredChildren++;
            }

            return new(0, height);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            ArrangedChildren = 0;
            var top = 0.0;
            foreach (UIElement child in InternalChildren)
            {
                child.Arrange(new(0, top, finalSize.Width, child.DesiredSize.Height));
                top += child.DesiredSize.Height;
                ArrangedChildren++;
            }

            return finalSize;
        }
    }
}
