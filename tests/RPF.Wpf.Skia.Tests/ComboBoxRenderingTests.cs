// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies pointer hit targets in a genuinely clickable dropdown visual tree.</summary>
[NotInParallel]
public sealed class ComboBoxRenderingTests
{
    /// <summary>Stores ExpectedHostCount.</summary>
    private const int ExpectedHostCount = 2;

    /// <summary>A face click opens an owned host and a hit-tested item commits selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FaceClickOpensOwnedHostAndItemHitCommitsSelection()
    {
        var previous = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        var factory = new TestHostFactory();
        PresentationRuntime.HostFactory = factory;
        var combo = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        _ = combo.Items.Add("first");
        _ = combo.Items.Add("second");
        var parent = new Window
        {
            Content = combo
        };
        try
        {
            parent.Show();
            var face = FindToggleButton(combo);
            face.RaiseEvent(new(ButtonBase.ClickEvent));
            var popup = factory.Windows[^1];
            var panel = GetPopupPanel(popup);
            var second = (ComboBoxItem)panel.Children[1];
            var localPoint = second.TranslatePoint(new(1, 1), popup);
            var point = new Point(popup.Bounds.X + localPoint.X, popup.Bounds.Y + localPoint.Y);
            var target = FindHitItem(VisualHitTester.HitTest(popup, point));

            var ownsPopup = ReferenceEquals(popup.Owner, parent);
            target?.DispatchPointerPressed(new(1, 1));
            var popupClosed = !popup.IsVisible;
            var selection = combo.SelectedItem;
            var open = combo.IsDropDownOpen;
            await Assert.That(target).IsSameReferenceAs(second);
            await Assert.That(factory.Windows.Count).IsEqualTo(ExpectedHostCount);
            await Assert.That(ownsPopup).IsTrue();
            await Assert.That(popupClosed).IsTrue();
            await Assert.That(selection).IsEqualTo("second");
            await Assert.That(open).IsFalse();
        }
        finally
        {
            try
            {
                parent.Close();
                parent.UpdateLayout();
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
                TextServices.Measurer = previousMeasurer;
            }
        }
    }

    /// <summary>Closing a dropdown retires generated context and detaches explicit visuals for reopening.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingAndReopeningRetiresContainersWithoutLosingExplicitSelection()
    {
        var previous = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        var factory = new TestHostFactory();
        PresentationRuntime.HostFactory = factory;
        var data = new object();
        var explicitItem = new ComboBoxItem { Content = "explicit", IsSelected = true };
        var combo = new ComboBox();
        _ = combo.Items.Add(data);
        _ = combo.Items.Add(explicitItem);
        var parent = new Window { Content = combo };
        try
        {
            parent.Show();
            combo.IsDropDownOpen = true;
            var firstPopup = factory.Windows[^1];
            var firstPanel = GetPopupPanel(firstPopup);
            var generated = (ComboBoxItem)firstPanel.Children[0];
            var originalContext = generated.DataContext;
            combo.IsDropDownOpen = false;
            var releasedContext = !ReferenceEquals(generated.DataContext, data);
            var explicitDetached = explicitItem.VisualParent is null;
            var generatedDetached = generated.VisualParent is null;
            var firstPopupDetached = !firstPopup.IsVisible;
            combo.IsDropDownOpen = true;
            var secondPanel = GetPopupPanel(factory.Windows[^1]);
            var regenerated = (ComboBoxItem)secondPanel.Children[0];
            var explicitReattached = ReferenceEquals(secondPanel.Children[1], explicitItem);
            await Assert.That(originalContext).IsSameReferenceAs(data);
            await Assert.That(releasedContext).IsTrue();
            await Assert.That(explicitDetached).IsTrue();
            await Assert.That(generatedDetached).IsTrue();
            await Assert.That(firstPopupDetached).IsTrue();
            await Assert.That(ReferenceEquals(generated, regenerated)).IsFalse();
            await Assert.That(regenerated.DataContext).IsSameReferenceAs(data);
            await Assert.That(explicitReattached).IsTrue();
            await Assert.That(combo.SelectedItem).IsSameReferenceAs(explicitItem);
            await Assert.That(explicitItem.IsSelected).IsTrue();
            await Assert.That(explicitItem.IsHighlighted).IsTrue();
        }
        finally
        {
            try
            {
                parent.Close();
                parent.UpdateLayout();
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
                TextServices.Measurer = previousMeasurer;
            }
        }
    }

