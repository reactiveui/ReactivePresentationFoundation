// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks that an ancestor search from an element follows the inheritance context after the last parent, as FrameworkObject.GetPreferVisualParent does.</summary>
public sealed class FindAncestorInheritanceContextTests
{
    /// <summary>The name of the element that owns the brush.</summary>
    private const string HostName = "BrushHost";

    /// <summary>The ancestor level that skips the inner border and reaches the one beyond the brush.</summary>
    private const int SecondLevel = 2;

    /// <summary>An element inside the content of a brush finds the element that owns the brush.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElementInBrushContentFindsTheBrushOwner()
    {
        var target = new Border();
        var content = new Border { Child = target };
        var brush = new VisualBrush { Visual = content };
        var host = new Grid { Name = HostName, Tag = brush };

        _ = target.SetBinding(FrameworkElement.TagProperty, CreateHostNameBinding(typeof(Grid)));

        await Assert.That(target.Tag).IsEqualTo(HostName);
        GC.KeepAlive(host);
    }

    /// <summary>The ancestor level counts the elements of the visual tree before the ones reached through the brush.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LevelCountsAncestorsBeforeAndAfterTheBrushHop()
    {
        var target = new Border();
        var inner = new Border { Child = target };
        var outer = new Border { Name = HostName, Tag = new VisualBrush { Visual = inner } };

        _ = target.SetBinding(FrameworkElement.TagProperty, new Binding(nameof(FrameworkElement.Name))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Border), SecondLevel),
        });

        await Assert.That(target.Tag).IsEqualTo(HostName);
        GC.KeepAlive(outer);
    }

    /// <summary>A binding that finds no ancestor resolves when the brush is given to its owner later.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BrushAssignedAfterTheBindingResolvesTheOwner()
    {
        var target = new Border();
        var content = new Border { Child = target };
        var brush = new VisualBrush { Visual = content };
        var host = new Grid { Name = HostName };

        _ = target.SetBinding(FrameworkElement.TagProperty, CreateHostNameBinding(typeof(Grid)));
        var before = target.Tag;
        host.Tag = brush;

        await Assert.That(before).IsNull();
        await Assert.That(target.Tag).IsEqualTo(HostName);
    }

    /// <summary>An element with no parent and no brush still finds no ancestor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElementWithoutParentOrBrushFindsNothing()
    {
        var target = new Border();

        _ = target.SetBinding(FrameworkElement.TagProperty, CreateHostNameBinding(typeof(Grid)));

        await Assert.That(target.Tag).IsNull();
    }

    /// <summary>Creates a binding to the name of the nearest ancestor of a type.</summary>
    /// <param name="ancestorType">The ancestor type.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateHostNameBinding(Type ancestorType) => new(nameof(FrameworkElement.Name))
    {
        RelativeSource = new(RelativeSourceMode.FindAncestor, ancestorType, 1),
    };
}
