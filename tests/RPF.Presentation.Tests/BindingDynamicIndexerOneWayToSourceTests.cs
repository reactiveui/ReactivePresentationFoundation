// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Dynamic;
using System.Reflection;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-only dynamic indexer binding transfers.</summary>
public sealed class BindingDynamicIndexerOneWayToSourceTests
{
    /// <summary>The initial source value.</summary>
    private const string SourceValue = "source";

    /// <summary>Skips the leaf getter initially and on notifications, but reads on an explicit target update.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SourceOnlyDynamicLeafIsReadOnlyOnExplicitTargetUpdate()
    {
        var source = new DynamicIndexSource { Value = SourceValue };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[key]")
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });

        var initialReads = source.ReadCount;
        var initialWrites = source.WriteCount;
        var initialSource = source.Value;
        source.Value = "changed";
        source.Notify();
        var notificationReads = source.ReadCount;
        var targetAfterNotification = target.Text;
        expression.UpdateTarget();

        await Assert.That(initialReads).IsEqualTo(0);
        await Assert.That(initialWrites).IsEqualTo(1);
        await Assert.That(initialSource).IsEqualTo(string.Empty);
        await Assert.That(notificationReads).IsEqualTo(0);
        await Assert.That(targetAfterNotification).IsEqualTo(string.Empty);
        await Assert.That(source.ReadCount).IsGreaterThan(0);
        await Assert.That(target.Text).IsEqualTo("changed");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Reads a dynamic intermediate indexer to locate the writable leaf without reading that leaf.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SourceOnlyDynamicPathReadsIntermediateIndexer()
    {
        var leaf = new DynamicIndexSource { Value = SourceValue };
        var root = new DynamicIndexSource { Value = leaf };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[outer][inner]")
        {
            Source = root,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });

        await Assert.That(root.ReadCount).IsGreaterThan(0);
        await Assert.That(root.WriteCount).IsEqualTo(0);
        await Assert.That(leaf.ReadCount).IsEqualTo(0);
        await Assert.That(leaf.WriteCount).IsEqualTo(1);
        await Assert.That(leaf.Value).IsEqualTo(string.Empty);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Ignores intermediate notifications until an explicit target refresh selects the new owner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IntermediateChangeDoesNotRedirectWritesUntilTargetRefresh()
    {
        const int InitialAndReplacementReads = 3;
        var first = new DynamicIndexSource { Value = "first" };
        var second = new DynamicIndexSource { Value = "second" };
        var root = new DynamicIndexSource { Value = first };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[outer][inner]")
        {
            Source = root,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });

        root.Value = second;
        root.Notify();
        target.SetCurrentValue(TextBox.TextProperty, "edited");
        var oldOwnerValue = first.Value;
        expression.UpdateTarget();
        var refreshed = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, "later");

        await Assert.That(oldOwnerValue).IsEqualTo("edited");
        await Assert.That(refreshed).IsEqualTo("second");
        await Assert.That(second.Value).IsEqualTo("later");
        await Assert.That(second.ReadCount).IsEqualTo(1);
        await Assert.That(root.ReadCount).IsEqualTo(InitialAndReplacementReads);
    }

    /// <summary>A critical leaf getter is not called at attachment and is retried by an explicit update.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CriticalLeafGetterIsDeferredUntilExplicitTargetUpdate()
    {
        var source = new DynamicIndexSource { Value = SourceValue, ThrowOnRead = true };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[key]")
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
        });

        var initialReads = source.ReadCount;
        var failure = await Assert.That(expression.UpdateTarget).Throws<TargetInvocationException>();
        var afterFailure = target.Text;
        source.ThrowOnRead = false;
        source.Value = "recovered";
        expression.UpdateTarget();

        await Assert.That(initialReads).IsEqualTo(0);
        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        await Assert.That(afterFailure).IsEqualTo(string.Empty);
        await Assert.That(target.Text).IsEqualTo("recovered");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Records dynamic index reads and writes and can raise an indexer notification.</summary>
    private sealed class DynamicIndexSource : DynamicObject, INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the underlying indexed value without invoking the dynamic getter.</summary>
        internal object? Value { get; set; }

        /// <summary>Gets the number of dynamic index reads.</summary>
        internal int ReadCount { get; private set; }

        /// <summary>Gets the number of dynamic index writes.</summary>
        internal int WriteCount { get; private set; }

        /// <summary>Gets or sets whether a read raises a critical error.</summary>
        internal bool ThrowOnRead { get; set; }

        /// <inheritdoc/>
        public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object? result)
        {
            ReadCount++;
            if (ThrowOnRead)
            {
                throw new SecurityException("blocked");
            }

            result = Value;
            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetIndex(SetIndexBinder binder, object[] indexes, object? value)
        {
            WriteCount++;
            Value = value;
            return true;
        }

        /// <summary>Raises an indexer change notification.</summary>
        internal void Notify() => PropertyChanged?.Invoke(this, new("Item[]"));
    }
}
