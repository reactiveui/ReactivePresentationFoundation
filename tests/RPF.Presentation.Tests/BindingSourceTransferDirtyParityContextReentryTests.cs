// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks initial OneTime data-context reentry against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityContextReentryTests
{
    /// <summary>The initial and nested conversion count.</summary>
    private const int ExpectedConversionCount = 2;

    /// <summary>A converter context replacement transfers recursively before the outer result wins.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialOneTimeConverterContextReplacementPreservesOuterResult()
    {
        var result = await OnTargetThread(static () =>
        {
            var callbacks = new List<string>();
            var first = new ContextSource("first", callbacks);
            var second = new ContextSource("second", callbacks);
            var target = new TextBlock { DataContext = first };
            var converter = new ContextReplacingConverter(target, second, callbacks);
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(ContextSource.Value))
            {
                Mode = BindingMode.OneTime,
                Converter = converter,
            });
#if NATIVE_WPF
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
            return (target.Text, contextIsSecond: ReferenceEquals(target.DataContext, second), firstGets: first.Gets,
                secondGets: second.Gets, converter.Calls, trace: string.Join('|', callbacks),
                targetDuringConversions: string.Join('|', converter.TargetValues), converter.TargetAfterReplacement);
        });

        await Assert.That(result.Text).IsEqualTo("out:first");
        await Assert.That(result.contextIsSecond).IsTrue();
        await Assert.That(result.firstGets).IsEqualTo(1);
        await Assert.That(result.secondGets).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(ExpectedConversionCount);
        await Assert.That(result.trace).IsEqualTo("get:first|convert:first|get:second|convert:second");
        await Assert.That(result.targetDuringConversions).IsEqualTo("|");
        await Assert.That(result.TargetAfterReplacement).IsEqualTo(string.Empty);
    }

    /// <summary>Runs native WPF operations on an STA and RPF operations on the current thread.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>The captured result.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Records reads from each context without introducing source notifications.</summary>
    /// <param name="name">The context value and trace label.</param>
    /// <param name="callbacks">The callback trace.</param>
    private sealed class ContextSource(string name, List<string> callbacks)
    {
        /// <summary>Gets the number of bound property reads.</summary>
        public int Gets { get; private set; }

        /// <summary>Gets the observed context value.</summary>
        public string Value
        {
            get
            {
                Gets++;
                callbacks.Add($"get:{name}");
                return name;
            }
        }
    }

    /// <summary>Replaces the context once while the initial conversion is still active.</summary>
    /// <param name="target">The bound target.</param>
    /// <param name="second">The replacement context.</param>
    /// <param name="callbacks">The callback trace.</param>
    private sealed class ContextReplacingConverter(TextBlock target, ContextSource second, List<string> callbacks) : IValueConverter
    {
        /// <summary>Gets the number of forward conversions.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets target values visible while the converter runs.</summary>
        public List<string> TargetValues { get; } = [];

        /// <summary>Gets the target value visible after replacing the context.</summary>
        public string? TargetAfterReplacement { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Calls++;
            callbacks.Add($"convert:{value}");
            TargetValues.Add(target.Text);
            if (Calls == 1)
            {
                target.DataContext = second;
                TargetAfterReplacement = target.Text;
            }

            return $"out:{value}";
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
