// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/TraceData.cs and MS/Internal/Generated/AvTraceMessages.cs.
using System.Diagnostics;
using System.Windows.Data;

namespace System.Windows.Diagnostics;

/// <summary>Reports binding failures to <see cref="BindingDiagnostics"/> with the codes and messages of the trace of WPF. Nothing is built while no diagnostics tool is attached.</summary>
internal static class BindingTrace
{
    /// <summary>The code of a source that cannot be found.</summary>
    internal const int NoSourceCode = 4;

    /// <summary>The code of a value that the target property does not accept.</summary>
    internal const int BadValueAtTransferCode = 5;

    /// <summary>The code of a converter that failed on the way to the target.</summary>
    internal const int BadConverterForTransferCode = 6;

    /// <summary>The code of a converter that failed on the way back to the source.</summary>
    internal const int BadConverterForUpdateCode = 7;

    /// <summary>The code of a value that could not be saved to the source.</summary>
    internal const int WorkerUpdateFailedCode = 8;

    /// <summary>The code of a multi-value converter that failed on the way back to the sources.</summary>
    internal const int BadMultiConverterForUpdateCode = 27;

    /// <summary>The code of a multi-binding that has no converter and no format for its target, so it transfers nothing.</summary>
    internal const int MultiValueConverterMissingForTransferCode = 28;

    /// <summary>The code of a multi-value converter that returned another number of values than there are children.</summary>
    internal const int MultiValueConverterMismatchCode = 30;

    /// <summary>The code of a multi-value converter that returned the unavailable value for a child.</summary>
    internal const int UnsetValueInMultiBindingUpdateCode = 32;

    /// <summary>The code of a path that does not resolve.</summary>
    internal const int PathErrorCode = 40;

    /// <summary>The prefix the trace of WPF writes before the message.</summary>
    private const string Prefix = "System.Windows.Data Error: ";

