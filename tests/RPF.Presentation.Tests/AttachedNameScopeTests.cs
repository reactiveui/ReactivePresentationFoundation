// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies attached namescopes drive framework services and active bindings.</summary>
public sealed class AttachedNameScopeTests
{
    /// <summary>The Inside test registration.</summary>
    private const string InsideName = "Inside";

    /// <summary>The Outside test registration.</summary>
    private const string OutsideName = "Outside";

    /// <summary>The Source test registration.</summary>
    private const string SourceName = "Source";

    /// <summary>The Value test registration.</summary>
    private const string ValueName = "Value";

    /// <summary>The InitialWidth test value.</summary>
    private const double InitialWidth = 12D;

    /// <summary>The ReplacementWidth test value.</summary>
    private const double ReplacementWidth = 24D;

    /// <summary>The ReentrantWidth test value.</summary>
    private const double ReentrantWidth = 36D;

    /// <summary>The UpdatedWidth test value.</summary>
    private const double UpdatedWidth = 48D;

    /// <summary>The number of complete GC lifetime observation cycles.</summary>
    private const int CollectionCycles = 3;

    /// <summary>Verifies child services use the closest attached owner and nested scopes form boundaries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildServicesUseNearestExplicitScopeAsync()
    {
        var outer = new StackPanel();
        var inner = new StackPanel();
        var child = new Border();
        _ = outer.Children.Add(inner);
        _ = inner.Children.Add(child);
        var outerScope = new NameScope();
        var innerScope = new NameScope();
        NameScope.SetNameScope(outer, outerScope);
        NameScope.SetNameScope(inner, innerScope);
        var outside = new object();
        var inside = new object();
        outer.RegisterName(OutsideName, outside);
        child.RegisterName(InsideName, inside);
        var found = child.FindName(InsideName);
        var leaked = child.FindName(OutsideName);
        child.UnregisterName(InsideName);

        await Assert.That(ReferenceEquals(found, inside)).IsTrue();
        await Assert.That(leaked).IsNull();
        await Assert.That(innerScope.FindName(InsideName)).IsNull();
        await Assert.That(ReferenceEquals(outerScope.FindName(OutsideName), outside)).IsTrue();
    }

