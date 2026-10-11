// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.ControlTemplateFactoryReentryTests.VisualObservations;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual binding setup failure before template attachment and current owner preservation.</summary>
[NotInParallel]
public sealed class FrameworkTemplatePreAttachmentFailureTests
{
    /// <summary>The actual transferred part name.</summary>
    private const string TransferredPartName = "PART_Transferred";

    /// <summary>The initial failed invocation and subsequent successful factory retry.</summary>
    private const int RetryFactoryAttempts = 2;

    /// <summary>The committed failed-setup value whose default restoration exercises cleanup notification.</summary>
    private const double FailedSetupOpacity = 0.5;

    /// <summary>A setup failure clears the pending tree and permits a second genuine factory attempt.</summary>
    /// <param name="cleanupThrows">Whether the real target-default restoration notification throws a secondary exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BindingSetupFailureReleasesOwnerAndAllowsFactoryRetry(bool cleanupThrows)
    {
        var part = new Border { Name = "PART_Failed" };
        var oldRoot = new Border { Child = part };
        var newRoot = new Border { Name = "PART_Retry" };
        var expected = new InvalidOperationException("Original template binding setup failure");
        var secondary = new InvalidOperationException("Secondary failed admission cleanup error");
        var attempts = 0;
        var cleanupCalls = 0;
        BindOwner(part, () =>
        {
            if (part.TemplatedParent is null)
            {
                return;
            }

            part.SetCurrentValue(UIElement.OpacityProperty, FailedSetupOpacity);
            throw expected;
        });
        using var cleanup = part.ObserveChanges(UIElement.OpacityProperty).Subscribe(new CleanupObserver(() =>
        {
            if (part.TemplatedParent is not null || attempts == 0)
            {
                return;
            }

            cleanupCalls++;
            if (!cleanupThrows)
            {
                return;
            }

            throw secondary;
        }));
        var control = new TemplateProbe
        {
            Template = new ControlTemplate { Factory = _ => NextRoot(ref attempts, oldRoot, newRoot) },
        };
        var actual = CaptureFailure(() => control.ApplyTemplate());
        var failedParent = oldRoot.VisualParent;
        var failedRootOwner = oldRoot.TemplatedParent;
        var failedPartOwner = part.TemplatedParent;
        var failedLookup = control.Lookup("PART_Failed");
        var failedChildren = control.VisualChildren.Count;
        var retried = control.ApplyTemplate();
        var current = SingleVisual(control.VisualChildren);
        var currentOwner = newRoot.TemplatedParent;
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(failedParent).IsNull();
        await Assert.That(failedRootOwner).IsNull();
        await Assert.That(failedPartOwner).IsNull();
        await Assert.That(failedLookup).IsNull();
        await Assert.That(failedChildren).IsEqualTo(0);
        await Assert.That(cleanupCalls).IsEqualTo(1);
        await Assert.That(retried).IsTrue();
        await Assert.That(attempts).IsEqualTo(RetryFactoryAttempts);
        await Assert.That(current).IsSameReferenceAs(newRoot);
        await Assert.That(currentOwner).IsSameReferenceAs(control);
    }

    /// <summary>A converter replacing the template before throwing keeps the genuinely newer attached tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingSetupReplacementPreservesCurrentTreeAndOriginalError()
    {
        var root = new Border();
        var replacement = new Border { Name = "PART_Current" };
        var control = new TemplateProbe();
        var expected = new InvalidOperationException("Original setup error after template replacement");
        var nestedApplied = false;
        BindOwner(root, () =>
        {
            if (!ReferenceEquals(root.TemplatedParent, control))
            {
                return;
            }

            control.Template = new ControlTemplate { Factory = _ => replacement };
            nestedApplied = control.ApplyTemplate();
            throw expected;
        });
        control.Template = new ControlTemplate { Factory = _ => root };
        var actual = CaptureFailure(() => control.ApplyTemplate());
        var actualRoot = SingleVisual(control.VisualChildren);
        var actualPart = control.Lookup("PART_Current");
        var retiredOwner = root.TemplatedParent;
        var retiredParent = root.VisualParent;
        var currentOwner = replacement.TemplatedParent;
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(nestedApplied).IsTrue();
        await Assert.That(actualRoot).IsSameReferenceAs(replacement);
        await Assert.That(actualPart).IsSameReferenceAs(replacement);
        await Assert.That(retiredOwner).IsNull();
        await Assert.That(retiredParent).IsNull();
        await Assert.That(currentOwner).IsSameReferenceAs(control);
    }

    /// <summary>A newer revision reusing the exact root is protected from old failed admission cleanup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingSetupRootReusePreservesCurrentRevisionOwnership()
    {
        var part = new Border { Name = "PART_Reused" };
        var root = new Border { Child = part };
        var control = new TemplateProbe();
        var expected = new InvalidOperationException("Original setup error after same-root reuse");
        var nestedApplied = false;
        BindOwner(root, () =>
        {
            if (!ReferenceEquals(root.TemplatedParent, control))
            {
                return;
            }

            control.Template = null;
            control.Template = new ControlTemplate { Factory = _ => root };
            nestedApplied = control.ApplyTemplate();
            throw expected;
        });
        control.Template = new ControlTemplate { Factory = _ => root };
        var actual = CaptureFailure(() => control.ApplyTemplate());
        var actualRoot = SingleVisual(control.VisualChildren);
        var actualPart = control.Lookup("PART_Reused");
        var actualRootOwner = root.TemplatedParent;
        var actualPartOwner = part.TemplatedParent;
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(nestedApplied).IsTrue();
        await Assert.That(actualRoot).IsSameReferenceAs(root);
        await Assert.That(actualPart).IsSameReferenceAs(part);
        await Assert.That(actualRootOwner).IsSameReferenceAs(control);
        await Assert.That(actualPartOwner).IsSameReferenceAs(control);
    }

