// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs.
using System.Reflection;
using System.Windows.Diagnostics;

namespace System.Windows.Data;

/// <content>Reports the failures of a child to <see cref="BindingDiagnostics"/> at the places where WPF traces them.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>Owns the failure reports of one child.</summary>
    private sealed partial class MultiBindingChildExpression
    {
        /// <summary>Stores whether the path failure of the current state was reported, so that it is reported once.</summary>
        private bool _pathFailureReported;

        /// <summary>Stores whether the converter failure of the current state was reported, so that it is reported once.</summary>
        private bool _converterFailureReported;

        /// <summary>Unwraps reflection invocation wrappers before an exception is reported.</summary>
        /// <param name="exception">The captured exception.</param>
        /// <returns>The innermost reflected application exception.</returns>
        private static Exception Unwrap(Exception exception)
        {
            while (exception is TargetInvocationException { InnerException: { } inner })
            {
                exception = inner;
            }

            return exception;
        }

        /// <summary>Reports a path or converter failure of the transfer that just produced the value of this child.</summary>
        /// <param name="sourceValue">The unconverted source value.</param>
        /// <param name="convertedValue">The value after the converter of the child.</param>
        private void TraceTransfer(object? sourceValue, object? convertedValue)
        {
            if (!BindingDiagnostics.IsEnabled)
            {
                return;
            }

            var pathError = _source.HasPathError;
            if (pathError && !_pathFailureReported)
            {
                ReportPathFailure();
            }

            _pathFailureReported = pathError;
            var converterFailed = !pathError && ReferenceEquals(convertedValue, DependencyProperty.UnsetValue) &&
                !ReferenceEquals(sourceValue, DependencyProperty.UnsetValue) && _binding.Converter is not null;
            if (converterFailed && !_converterFailureReported)
            {
                BindingTrace.BadConverterForTransfer(this, _binding.Converter, sourceValue);
            }

            _converterFailureReported = converterFailed;
        }

        /// <summary>Reports a path that does not resolve, or a source that cannot be found when the child names one.</summary>
        private void ReportPathFailure()
        {
            if (!string.IsNullOrEmpty(_binding.ElementName) && _source.Root is null)
            {
                BindingTrace.NoSource(this, $"ElementName={_binding.ElementName}");
            }
            else if (_binding.RelativeSource is { } relative && _source.Root is null)
            {
                BindingTrace.NoSource(this, $"RelativeSource {relative.Mode}");
            }
            else
            {
                BindingTrace.PathError(this, _binding.Path.Path, _source.Root);
            }
        }
    }
}
