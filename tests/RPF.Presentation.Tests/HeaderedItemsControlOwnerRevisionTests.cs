// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.ControlTemplateFactoryReentryTests.VisualObservations;

namespace RPF.Presentation.Tests;

/// <summary>Checks genuine header callbacks against retained visual ownership.</summary>
[NotInParallel]
public sealed class HeaderedItemsControlOwnerRevisionTests
{
    /// <summary>The layout extent.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The actual default host count.</summary>
    private const int HostCount = 2;

    /// <summary>The bounded foreign-owner thread join.</summary>
    private const int OwnerJoinSeconds = 4;

    /// <summary>The actual inherited value changed by the presenter detach.</summary>
    private const string OwnerContext = "header owner context";

    /// <summary>A selector cannot publish its old result after changing the header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorReplacingHeaderKeepsCurrentTemplateAndData()
    {
        var firstData = new object();
        var secondData = new object();
        var obsolete = new Border();
        var current = new Border();
        var obsoleteTemplate = new DataTemplate { Factory = _ => obsolete };
        var currentTemplate = new DataTemplate { Factory = _ => current };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = firstData };
        control.HeaderTemplateSelector = new CallbackSelector((item, owner) =>
        {
            if (ReferenceEquals(item, firstData))
            {
                owner.Header = secondData;
                return obsoleteTemplate;
            }

            return currentTemplate;
        });
        control.Measure(new(LayoutExtent, LayoutExtent));
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var content = presenter.Content;
        var template = presenter.ContentTemplate;
        var child = SingleVisual(presenter.VisualChildren);
        var context = current.DataContext;
        var obsoleteParent = obsolete.VisualParent;
        await Assert.That(content).IsSameReferenceAs(secondData);
        await Assert.That(template).IsSameReferenceAs(currentTemplate);
        await Assert.That(child).IsSameReferenceAs(current);
        await Assert.That(context).IsSameReferenceAs(secondData);
        await Assert.That(obsoleteParent).IsNull();
    }

    /// <summary>A selector cannot overwrite an explicit header template installed during selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorInstallingHeaderTemplateKeepsExplicitVisual()
    {
        var data = new object();
        var obsolete = new Border();
        var current = new Border();
        var obsoleteTemplate = new DataTemplate { Factory = _ => obsolete };
        var currentTemplate = new DataTemplate { Factory = _ => current };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = data };
        control.HeaderTemplateSelector = new CallbackSelector((_, owner) =>
        {
            owner.HeaderTemplate = currentTemplate;
            return obsoleteTemplate;
        });
        control.Measure(new(LayoutExtent, LayoutExtent));
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var template = presenter.ContentTemplate;
        var child = SingleVisual(presenter.VisualChildren);
        var context = current.DataContext;
        var obsoleteParent = obsolete.VisualParent;
        await Assert.That(template).IsSameReferenceAs(currentTemplate);
        await Assert.That(child).IsSameReferenceAs(current);
        await Assert.That(context).IsSameReferenceAs(data);
        await Assert.That(obsoleteParent).IsNull();
    }

    /// <summary>Restoring the original header identity still invalidates the outer selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorHeaderRemoveAndRestoreRejectsObsoleteOuterResult()
    {
        var data = new object();
        var obsolete = new Border();
        var current = new Border();
        var obsoleteTemplate = new DataTemplate { Factory = _ => obsolete };
        var currentTemplate = new DataTemplate { Factory = _ => current };
        var state = new CallbackState();
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = data };
        control.HeaderTemplateSelector = new CallbackSelector((_, owner) =>
        {
            if (!state.Entered)
            {
                state.Entered = true;
                owner.Header = null;
                owner.Header = data;
                return obsoleteTemplate;
            }

            return currentTemplate;
        });
        control.Measure(new(LayoutExtent, LayoutExtent));
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var template = presenter.ContentTemplate;
        var child = SingleVisual(presenter.VisualChildren);
        var header = control.Header;
        var hasHeader = control.HasHeader;
        var obsoleteParent = obsolete.VisualParent;
        await Assert.That(template).IsSameReferenceAs(currentTemplate);
        await Assert.That(child).IsSameReferenceAs(current);
        await Assert.That(header).IsSameReferenceAs(data);
        await Assert.That(hasHeader).IsTrue();
        await Assert.That(obsoleteParent).IsNull();
    }

    /// <summary>Real user formatting cannot overwrite a nested current header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderFormatterReentryKeepsCurrentText()
    {
        const string currentText = "current";
        const string format = "Header: {0}";
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, HeaderStringFormat = format };
        control.Header = new CallbackFormattingHeader(() => control.Header = currentText);
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var header = control.Header;
        var content = presenter.Content;
        await Assert.That(header).IsEqualTo(currentText);
        await Assert.That(content).IsEqualTo("Header: current");
    }

    /// <summary>Real parent-change notification can restore defaults before the outer detach finishes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderPresenterDetachRestoresBothHostsWithoutDuplicateAttachment()
    {
        var header = new Border();
        var item = new Border();
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, DataContext = OwnerContext, Header = header };
        _ = control.Items.Add(item);
        control.Measure(new(LayoutExtent, LayoutExtent));
        var itemHost = control.VisualChildren[0];
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var initialContext = presenter.DataContext;
        object? detachedContext = OwnerContext;
        var state = new CallbackState();
        presenter.DataContextChanged += (_, _) =>
        {
            if (state.Entered || presenter.VisualParent is not null)
            {
                return;
            }

            state.Entered = true;
            detachedContext = presenter.DataContext;
            control.Template = null;
        };
        control.Template = new ControlTemplate { Factory = static _ => new Border() };
        var template = control.Template;
        var children = SnapshotVisuals(control.VisualChildren);
        var headerParent = header.VisualParent;
        var itemParent = item.VisualParent;
        var content = presenter.Content;
        await Assert.That(initialContext).IsEqualTo(OwnerContext);
        await Assert.That(detachedContext).IsNull();
        await Assert.That(state.Entered).IsTrue();
        await Assert.That(template).IsNull();
        await Assert.That(children.Length).IsEqualTo(HostCount);
        await Assert.That(children[0]).IsSameReferenceAs(itemHost);
        await Assert.That(children[1]).IsSameReferenceAs(presenter);
        await Assert.That(headerParent).IsSameReferenceAs(presenter);
        await Assert.That(itemParent).IsSameReferenceAs(itemHost);
        await Assert.That(content).IsSameReferenceAs(header);
    }

    /// <summary>A real data factory must not retain an obsolete visual after replacing the owner's header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderDataFactoryReplacementKeepsOnlyCurrentHeaderVisual()
    {
        var first = new Border();
        var second = new Border();
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true };
        control.HeaderTemplate = new DataTemplate
        {
            Factory = _ =>
            {
                control.Header = second;
                control.HeaderTemplate = null;
                return first;
            },
        };
        control.Header = new();
        control.Measure(new(LayoutExtent, LayoutExtent));
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var child = SingleVisual(presenter.VisualChildren);
        var header = control.Header;
        var content = presenter.Content;
        var template = presenter.ContentTemplate;
        var firstParent = first.VisualParent;
        await Assert.That(header).IsSameReferenceAs(second);
        await Assert.That(content).IsSameReferenceAs(second);
        await Assert.That(template).IsNull();
        await Assert.That(child).IsSameReferenceAs(second);
        await Assert.That(firstParent).IsNull();
    }

    /// <summary>Existing dependency-object preflight rejects a real foreign header before commit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignHeaderIsRejectedBeforeHeaderAndReadOnlyStateChange()
    {
        var header = new Border();
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = header };
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var observation = new ForeignVisualObservation();
        var thread = new Thread(() => observation.Visual = new()) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Actual foreign-header owner did not finish.");
        }

        var foreign = observation.Visual ?? throw new InvalidOperationException("Actual foreign visual was not created.");
        var failure = CaptureFailure(() => control.Header = foreign);
        var actualHeader = control.Header;
        var hasHeader = control.HasHeader;
        var content = presenter.Content;
        var parent = header.VisualParent;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(actualHeader).IsSameReferenceAs(header);
        await Assert.That(hasHeader).IsTrue();
        await Assert.That(content).IsSameReferenceAs(header);
        await Assert.That(parent).IsSameReferenceAs(presenter);
    }

    /// <summary>Captures an actual synchronous owner-operation failure.</summary>
    /// <param name="action">The owner operation.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Invokes a real public template selection callback.</summary>
    /// <param name="select">The actual selection callback.</param>
    private sealed class CallbackSelector(Func<object?, HeaderedItemsControl, DataTemplate?> select) : DataTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container) => select(item, (HeaderedItemsControl)container);
    }

    /// <summary>Records a genuine once-only callback entry.</summary>
    private sealed class CallbackState
    {
        /// <summary>Gets or sets whether the callback ran.</summary>
        public bool Entered { get; set; }
    }

    /// <summary>Transfers a genuinely created foreign-thread visual after Thread.Join.</summary>
    private sealed class ForeignVisualObservation
    {
        /// <summary>Gets or sets the actual foreign visual.</summary>
        public Border? Visual { get; set; }
    }

    /// <summary>Runs genuine IFormattable user code before returning obsolete text.</summary>
    /// <param name="changeHeader">The actual owner mutation during formatting.</param>
    private sealed class CallbackFormattingHeader(Action changeHeader) : IFormattable
    {
        /// <summary>Stores whether user formatting already changed the owner.</summary>
        private bool _changed;

        /// <inheritdoc/>
        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            if (!_changed)
            {
                _changed = true;
                changeHeader();
            }

            return "obsolete";
        }
    }
}
