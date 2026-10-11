// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Tests for the control parity members.</summary>
public class ControlParityTests
{
    /// <summary>Verifies the content presence property follows the content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HasContentFollowsContent()
    {
        var control = new ContentControl();
        await Assert.That(control.HasContent).IsFalse();
        control.Content = "x";
        await Assert.That(control.HasContent).IsTrue();
        control.Content = null;
        await Assert.That(control.HasContent).IsFalse();
    }

    /// <summary>Verifies presenter defaults and round-trips.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentPresenterDefaults()
    {
        var presenter = new ContentPresenter();
        await Assert.That(presenter.ContentSource).IsEqualTo("Content");
        await Assert.That(presenter.RecognizesAccessKey).IsFalse();
        presenter.RecognizesAccessKey = true;
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
    }

    /// <summary>Verifies grid shared-size scope and grid lines round-trip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GridSharedSizeScopeAndLines()
    {
        var grid = new Grid();
        await Assert.That(Grid.GetIsSharedSizeScope(grid)).IsFalse();
        Grid.SetIsSharedSizeScope(grid, true);
        await Assert.That(Grid.GetIsSharedSizeScope(grid)).IsTrue();
        grid.ShowGridLines = true;
        await Assert.That(grid.ShowGridLines).IsTrue();
        await Assert.That(grid.ShouldSerializeRowDefinitions()).IsFalse();
        grid.RowDefinitions.Add(new());
        await Assert.That(grid.ShouldSerializeRowDefinitions()).IsTrue();
    }

    /// <summary>Verifies button flags, label target and image stretch direction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SimpleControlProperties()
    {
        var button = new Button { IsCancel = true, IsDefault = true };
        await Assert.That(button.IsCancel).IsTrue();
        await Assert.That(button.IsDefault).IsTrue();
        await Assert.That(button.IsDefaulted).IsFalse();

        var target = new TextBox();
        var label = new Label { Target = target };
        await Assert.That(label.Target).IsSameReferenceAs(target);

        var image = new Image();
        await Assert.That(image.StretchDirection).IsEqualTo(StretchDirection.Both);
        image.StretchDirection = StretchDirection.DownOnly;
        await Assert.That(image.StretchDirection).IsEqualTo(StretchDirection.DownOnly);
    }

    /// <summary>Verifies logical orientation exposure on panels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PanelLogicalOrientation()
    {
        await Assert.That(new Canvas().HasLogicalOrientationPublic).IsFalse();
        var stack = new StackPanel { Orientation = Orientation.Horizontal };
        await Assert.That(stack.HasLogicalOrientationPublic).IsTrue();
        await Assert.That(stack.LogicalOrientationPublic).IsEqualTo(Orientation.Horizontal);
    }
}
