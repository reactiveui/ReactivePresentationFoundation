// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies generated item-host projection through control templates.</summary>
[NotInParallel]
public sealed class ItemsPresenterTests
{
    /// <summary>The deterministic layout extent.</summary>
    private const double Extent = 200;

    /// <summary>The number of retained item containers.</summary>
    private const int ContainerCount = 2;

    /// <summary>The first generated data item.</summary>
    private const string FirstItem = "first";

    /// <summary>The second generated data item.</summary>
    private const string SecondItem = "second";

    /// <summary>Stores the text measurer replaced for deterministic generated content.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>An ItemsPresenter hosts the owner's actual containers and releases them when the template retires.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplatePresenterHostsAndReleasesOwnerContainers()
    {
        ItemsPresenter? presenter = null;
        var items = new ItemsControl
        {
            Template = new ControlTemplate
            {
                Factory = _ => presenter = new(),
            },
        };
        _ = items.Items.Add(FirstItem);
        _ = items.Items.Add(SecondItem);

        Layout(items);
        var host = (StackPanel)VisualTreeHelper.GetChild(presenter!, 0);
        var firstContainer = host.Children[0];

        items.Template = null;
        Layout(items);

        await Assert.That(host.Children.Count).IsEqualTo(ContainerCount);
        await Assert.That(host.Children[0]).IsSameReferenceAs(firstContainer);
        await Assert.That(host.VisualParent).IsSameReferenceAs(items);
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter!)).IsEqualTo(0);
    }

    /// <summary>Collection invalidation reaches the presenter even after its template subtree has valid layout caches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedPresenterRefreshesAfterCollectionChange()
    {
        var items = new ItemsControl
        {
            Template = new ControlTemplate { Factory = static _ => new ItemsPresenter() },
        };
        _ = items.Items.Add(FirstItem);
        Layout(items);
        var presenter = (ItemsPresenter)VisualTreeHelper.GetChild(items, 0);
        var host = (StackPanel)VisualTreeHelper.GetChild(presenter, 0);
        var firstContainer = host.Children[0];

        _ = items.Items.Add(SecondItem);
        Layout(items);

        await Assert.That(host.Children.Count).IsEqualTo(ContainerCount);
        await Assert.That(host.Children[0]).IsSameReferenceAs(firstContainer);
    }

    /// <summary>A ListBox template keeps the transferred generated host visible inside its presenter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListBoxPresenterKeepsGeneratedHostVisible()
    {
        var list = new ListBox
        {
            Template = new ControlTemplate { Factory = static _ => new ItemsPresenter() },
        };
        _ = list.Items.Add(FirstItem);
        _ = list.Items.Add(SecondItem);

        Layout(list);
        var presenter = (ItemsPresenter)VisualTreeHelper.GetChild(list, 0);
        var host = (StackPanel)VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(host.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(host.Children.Count).IsEqualTo(ContainerCount);
        await Assert.That(host.Children[0]).IsTypeOf<ListBoxItem>();
    }

    /// <summary>A detach callback failure is preserved after the host and remaining owner state are restored.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingPresenterDetachStillRestoresGeneratedHost()
    {
        ItemsPresenter? presenter = null;
        var items = new ItemsControl
        {
            DataContext = "owner",
            Template = new ControlTemplate
            {
                Factory = _ => presenter = new() { DataContext = "template" },
            },
        };
        _ = items.Items.Add("item");
        Layout(items);
        var host = (StackPanel)VisualTreeHelper.GetChild(presenter!, 0);
        var expected = new InvalidOperationException("original presenter detach failure");
        var entered = false;
        host.DataContextChanged += (_, _) =>
        {
            if (entered || host.VisualParent is not null)
            {
                return;
            }

            entered = true;
            throw expected;
        };

        var caught = await Assert.That(() => items.Template = null).Throws<InvalidOperationException>();

        await Assert.That(caught).IsSameReferenceAs(expected);
        await Assert.That(entered).IsTrue();
        await Assert.That(host.VisualParent).IsSameReferenceAs(items);
        await Assert.That(VisualTreeHelper.GetChildrenCount(presenter!)).IsEqualTo(0);
        await Assert.That(presenter!.TemplatedParent).IsNull();
    }

    /// <summary>Measures and arranges one templated item owner.</summary>
    /// <param name="element">The owner to lay out.</param>
    private static void Layout(UIElement element)
    {
        element.Measure(new(Extent, Extent));
        element.Arrange(new(0, 0, Extent, Extent));
    }
}
