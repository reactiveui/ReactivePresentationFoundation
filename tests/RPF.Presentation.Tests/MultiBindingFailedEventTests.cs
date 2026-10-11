// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that failures of a multi-binding and its children reach <see cref="BindingDiagnostics.BindingFailed"/> with the codes and messages of the trace of WPF.</summary>
[NotInParallel]
public sealed class MultiBindingFailedEventTests
{
    /// <summary>The code of a value that the target property does not accept.</summary>
    private const int BadValueCode = 5;

    /// <summary>The code of a converter that fails on the way to the target.</summary>
    private const int ConverterCode = 6;

    /// <summary>The code of a converter that fails on the way back to the source.</summary>
    private const int ConvertBackCode = 7;

    /// <summary>The code of a value that cannot be saved to the source.</summary>
    private const int UpdateFailedCode = 8;

    /// <summary>The code of a source that cannot be found.</summary>
    private const int NoSourceCode = 4;

    /// <summary>The code of a path that does not resolve.</summary>
    private const int PathErrorCode = 40;

    /// <summary>The code of a multi-value converter that fails on the way back.</summary>
    private const int MultiConvertBackCode = 27;

    /// <summary>The code of a multi-value converter that returns the wrong number of values.</summary>
    private const int MismatchCode = 30;

    /// <summary>The code of a multi-value converter that returns the unavailable value for a child.</summary>
    private const int UnsetCode = 32;

    /// <summary>The name of a property the source does not have.</summary>
    private const string MissingName = "Missing";

    /// <summary>The text of an edit.</summary>
    private const string EditedText = "changed";

    /// <summary>The way a reverse conversion fails.</summary>
    private enum SplitKind
    {
        /// <summary>Splits into one value per child.</summary>
        Both,

        /// <summary>Returns null.</summary>
        Null,

        /// <summary>Returns fewer values than there are children.</summary>
        Short,

        /// <summary>Returns the unavailable value for the first child.</summary>
        Unset,
    }

    /// <summary>Covers the child expression: a path that does not resolve is reported as an error of the child with the path in the arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnresolvedChildPathIsReported()
    {
        var (failures, expression) = Run(static () =>
        {
            var target = new TextBlock();
            var definition = CreateDefinition(new(MissingName) { Source = new Provider() }, new(nameof(Provider.Name)) { Source = new Provider() });
            return (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        });

        var failure = Find(failures, PathErrorCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Error);
        await Assert.That(failure.Binding).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(failure.Message).StartsWith("System.Windows.Data Error: 40 : BindingExpression path error: 'Missing' property not found");
        await Assert.That(failure.Parameters[0]).IsEqualTo(MissingName);
        await Assert.That(failures.FindAll(static item => item.Code == PathErrorCode).Count).IsEqualTo(1);
    }

    /// <summary>Covers the child expression: a child that names an element that does not exist is reported as a source that cannot be found.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingElementNameOfAChildIsReportedAsNoSource()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBlock();
            var definition = CreateDefinition(new("Text") { ElementName = "nobody" }, new(nameof(Provider.Name)) { Source = new Provider() });
            return (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        });

