// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the ItemsControl public surface added for WPF parity.</summary>
[NotInParallel]
public sealed class ItemsControlParityTests
{
    /// <summary>The alternation count used by the fixture.</summary>
    private const int Alternation = 2;

    /// <summary>The measure extent.</summary>
    private const double Extent = 200;

    /// <summary>The index of the third container.</summary>
    private const int Third = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Defaults match WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var control = new ItemsControl();

        await Assert.That(control.AlternationCount).IsEqualTo(0);
        await Assert.That(control.ItemsPanel).IsNotNull();
        await Assert.That(control.ItemContainerStyle).IsNull();
        await Assert.That(control.ItemStringFormat).IsNull();
        await Assert.That(control.ShouldSerializeGroupStyle()).IsFalse();
        await Assert.That(() => control.AlternationCount = -1).Throws<ArgumentException>();
    }

    /// <summary>Alternation indexes cycle across generated containers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AlternationIndexCycles()
    {
        var control = new ItemsControl { AlternationCount = Alternation };
        _ = control.Items.Add("a");
        _ = control.Items.Add("b");
        _ = control.Items.Add("c");
        control.Measure(new(Extent, Extent));

        await Assert.That(ItemsControl.GetAlternationIndex(control.ItemContainerGenerator.ContainerFromIndex(0)!)).IsEqualTo(0);
        await Assert.That(ItemsControl.GetAlternationIndex(control.ItemContainerGenerator.ContainerFromIndex(1)!)).IsEqualTo(1);
        await Assert.That(ItemsControl.GetAlternationIndex(control.ItemContainerGenerator.ContainerFromIndex(Third)!)).IsEqualTo(0);
    }

    /// <summary>Containers map back to their owner and the style is applied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContainersMapToOwnerAndReceiveStyle()
    {
        var style = new Style(typeof(ContentPresenter));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, "styled"));
        var control = new ItemsControl { ItemContainerStyle = style };
        _ = control.Items.Add("a");
        control.Measure(new(Extent, Extent));
        var container = control.ItemContainerGenerator.ContainerFromIndex(0)!;

        await Assert.That(ItemsControl.ItemsControlFromItemContainer(container)).IsEqualTo(control);
        await Assert.That(control.ContainerFromElement(container)).IsEqualTo(container);
        await Assert.That(((FrameworkElement)container).Tag).IsEqualTo("styled");
    }
}
