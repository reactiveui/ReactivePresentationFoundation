// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real inherited and virtual content markup contracts without assuming new logical adoption.</summary>
public sealed partial class ContentControlMarkupTests
{
    /// <summary>Default object admission produces the existing real retained and drawn content.</summary>
    /// <param name="userControl">Whether the inherited UserControl contract is exercised.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DefaultObjectContentRetainsAndDrawsItsActualVisual(bool userControl)
    {
        var context = new object();
        var owner = CreateOwner(userControl);
        owner.DataContext = context;
        var child = new PaintedLeaf();
        ((IAddChild)owner).AddChild(child);
        owner.Measure(Available);
        owner.Arrange(new(default, Available));
        using var drawing = new DrawingRecorder();
        DrawRetainedTree(owner, drawing);
        var contentRetained = ReferenceEquals(owner.Content, child);
        var actualParent = ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        var inheritedContext = ReferenceEquals(child.DataContext, context);
        var positiveSize = child.RenderSize.Width > 0 && child.RenderSize.Height > 0;
        var painted = HasPaint(drawing);
        await Assert.That(contentRetained).IsTrue();
        await Assert.That(actualParent).IsTrue();
        await Assert.That(inheritedContext).IsTrue();
        await Assert.That(positiveSize).IsTrue();
        await Assert.That(painted).IsTrue();
    }

    /// <summary>Text admission preserves the exact requested string, including empty and whitespace.</summary>
    /// <param name="userControl">Whether inheritance supplies the interface.</param>
    /// <param name="text">The exact text requested through the real interface.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "")]
    [Arguments(false, " \t\n")]
    [Arguments(false, "content text")]
    [Arguments(true, "")]
    [Arguments(true, " \t\n")]
    [Arguments(true, "content text")]
    public async Task TextUsesTheExactDefaultContentPolicy(bool userControl, string text)
    {
        var owner = CreateOwner(userControl);
        ((IAddChild)owner).AddText(text);
        await Assert.That(ReferenceEquals(owner.Content, text)).IsTrue();
    }

    /// <summary>Only a second nonnull object is rejected; either null markup entry clears an occupied value.</summary>
    /// <param name="userControl">Whether the UserControl base contract is exercised.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullClearsOccupiedContentAndSecondNonnullIsRejected(bool userControl)
    {
        var owner = CreateOwner(userControl);
        var markup = (IAddChild)owner;
        var first = new object();
        var second = new object();
        markup.AddChild(first);
        var failure = Capture(() => markup.AddChild(second));
        var preserved = failure is InvalidOperationException && ReferenceEquals(owner.Content, first);
        markup.AddChild(null);
        var clearedChild = owner.Content is null;
        markup.AddChild(second);
        markup.AddText(null);
        await Assert.That(preserved && clearedChild && owner.Content is null).IsTrue();
    }

    /// <summary>Interface AddText reaches both virtual hooks through the actual base chain.</summary>
    /// <param name="userControl">Whether the overrides inherit through UserControl.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ActualVirtualTextAndChildOverridesKeepTheirCallOrder(bool userControl)
    {
        var (owner, log) = CreateTrackedOwner(userControl);
        var markup = (IAddChild)owner;
        const string Text = "virtual text";
        markup.AddText(Text);
        var order = string.Join(',', log.Events);
        var textStored = ReferenceEquals(owner.Content, Text) && log.Values.Count == 1 && ReferenceEquals(log.Values[0], Text);
        markup.AddChild(null);
        var child = new PaintedLeaf();
        markup.AddChild(child);
        await Assert.That(order).IsEqualTo("text.before,child.before,child.after,text.after");
        await Assert.That(textStored && ReferenceEquals(owner.Content, child) && ReferenceEquals(child.VisualParent, owner)).IsTrue();
    }

    /// <summary>Even permissive user overrides are not entered by a foreign-thread interface call.</summary>
    /// <param name="userControl">Whether the inherited UserControl entry is exercised.</param>
    /// <returns>The bounded asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InterfaceChecksTheOwnerThreadBeforeAnyVirtualOverride(bool userControl)
    {
        var (owner, log) = CreateTrackedOwner(userControl);
        var ownerThread = Environment.CurrentManagedThreadId;
        var failures = await RunForeignCalls((IAddChild)owner);
        await Assert.That(failures.ThreadId != ownerThread).IsTrue();
        await Assert.That(failures.Child?.GetType() == typeof(InvalidOperationException)).IsTrue();
        await Assert.That(failures.Whitespace?.GetType() == typeof(InvalidOperationException)).IsTrue();
        await Assert.That(failures.NullText?.GetType() == typeof(InvalidOperationException)).IsTrue();
        await Assert.That(log.Events.Count == 0 && log.Values.Count == 0).IsTrue();
    }

    /// <summary>A reentrant real template factory cannot replace the newer markup-owned visual with its old result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupReentryDuringARealContentFactoryKeepsTheCurrentWinner()
    {
        var owner = new ContentControl { OverridesDefaultStyle = true };
        var winner = new PaintedLeaf();
        var obsolete = new PaintedLeaf();
        var calls = new CallbackCount();
        owner.ContentTemplate = new()
        {
            Factory = _ =>
            {
                calls.Value++;
                owner.ContentTemplate = null;
                ((IAddChild)owner).AddChild(null);
                ((IAddChild)owner).AddChild(winner);
                return obsolete;
            }
        };
        ((IAddChild)owner).AddChild(new());
        owner.Measure(Available);
        await Assert.That(calls.Value == 1 && ReferenceEquals(owner.Content, winner) && ReferenceEquals(winner.VisualParent, owner) && obsolete.VisualParent is null).IsTrue();
    }

    /// <summary>Rejected content leaves a live binding intact; accepted null follows the existing ordinary local-write retirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupAdmissionPreservesTheExistingBindingReplacementRules()
    {
        var first = new object();
        var second = new object();
        var source = new ContentSource { Value = first };
        var owner = new ContentControl { OverridesDefaultStyle = true };
        var expression = owner.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ContentSource.Value)) { Source = source });
        var failure = Capture(() => ((IAddChild)owner).AddChild(new()));
        var bindingRetained = failure is InvalidOperationException && ReferenceEquals(owner.GetBindingExpression(ContentControl.ContentProperty), expression);
        source.Value = second;
        var transferred = ReferenceEquals(owner.Content, second);
        ((IAddChild)owner).AddChild(null);
        source.Value = first;
        await Assert.That(bindingRetained && transferred && owner.Content is null && owner.GetBindingExpression(ContentControl.ContentProperty) is null).IsTrue();
    }
}
