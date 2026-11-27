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

    /// <summary>The code of a converter that failed on the way to the target.</summary>
    internal const int BadConverterForTransferCode = 6;

    /// <summary>The code of a converter that failed on the way back to the source.</summary>
    internal const int BadConverterForUpdateCode = 7;

    /// <summary>The code of a value that could not be saved to the source.</summary>
    internal const int WorkerUpdateFailedCode = 8;

    /// <summary>The code of a path that does not resolve.</summary>
    internal const int PathErrorCode = 40;

    /// <summary>The prefix the trace of WPF writes before the message.</summary>
    private const string Prefix = "System.Windows.Data Error: ";

    /// <summary>Reports that the source named by an element name or a relative source was not found.</summary>
    /// <param name="binding">The expression.</param>
    /// <param name="reference">The description of the reference, such as <c>ElementName=box</c>.</param>
    internal static void NoSource(BindingExpression binding, string reference)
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
    internal static void PathError(BindingExpression binding, string path, object? dataItem)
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
    internal static void BadConverterForTransfer(BindingExpression binding, object? converter, object? value)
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
    internal static void BadConverterForUpdate(BindingExpression binding, object? value, Exception? exception)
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
    internal static void WorkerUpdateFailed(BindingExpression binding, Exception exception)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return;
        }

        Notify(TraceEventType.Error, WorkerUpdateFailedCode, "Cannot save value from target back to source.", binding, [exception]);
    }

    /// <summary>Gets the severity of a failure of an expression: a warning when a fallback value stands in, an error otherwise.</summary>
    /// <param name="binding">The expression.</param>
    /// <returns>The severity.</returns>
    private static TraceEventType LevelOf(BindingExpression binding) =>
        ReferenceEquals(binding.ParentBinding.FallbackValue, DependencyProperty.UnsetValue) ? TraceEventType.Error : TraceEventType.Warning;

    /// <summary>Builds the message and hands the failure to the diagnostics.</summary>
    /// <param name="level">The severity.</param>
    /// <param name="code">The code of the failure.</param>
    /// <param name="message">The message of the failure.</param>
    /// <param name="binding">The expression.</param>
    /// <param name="parameters">The values that describe the failure, or null.</param>
    private static void Notify(TraceEventType level, int code, string message, BindingExpression binding, object?[]? parameters)
    {
        var target = binding.Target;
        var text = $"{Prefix}{code} : {message}; BindingExpression:Path={binding.ParentBinding.Path.Path}; target element is '{target?.GetType().Name}'; "
            + $"target property is '{binding.TargetProperty?.Name}' (type '{binding.TargetProperty?.PropertyType.Name}')";
        BindingDiagnostics.NotifyBindingFailed(new(level, code, text, binding, parameters!));
    }
}
