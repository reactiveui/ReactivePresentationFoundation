// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="InkCanvas"/> behaviour against WPF 11.0.0: default style, selection validation, paste, commands and thread affinity.</summary>
[NotInParallel]
public sealed class InkCanvasParityTests
{
    /// <summary>The default minimum width WPF applies while the width is automatic.</summary>
    private const double DefaultMinWidth = 350;

    /// <summary>The default minimum height WPF applies while the height is automatic.</summary>
    private const double DefaultMinHeight = 250;

    /// <summary>A coordinate used for stroke points.</summary>
    private const double Near = 10;

    /// <summary>A coordinate used for stroke points.</summary>
    private const double Far = 50;

    /// <summary>The size of the available layout space.</summary>
    private const double Extent = 1000;

    /// <summary>The stroke count after one copy was pasted.</summary>
    private const int PastedCount = 2;

    /// <summary>Verifies an automatic width and height are raised to the WPF minimums.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DefaultStyleAppliesMinimumSizeWhileSizeIsAutomatic()
    {
        var canvas = new InkCanvas();

        canvas.Measure(new(Extent, Extent));

        await Assert.That(canvas.DesiredSize.Width).IsEqualTo(DefaultMinWidth);
        await Assert.That(canvas.DesiredSize.Height).IsEqualTo(DefaultMinHeight);
        await Assert.That(canvas.FocusVisualStyle).IsNull();
    }

    /// <summary>Verifies an explicit size is not raised to the minimum.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ExplicitSizeIsNotRaisedToTheMinimum()
    {
        var canvas = new InkCanvas { Width = Far, Height = Far };

        canvas.Measure(new(Extent, Extent));

        await Assert.That(canvas.DesiredSize.Width).IsEqualTo(Far);
        await Assert.That(canvas.DesiredSize.Height).IsEqualTo(Far);
    }

    /// <summary>Verifies the event argument carriers know their routed event.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StrokeCollectedArgumentsCarryTheirRoutedEvent()
    {
        var args = new InkCanvasStrokeCollectedEventArgs(CreateStroke());

        await Assert.That(ReferenceEquals(args.RoutedEvent, InkCanvas.StrokeCollectedEvent)).IsTrue();
    }

