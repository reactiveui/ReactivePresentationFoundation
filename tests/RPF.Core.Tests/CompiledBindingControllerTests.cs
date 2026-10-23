// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using RPF.Core.CompiledBindings;

namespace RPF.Core.Tests;

/// <summary>Checks bounded invalidation and unsuccessful source-write semantics.</summary>
public sealed class CompiledBindingControllerTests
{
    /// <summary>The documented synchronous transfer retry bound.</summary>
    private const int MaximumPasses = 32;

    /// <summary>Checks getters that invalidate on every read fail instead of hanging the owner dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContinuouslyInvalidatingGetterHasABoundedFailure()
    {
        var model = new Source();
        var reads = 0;
        using var source = new DelegateCompiledBindingSource<Source, string>(
            root =>
            {
                reads++;
                root.Notify();
                return new(string.Empty);
            },
            null,
            static (root, observer) => observer.Observe(root, nameof(Source.Text)));
        using var controller = new CompiledBindingController<string>(
            source,
            CompiledBindingDirection.OneWay,
            CompiledBindingUpdateTrigger.PropertyChanged,
            static _ => { },
            static () => new(string.Empty),
            static action => action());
        Exception? failure = null;
        try
        {
            controller.SetSource(model);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(reads).IsEqualTo(MaximumPasses);
    }

    /// <summary>Checks a generated writer declining an unavailable path keeps the pending edit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableWriterLeavesTheTargetDirty()
    {
        var publications = 0;
        using var source = new DelegateCompiledBindingSource<Source, string>(static _ => new(string.Empty), static (_, _) => false, null);
        using var controller = new CompiledBindingController<string>(
            source,
            CompiledBindingDirection.TwoWay,
            CompiledBindingUpdateTrigger.Explicit,
            _ => publications++,
            static () => new("edit"),
            static action => action());
        controller.SetSource(new Source());
        controller.TargetChanged();
        controller.UpdateSource();
        await Assert.That(controller.IsDirty).IsTrue();
        await Assert.That(publications).IsEqualTo(1);
    }

    /// <summary>Checks source-only mode writes its target initially and ignores independent source edits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneWayToSourceNeverPublishesSourceValuesToTheTarget()
    {
        var model = new Source();
        var publications = 0;
        const string target = "retained target";
        using var source = new DelegateCompiledBindingSource<Source, string>(
            static root => new(root.Text),
            static (root, value) =>
            {
                root.Text = value;
                return true;
            },
            static (root, observer) => observer.Observe(root, nameof(Source.Text)));
        using var controller = new CompiledBindingController<string>(
            source,
            CompiledBindingDirection.OneWayToSource,
            CompiledBindingUpdateTrigger.PropertyChanged,
            _ => publications++,
            static () => new(target),
            static action => action());
        controller.SetSource(model);
        var initial = model.Text;
        model.Text = "source notification";
        var afterNotification = model.Text;
        controller.UpdateTarget();
        await Assert.That(initial).IsEqualTo(target);
        await Assert.That(afterNotification).IsEqualTo("source notification");
        await Assert.That(publications).IsEqualTo(0);
    }

    /// <summary>Provides notifications for bounded source-read tests.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets a statically selected source property.</summary>
        public string Text
        {
            get;
            set
            {
                field = value;
                Notify();
            }
        } = string.Empty;

        /// <summary>Invalidates the generated source property.</summary>
        public void Notify() => PropertyChanged?.Invoke(this, new(nameof(Text)));
    }
}
