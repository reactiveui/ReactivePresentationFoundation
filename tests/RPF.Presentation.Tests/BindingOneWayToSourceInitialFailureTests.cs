// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's pending target value after a critical initial source write.</summary>
public sealed class BindingOneWayToSourceInitialFailureTests
{
    /// <summary>The binding fallback cached after the failed source write.</summary>
    private const string Fallback = "fallback";

    /// <summary>The value assigned by the reentrant target callback.</summary>
    private const string Reentrant = "reentrant";

    /// <summary>The target value before attachment.</summary>
    private const string Previous = "before";

    /// <summary>The source value returned by a target refresh.</summary>
    private const string SourceValue = "source";

    /// <summary>A later source value.</summary>
    private const string LaterSourceValue = "later";

    /// <summary>The number of changes after publication and clearing.</summary>
    private const int PublishedAndClearedChanges = 2;

    /// <summary>Subsequent explicit target updates remain deferred after a critical initial setter failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSetterFailureKeepsLaterTargetUpdatesDeferred()
    {
        var target = new ObservedContentControl();
        var source = new ThrowingSource();
        var binding = new Binding(nameof(ThrowingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = Fallback,
        };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)!;
        source.ThrowOnWrite = false;
        target.InvalidateProperty(ContentControl.ContentProperty);
        expression.UpdateTarget();
        await Assert.That(target.Content).IsEqualTo(Fallback);
        target.InvalidateProperty(ContentControl.ContentProperty);
        await Assert.That(target.Content).IsEqualTo(SourceValue);
        target.SetCurrentValue(ContentControl.ContentProperty, "edited");
        source.ReadValue = LaterSourceValue;

        expression.UpdateTarget();

        await Assert.That(target.Content).IsEqualTo("edited");
        target.InvalidateProperty(ContentControl.ContentProperty);
        await Assert.That(target.Content).IsEqualTo(LaterSourceValue);
    }