    /// <summary>Verifies direct namescope mutations refresh ElementName expressions and old sources detach.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectScopeMutationRetargetsExistingBindingAsync()
    {
        var root = new StackPanel();
        var target = new Border();
        _ = root.Children.Add(target);
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        using var binding = target.SetBinding(
            Canvas.LeftProperty,
            new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var source = new Border { Width = InitialWidth };
        scope.RegisterName(SourceName, source);
        var initial = (double)target.GetValue(Canvas.LeftProperty)!;
        scope.UnregisterName(SourceName);
        var absent = double.IsNaN((double)target.GetValue(Canvas.LeftProperty)!);
        var replacement = new Border { Width = ReplacementWidth };
        scope.RegisterName(SourceName, replacement);
        source.Width = ReentrantWidth;
        var replaced = (double)target.GetValue(Canvas.LeftProperty)!;
        replacement.Width = UpdatedWidth;
        var updated = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(absent).IsTrue();
        await Assert.That(replaced).IsEqualTo(ReplacementWidth);
        await Assert.That(updated).IsEqualTo(UpdatedWidth);
    }

    /// <summary>Verifies scope replacement detaches old notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingScopeDetachesOldObservationAsync()
    {
        var root = new StackPanel();
        var target = new Border();
        _ = root.Children.Add(target);
        var first = new NameScope();
        var second = new NameScope();
        first.RegisterName(SourceName, new Border { Width = InitialWidth });
        second.RegisterName(SourceName, new Border { Width = ReplacementWidth });
        NameScope.SetNameScope(root, first);
        var converter = new CountingConverter();
        using var binding = target.SetBinding(
            Canvas.LeftProperty,
            new Binding(nameof(Border.Width)) { ElementName = SourceName, Converter = converter });
        NameScope.SetNameScope(root, second);
        var replaced = (double)target.GetValue(Canvas.LeftProperty)!;
        var before = converter.Count;
        first.UnregisterName(SourceName);
        first.RegisterName(SourceName, new Border { Width = ReentrantWidth });
        var after = converter.Count;
        var current = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(replaced).IsEqualTo(ReplacementWidth);
        await Assert.That(current).IsEqualTo(ReplacementWidth);
        await Assert.That(after).IsEqualTo(before);
    }

    /// <summary>Verifies explicit misses cannot escape the owning scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitScopeMissStopsFallbackSearchAsync()
    {
        var outer = new StackPanel();
        var inner = new StackPanel();
        var target = new Border();
        _ = outer.Children.Add(inner);
        _ = inner.Children.Add(target);
        _ = inner.Children.Add(new Border { Name = SourceName, Width = UpdatedWidth });
        NameScope.SetNameScope(outer, new NameScope());
        outer.RegisterName(SourceName, new Border { Width = InitialWidth });
        NameScope.SetNameScope(inner, new NameScope());
        using var binding = target.SetBinding(
            Canvas.LeftProperty,
            new Binding(nameof(Border.Width)) { ElementName = SourceName });

        await Assert.That(inner.FindName(SourceName)).IsNull();
        await Assert.That(double.IsNaN((double)target.GetValue(Canvas.LeftProperty)!)).IsTrue();
    }

    /// <summary>Verifies an outer name lookup cannot enter a child's explicit namescope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OuterLookupDoesNotEnterExplicitChildScopeAsync()
    {
        var outer = new StackPanel();
        var inner = new StackPanel();
        _ = outer.Children.Add(inner);
        var scope = new NameScope();
        NameScope.SetNameScope(inner, scope);
        var source = new Border();
        inner.RegisterName(SourceName, source);
        await Assert.That(outer.FindName(SourceName)).IsNull();
        await Assert.That(ReferenceEquals(inner.FindName(SourceName), source)).IsTrue();
    }

    /// <summary>Verifies the canonical interface works for custom namescopes through framework services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomScopeReceivesFrameworkOperationsAsync()
    {
        var root = new StackPanel();
        var target = new Border();
        _ = root.Children.Add(target);
        var custom = new CustomScope();
        NameScope.SetNameScope(root, custom);
        var value = new object();
        target.RegisterName(ValueName, value);
        var resolved = target.FindName(ValueName);
        target.UnregisterName(ValueName);
        await Assert.That(ReferenceEquals(resolved, value)).IsTrue();
        await Assert.That(custom.Registered).IsEqualTo(1);
        await Assert.That(custom.Unregistered).IsEqualTo(1);
        await Assert.That(custom.FindName(ValueName)).IsNull();
    }

    /// <summary>Verifies reparenting a binding target retargets the nearest attached scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReparentingRetargetsExplicitScopesAsync()
    {
        var first = new StackPanel();
        var second = new StackPanel();
        var target = new Border();
        var firstScope = new NameScope();
        var secondScope = new NameScope();
        firstScope.RegisterName(SourceName, new Border { Width = InitialWidth });
        secondScope.RegisterName(SourceName, new Border { Width = ReplacementWidth });
        NameScope.SetNameScope(first, firstScope);
        NameScope.SetNameScope(second, secondScope);
        _ = first.Children.Add(target);
        using var binding = target.SetBinding(
            Canvas.LeftProperty,
            new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var initial = (double)target.GetValue(Canvas.LeftProperty)!;
        _ = first.Children.Remove(target);
        _ = second.Children.Add(target);
        var moved = (double)target.GetValue(Canvas.LeftProperty)!;
        firstScope.Clear();
        var afterOldScopeChanged = (double)target.GetValue(Canvas.LeftProperty)!;
        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(moved).IsEqualTo(ReplacementWidth);
        await Assert.That(afterOldScopeChanged).IsEqualTo(ReplacementWidth);
    }

    /// <summary>Verifies a live external scope cannot retain an abandoned framework owner or its observer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Forces collection only in this lifetime regression test to observe weak ownership.")]
    public async Task LongLivedScopeDoesNotRetainOwnerOrSubscriptionAsync()
    {
        var scope = new NameScope();
        var retired = RetireOwner(scope);
        for (var index = 0; index < CollectionCycles; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        var ownerReleased = !retired.Owner.IsAlive;
        var listenerReleased = !retired.Subscription.IsAlive;
        scope.RegisterName("Prune", new());
        GC.KeepAlive(scope);
        await Assert.That(ownerReleased).IsTrue();
        await Assert.That(listenerReleased).IsTrue();
    }

    /// <summary>Verifies foreign-thread collection changes notify UI bindings on the owner dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadMutationQueuesOwnerNotificationAsync()
    {
        var root = new StackPanel();
        var target = new Border();
        _ = root.Children.Add(target);
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        var source = new Border { Width = InitialWidth };
        var converter = new CountingConverter();
        using var binding = target.SetBinding(
            Canvas.LeftProperty,
            new Binding(nameof(Border.Width)) { ElementName = SourceName, Converter = converter });
        var ownerThread = Environment.CurrentManagedThreadId;
        var before = converter.Count;
        var worker = new Thread(() => scope.RegisterName(SourceName, source));
        worker.Start();
        worker.Join();
        var afterWorker = converter.Count;
        root.Dispatcher.Pump();
        var resolved = (double)target.GetValue(Canvas.LeftProperty)!;
        var callbackThread = converter.LastThread;
        await Assert.That(afterWorker).IsEqualTo(before);
        await Assert.That(resolved).IsEqualTo(InitialWidth);
        await Assert.That(callbackThread).IsEqualTo(ownerThread);
    }

    /// <summary>Verifies attached services preserve owner access checks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedServicesRequireOwnerThreadAsync()
    {
        var owner = new Border();
        NameScope.SetNameScope(owner, new NameScope());
        Exception? getFailure = null;
        Exception? registerFailure = null;
        var worker = new Thread(() =>
        {
            try
            {
                _ = NameScope.GetNameScope(owner);
            }
            catch (Exception error)
            {
                getFailure = error;
            }

            try
            {
                owner.RegisterName(SourceName, new());
            }
            catch (Exception error)
            {
                registerFailure = error;
            }
        });
        worker.Start();
        worker.Join();
        await Assert.That(getFailure is InvalidOperationException).IsTrue();
        await Assert.That(registerFailure is InvalidOperationException).IsTrue();
    }

    /// <summary>Verifies a scope replacement during a converter callback remains authoritative.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantScopeReplacementUsesNewestAttachmentAsync()
    {
        var root = new StackPanel();
        var target = new Border();
        _ = root.Children.Add(target);
        var first = new NameScope();
        var second = new NameScope();
        first.RegisterName(SourceName, new Border { Width = InitialWidth });
        second.RegisterName(SourceName, new Border { Width = ReentrantWidth });
        NameScope.SetNameScope(root, first);
        var converter = new CountingConverter();
        using var binding = target.SetBinding(
            Canvas.LeftProperty,
            new Binding(nameof(Border.Width)) { ElementName = SourceName, Converter = converter });
        converter.OnConvert = () =>
        {
            converter.OnConvert = null;
            NameScope.SetNameScope(root, second);
        };
        first.UnregisterName(SourceName);
        first.RegisterName(SourceName, new Border { Width = ReplacementWidth });
        var current = (double)target.GetValue(Canvas.LeftProperty)!;
        var attachment = NameScope.GetNameScope(root);
        await Assert.That(current).IsEqualTo(ReentrantWidth);
        await Assert.That(ReferenceEquals(attachment, second)).IsTrue();
    }

    /// <summary>Verifies retained scopes remain mutable after UI shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedScopeRemainsUsableAfterDispatcherShutdownAsync()
    {
        var scope = new NameScope();
        FrameworkElement? retainedOwner = null;
        Border? source = null;
        CountingConverter? converter = null;
        Exception? setupFailure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var root = new StackPanel();
                var target = new Border();
                _ = root.Children.Add(target);
                source = new Border { Width = InitialWidth };
                converter = new();
                NameScope.SetNameScope(root, scope);
                _ = target.SetBinding(
                    Canvas.LeftProperty,
                    new Binding(nameof(Border.Width)) { ElementName = SourceName, Converter = converter });
                retainedOwner = root;
                root.Dispatcher.InvokeShutdown();
            }
            catch (Exception error)
            {
                setupFailure = error;
            }
        });
        thread.Start();
        thread.Join();
        var before = converter?.Count;
        scope.RegisterName(SourceName, source!);
        var after = converter?.Count;
        var registered = scope.FindName(SourceName);
        GC.KeepAlive(retainedOwner);
        await Assert.That(setupFailure).IsNull();
        await Assert.That(after).IsEqualTo(before);
        await Assert.That(ReferenceEquals(registered, source)).IsTrue();
    }

