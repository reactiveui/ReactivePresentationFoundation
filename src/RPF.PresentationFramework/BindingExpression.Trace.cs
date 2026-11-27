// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;

namespace System.Windows.Data;

/// <content>Reports binding failures to <see cref="BindingDiagnostics"/> at the places where WPF traces them.</content>
public sealed partial class BindingExpression
{
    /// <summary>Reports a path that does not resolve, or a source that cannot be found when the binding names one.</summary>
    /// <param name="changed">Whether the status changed to a path error with this transfer, so that the failure is reported once.</param>
    private void ReportPathFailure(bool changed)
    {
        if (!changed || !BindingDiagnostics.IsEnabled)
        {
            return;
        }

        var binding = ParentBinding;
        if (!string.IsNullOrEmpty(binding.ElementName) && DataItem is null)
        {
            BindingTrace.NoSource(this, $"ElementName={binding.ElementName}");
            return;
        }

        if (binding.RelativeSource is { } relative && DataItem is null)
        {
            BindingTrace.NoSource(this, $"RelativeSource {relative.Mode}");
            return;
        }

        BindingTrace.PathError(this, binding.Path.Path, DataItem);
    }

    /// <summary>Reports a converter that rejected a source value on the way to the target.</summary>
    /// <param name="changed">Whether the status changed to a target error with this transfer, so that the failure is reported once.</param>
    /// <param name="sourceValue">The unconverted source value.</param>
    /// <param name="convertedValue">The converter result.</param>
    private void ReportTransferFailure(bool changed, object? sourceValue, object? convertedValue)
    {
        if (!changed || !BindingDiagnostics.IsEnabled || ParentBinding.Converter is not { } converter)
        {
            return;
        }

        if (!ReferenceEquals(convertedValue, DependencyProperty.UnsetValue) || ReferenceEquals(sourceValue, DependencyProperty.UnsetValue))
        {
            return;
        }

        BindingTrace.BadConverterForTransfer(this, converter, sourceValue);
    }
}
