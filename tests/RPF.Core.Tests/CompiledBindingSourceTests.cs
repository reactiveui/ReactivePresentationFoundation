// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using RPF.Core.CompiledBindings;

namespace RPF.Core.Tests;

/// <summary>Exercises the reflection-free source and portable transfer controller.</summary>
public sealed class CompiledBindingSourceTests
{
    /// <summary>The initial source value.</summary>
    private const string InitialText = "initial";

    /// <summary>The queued source value.</summary>
    private const string QueuedText = "queued";

    /// <summary>The unloaded source value.</summary>
    private const string UnloadedText = "unloaded";

    /// <summary>The expected minimum observer notifications.</summary>
    private const int MinimumNotifications = 4;

    /// <summary>Checks null leaves remain available while null intermediate routes are unavailable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullLeafIsDifferentFromUnavailableRoute()
    {
        using var source = CreateSource();
        var root = new Model();
        source.SetSource(root);
        var unavailable = source.TryGetValue(out _);
        root.Child = new();
        var available = source.TryGetValue(out var value);
        await Assert.That(unavailable).IsFalse();
        await Assert.That(available).IsTrue();
        await Assert.That(value).IsNull();
    }

    /// <summary>Checks route rebuilding detaches both the former leaf and the former root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedChainsAndRootsStopNotifying()
    {
        using var source = CreateSource();
        var oldChild = new Model { Text = "old" };
        var root = new Model { Child = oldChild };
        source.SetSource(root);
        _ = source.TryGetValue(out _);
        var changes = 0;
        source.Changed += (_, _) => changes++;
        root.Child = new() { Text = "new" };
        _ = source.TryGetValue(out var next);
        oldChild.Text = "retired";
        var afterChild = changes;
        source.SetSource(new Model { Child = new() });
        _ = source.TryGetValue(out _);
        root.Child = new();
        source.Dispose();
        await Assert.That(next).IsEqualTo("new");
        await Assert.That(afterChild).IsEqualTo(1);
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Checks wildcard property notifications and collection invalidation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserverFiltersNamesAndAcceptsWildcardsAndCollections()
    {
        var model = new Model();
        var collection = new ObservableCollection<string>();
        var changes = 0;
        using var observer = new CompiledBindingObserver(() => changes++);
        observer.Observe(model, nameof(Model.Text));
        observer.Observe(collection, "Item[]");
        model.Notify(nameof(Model.Child));
        model.Notify(nameof(Model.Text));
        model.Notify(null);
        model.Notify(string.Empty);
        collection.Add("item");
        var beforeDispose = changes;
        observer.Dispose();
        model.Notify(null);
        collection.Clear();
        await Assert.That(beforeDispose >= MinimumNotifications).IsTrue();
        await Assert.That(changes).IsEqualTo(beforeDispose);
    }

    /// <summary>Checks writable routes use direct delegates and incompatible roots remain unavailable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypedSetterRejectsMissingOrIncompatibleRoots()
    {
        using var source = CreateSource();
        source.SetSource(new());
        var incompatibleRead = source.TryGetValue(out _);
        var incompatibleWrite = source.TrySetValue("value");
        var root = new Model { Child = new() };
        source.SetSource(root);
        var written = source.TrySetValue("written");
        await Assert.That(incompatibleRead).IsFalse();
        await Assert.That(incompatibleWrite).IsFalse();
        await Assert.That(written).IsTrue();
        await Assert.That(root.Child.Text).IsEqualTo("written");
    }

    /// <summary>Checks two-way edits honor the explicit and focus triggers.</summary>
    /// <param name="trigger">The delayed update policy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(CompiledBindingUpdateTrigger.Explicit)]
    [Arguments(CompiledBindingUpdateTrigger.LostFocus)]
    public async Task DelayedEditsAreDirtyUntilCommitted(CompiledBindingUpdateTrigger trigger)
    {
        var model = new Model { Child = new() { Text = InitialText } };
        string? target = null;
        using var controller = new CompiledBindingController<string?>(
            CreateSource(),
            CompiledBindingDirection.TwoWay,
            trigger,
            value => target = value.Value,
            () => new(target),
            static action => action());
        controller.SetSource(model);
        target = "edited";
        controller.TargetChanged();
        var beforeCommit = model.Child.Text;
        var wasDirty = controller.IsDirty;
        if (trigger == CompiledBindingUpdateTrigger.LostFocus)
        {
            controller.LostFocus();
        }
        else
        {
            controller.UpdateSource();
        }

        await Assert.That(beforeCommit).IsEqualTo(InitialText);
        await Assert.That(wasDirty).IsTrue();
        await Assert.That(model.Child.Text).IsEqualTo("edited");
        await Assert.That(controller.IsDirty).IsFalse();
    }

    /// <summary>Checks one-time transfers are reset by root identity and explicit refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneTimeTransfersOncePerRootAndSupportsExplicitRefresh()
    {
        var model = new Model { Child = new() { Text = "first" } };
        string? target = null;
        using var controller = new CompiledBindingController<string?>(
            CreateSource(),
            CompiledBindingDirection.OneTime,
            CompiledBindingUpdateTrigger.PropertyChanged,
            value => target = value.Value,
            () => new(target),
            static action => action());
        controller.SetSource(model);
        model.Child.Text = "second";
        controller.SetSource(model);
        var retained = target;
        controller.UpdateTarget();
        var refreshed = target;
        controller.SetSource(new Model { Child = new() { Text = "third" } });
        await Assert.That(retained).IsEqualTo("first");
        await Assert.That(refreshed).IsEqualTo("second");
        await Assert.That(target).IsEqualTo("third");
    }

    /// <summary>Checks dispatcher scheduling delays source traversal and disposal cancels queued work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedNotificationsRespectDisposalAndSuspension()
    {
        var model = new Model { Child = new() { Text = InitialText } };
        var queue = new Queue<Action>();
        string? target = null;
        using var controller = new CompiledBindingController<string?>(
            CreateSource(),
            CompiledBindingDirection.OneWay,
            CompiledBindingUpdateTrigger.PropertyChanged,
            value => target = value.Value,
            () => new(target),
            queue.Enqueue);
        controller.SetSource(model);
        model.Child.Text = QueuedText;
        var beforeDispatch = target;
        queue.Dequeue()();
        var afterDispatch = target;
        controller.Suspend();
        model.Child.Text = UnloadedText;
        var whileSuspended = target;
        controller.Resume(model);
        var afterResume = target;
        model.Child.Text = "disposed";
        controller.Dispose();
        while (queue.TryDequeue(out var action))
        {
            action();
        }

        await Assert.That(beforeDispatch).IsEqualTo(InitialText);
        await Assert.That(afterDispatch).IsEqualTo(QueuedText);
        await Assert.That(whileSuspended).IsEqualTo(QueuedText);
        await Assert.That(afterResume).IsEqualTo(UnloadedText);
        await Assert.That(target).IsEqualTo(UnloadedText);
    }

    /// <summary>Checks an observer-triggered root replacement cannot publish an obsolete read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantReadPublishesTheNewestRoot()
    {
        CompiledBindingController<string?>? controller = null;
        var original = new Model { Text = "old" };
        var replacement = new Model { Text = "new" };
        var replaced = false;
        var source = new DelegateCompiledBindingSource<Model, string?>(
            root =>
        {
            if (!replaced)
            {
                replaced = true;
                controller!.SetSource(replacement);
            }

            return new(root.Text);
            },
            null,
            null);
        string? target = null;
        using (controller = new(source, CompiledBindingDirection.OneWay, CompiledBindingUpdateTrigger.PropertyChanged, value => target = value.Value, () => new(target), static action => action()))
        {
            controller.SetSource(original);
        }

        await Assert.That(target).IsEqualTo("new");
    }

    /// <summary>Creates a typed nested source route.</summary>
    /// <returns>The independently owned source.</returns>
    private static DelegateCompiledBindingSource<Model, string?> CreateSource() => new(
        static root => root.Child is { } child ? new(child.Text) : default,
        static (root, value) =>
        {
            if (root.Child is not { } child)
            {
                return false;
            }

            child.Text = value;
            return true;
        },
        static (root, observer) =>
        {
            observer.Observe(root, nameof(Model.Child));
            observer.Observe(root.Child, nameof(Model.Text));
        });

    /// <summary>A mutable notification source for generated delegate probes.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the text leaf.</summary>
        public string? Text
        {
            get;
            set
            {
                field = value;
                Notify(nameof(Text));
            }
        }

        /// <summary>Gets or sets the intermediate child.</summary>
        public Model? Child
        {
            get;
            set
            {
                field = value;
                Notify(nameof(Child));
            }
        }

        /// <summary>Raises a property notification.</summary>
        /// <param name="name">The changed property or a wildcard.</param>
        public void Notify(string? name) => PropertyChanged?.Invoke(this, new(name));
    }
}