    /// <summary>Gets the item panel presented inside the popup surface: the panel of the items presenter of the template of the combo box.</summary>
    /// <param name="popup">The popup surface.</param>
    /// <returns>The dropdown item panel.</returns>
    private static StackPanel GetPopupPanel(Window popup) =>
        FindItemPanel(popup) ?? throw new InvalidOperationException("Expected a dropdown panel inside the popup surface.");

    /// <summary>Finds the first stack panel below a visual that holds combo box items.</summary>
    /// <param name="root">The root of the search.</param>
    /// <returns>The panel, or null.</returns>
    private static StackPanel? FindItemPanel(Visual root)
    {
        if (root is StackPanel { Children.Count: > 0 } panel && panel.Children[0] is ComboBoxItem)
        {
            return panel;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (FindItemPanel((Visual)VisualTreeHelper.GetChild(root, index)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the dropdown item containing a hit visual.</summary>
    /// <param name="visual">The hit visual.</param>
    /// <returns>The containing item, if present.</returns>
    private static ComboBoxItem? FindHitItem(Visual? visual)
    {
        for (; visual is not null; visual = visual.VisualParent)
        {
            if (visual is ComboBoxItem item)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Finds the toggle button of the template of a combo box, which opens the drop-down.</summary>
    /// <param name = "combo">The combo box.</param>
    /// <returns>The toggle button.</returns>
    private static ToggleButton FindToggleButton(ComboBox combo) =>
        FindToggleButton((Visual)combo) ?? throw new InvalidOperationException("Expected a toggle button in the template of the combo box.");

    /// <summary>Finds the first toggle button below a visual.</summary>
    /// <param name = "root">The root of the search.</param>
    /// <returns>The toggle button, or null.</returns>
    private static ToggleButton? FindToggleButton(Visual root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = (Visual)VisualTreeHelper.GetChild(root, index);
            var found = child as ToggleButton ?? FindToggleButton(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Creates hosts without launching a platform window.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the hosted windows.</summary>
        public List<Window> Windows { get; } = [];

        /// <summary>Registers a hosted window.</summary>
        /// <param name = "window">The requested window.</param>
        /// <returns>The test host.</returns>
        public IWindowHost Create(Window window)
        {
            Windows.Add(window);
            return new TestHost();
        }
    }

    /// <summary>Models the host lifecycle without native resources.</summary>
    private sealed class TestHost : IPopupWindowHost
    {
        /// <summary>Defines the deterministic desktop width.</summary>
        private const int DesktopWidth = 800;

        /// <summary>Defines the deterministic desktop height.</summary>
        private const int DesktopHeight = 600;

        /// <summary>Gets whether the host remains open.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Gets or sets the requested topmost state.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the client origin in deterministic screen coordinates.</summary>
        public Point ClientOrigin { get; private set; }

        /// <summary>Gets the deterministic desktop work area.</summary>
        public Rect WorkArea => new(0, 0, DesktopWidth, DesktopHeight);

        /// <summary>Positions the transient surface in deterministic screen coordinates.</summary>
        /// <param name="bounds">The requested popup rectangle.</param>
        /// <param name="activate">Whether native activation was requested.</param>
        public void ConfigurePopup(Rect bounds, bool activate) => ClientOrigin = new(bounds.X, bounds.Y);

        /// <summary>Closes the test host.</summary>
        public void Dispose() => IsOpen = false;

        /// <summary>Invalidates the test host.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Pumps the test host.</summary>
        public void Pump()
        {
        }

        /// <summary>Shows the test host.</summary>
        public void Show()
        {
        }
    }
}
