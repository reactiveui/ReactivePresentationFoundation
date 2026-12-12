// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using OperationsDashboard.App;

namespace RPF.Dashboard.Content.Tests;

/// <summary>Checks the effect negotiation used by the visible transfer workspace.</summary>
[NotInParallel]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Pointer coordinates and timestamps are pinned gesture values.")]
public sealed class DragDropWorkspaceTests
{
    /// <summary>Ctrl chooses copy and an ordinary transfer chooses move.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ModifierChoosesRequestedEffect()
    {
        const DragDropEffects allowed = DragDropEffects.Copy | DragDropEffects.Move;
        await Assert.That(DragDropWorkspace.ChooseEffect(true, allowed, true)).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(DragDropWorkspace.ChooseEffect(true, allowed, false)).IsEqualTo(DragDropEffects.Move);
    }

    /// <summary>External sources restricting transfers keep their supported effect.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SupportedEffectIsRespected()
    {
        await Assert.That(DragDropWorkspace.ChooseEffect(true, DragDropEffects.Copy, false)).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(DragDropWorkspace.ChooseEffect(true, DragDropEffects.Move, true)).IsEqualTo(DragDropEffects.Move);
    }

    /// <summary>Empty, unsupported and forbidden transfers are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedTransferIsRejected()
    {
        await Assert.That(DragDropWorkspace.ChooseEffect(false, DragDropEffects.All, false)).IsEqualTo(DragDropEffects.None);
        await Assert.That(DragDropWorkspace.ChooseEffect(true, DragDropEffects.Link, true)).IsEqualTo(DragDropEffects.None);
        await Assert.That(DragDropWorkspace.ChooseEffect(true, DragDropEffects.None, false)).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>Keyboard alternatives copy, move, clear and restore the visible work order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardTransfersAndResetUpdateVisibleContent()
    {
        var window = new DragDropWindow();
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (TextBlock)((Border)panel.Children[3]).Child;
        var target = (TextBlock)((Border)panel.Children[5]).Child;
        var actions = (WrapPanel)panel.Children[6];
        var status = (TextBlock)panel.Children[7];

        ((Button)actions.Children[0]).RaiseEvent(new(Button.ClickEvent));
        await Assert.That(source.Text).IsEqualTo(DragDropWorkspace.InitialText);
        await Assert.That(target.Text).IsEqualTo(source.Text);
        ((Button)actions.Children[1]).RaiseEvent(new(Button.ClickEvent));
        await Assert.That(source.Text).IsEqualTo(string.Empty);
        await Assert.That(target.Text).IsEqualTo(DragDropWorkspace.InitialText);
        ((Button)actions.Children[1]).RaiseEvent(new(Button.ClickEvent));
        await Assert.That(status.Text).Contains("Source is empty");
        ((Button)actions.Children[2]).RaiseEvent(new(Button.ClickEvent));
        await Assert.That(target.Text).IsEqualTo("Drop plain text here");
        ((Button)actions.Children[3]).RaiseEvent(new(Button.ClickEvent));
        await Assert.That(source.Text).IsEqualTo(DragDropWorkspace.InitialText);
        await Assert.That(AutomationProperties.GetName(actions.Children[0])).IsEqualTo("Copy to tray");
        await Assert.That(AutomationProperties.GetLiveSetting(status)).IsEqualTo(AutomationLiveSetting.Polite);
        await Assert.That(new TextBlockAutomationPeer(status).GetName()).IsEqualTo(status.Text);
        window.Close();
    }

    /// <summary>A nested event loop cannot start a second drag or delete a restored source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantDragPreservesChangedSource()
    {
        var window = new DragDropWindow();
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (TextBlock)((Border)panel.Children[3]).Child;
        var actions = (WrapPanel)panel.Children[6];
        var nestedStarted = false;
        window.ExecuteDrag(_ =>
        {
            window.ExecuteDrag(_ =>
            {
                nestedStarted = true;
                return DragDropEffects.Move;
            });
            ((Button)actions.Children[3]).RaiseEvent(new(Button.ClickEvent));
            return DragDropEffects.Move;
        });
        await Assert.That(nestedStarted).IsFalse();
        await Assert.That(source.Text).IsEqualTo(DragDropWorkspace.InitialText);
        window.ExecuteDrag(static _ => DragDropEffects.Move);
        await Assert.That(source.Text).IsEqualTo(string.Empty);
        window.Close();
    }

    /// <summary>Cancelled drags retain their source and release the active-operation guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledDragRetainsSource()
    {
        var window = new DragDropWindow();
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (TextBlock)((Border)panel.Children[3]).Child;
        var status = (TextBlock)panel.Children[7];
        window.ExecuteDrag(static _ => DragDropEffects.None);
        await Assert.That(source.Text).IsEqualTo(DragDropWorkspace.InitialText);
        await Assert.That(status.Text).Contains("cancelled");
        window.ExecuteDrag(static _ => DragDropEffects.Move);
        await Assert.That(source.Text).IsEqualTo(string.Empty);
        window.Close();
    }

    /// <summary>Capture delivers outside movement and release without arming a later unrelated press.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerCaptureTracksOutsideReleaseAndFastMovement()
    {
        var transfers = 0;
        var capturedDuringTransfer = true;
        var window = new DragDropWindow((_, _) =>
        {
            transfers++;
            capturedDuringTransfer = Mouse.Captured is not null;
            return DragDropEffects.None;
        });
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (Border)panel.Children[3];
        source.DispatchPointerPressed(new(2, 2));
        await Assert.That(Mouse.Captured).IsSameReferenceAs(source);
        panel.DispatchPointerReleased(new(1000, 1000));
        await Assert.That(Mouse.Captured).IsNull();
        panel.DispatchPointerPressed(new(1000, 1000));
        source.DispatchPointerMoved(new(100, 100));
        await Assert.That(transfers).IsEqualTo(0);
        panel.DispatchPointerReleased(new(1000, 1000));
        source.DispatchPointerPressed(new(2, 2));
        panel.DispatchPointerMoved(new(1000, 1000));
        await Assert.That(transfers).IsEqualTo(1);
        await Assert.That(capturedDuringTransfer).IsFalse();
        panel.DispatchPointerReleased(new(1000, 1000));
        window.Close();
    }

    /// <summary>Losing capture cancels the pending gesture before a pressed pointer reenters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LostCaptureCancelsPendingGesture()
    {
        var transfers = 0;
        var window = new DragDropWindow((_, _) =>
        {
            transfers++;
            return DragDropEffects.None;
        });
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (Border)panel.Children[3];
        var other = (Border)panel.Children[5];
        source.DispatchPointerPressed(new(2, 2));
        _ = Mouse.Capture(other);
        source.DispatchPointerMoved(new(100, 100));
        await Assert.That(transfers).IsEqualTo(0);
        other.DispatchPointerReleased(new(1000, 1000));
        _ = Mouse.Capture(null!);
        source.DispatchPointerPressed(new(2, 2));
        window.Close();
        await Assert.That(Mouse.Captured).IsNull();
    }

    /// <summary>Window deactivation releases an armed source even without a pointer release.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowDeactivationDisarmsGesture()
    {
        var transfers = 0;
        var window = new DragDropWindow((_, _) =>
        {
            transfers++;
            return DragDropEffects.None;
        });
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (Border)panel.Children[3];
        source.DispatchPointerPressed(new(2, 2));
        _ = typeof(Window).GetMethod("OnDeactivated", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, [EventArgs.Empty]);
        await Assert.That(Mouse.Captured).IsNull();
        source.DispatchPointerMoved(new(100, 100));
        await Assert.That(transfers).IsEqualTo(0);
        source.DispatchPointerReleased(new(100, 100));
        window.Close();
    }

    /// <summary>Routed drop events populate multiline content and reject unsupported payloads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedDropsAcceptTextAndRejectUnsupportedData()
    {
        var window = new DragDropWindow();
        var scroll = (ScrollViewer)window.Content;
        var panel = (StackPanel)scroll.Content;
        var target = (Border)panel.Children[5];
        var text = (TextBlock)target.Child;
        var payload = string.Join(Environment.NewLine, Enumerable.Repeat("Long work order detail", 200));
        var drop = CreateDrop(new DataObject(DataFormats.UnicodeText, payload));
        target.RaiseEvent(drop);
        await Assert.That(drop.Effects).IsEqualTo(DragDropEffects.Move);
        await Assert.That(drop.Handled).IsTrue();
        await Assert.That(text.Text).IsEqualTo(payload);
        await Assert.That(scroll.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new LayoutMeasurer();
            scroll.Measure(new(500, 250));
            scroll.Arrange(new(0, 0, 500, 250));
            scroll.UpdateLayout();
            scroll.ScrollToEnd();
            scroll.UpdateLayout();
            await Assert.That(scroll.ExtentHeight).IsGreaterThan(scroll.ViewportHeight);
            await Assert.That(scroll.VerticalOffset).IsGreaterThan(0);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }

        var unsupported = CreateDrop(new DataObject("application/x-work-order", new object()));
        target.RaiseEvent(unsupported);
        await Assert.That(unsupported.Effects).IsEqualTo(DragDropEffects.None);
        await Assert.That(text.Text).IsEqualTo(payload);
        var empty = CreateDrop(new DataObject(DataFormats.UnicodeText, string.Empty));
        target.RaiseEvent(empty);
        await Assert.That(empty.Effects).IsEqualTo(DragDropEffects.None);
        window.Close();
    }

    /// <summary>Creates a drop event over the given data.</summary>
    /// <param name="data">The dropped data.</param>
    /// <returns>The drop event arguments.</returns>
    private static DragEventArgs CreateDrop(IDataObject data)
    {
        // DragEventArgs has no public constructor. Construct real RPF event args only in this test fixture.
        var constructor = typeof(DragEventArgs).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(IDataObject), typeof(DragDropKeyStates), typeof(DragDropEffects)],
            null)!;
        var args = (DragEventArgs)constructor.Invoke([data, DragDropKeyStates.None, DragDropEffects.Copy | DragDropEffects.Move]);
        args.RoutedEvent = DragDrop.DropEvent;
        return args;
    }

    /// <summary>Provides deterministic dimensions for the managed scroll layout test.</summary>
    private sealed class LayoutMeasurer : ITextMeasurer
    {
        /// <inheritdoc />
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
