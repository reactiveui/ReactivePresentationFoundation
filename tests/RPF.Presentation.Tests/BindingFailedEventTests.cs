// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that binding failures reach <see cref="BindingDiagnostics.BindingFailed"/> with the codes and arguments of the trace of WPF.</summary>
[NotInParallel]
public sealed class BindingFailedEventTests
{
    /// <summary>The code of a path that does not resolve.</summary>
    private const int PathErrorCode = 40;

    /// <summary>The code of a source that cannot be found.</summary>
    private const int NoSourceCode = 4;

    /// <summary>The code of a converter that fails on the way to the target.</summary>
    private const int ConverterCode = 6;

    /// <summary>The code of a value that cannot be saved to the source.</summary>
    private const int UpdateFailedCode = 8;

    /// <summary>The name of a property the source does not have.</summary>
    private const string MissingName = "Missing";

    /// <summary>A path that does not resolve is reported as an error with the path in the arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnresolvedPathIsReported()
    {
        var (failures, expression) = Run(static () =>
        {
            var target = new TextBlock();
            return BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(MissingName) { Source = new Source() });
        });

        var failure = Find(failures, PathErrorCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Error);
        await Assert.That(failure.Binding).IsSameReferenceAs(expression);
        await Assert.That(failure.Message).StartsWith("System.Windows.Data Error: 40 : BindingExpression path error: 'Missing' property not found");
        await Assert.That(failure.Parameters[0]).IsEqualTo(MissingName);
    }

    /// <summary>A fallback value turns the severity of a failure into a warning.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FallbackValueMakesTheFailureAWarning()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBlock();
            return BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(MissingName) { Source = new Source(), FallbackValue = "none" });
        });

        await Assert.That(Find(failures, PathErrorCode).EventType).IsEqualTo(TraceEventType.Warning);
    }

    /// <summary>An element name that names no element is reported as a source that cannot be found.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingElementNameIsReportedAsNoSource()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBlock();
            return BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("Text") { ElementName = "nobody" });
        });

        var failure = Find(failures, NoSourceCode);
        await Assert.That(failure.Message).Contains("Cannot find source for binding with reference 'ElementName=nobody'");
    }

    /// <summary>A converter that rejects the value is reported with the name of the converter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RejectingConverterIsReported()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBlock();
            return BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(Source.Name)) { Source = new Source(), Converter = new RejectingConverter() });
        });

        var failure = Find(failures, ConverterCode);
        await Assert.That(failure.Message).Contains("'RejectingConverter' converter failed to convert value 'name'");
    }

    /// <summary>A source whose setter throws is reported with the exception in the arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FailingSourceSetterIsReported()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBox();
            var expression = BindingOperations.SetBinding(
                target,
                TextBox.TextProperty,
                new Binding(nameof(Source.Throwing)) { Source = new Source(), Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit });
            target.Text = "changed";
            expression.UpdateSource();
            return expression;
        });

        var failure = Find(failures, UpdateFailedCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Error);
        await Assert.That(failure.Parameters[0] is InvalidOperationException).IsTrue();
    }

    /// <summary>Nothing is raised while diagnostics are off, which is the normal state of an application.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NothingIsRaisedWhileDiagnosticsAreOff()
    {
        var raised = 0;
        EventHandler<BindingFailedEventArgs> handler = (_, _) => raised++;
        var previous = SetEnabled(false);
        try
        {
            BindingDiagnostics.BindingFailed += handler;
            _ = BindingOperations.SetBinding(new TextBlock(), TextBlock.TextProperty, new Binding(MissingName) { Source = new Source() });
            BindingDiagnostics.BindingFailed -= handler;
        }
        finally
        {
            _ = SetEnabled(previous);
        }

        await Assert.That(raised).IsEqualTo(0);
    }

    /// <summary>Turns the diagnostics on or off, which the framework decides from the debugger and the environment, and reports the previous state.</summary>
    /// <param name="enabled">Whether the diagnostics are on.</param>
    /// <returns>The previous state.</returns>
    private static bool SetEnabled(bool enabled)
    {
        var property = typeof(BindingDiagnostics).GetProperty("IsEnabled", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The diagnostics switch is missing.");
        var previous = (bool)property.GetValue(null)!;
        property.SetValue(null, enabled);
        return previous;
    }

    /// <summary>Finds the first failure with a code.</summary>
    /// <param name="failures">The failures.</param>
    /// <param name="code">The code.</param>
    /// <returns>The failure.</returns>
    private static BindingFailedEventArgs Find(List<BindingFailedEventArgs> failures, int code)
    {
        foreach (var failure in failures)
        {
            if (failure.Code == code)
            {
                return failure;
            }
        }

        throw new InvalidOperationException($"No binding failure with code {code} was raised.");
    }

    /// <summary>Runs a scenario with diagnostics on and collects the failures it raises.</summary>
    /// <param name="scenario">The scenario, which returns the binding expression the failures belong to.</param>
    /// <returns>The failures and the expression.</returns>
    private static (List<BindingFailedEventArgs> Failures, BindingExpressionBase Expression) Run(Func<BindingExpressionBase> scenario)
    {
        var failures = new List<BindingFailedEventArgs>();
        EventHandler<BindingFailedEventArgs> handler = (_, args) => failures.Add(args);
        var previous = SetEnabled(true);
        try
        {
            BindingDiagnostics.BindingFailed += handler;
            var expression = scenario();
            BindingDiagnostics.BindingFailed -= handler;
            return (failures, expression);
        }
        finally
        {
            _ = SetEnabled(previous);
        }
    }

    /// <summary>A converter that rejects every value.</summary>
    private sealed class RejectingConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => DependencyProperty.UnsetValue;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => DependencyProperty.UnsetValue;
    }

    /// <summary>The binding source.</summary>
    private sealed class Source
    {
        /// <summary>Gets the name shown by the bindings.</summary>
        public string Name => "name";

        /// <summary>Gets or sets a property whose setter throws.</summary>
        public string Throwing
        {
            get => string.Empty;
            set => throw new InvalidOperationException(value);
        }
    }
}
#endif