    /// <summary>A real second template owner can adopt the produced root before the original converter throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingSetupTransferPreservesActualNewOwnerAndAllowsOriginalRetry()
    {
        var part = new Border { Name = TransferredPartName };
        var root = new Border { Child = part };
        var retryRoot = new Border();
        var first = new TemplateProbe();
        var second = new TemplateProbe { Template = new ControlTemplate { Factory = _ => root } };
        var expected = new InvalidOperationException("Original setup error after actual owner transfer");
        var attempts = 0;
        var transferred = false;
        BindOwner(root, () =>
        {
            if (!ReferenceEquals(root.TemplatedParent, first))
            {
                return;
            }

            transferred = second.ApplyTemplate();
            throw expected;
        });
        first.Template = new ControlTemplate { Factory = _ => NextRoot(ref attempts, root, retryRoot) };
        var actual = CaptureFailure(() => first.ApplyTemplate());
        var pendingChildren = first.VisualChildren.Count;
        var staleLookup = first.Lookup(TransferredPartName);
        var secondRoot = SingleVisual(second.VisualChildren);
        var transferredPart = second.Lookup(TransferredPartName);
        var rootOwner = root.TemplatedParent;
        var partOwner = part.TemplatedParent;
        var retried = first.ApplyTemplate();
        var currentFirst = SingleVisual(first.VisualChildren);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(transferred && retried).IsTrue();
        await Assert.That(pendingChildren).IsEqualTo(0);
        await Assert.That(staleLookup).IsNull();
        await Assert.That(secondRoot).IsSameReferenceAs(root);
        await Assert.That(transferredPart).IsSameReferenceAs(part);
        await Assert.That(rootOwner).IsSameReferenceAs(second);
        await Assert.That(partOwner).IsSameReferenceAs(second);
        await Assert.That(attempts).IsEqualTo(RetryFactoryAttempts);
        await Assert.That(currentFirst).IsSameReferenceAs(retryRoot);
    }

    /// <summary>An actual owner attachment performed by callback remains committed when setup then throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingSetupErrorPreservesActuallyAttachedCurrentRoot()
    {
        var root = new Border { Name = "PART_Attached" };
        var control = new TemplateProbe();
        var expected = new InvalidOperationException("Original setup error after actual attachment");
        var attempts = 0;
        BindOwner(root, () =>
        {
            if (!ReferenceEquals(root.TemplatedParent, control))
            {
                return;
            }

            control.AttachActualRoot(root);
            throw expected;
        });
        control.Template = new ControlTemplate
        {
            Factory = _ =>
            {
                attempts++;
                return root;
            },
        };
        var actual = CaptureFailure(() => control.ApplyTemplate());
        var repeated = control.ApplyTemplate();
        var actualRoot = SingleVisual(control.VisualChildren);
        var actualParent = root.VisualParent;
        var actualOwner = root.TemplatedParent;
        var actualPart = control.Lookup("PART_Attached");
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(repeated).IsFalse();
        await Assert.That(attempts).IsEqualTo(1);
        await Assert.That(actualRoot).IsSameReferenceAs(root);
        await Assert.That(actualParent).IsSameReferenceAs(control);
        await Assert.That(actualOwner).IsSameReferenceAs(control);
        await Assert.That(actualPart).IsSameReferenceAs(root);
    }

    /// <summary>Counts the genuine factory callback before choosing its first or retry result.</summary>
    /// <param name="attempts">The actual factory invocation count.</param>
    /// <param name="first">The first actual factory root.</param>
    /// <param name="retry">The subsequent actual factory root.</param>
    /// <returns>The root corresponding to this genuine factory attempt.</returns>
    private static FrameworkElement NextRoot(ref int attempts, FrameworkElement first, FrameworkElement retry)
    {
        attempts++;
        return attempts == 1 ? first : retry;
    }

    /// <summary>Installs a real converter using the public templated-parent source mode.</summary>
    /// <param name="target">The produced template element.</param>
    /// <param name="callback">The actual converter operation.</param>
    private static void BindOwner(FrameworkElement target, Action callback) => target.SetBinding(
        UIElement.OpacityProperty,
        new Binding(nameof(Control.Opacity))
        {
            RelativeSource = new(RelativeSourceMode.TemplatedParent),
            Converter = new CallbackConverter(callback),
        });

    /// <summary>Captures the original public-operation exception.</summary>
    /// <param name="operation">The actual apply operation.</param>
    /// <returns>The same thrown exception or null.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Invokes genuine application converter code before publishing the actual numeric target value.</summary>
    /// <param name="callback">The actual converter callback.</param>
    private sealed class CallbackConverter(Action callback) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            callback();
            return 1.0;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => Binding.DoNothing;
    }

    /// <summary>Exercises application code during real target property default restoration.</summary>
    /// <param name="callback">The actual cleanup notification.</param>
    private sealed class CleanupObserver(Action callback) : IObserver<ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnNext(ReactivePropertyChange<object?> value) => callback();

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }
    }

    /// <summary>Exposes genuine inherited lookup and visual attachment through a derived owner.</summary>
    private sealed class TemplateProbe : Control
    {
        /// <summary>Reads the actual applied template scope.</summary>
        /// <param name="name">The public template name.</param>
        /// <returns>The actual dependency object or null.</returns>
        public DependencyObject? Lookup(string name) => GetTemplateChild(name);

        /// <summary>Attaches the actual root through the ordinary protected visual operation.</summary>
        /// <param name="root">The real unparented factory result.</param>
        public void AttachActualRoot(FrameworkElement root) => AddChildVisual(root);
    }
}