    /// <summary>Leaves an attached scope alive while retiring its owner and observer.</summary>
    /// <param name="scope">The externally retained scope.</param>
    /// <returns>Weak observations of both independently collectible objects.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Owner, WeakReference Subscription) RetireOwner(NameScope scope)
    {
        var owner = new Border();
        NameScope.SetNameScope(owner, scope);
        var field = typeof(FrameworkElement).GetField(
            "AttachedNameScopeSubscriptions",
            BindingFlags.NonPublic | BindingFlags.Static)!;

        // The value type is private. Invoke the public CWT service without retaining its value in the test frame.
        return (new WeakReference(owner), GetSubscription(field.GetValue(null)!, owner));
    }

    /// <summary>Observes the private subscription's lifetime without retaining it.</summary>
    /// <param name="table">The framework weak ownership table.</param>
    /// <param name="owner">The attached owner.</param>
    /// <returns>A weak observation of the actual subscription.</returns>
    private static WeakReference GetSubscription(object table, FrameworkElement owner)
    {
        var arguments = new object?[] { owner, null };
        var method = table.GetType().GetMethod(nameof(ConditionalWeakTable<,>.TryGetValue))!;
        _ = method.Invoke(table, arguments);
        return new(arguments[1]);
    }

    /// <summary>Exercises framework services through an application-defined scope implementation.</summary>
    private sealed class CustomScope : INameScope
    {
        /// <summary>The application's registered mappings.</summary>
        private readonly Dictionary<string, object> _values = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Gets the registration call count.</summary>
        public int Registered { get; private set; }

        /// <summary>Gets the unregistration call count.</summary>
        public int Unregistered { get; private set; }

        /// <inheritdoc/>
        public object? FindName(string name) => _values.GetValueOrDefault(name);

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement)
        {
            _values.Add(name, scopedElement);
            Registered++;
        }

        /// <inheritdoc/>
        public void UnregisterName(string name)
        {
            _ = _values.Remove(name);
            Unregistered++;
        }
    }

    /// <summary>Records actual consumer evaluation and supports application reentry.</summary>
    private sealed class CountingConverter : IValueConverter
    {
        /// <summary>Gets the conversion count.</summary>
        public int Count { get; private set; }

        /// <summary>Gets the last conversion thread.</summary>
        public int LastThread { get; private set; }

        /// <summary>Gets or sets the application callback invoked during conversion.</summary>
        public Action? OnConvert { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Count++;
            LastThread = Environment.CurrentManagedThreadId;
            OnConvert?.Invoke();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }
}
