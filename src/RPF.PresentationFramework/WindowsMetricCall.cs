// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>The call of Windows that answers a metric.</summary>
/// <param name="Kind">The function and the way its answer maps to the value of WPF.</param>
/// <param name="Code">The index of GetSystemMetrics or the action of SystemParametersInfo.</param>
internal readonly record struct WindowsMetricCall(WindowsMetricKind Kind, uint Code)
{
    /// <summary>Initializes a new instance of the <see cref="WindowsMetricCall"/> struct for GetSystemMetrics.</summary>
    /// <param name="kind">The function and the way its answer maps to the value of WPF.</param>
    /// <param name="index">The index of the metric.</param>
    internal WindowsMetricCall(WindowsMetricKind kind, int index)
        : this(kind, (uint)index)
    {
    }
}