        await Assert.That(Find(failures, NoSourceCode).Message).Contains("Cannot find source for binding with reference 'ElementName=nobody'");
    }

    /// <summary>Covers the child expression: a converter of a child that rejects the value is reported with the name of the converter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RejectingChildConverterIsReported()
    {
        var (failures, expression) = Run(static () =>
        {
            var target = new TextBlock();
            var definition = CreateDefinition(
                new(nameof(Provider.Name)) { Source = new Provider(), Converter = new RejectingConverter() },
                new(nameof(Provider.Name)) { Source = new Provider() });
            return (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        });

        var failure = Find(failures, ConverterCode);
        await Assert.That(failure.Message).Contains("'RejectingConverter' converter failed to convert value 'name'");
        await Assert.That(failure.Binding).IsSameReferenceAs(expression.BindingExpressions[0]);
    }

    /// <summary>Covers the child expression: a source setter that throws is reported with the exception in the arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FailingChildSetterIsReported()
    {
        var (failures, expression) = Run(static () =>
        {
            var target = new TextBox();
            var definition = CreateDefinition(
                new(nameof(Provider.Throwing)) { Source = new Provider() },
                new(nameof(Provider.Name)) { Source = new Provider(), Mode = BindingMode.OneWay });
            definition.Mode = BindingMode.TwoWay;
            definition.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
            var created = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
            target.Text = EditedText;
            created.UpdateSource();
            return created;
        });

        var failure = Find(failures, UpdateFailedCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Error);
        await Assert.That(failure.Parameters[0] is InvalidOperationException).IsTrue();
        await Assert.That(failure.Binding).IsSameReferenceAs(expression.BindingExpressions[0]);
    }

    /// <summary>Covers the child expression: a reverse converter of a child that throws is reported with the exception in the arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThrowingChildConvertBackIsReported()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBox();
            var definition = CreateDefinition(
                new(nameof(Provider.Name)) { Source = new Provider(), Converter = new ThrowingConverter(), Mode = BindingMode.TwoWay },
                new(nameof(Provider.Name)) { Source = new Provider(), Mode = BindingMode.OneWay });
            definition.Mode = BindingMode.TwoWay;
            definition.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
            var created = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
            target.Text = EditedText;
            created.UpdateSource();
            return created;
        });

        var failure = Find(failures, ConvertBackCode);
        await Assert.That(failure.Message).Contains("ConvertBack cannot convert value 'changed'");
        await Assert.That(failure.Parameters[0] is FormatException).IsTrue();
    }

    /// <summary>Covers the multi-binding expression: a reverse conversion that returns null is reported with the converter and the value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullFromTheMultiValueConvertBackIsReported()
    {
        var (failures, expression) = Run(static () => EditWith(SplitKind.Null));

        var failure = Find(failures, MultiConvertBackCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Error);
        await Assert.That(failure.Message).Contains("'SplittingConverter' MultiValueConverter failed to convert back value 'changed' (type 'String')");
        await Assert.That(failure.Binding).IsSameReferenceAs(expression);
    }

    /// <summary>Covers the multi-binding expression: a reverse conversion that returns the wrong number of values is reported as information.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WrongValueCountFromTheMultiValueConvertBackIsReported()
    {
        var (failures, _) = Run(static () => EditWith(SplitKind.Short));

        var failure = Find(failures, MismatchCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Information);
        await Assert.That(failure.Message).Contains("MultiValueConverter did not return the same number of values as the count of inner bindings.");
    }

    /// <summary>Covers the multi-binding expression: the unavailable value for a child is reported with the position of the child.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnsetValueFromTheMultiValueConvertBackIsReported()
    {
        var (failures, _) = Run(static () => EditWith(SplitKind.Unset));

        var failure = Find(failures, UnsetCode);
        await Assert.That(failure.EventType).IsEqualTo(TraceEventType.Information);
        await Assert.That(failure.Message).Contains("'SplittingConverter' MultiValueConverter returned UnsetValue after converting");
        await Assert.That(failure.Message).Contains("for source binding '0' (type 'String').");
    }

    /// <summary>Covers the multi-binding expression: a value that the target property does not accept is reported.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ValueThatTheTargetRejectsIsReported()
    {
        var (failures, expression) = Run(static () =>
        {
            var target = new TextBlock();
            var definition = CreateDefinition(new(nameof(Provider.Name)) { Source = new Provider() }, new(nameof(Provider.Name)) { Source = new Provider() });
            return (MultiBindingExpression)target.SetBinding(FrameworkElement.WidthProperty, definition);
        });

        var failure = Find(failures, BadValueCode);
        await Assert.That(failure.Message).Contains("Value produced by BindingExpression is not valid for target property.");
        await Assert.That(failure.Binding).IsSameReferenceAs(expression);
    }

    /// <summary>Covers BindingTrace: the text of a failure of a child ends with the description of the child as WPF writes it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildFailureTextEndsWithTheDescriptionOfTheChild()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBlock();
            var definition = CreateDefinition(new(MissingName) { Source = new Provider() }, new(nameof(Provider.Name)) { Source = new Provider() });
            return (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        });

        var message = Find(failures, PathErrorCode).Message;
        var start = message.IndexOf("BindingExpression:Path=Missing; DataItem='Provider' (HashCode=", StringComparison.Ordinal);
        await Assert.That(start).IsGreaterThan(0);
        await Assert.That(message[start..]).EndsWith("); target element is 'TextBlock' (Name=''); target property is 'Text' (type 'String')");
        await Assert.That(message[(start - 1)..start]).IsEqualTo(" ");
    }

    /// <summary>Covers BindingTrace: the text of a failure of the multi-binding names the type of the expression and describes only its target.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingFailureTextEndsWithTheDescriptionOfTheTarget()
    {
        var (failures, _) = Run(static () =>
        {
            var target = new TextBlock();
            var definition = CreateDefinition(new(nameof(Provider.Name)) { Source = new Provider() }, new(nameof(Provider.Name)) { Source = new Provider() });
            return (MultiBindingExpression)target.SetBinding(FrameworkElement.WidthProperty, definition);
        });

        await Assert.That(Find(failures, BadValueCode).Message)
            .EndsWith("not valid for target property. MultiBindingExpression:target element is 'TextBlock' (Name=''); target property is 'Width' (type 'Double')");
    }

    /// <summary>Covers BindingTrace: nothing is raised while diagnostics are off, which is the normal state of an application.</summary>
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
            var definition = CreateDefinition(new(MissingName) { Source = new Provider() }, new(nameof(Provider.Name)) { Source = new Provider() });
            _ = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
            BindingDiagnostics.BindingFailed -= handler;
        }
        finally
        {
            _ = SetEnabled(previous);
        }

        await Assert.That(raised).IsEqualTo(0);
    }

    /// <summary>Creates a two-way text box aggregate whose reverse conversion is replaced and edits it.</summary>
    /// <param name="kind">How the reverse conversion fails.</param>
    /// <returns>The expression.</returns>
    private static MultiBindingExpression EditWith(SplitKind kind)
    {
        var target = new TextBox();
        var definition = CreateDefinition(
            new(nameof(Provider.Name)) { Source = new Provider(), Mode = BindingMode.TwoWay },
            new(nameof(Provider.Name)) { Source = new Provider(), Mode = BindingMode.TwoWay });
        definition.Converter = new SplittingConverter(kind);
        definition.Mode = BindingMode.TwoWay;
        definition.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
        var created = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
        target.Text = EditedText;
        created.UpdateSource();
        return created;
    }

    /// <summary>Creates a multi-binding over two children.</summary>
    /// <param name="first">The first child.</param>
    /// <param name="second">The second child.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(Binding first, Binding second)
    {
        var definition = new MultiBinding { Converter = new SplittingConverter(SplitKind.Both) };
        definition.Bindings.Add(first);
        definition.Bindings.Add(second);
        return definition;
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
    /// <param name="scenario">The scenario, which returns the multi-binding expression the failures belong to.</param>
    /// <returns>The failures and the expression.</returns>
    private static (List<BindingFailedEventArgs> Failures, MultiBindingExpression Expression) Run(Func<MultiBindingExpression> scenario)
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

    /// <summary>A converter whose reverse conversion throws.</summary>
    private sealed class ThrowingConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new FormatException("The value cannot be converted back.");
    }

    /// <summary>Joins the values and splits them back in the way its kind says.</summary>
    /// <param name="kind">How the reverse conversion behaves.</param>
    private sealed class SplittingConverter(SplitKind kind) : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
            targetType == typeof(string) ? $"{values[0]}|{values[1]}" : "not a width";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => kind switch
        {
            SplitKind.Null => null!,
            SplitKind.Short => [value],
            SplitKind.Unset => [DependencyProperty.UnsetValue, value],
            _ => [value, value],
        };
    }

    /// <summary>The binding source.</summary>
    private sealed class Provider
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
