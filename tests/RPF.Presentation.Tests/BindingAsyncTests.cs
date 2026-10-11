// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous source access while binding state remains dispatcher-owned.</summary>
public sealed class BindingAsyncTests
{
    /// <summary>The pending fallback.</summary>
    private const string Pending = "pending";

    /// <summary>The initial source value.</summary>
    private const string Initial = "value";

    /// <summary>The source write proposal.</summary>
    private const string Written = "written";

    /// <summary>The two-segment source path.</summary>
    private const string ChildValuePath = "Child.Value";

    /// <summary>The worker deadline in seconds.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Checks worker getters, pending fallback and dispatcher conversion for both target routes.</summary>
    /// <param name="content">Whether the target uses the nonvisual source route.</param>
    /// <param name="mode">The source-reading mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, BindingMode.OneWay)]
    [Arguments(true, BindingMode.OneWay)]
    [Arguments(false, BindingMode.OneTime)]
    [Arguments(true, BindingMode.OneTime)]
    public async Task GetterUsesWorkerAndConverterUsesDispatcher(bool content, BindingMode mode)
    {
        string? pending = null;
        string? ready = null;
        var pendingStatus = BindingStatus.Unattached;
        var readyStatus = BindingStatus.Unattached;
        var getterOnWorker = false;
        var converterOnOwner = false;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source();
            var converter = new Converter();
            DependencyObject target = content ? new System.Windows.Documents.Run() : new TextBlock();
            var property = content ? System.Windows.Documents.Run.TextProperty : TextBlock.TextProperty;
            using var expression = BindingOperations.SetBinding(target, property, new Binding(nameof(Source.Value))
            {
                Source = source,
                IsAsync = true,
                FallbackValue = Pending,
                Converter = converter,
                Mode = mode,
            });
            pending = (string?)target.GetValue(property);
            pendingStatus = expression.Status;
            WaitFor(dispatcher, () => source.Entered.IsSet);
            getterOnWorker = source.GetterThread != Environment.CurrentManagedThreadId;
            source.Release.Set();
            WaitFor(dispatcher, () => Equals(target.GetValue(property), Initial));
            ready = (string?)target.GetValue(property);
            readyStatus = expression.Status;
            converterOnOwner = converter.Thread == Environment.CurrentManagedThreadId;
        });
        await Assert.That(pending).IsEqualTo(Pending);
        await Assert.That(pendingStatus).IsEqualTo(BindingStatus.AsyncRequestPending);
        await Assert.That(ready).IsEqualTo(Initial);
        await Assert.That(readyStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(getterOnWorker).IsTrue();
        await Assert.That(converterOnOwner).IsTrue();
    }

    /// <summary>Checks that replacement source and detachment retire blocked getter completions.</summary>
    /// <param name="detach">Whether the expression is detached instead of changing context.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LateGetterCannotOverwriteNewerValue(bool detach)
    {
        string? result = null;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var first = new Source();
            using var next = new Source { Stored = "next" };
            next.Release.Set();
            var target = new TextBlock { DataContext = first };
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Source.Value)) { IsAsync = true });
            WaitFor(dispatcher, () => first.Entered.IsSet);
            if (detach)
            {
                BindingOperations.ClearBinding(target, TextBlock.TextProperty);
                target.Text = "next";
            }
            else
            {
                target.DataContext = next;
                WaitFor(dispatcher, () => target.Text == "next");
            }

            first.Release.Set();
            WaitFor(dispatcher, () => first.Exited.IsSet);
            dispatcher.Pump();
            result = target.Text;
        });
        await Assert.That(result).IsEqualTo("next");
    }

    /// <summary>Checks worker setters and source notifications returning to the dispatcher.</summary>
    /// <param name="fails">Whether the worker setter throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetterUsesWorkerAndCompletesSourceUpdate(bool fails)
    {
        var worker = false;
        var updated = false;
        var clean = false;
        var hasError = false;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source { SetterFails = fails };
            source.Release.Set();
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(Source.Value))
            {
                Source = source,
                IsAsync = true,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                ValidatesOnExceptions = true,
            });
            WaitFor(dispatcher, () => target.Text == Initial);
            target.Text = Written;
            expression.UpdateSource();
            WaitFor(dispatcher, () => source.SetEntered.IsSet);
            worker = source.SetterThread != Environment.CurrentManagedThreadId;
            source.SetRelease.Set();
            WaitFor(dispatcher, () => !expression.IsDirty && target.Text == Written);
            updated = source.Stored == Written;
            clean = !expression.IsDirty;
            hasError = expression.HasValidationError;
        });
        await Assert.That(worker).IsTrue();
        await Assert.That(updated).IsEqualTo(!fails);
        await Assert.That(clean).IsTrue();
        await Assert.That(hasError).IsEqualTo(fails);
    }

    /// <summary>A resolved source setter can run before its asynchronous getter completes.</summary>
    /// <param name="dotted">Whether the leaf follows an asynchronously read intermediate owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitUpdateWritesWhileLeafGetterIsPending(bool dotted)
    {
        var setterBeforeRelease = false;
        string? stored = null;
        string? displayed = null;
        var dirty = true;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source();
            source.SetRelease.Set();
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, new Binding(dotted ? ChildValuePath : nameof(Source.Value))
            {
                Source = dotted ? new Parent(source) : source,
                IsAsync = true,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            });
            WaitFor(dispatcher, () => source.Entered.IsSet);
            target.Text = Written;
            expression.UpdateSource();
            WaitFor(dispatcher, () => source.SetEntered.IsSet);
            setterBeforeRelease = !source.Release.IsSet;
            source.Release.Set();
            WaitFor(dispatcher, () => source.Stored == Written && !expression.IsDirty && target.Text == Written);
            stored = source.Stored;
            displayed = target.Text;
            dirty = expression.IsDirty;
        });
        await Assert.That(setterBeforeRelease).IsTrue();
        await Assert.That(stored).IsEqualTo(Written);
        await Assert.That(displayed).IsEqualTo(Written);
        await Assert.That(dirty).IsFalse();
    }

    /// <summary>Checks WPF's pending fallback after an asynchronous getter fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetterFailureSettlesWithoutEscapingWorker()
    {
        var status = BindingStatus.Unattached;
        string? result = null;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source { Throw = true };
            var target = new TextBlock();
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Source.Value))
            {
                Source = source,
                IsAsync = true,
                FallbackValue = "fallback",
            });
            source.Release.Set();
            WaitFor(dispatcher, () => source.Exited.IsSet);
            dispatcher.Pump();
            status = expression.Status;
            result = target.Text;
        });
        await Assert.That(result).IsEqualTo("fallback");
        await Assert.That(status).IsEqualTo(BindingStatus.AsyncRequestPending);
    }

    /// <summary>A notification on an unchanged owner replaces the old result with pending fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceNotificationStartsFreshWorkerRead()
    {
        string? pending = null;
        string? ready = null;
        var status = BindingStatus.Unattached;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source();
            source.Release.Set();
            var target = new TextBlock();
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Source.Value))
            {
                Source = source,
                IsAsync = true,
                FallbackValue = Pending,
            });
            WaitFor(dispatcher, () => target.Text == Initial);
            source.Release.Reset();
            source.Publish("next");
            pending = target.Text;
            status = expression.Status;
            source.Release.Set();
            WaitFor(dispatcher, () => target.Text == "next");
            ready = target.Text;
        });
        await Assert.That(pending).IsEqualTo(Pending);
        await Assert.That(status).IsEqualTo(BindingStatus.AsyncRequestPending);
        await Assert.That(ready).IsEqualTo("next");
    }

    /// <summary>Each segment of a dotted CLR path resumes after its own worker read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DottedPathResumesAfterIntermediateRead()
    {
        string? ready = null;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source();
            var target = new TextBlock();
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(ChildValuePath)
            {
                Source = new Parent(source),
                IsAsync = true,
            });
            WaitFor(dispatcher, () => source.Entered.IsSet);
            source.Release.Set();
            WaitFor(dispatcher, () => target.Text == Initial);
            ready = target.Text;
        });
        await Assert.That(ready).IsEqualTo(Initial);
    }

    /// <summary>Dependency property wrappers continue synchronously on their owner dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DependencyPropertySourceStaysOnDispatcher()
    {
        string? result = null;
        var status = BindingStatus.Unattached;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            var source = new TextBlock { Text = Initial };
            var target = new TextBlock();
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text))
            {
                Source = source,
                IsAsync = true,
            });
            result = target.Text;
            status = expression.Status;
        });
        await Assert.That(result).IsEqualTo(Initial);
        await Assert.That(status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Only an asynchronous intermediate owner causes WPF's source-only initial forward read.</summary>
    /// <param name="dotted">Whether the path first awaits an intermediate owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceOnlyAsyncInitializationReadsForward(bool dotted)
    {
        var sourceUnchanged = false;
        var leafRead = false;
        var setterCalled = true;
        ManualDispatcher.Run((_, dispatcher) =>
        {
            using var source = new Source();
            source.Release.Set();
            source.SetRelease.Set();
            var target = new TextBox { Text = Written };
            using var expression = target.SetBinding(TextBox.TextProperty, new Binding(dotted ? ChildValuePath : nameof(Source.Value))
            {
                Source = dotted ? new Parent(source) : source,
                Mode = BindingMode.OneWayToSource,
                IsAsync = true,
                FallbackValue = Written,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            });
            WaitFor(dispatcher, () => dotted ? target.Text == Initial : source.Stored == Written && !expression.IsDirty);
            sourceUnchanged = source.Stored == Initial;
            leafRead = source.Entered.IsSet;
            setterCalled = source.SetEntered.IsSet;
        });
        await Assert.That(sourceUnchanged).IsEqualTo(dotted);
        await Assert.That(leafRead).IsEqualTo(dotted);
        await Assert.That(setterCalled).IsEqualTo(!dotted);
    }

    /// <summary>Drains the dispatcher until the worker's observable effect is published.</summary>
    /// <param name="dispatcher">The isolated owner dispatcher.</param>
    /// <param name="condition">The expected worker or target state.</param>
    private static void WaitFor(Dispatcher dispatcher, Func<bool> condition)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        while (!condition() && System.Diagnostics.Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(WorkerTimeoutSeconds))
        {
            dispatcher.Pump();
            _ = Thread.Yield();
        }

        if (condition())
        {
            return;
        }

        throw new TimeoutException("The asynchronous binding did not complete.");
    }

    /// <summary>Provides an intermediate property for an asynchronously resolved path.</summary>
    /// <param name="source">The final path owner.</param>
    private sealed class Parent(Source source)
    {
        /// <summary>Gets the next path owner.</summary>
        public Source Child { get; } = source;
    }

    /// <summary>Provides controlled blocking CLR accessors.</summary>
    private sealed class Source : INotifyPropertyChanged, IDisposable
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the asynchronously accessed source value.</summary>
        public string Value
        {
            get
            {
                GetterThread = Environment.CurrentManagedThreadId;
                Entered.Set();
                Release.Wait();
                Exited.Set();
                return Throw ? throw new InvalidOperationException("getter failed") : Stored;
            }

            set
            {
                SetterThread = Environment.CurrentManagedThreadId;
                SetEntered.Set();
                SetRelease.Wait();
                if (SetterFails)
                {
                    throw new InvalidOperationException("setter failed");
                }

                Stored = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <summary>Gets the getter-entry signal.</summary>
        internal ManualResetEventSlim Entered { get; } = new();

        /// <summary>Gets the getter-release signal.</summary>
        internal ManualResetEventSlim Release { get; } = new();

        /// <summary>Gets the getter-exit signal.</summary>
        internal ManualResetEventSlim Exited { get; } = new();

        /// <summary>Gets the setter-entry signal.</summary>
        internal ManualResetEventSlim SetEntered { get; } = new();

        /// <summary>Gets the setter-release signal.</summary>
        internal ManualResetEventSlim SetRelease { get; } = new();

        /// <summary>Gets or sets the stored source value.</summary>
        internal string Stored { get; set; } = Initial;

        /// <summary>Gets or sets whether the getter fails.</summary>
        internal bool Throw { get; set; }

        /// <summary>Gets or sets whether the setter fails.</summary>
        internal bool SetterFails { get; set; }

        /// <summary>Gets the getter thread.</summary>
        internal int GetterThread { get; private set; }

        /// <summary>Gets the setter thread.</summary>
        internal int SetterThread { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            Release.Set();
            SetRelease.Set();
            Entered.Dispose();
            Release.Dispose();
            Exited.Dispose();
            SetEntered.Dispose();
            SetRelease.Dispose();
        }

        /// <summary>Publishes a new stored value without entering the test setter gate.</summary>
        /// <param name="value">The new source value.</param>
        internal void Publish(string value)
        {
            Stored = value;
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Records the converter's dispatcher thread.</summary>
    private sealed class Converter : IValueConverter
    {
        /// <summary>Gets the most recent forward conversion thread.</summary>
        internal int Thread { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Thread = Environment.CurrentManagedThreadId;
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }
}
