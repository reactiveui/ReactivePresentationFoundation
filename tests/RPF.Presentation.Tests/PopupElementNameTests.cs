// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies an <c>ElementName</c> binding inside the child of a popup finds the names of the tree that holds the popup.</summary>
[NotInParallel]
public sealed class PopupElementNameTests
{
    /// <summary>The name of the element the bindings read.</summary>
    private const string SourceName = "Source";

    /// <summary>The width of the named element.</summary>
    private const double SourceWidth = 33;

    /// <summary>The extent of the owner.</summary>
    private const double OwnerExtent = 200;

    /// <summary>Verifies a binding inside the popup child of a control template reads a named part of the template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingInThePopupOfATemplateFindsAPartOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var probe = new Border();
            var template = new ControlTemplate(typeof(ContentControl))
            {
                Factory = owner =>
                {
                    _ = probe.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
                    var source = new Border { Name = SourceName, Width = SourceWidth, Height = SourceWidth };
                    var popup = new Popup { Child = probe, PlacementTarget = source };
                    var root = new Grid();
                    _ = root.Children.Add(source);
                    _ = root.Children.Add(popup);
                    var names = new NameScope();
                    NameScope.SetNameScope(root, names);
                    names.RegisterName(SourceName, source);
                    return root;
                },
            };
            var control = new ContentControl { Template = template };
            var window = new Window { Content = control, Width = OwnerExtent, Height = OwnerExtent };
            window.Show();
            control.Measure(new(OwnerExtent, OwnerExtent));
            var popup = (Popup)((Grid)VisualTreeHelper.GetChild(control, 0)).Children[1];
            popup.IsOpen = true;
            var inPopup = probe.Width;
            popup.IsOpen = false;
            window.Close();
            return inPopup;
        });

        await Assert.That(result).IsEqualTo(SourceWidth);
    }

    /// <summary>Verifies the binding of a closed popup finds the names too: the lookup follows the logical tree, which holds the child of the popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingInAClosedPopupFindsAPartOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var probe = new Border();
            var template = new ControlTemplate(typeof(ContentControl))
            {
                Factory = owner =>
                {
                    _ = probe.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
                    var source = new Border { Name = SourceName, Width = SourceWidth, Height = SourceWidth };
                    var root = new Grid();
                    _ = root.Children.Add(source);
                    _ = root.Children.Add(new Popup { Child = probe, PlacementTarget = source });
                    var names = new NameScope();
                    NameScope.SetNameScope(root, names);
                    names.RegisterName(SourceName, source);
                    return root;
                },
            };
            var control = new ContentControl { Template = template };
            control.Measure(new(OwnerExtent, OwnerExtent));
            return probe.Width;
        });

        await Assert.That(result).IsEqualTo(SourceWidth);
    }

    /// <summary>Verifies a binding inside the popup child finds a name of the window that holds the popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingInAPopupFindsANameOfTheWindow()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var probe = new Border();
            _ = probe.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
            var source = new Border { Name = SourceName, Width = SourceWidth, Height = SourceWidth };
            var popup = new Popup { Child = probe, PlacementTarget = source };
            var root = new Grid();
            _ = root.Children.Add(source);
            _ = root.Children.Add(popup);
            var window = new Window { Content = root, Width = OwnerExtent, Height = OwnerExtent };
            var names = new NameScope();
            NameScope.SetNameScope(root, names);
            names.RegisterName(SourceName, source);
            window.Show();
            popup.IsOpen = true;
            var inPopup = probe.Width;
            window.Close();
            return inPopup;
        });

        await Assert.That(result).IsEqualTo(SourceWidth);
    }
}
