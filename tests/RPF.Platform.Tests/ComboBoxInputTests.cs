// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wpf.Skia;

namespace RPF.Platform.Tests;

/// <summary>Verifies native pointer routing through explicit combo-box dropdown content.</summary>
[NotInParallel]
public sealed class ComboBoxInputTests
{
    /// <summary>A native pointer selects an explicit container through its nonfocusable content and closes the popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerThroughExplicitVisualSelectsItemAndClosesPopup()
    {
        const double ItemWidth = 100;
        const double ItemHeight = 24;
        const double PointerInset = 5;
        var previous = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var factory = new HostFactory();
        PresentationRuntime.HostFactory = factory;
        TextServices.Measurer = new SkiaTextMeasurer();
        var first = new ComboBoxItem { Content = new Border { Width = ItemWidth, Height = ItemHeight } };
        var second = new ComboBoxItem { Content = new Border { Width = ItemWidth, Height = ItemHeight } };
        var combo = new ComboBox();
        _ = combo.Items.Add(first);
        _ = combo.Items.Add(second);
        var parent = new Window { Content = combo };
        try
        {
            parent.Show();
            combo.IsDropDownOpen = true;
            var popup = factory.Windows[^1];
            var input = new WindowInputDispatcher(popup);
            var point = second.TranslatePoint(new(PointerInset, PointerInset), popup);
            input.PointerPressed(point);
            input.PointerReleased(point);
            var focused = combo.IsKeyboardFocused;
            input.Deactivate();
            await Assert.That(combo.SelectedItem).IsSameReferenceAs(second);
            await Assert.That(combo.SelectedIndex).IsEqualTo(1);
            await Assert.That(second.IsSelected).IsTrue();
            await Assert.That(first.IsSelected).IsFalse();
            await Assert.That(combo.IsDropDownOpen).IsFalse();
            await Assert.That(popup.IsVisible).IsFalse();
            await Assert.That(second.VisualParent).IsNull();
            await Assert.That(focused).IsTrue();
        }
        finally
        {
            try
            {
                parent.Close();

                // The text of the template of the combo box is laid out with the text services of this test, before they are restored.
                parent.UpdateLayout();
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
                TextServices.Measurer = previousMeasurer;
            }
        }
    }

    /// <summary>Collects popup windows without allocating platform resources.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the created windows.</summary>
        public List<Window> Windows { get; } = [];

        /// <summary>Creates an in-memory host.</summary>
        /// <param name="window">The window being hosted.</param>
        /// <returns>The test host.</returns>
        public IWindowHost Create(Window window)
        {
            Windows.Add(window);
            return new Host();
        }
    }

    /// <summary>Models native window lifetime for input routing tests.</summary>
    private sealed class Host : IPopupWindowHost
    {
        /// <summary>The deterministic fake desktop extent.</summary>
        private const int WorkAreaExtent = 1000;

        /// <summary>Gets whether the host remains open.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Gets or sets the topmost request.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the fake client origin.</summary>
        public Point ClientOrigin => default;

        /// <summary>Gets the fake desktop work area.</summary>
        public Rect WorkArea => new(0, 0, WorkAreaExtent, WorkAreaExtent);

        /// <summary>Accepts popup placement without allocating native resources.</summary>
        /// <param name="bounds">The requested popup bounds.</param>
        /// <param name="activate">Whether activation was requested.</param>
        public void ConfigurePopup(Rect bounds, bool activate)
        {
        }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;

        /// <summary>Accepts invalidation without a native renderer.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Accepts event pumping without native messages.</summary>
        public void Pump()
        {
        }

        /// <summary>Accepts the show request.</summary>
        public void Show()
        {
        }
    }
}
