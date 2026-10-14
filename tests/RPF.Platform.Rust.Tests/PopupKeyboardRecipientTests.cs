// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies owner keyboard forwarding eligibility without an OS presentation surface.</summary>
[NotInParallel]
public sealed class PopupKeyboardRecipientTests
{
    /// <summary>The test editor's logical width.</summary>
    private const int EditorWidth = 80;

    /// <summary>The test editor's logical height.</summary>
    private const int EditorHeight = 20;

    /// <summary>Accepts registered nested popup focus and rejects normal or unrelated owned windows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyFocusedRegisteredPopupDescendantsReceiveOwnerKeys()
    {
        var result = await ObserveRecipients();
        await Assert.That(result.Owner).IsTrue();
        await Assert.That(result.Popup).IsTrue();
        await Assert.That(result.Nested).IsTrue();
        await Assert.That(result.NestedOwner).IsTrue();
        await Assert.That(result.Unrelated).IsTrue();
        await Assert.That(result.OrdinaryOwned).IsTrue();
        await Assert.That(result.Closed).IsTrue();
    }

    /// <summary>Runs the independent visual trees and popup registry on one dedicated UI thread.</summary>
    /// <returns>The observed eligibility of each source and focused tree.</returns>
    private static Task<RecipientResults> ObserveRecipients()
    {
        var completion = new TaskCompletionSource<RecipientResults>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previousFactory = RPF.Presentation.PresentationRuntime.HostFactory;
            var previousMeasurer = TextServices.Measurer;
            try
            {
                RecipientResults result;
                try
                {
                    RPF.Presentation.PresentationRuntime.HostFactory = new HostFactory();
                    TextServices.Measurer = new TestTextMeasurer();
                    result = ObserveWindows();
                }
                finally
                {
                    try
                    {
                        _ = Keyboard.Focus(null);
                    }
                    finally
                    {
                        RPF.Presentation.PresentationRuntime.HostFactory = previousFactory;
                        TextServices.Measurer = previousMeasurer;
                    }
                }

                completion.SetResult(result);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        thread.Start();
        return completion.Task;
    }

    /// <summary>Constructs ordinary, owned, registered and nested transient visual trees.</summary>
    /// <returns>The recipient checks made while the corresponding element has focus.</returns>
    private static RecipientResults ObserveWindows()
    {
        var target = NewEditor();
        var owner = new Window { Content = target };
        var unrelatedTarget = NewEditor();
        var unrelatedOwner = new Window { Content = unrelatedTarget };
        owner.Show();
        unrelatedOwner.Show();
        try
        {
            _ = Keyboard.Focus(target);
            var ownFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(owner), owner);
            var editor = NewEditor();
            var popup = new System.Windows.Controls.Primitives.Popup { PlacementTarget = target, Child = editor, IsOpen = true };
            var popupWindow = owner.OwnedWindows[0];
            _ = Keyboard.Focus(editor);
            var popupFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(owner), popupWindow);
            var nestedEditor = NewEditor();
            var nested = new System.Windows.Controls.Primitives.Popup { PlacementTarget = editor, Child = nestedEditor, IsOpen = true };
            var nestedWindow = popupWindow.OwnedWindows[0];
            _ = Keyboard.Focus(nestedEditor);
            var nestedFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(owner), nestedWindow);
            var nestedOwnerFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(popupWindow), nestedWindow);
            var unrelatedEditor = NewEditor();
            var unrelated = new System.Windows.Controls.Primitives.Popup { PlacementTarget = unrelatedTarget, Child = unrelatedEditor, IsOpen = true };
            _ = Keyboard.Focus(unrelatedEditor);
            var unrelatedFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(owner), owner);
            var ordinaryEditor = NewEditor();
            var ordinary = new Window { Owner = owner, Content = ordinaryEditor };
            ordinary.Show();
            _ = Keyboard.Focus(ordinaryEditor);
            var ordinaryFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(owner), owner);
            nested.IsOpen = false;
            popup.IsOpen = false;
            _ = Keyboard.Focus(editor);
            var closedFocus = ReferenceEquals(RustWpfWindow.ResolveKeyboardRecipient(owner), owner);
            unrelated.IsOpen = false;
            return new(ownFocus, popupFocus, nestedFocus, nestedOwnerFocus, unrelatedFocus, ordinaryFocus, closedFocus);
        }
        finally
        {
            owner.Close();
            unrelatedOwner.Close();
        }
    }

    /// <summary>Creates an explicitly sized focusable editor for each independent tree.</summary>
    /// <returns>The editor.</returns>
    private static TextBox NewEditor() => new() { Width = EditorWidth, Height = EditorHeight };

    /// <summary>Stores the observed eligibility checks.</summary>
    /// <param name="Owner">Whether owner focus remains with its source.</param>
    /// <param name="Popup">Whether a registered popup receives its owner's keys.</param>
    /// <param name="Nested">Whether the root owner reaches a nested popup.</param>
    /// <param name="NestedOwner">Whether the direct popup owner reaches its nested popup.</param>
    /// <param name="Unrelated">Whether another owner's popup is rejected.</param>
    /// <param name="OrdinaryOwned">Whether a normal owned window is rejected.</param>
    /// <param name="Closed">Whether a closed detached popup is rejected.</param>
    private readonly record struct RecipientResults(bool Owner, bool Popup, bool Nested, bool NestedOwner, bool Unrelated, bool OrdinaryOwned, bool Closed);

    /// <summary>Supplies deterministic text measurements for the fake presentation trees.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Creates fake desktop hosts for the semantic recipient tests.</summary>
    private sealed class HostFactory : RPF.Presentation.IPresentationHostFactory
    {
        /// <summary>Creates a host without allocating an OS window.</summary>
        /// <param name="window">The window whose lifetime is tested.</param>
        /// <returns>The fake host.</returns>
        public RPF.Presentation.IWindowHost Create(Window window) => new Host();
    }

    /// <summary>Provides geometry and lifetimes without native input or framebuffer state.</summary>
    private sealed class Host : RPF.Presentation.IPopupWindowHost
    {
        /// <summary>The fake desktop work-area width.</summary>
        private const int WorkWidth = 800;

        /// <summary>The fake desktop work-area height.</summary>
        private const int WorkHeight = 600;

        /// <summary>Gets whether the fake surface is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the fake topmost state.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the fake client origin.</summary>
        public Point ClientOrigin => default;

        /// <summary>Gets the finite fake desktop work area.</summary>
        public Rect WorkArea => new(0, 0, WorkWidth, WorkHeight);

        /// <summary>Accepts placement without creating a native surface.</summary>
        /// <param name="bounds">The requested screen client bounds.</param>
        /// <param name="activate">The requested activation policy.</param>
        public void ConfigurePopup(Rect bounds, bool activate) { }

        /// <summary>Marks the fake surface open.</summary>
        public void Show() => IsOpen = true;

        /// <summary>Pumps no native state.</summary>
        public void Pump() { }

        /// <summary>Invalidates no framebuffer.</summary>
        public void Invalidate() { }

        /// <summary>Marks the fake surface closed.</summary>
        public void Dispose() => IsOpen = false;
    }
}