    /// <summary>Failed activation keeps the expression and publishes its cached value only on invalidation.</summary>
    /// <param name="refresh">Whether to read the source before invalidation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CriticalInitialSetterPreservesPendingValue(bool refresh)
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new ThrowingSource();
        var binding = new Binding(nameof(ThrowingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            FallbackValue = Fallback,
        };

        var failure = await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty);
        await Assert.That(failure).IsNotNull();
        await Assert.That(expression).IsNotNull();
        await Assert.That(expression!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(0);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(source.WriteCount).IsEqualTo(1);
        await Assert.That(source.LastWrite).IsEqualTo(Fallback);

        if (refresh)
        {
            expression.UpdateTarget();
        }

        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(0);
        await Assert.That(source.ReadCount).IsEqualTo(refresh ? 1 : 0);
        target.InvalidateProperty(ContentControl.ContentProperty);

        var published = refresh ? SourceValue : Fallback;
        await Assert.That(target.Content).IsEqualTo(published);
        await Assert.That(target.Changes.Count).IsEqualTo(1);
        await Assert.That(target.Changes[0].OldValue).IsNull();
        await Assert.That(target.Changes[0].NewValue).IsEqualTo(published);
        await Assert.That(source.ReadCount).IsEqualTo(refresh ? 1 : 0);
        await Assert.That(source.WriteCount).IsEqualTo(1);
        await Assert.That(BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)).IsSameReferenceAs(expression);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);

        BindingOperations.ClearBinding(target, ContentControl.ContentProperty);
        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(PublishedAndClearedChanges);
        await Assert.That(target.Changes[1].OldValue).IsEqualTo(published);
        await Assert.That(target.Changes[1].NewValue).IsNull();
        await Assert.That(BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)).IsNull();
    }

    /// <summary>An invalidation callback may replace the published value with a nested target edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingInvalidationAllowsReentrantTargetEdit()
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new ThrowingSource();
        var binding = new Binding(nameof(ThrowingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = Fallback,
        };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();
        source.ThrowOnWrite = false;
        target.DuringChange = () =>
        {
            target.DuringChange = null;
            target.SetCurrentValue(ContentControl.ContentProperty, Reentrant);
        };

        target.InvalidateProperty(ContentControl.ContentProperty);

        await Assert.That(target.Content).IsEqualTo(Reentrant);
        await Assert.That(source.LastWrite).IsEqualTo(Reentrant);
        await Assert.That(source.WriteCount).IsEqualTo(PublishedAndClearedChanges);
        await Assert.That(target.Changes.Count).IsEqualTo(PublishedAndClearedChanges);
        await Assert.That(target.Changes[0]).IsEqualTo(((object?)null, (object?)Fallback));
        await Assert.That(target.Changes[1]).IsEqualTo(((object?)Fallback, (object?)Reentrant));
    }

    /// <summary>Clearing a pending expression before invalidation keeps the silent default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingPendingExpressionIsSilent()
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new ThrowingSource();
        var binding = new Binding(nameof(ThrowingSource.Value)) { Source = source, Mode = BindingMode.OneWayToSource, FallbackValue = Fallback };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)!;
        expression.UpdateTarget();

        BindingOperations.ClearBinding(target, ContentControl.ContentProperty);

        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(0);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>A later target edit recovers a binding whose initial setter failed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetEditRecoversFailedActivation()
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new ThrowingSource();
        var binding = new Binding(nameof(ThrowingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = Fallback,
        };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();
        source.ThrowOnWrite = false;

        target.SetCurrentValue(ContentControl.ContentProperty, Reentrant);

        await Assert.That(source.LastWrite).IsEqualTo(Reentrant);
        await Assert.That(source.WriteCount).IsEqualTo(PublishedAndClearedChanges);
        await Assert.That(target.Content).IsEqualTo(Reentrant);
        await Assert.That(target.Changes.Count).IsEqualTo(1);
        await Assert.That(target.Changes[0]).IsEqualTo(((object?)null, (object?)Reentrant));
        await Assert.That(BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)!.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A source refresh updates the value used by an explicit source write while the target stays pending.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingTargetRefreshUpdatesExplicitSourceProposal()
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new ThrowingSource();
        var binding = new Binding(nameof(ThrowingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = Fallback,
        };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)!;
        source.ThrowOnWrite = false;

        expression.UpdateTarget();
        expression.UpdateSource();

        await Assert.That(source.LastWrite).IsEqualTo(SourceValue);
        await Assert.That(source.WriteCount).IsEqualTo(PublishedAndClearedChanges);
        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(0);
    }

    /// <summary>A nested accepted target edit survives an outer initial setter failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSetterFailureRetainsNestedTargetEdit()
    {
        var target = new ObservedContentControl { Content = Previous };
        var source = new ThrowingSource();
        source.DuringWrite = () =>
        {
            source.DuringWrite = null;
            source.ThrowOnWrite = false;
            target.SetCurrentValue(ContentControl.ContentProperty, Reentrant);
            source.ThrowOnWrite = true;
        };
        var binding = new Binding(nameof(ThrowingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = Fallback,
        };

        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<SecurityException>();

        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty);
        await Assert.That(expression).IsNotNull();
        await Assert.That(expression!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(target.Content).IsEqualTo(Reentrant);
        await Assert.That(source.WriteCount).IsEqualTo(PublishedAndClearedChanges);
        target.InvalidateProperty(ContentControl.ContentProperty);
        await Assert.That(target.Content).IsEqualTo(Reentrant);
        await Assert.That(source.WriteCount).IsEqualTo(PublishedAndClearedChanges);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Notifying sources and explicit property paths preserve WPF's reflection wrapper.</summary>
    /// <param name="explicitPath">Whether to pass a property info as a path parameter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReflectionAccessorRetainsSetterExceptionWrapper(bool explicitPath)
    {
        ThrowingSource source = explicitPath ? new() : new NotifyingSource();
        var path = explicitPath
            ? new PropertyPath("(0)", typeof(ThrowingSource).GetProperty(nameof(ThrowingSource.Value))!)
            : new PropertyPath(nameof(ThrowingSource.Value));
        var binding = new Binding { Source = source, Path = path, Mode = BindingMode.OneWayToSource };
        var target = new ContentControl();

        var failure = await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();

        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        await Assert.That(BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)).IsNotNull();
    }

    /// <summary>Records effective property changes, including their old and new values.</summary>
    private sealed class ObservedContentControl : ContentControl
    {
        /// <summary>Gets the changes observed after construction.</summary>
        public List<(object? OldValue, object? NewValue)> Changes { get; } = [];

        /// <summary>Gets or sets a callback invoked during a target change.</summary>
        public Action? DuringChange { get; set; }

        /// <inheritdoc />
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            Changes.Add((oldContent, newContent));
            DuringChange?.Invoke();
            base.OnContentChanged(oldContent, newContent);
        }
    }

    /// <summary>A source with a readable value and a critical failing setter.</summary>
    private class ThrowingSource
    {
        /// <summary>Gets the number of reads.</summary>
        public int ReadCount { get; private set; }

        /// <summary>Gets the number of writes.</summary>
        public int WriteCount { get; private set; }

        /// <summary>Gets the last attempted write.</summary>
        public string? LastWrite { get; private set; }

        /// <summary>Gets or sets whether a source write fails critically.</summary>
        public bool ThrowOnWrite { get; set; } = true;

        /// <summary>Gets or sets a callback invoked inside a source setter.</summary>
        public Action? DuringWrite { get; set; }

        /// <summary>Gets or sets the value returned by the source getter.</summary>
        public string ReadValue { get; set; } = SourceValue;

        /// <summary>Gets or sets the source value; the setter throws a critical exception.</summary>
        public string Value
        {
            get
            {
                ReadCount++;
                return ReadValue;
            }

            set
            {
                WriteCount++;
                LastWrite = value;
                DuringWrite?.Invoke();
                if (!ThrowOnWrite)
                {
                    return;
                }

                throw new SecurityException("synthetic");
            }
        }
    }

    /// <summary>Exposes the notification contract that selects WPF's reflected accessor.</summary>
    private sealed class NotifyingSource : ThrowingSource, INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }
    }
}