    /// <summary>Verifies the protected selection event raisers reject null arguments.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectionEventRaisersRejectNull()
    {
        var canvas = new ExposedInkCanvas();

        await Assert.That(() => canvas.RaiseMoved(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => canvas.RaiseResized(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => canvas.RaiseChanged(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies selecting foreign strokes and elements ignores them instead of throwing.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectIgnoresStrokesAndElementsThatAreNotHosted()
    {
        var canvas = new InkCanvas();
        var own = CreateStroke();
        canvas.Strokes.Add(own);
        var hosted = new Border();
        _ = canvas.Children.Add(hosted);

        canvas.Select([own, CreateStroke()], [hosted, new Border()]);

        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(1);
        await Assert.That(canvas.GetSelectedElements().Count).IsEqualTo(1);
        await Assert.That(canvas.EditingMode).IsEqualTo(InkCanvasEditingMode.Select);
    }

    /// <summary>Verifies an element nested below a hosted element can be selected.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectAcceptsNestedDescendants()
    {
        var canvas = new InkCanvas();
        var nested = new Border();
        _ = canvas.Children.Add(new Border { Child = nested });

        canvas.Select([nested]);

        await Assert.That(canvas.GetSelectedElements().Count).IsEqualTo(1);
    }

    /// <summary>Verifies strokes added by a selection changing handler are validated against the strokes.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectionChangingHandlerSelectionIsValidated()
    {
        var canvas = new InkCanvas();
        var own = CreateStroke();
        canvas.Strokes.Add(own);
        canvas.SelectionChanging += static (_, e) => e.SetSelectedStrokes([CreateStroke()]);

        canvas.Select([own]);

        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);
    }

    /// <summary>Verifies replacing the strokes drops the selected strokes but keeps the selected elements.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReplacingStrokesKeepsSelectedElements()
    {
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        var element = new Border();
        _ = canvas.Children.Add(element);
        canvas.Select([stroke], [element]);
        var changed = 0;
        canvas.SelectionChanged += (_, _) => changed++;

        canvas.Strokes = [];

        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);
        await Assert.That(canvas.GetSelectedElements().Count).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(0);
    }

    /// <summary>Verifies pasting outside of select mode keeps the mode and leaves nothing selected.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PasteOutsideSelectModeDoesNotSelect()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);
        canvas.CopySelection();
        canvas.EditingMode = InkCanvasEditingMode.Ink;

        canvas.Paste();

        await Assert.That(canvas.EditingMode).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(canvas.Strokes.Count).IsEqualTo(PastedCount);
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);
    }

    /// <summary>Verifies the copy, cut, delete and select-all commands follow the selection.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EditCommandsFollowTheSelection()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);

        await Assert.That(ApplicationCommands.Copy.CanExecute(null, canvas)).IsFalse();
        await Assert.That(ApplicationCommands.Delete.CanExecute(null, canvas)).IsFalse();
        await Assert.That(ApplicationCommands.SelectAll.CanExecute(null, canvas)).IsFalse();

        canvas.Select([stroke]);

        await Assert.That(ApplicationCommands.SelectAll.CanExecute(null, canvas)).IsTrue();

        await Assert.That(ApplicationCommands.Copy.CanExecute(null, canvas)).IsTrue();
        await Assert.That(ApplicationCommands.Cut.CanExecute(null, canvas)).IsTrue();
        await Assert.That(ApplicationCommands.Delete.CanExecute(null, canvas)).IsTrue();

        ApplicationCommands.Delete.Execute(null, canvas);

        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);
    }

    /// <summary>Verifies the select-all command selects strokes and children in select mode only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectAllCommandSelectsEverythingInSelectMode()
    {
        var canvas = new InkCanvas();
        canvas.Strokes.Add(CreateStroke());
        _ = canvas.Children.Add(new Border());

        ApplicationCommands.SelectAll.Execute(null, canvas);
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);

        canvas.EditingMode = InkCanvasEditingMode.Select;
        ApplicationCommands.SelectAll.Execute(null, canvas);

        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(1);
        await Assert.That(canvas.GetSelectedElements().Count).IsEqualTo(1);
    }

    /// <summary>Verifies the paste command copies through the clipboard and adds the strokes.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CopyAndPasteCommandsRoundTripStrokes()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);

        ApplicationCommands.Copy.Execute(null, canvas);
        await Assert.That(ApplicationCommands.Paste.CanExecute(null, canvas)).IsTrue();
        ApplicationCommands.Paste.Execute(null, canvas);

        await Assert.That(canvas.Strokes.Count).IsEqualTo(PastedCount);
    }

    /// <summary>Verifies the clipboard shortcuts of WPF run the matching commands on the canvas.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClipboardShortcutsRunTheCommands()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);
        var key = new KeyEventArgs(Key.Delete, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent };

        canvas.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.CanPaste()).IsTrue();

        var paste = new KeyEventArgs(Key.Insert, ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent };
        canvas.RaiseEvent(paste);

        await Assert.That(paste.Handled).IsTrue();
        await Assert.That(canvas.Strokes.Count).IsEqualTo(1);

        canvas.Select([canvas.Strokes[0]]);
        var copy = new KeyEventArgs(Key.Insert, ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent };
        canvas.RaiseEvent(copy);

        await Assert.That(copy.Handled).IsTrue();
        await Assert.That(canvas.Strokes.Count).IsEqualTo(1);
    }

    /// <summary>Verifies changing an offset of an element outside of the canvas does not invalidate its parent.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task OffsetChangesOnlyInvalidateTheInnerCanvas()
    {
        var panel = new StackPanel();
        var child = new Border { Width = Near, Height = Near };
        _ = panel.Children.Add(child);
        panel.Measure(new(Extent, Extent));
        panel.Arrange(new(0, 0, Extent, Extent));

        InkCanvas.SetLeft(child, Near);

        await Assert.That(panel.IsMeasureValid).IsTrue();
        await Assert.That(panel.IsArrangeValid).IsTrue();
    }

    /// <summary>Verifies a handled cursor query is still answered when the cursor is forced.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ForceCursorOverridesAHandledCursorQuery()
    {
        var canvas = new InkCanvas { ForceCursor = true };
        var query = new QueryCursorEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.QueryCursorEvent, Handled = true };

        canvas.RaiseEvent(query);

        await Assert.That(ReferenceEquals(query.Cursor, Cursors.Pen)).IsTrue();
    }

    /// <summary>Verifies a handled cursor query is left alone when the cursor is not forced.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task HandledCursorQueryIsKeptWithoutForceCursor()
    {
        var canvas = new InkCanvas();
        var query = new QueryCursorEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.QueryCursorEvent, Handled = true };

        canvas.RaiseEvent(query);

        await Assert.That(query.Cursor).IsNull();
    }

    /// <summary>Verifies the default state set by the class constructor of WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClassDefaultsMatchWpf()
    {
        var canvas = new InkCanvas();

        await Assert.That(canvas.ClipToBounds).IsTrue();
        await Assert.That(canvas.Focusable).IsTrue();
        await Assert.That(Stylus.GetIsFlicksEnabled(canvas)).IsFalse();
        await Assert.That(Stylus.GetIsTapFeedbackEnabled(canvas)).IsFalse();
        await Assert.That(Stylus.GetIsTouchFeedbackEnabled(canvas)).IsFalse();
        await Assert.That(canvas.Background).IsNotNull();
    }

    /// <summary>Verifies the deselect command clears the selection and Escape runs it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EscapeDeselects()
    {
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);
        var key = new KeyEventArgs(Key.Escape) { RoutedEvent = UIElement.KeyDownEvent };

        canvas.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);
    }

    /// <summary>Verifies only the ink serialized format is preferred by default and the list is distinct.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PreferredPasteFormatsDefaultToInkAndAreDistinct()
    {
        var canvas = new InkCanvas();

        await Assert.That(string.Join(",", canvas.PreferredPasteFormats)).IsEqualTo(nameof(InkCanvasClipboardFormat.InkSerializedFormat));

        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.Text, InkCanvasClipboardFormat.Xaml, InkCanvasClipboardFormat.Text];

        await Assert.That(string.Join(",", canvas.PreferredPasteFormats)).IsEqualTo("Text,Xaml");
        await Assert.That(() => canvas.PreferredPasteFormats = [(InkCanvasClipboardFormat)int.MaxValue]).Throws<ArgumentException>();
    }

    /// <summary>Verifies copy publishes data to the clipboard that the canvas can paste.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CopyPublishesDataThatCanBePasted()
    {
        var backend = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);

        canvas.CopySelection();

        await Assert.That(backend.GetDataObject().GetFormats().Length).IsGreaterThan(0);
        await Assert.That(canvas.CanPaste()).IsTrue();
    }

    /// <summary>Verifies paste honours the preferred formats: text becomes a text box, unlisted formats are ignored.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PasteHonoursThePreferredFormats()
    {
        var backend = InMemoryClipboardBackend.Install();
        DataObject data = new();
        data.SetData(DataFormats.UnicodeText, "pasted");
        backend.SetDataObject(data, true);
        var canvas = new InkCanvas();

        await Assert.That(canvas.CanPaste()).IsFalse();
        canvas.Paste();
        await Assert.That(canvas.Children.Count).IsEqualTo(0);

        canvas.PreferredPasteFormats = [InkCanvasClipboardFormat.Text];
        await Assert.That(canvas.CanPaste()).IsTrue();
        canvas.Paste();

        await Assert.That(canvas.Children.Count).IsEqualTo(1);
        await Assert.That(((TextBox)canvas.Children[0]).Text).IsEqualTo("pasted");
    }

    /// <summary>Verifies cut leaves selected elements alone because they are not copied.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CutKeepsElementsThatWereNotCopied()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        var element = new Border();
        _ = canvas.Children.Add(element);
        canvas.Select([stroke], [element]);

        canvas.CutSelection();

        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.Children.Count).IsEqualTo(1);
        await Assert.That(canvas.GetSelectedElements().Count).IsEqualTo(1);
    }

    /// <summary>Verifies paste places the content at the requested point.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PasteMovesTheContentToThePoint()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);
        canvas.CopySelection();
        canvas.Strokes.Clear();
        const double target = 100;

        canvas.Paste(new(target, target));

        var bounds = canvas.GetSelectionBounds();
        await Assert.That(bounds.Left).IsEqualTo(target);
        await Assert.That(bounds.Top).IsEqualTo(target);
    }

    /// <summary>Verifies the members that verify access reject other threads.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MembersRejectOtherThreads()
    {
        var canvas = new InkCanvas();
        Exception? thrown = null;

        var thread = new Thread(() =>
        {
            try
            {
                _ = canvas.UseCustomCursor;
            }
            catch (InvalidOperationException ex)
            {
                thrown = ex;
            }
        });
        thread.Start();
        thread.Join();

        await Assert.That(thrown).IsNotNull();
    }

    /// <summary>Creates a diagonal stroke.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke() =>
        new(new StylusPointCollection([new Point(Near, Near), new Point(Far, Far)]));

    /// <summary>An ink canvas that exposes protected members.</summary>
    private sealed class ExposedInkCanvas : InkCanvas
    {
        /// <summary>Raises the moved event.</summary>
        /// <param name="e">The arguments.</param>
        internal void RaiseMoved(EventArgs e) => OnSelectionMoved(e);

        /// <summary>Raises the resized event.</summary>
        /// <param name="e">The arguments.</param>
        internal void RaiseResized(EventArgs e) => OnSelectionResized(e);

        /// <summary>Raises the changed event.</summary>
        /// <param name="e">The arguments.</param>
        internal void RaiseChanged(EventArgs e) => OnSelectionChanged(e);
    }
}
