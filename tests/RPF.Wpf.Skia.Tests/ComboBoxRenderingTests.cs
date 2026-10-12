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
        var combo = new ComboBox();
        _ = combo.Items.Add("first");
        _ = combo.Items.Add("second");
        var parent = new Window
        {
            Content = combo
        };
        try
        {
            parent.Show();
            var face = FindButton(combo);
            face.RaiseEvent(new(ButtonBase.ClickEvent));
            var popup = factory.Windows[^1];
            var panel = (StackPanel)popup.Content!;
            var second = (Button)panel.Children[1];
            var point = new Point(panel.Bounds.X + second.Bounds.X + 1, panel.Bounds.Y + second.Bounds.Y + 1);
            var hit = VisualHitTester.HitTest(popup, point);
            ButtonBase? target = null;
            for (var visual = hit; visual is not null; visual = visual.VisualParent)
            {
                if (visual is ButtonBase button)
                {
                    target = button;
                    break;
                }
            }

            var ownsPopup = ReferenceEquals(popup.Owner, parent);
            target?.RaiseEvent(new(ButtonBase.ClickEvent));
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
            parent.Close();
            PresentationRuntime.HostFactory = previous;
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Provides FindButton.</summary>
    /// <param name = "combo">The combo value.</param>
    /// <returns>The operation result.</returns>
    private static Button FindButton(ComboBox combo)
    {
        var found = new List<Button>();
        foreach (var child in combo.VisualChildren)
        {
            if (child is not Button button)
            {
                continue;
            }

            found.Add(button);
        }

        return found.Count == 1 ? found[0] : throw new InvalidOperationException("Expected exactly one button in the combo box visual children.");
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
    private sealed class TestHost : IWindowHost
    {
        /// <summary>Gets whether the host remains open.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Gets or sets the requested topmost state.</summary>
        public bool Topmost { get; set; }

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