    /// <summary>Reports that the source named by an element name or a relative source was not found.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="reference">The description of the reference, such as <c>ElementName=box</c>.</param>
    internal static void NoSource(BindingExpressionBase binding, string reference)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(LevelOf(binding), NoSourceCode, $"Cannot find source for binding with reference '{reference}'.", binding, null);
    }

    /// <summary>Reports that the path does not resolve against the data item.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="path">The path that failed.</param>
    /// <param name="dataItem">The object the path was resolved against.</param>
    internal static void PathError(BindingExpressionBase binding, string path, object? dataItem)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        var owner = dataItem?.GetType().Name ?? "null";
        Notify(LevelOf(binding), PathErrorCode, $"BindingExpression path error: '{path}' property not found on 'object' '{owner}'.", binding, [path, dataItem, false]);
    }

    /// <summary>Reports that a converter could not convert a source value for the target.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="converter">The converter.</param>
    /// <param name="value">The value that was converted.</param>
    internal static void BadConverterForTransfer(BindingExpressionBase binding, object? converter, object? value)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(
            LevelOf(binding),
            BadConverterForTransferCode,
            $"'{converter?.GetType().Name}' converter failed to convert value '{value}' (type '{value?.GetType().Name}'); fallback value will be used, if available.",
            binding,
            null);
    }

    /// <summary>Reports that a value of the target could not be converted back for the source.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="value">The value that was converted back.</param>
    /// <param name="exception">The exception the conversion threw, or null.</param>
    internal static void BadConverterForUpdate(BindingExpressionBase binding, object? value, Exception? exception)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(
            TraceEventType.Error,
            BadConverterForUpdateCode,
            $"ConvertBack cannot convert value '{value}' (type '{value?.GetType().Name}').",
            binding,
            exception is null ? null : [exception]);
    }

    /// <summary>Reports that a value of the target could not be saved to the source.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="exception">The exception the source setter threw.</param>
    internal static void WorkerUpdateFailed(BindingExpressionBase binding, Exception exception)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(TraceEventType.Error, WorkerUpdateFailedCode, "Cannot save value from target back to source.", binding, [exception]);
    }

    /// <summary>Reports that a value of the target could not be converted back into values for the children.</summary>
    /// <param name="binding">The multi-binding expression.</param>
    /// <param name="converter">The multi-value converter.</param>
    /// <param name="value">The value that was converted back.</param>
    internal static void BadMultiConverterForUpdate(BindingExpressionBase binding, object? converter, object? value)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(
            TraceEventType.Error,
            BadMultiConverterForUpdateCode,
            $"'{converter?.GetType().Name}' MultiValueConverter failed to convert back value '{value}' (type '{value?.GetType().Name}'). Check the converter's ConvertBack method.",
            binding,
            null);
    }

    /// <summary>Reports that a multi-binding has neither a converter nor a format that applies to its target property.</summary>
    /// <param name="binding">The multi-binding expression.</param>
    internal static void MultiValueConverterMissingForTransfer(BindingExpressionBase binding)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(TraceEventType.Error, MultiValueConverterMissingForTransferCode, "MultiBinding failed because it has no valid Converter.", binding, null);
    }

    /// <summary>Reports that the reverse conversion returned another number of values than the multi-binding has children.</summary>
    /// <param name="binding">The multi-binding expression.</param>
    /// <param name="converter">The multi-value converter.</param>
    /// <param name="childCount">The number of children.</param>
    /// <param name="valueCount">The number of values returned.</param>
    internal static void MultiValueConverterMismatch(BindingExpressionBase binding, object? converter, int childCount, int valueCount)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(
            TraceEventType.Information,
            MultiValueConverterMismatchCode,
            "MultiValueConverter did not return the same number of values as the count of inner bindings.",
            binding,
            [converter?.GetType().Name, childCount, valueCount]);
    }

    /// <summary>Reports that the reverse conversion returned the unavailable value for a child.</summary>
    /// <param name="binding">The multi-binding expression.</param>
    /// <param name="converter">The multi-value converter.</param>
    /// <param name="index">The position of the child.</param>
    /// <param name="type">The type the converter was asked to produce for the child.</param>
    internal static void UnsetValueInMultiBindingUpdate(BindingExpressionBase binding, object? converter, int index, Type? type)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(
            TraceEventType.Information,
            UnsetValueInMultiBindingUpdateCode,
            $"'{converter?.GetType().Name}' MultiValueConverter returned UnsetValue after converting 'DependencyProperty.UnsetValue' for source binding '{index}' (type '{type?.Name}').",
            binding,
            null);
    }

    /// <summary>Reports that the value of an expression is not valid for its target property.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="value">The value that the target property rejected.</param>
    internal static void BadValueAtTransfer(BindingExpressionBase binding, object? value)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(LevelOf(binding), BadValueAtTransferCode, "Value produced by BindingExpression is not valid for target property.", binding, [value, binding]);
    }

    /// <summary>Gets the severity of a failure of an expression: a warning when a fallback value stands in, an error otherwise.</summary>
    /// <param name="binding">The expression.</param>
    /// <returns>The severity.</returns>
    private static TraceEventType LevelOf(BindingExpressionBase binding) =>
        ReferenceEquals(binding.ParentBindingBase.FallbackValue, DependencyProperty.UnsetValue) ? TraceEventType.Error : TraceEventType.Warning;

    /// <summary>Describes an expression the way the trace of WPF does: its type name, then for a single-source expression the path and the data item, then the target.</summary>
    /// <param name="binding">The expression.</param>
    /// <returns>The description.</returns>
    private static string Describe(BindingExpressionBase binding)
    {
        var target = DescribeTarget(binding.Target, binding.TargetProperty);
        return binding.TraceDefinition is { } definition
            ? $"BindingExpression:Path={definition.Path.Path}; DataItem={DescribeSource(binding.TraceDataItem)}; {target}"
            : $"{binding.GetType().Name}:{target}";
    }

    /// <summary>Describes an object that is a source or a target: an element by its type and name, any other object by its type and hash code.</summary>
    /// <param name="source">The object, or null.</param>
    /// <returns>The description.</returns>
    private static string DescribeSource(object? source) => source switch
    {
        null => "null",
        FrameworkElement element => $"'{element.GetType().Name}' (Name='{element.Name}')",
        _ => $"'{source.GetType().Name}' (HashCode={source.GetHashCode()})",
    };

    /// <summary>Describes the target element and the target property of an expression.</summary>
    /// <param name="target">The target element, or null.</param>
    /// <param name="property">The target property, or null.</param>
    /// <returns>The description.</returns>
    private static string DescribeTarget(DependencyObject? target, DependencyProperty? property)
    {
        var element = target is null ? string.Empty : $"target element is {DescribeSource(target)}";
        var separator = target is null || property is null ? string.Empty : "; ";
        var name = property is null ? string.Empty : $"target property is '{property.Name}' (type '{property.PropertyType.Name}')";
        return element + separator + name;
    }

    /// <summary>Builds the message and hands the failure to the diagnostics.</summary>
    /// <param name="level">The severity.</param>
    /// <param name="code">The code of the failure.</param>
    /// <param name="message">The message of the failure.</param>
    /// <param name="binding">The expression.</param>
    /// <param name="parameters">The values that describe the failure, or null.</param>
    private static void Notify(TraceEventType level, int code, string message, BindingExpressionBase binding, object?[]? parameters)
    {
        var text = $"{Prefix}{code} : {message} {Describe(binding)}";
        BindingDiagnostics.NotifyBindingFailed(new(level, code, text, binding, parameters!));
    }
}
