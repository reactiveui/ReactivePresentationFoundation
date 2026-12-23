// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Names the call of Windows that answers a metric and how its answer maps to the value of WPF.</summary>
internal enum WindowsMetricKind
{
    /// <summary>Windows has no call for the metric.</summary>
    None,

    /// <summary>SystemParametersInfo answers with a NONCLIENTMETRICSW pixel dimension.</summary>
    NonClientPixels,

    /// <summary>GetSystemMetrics answers with a length in pixels.</summary>
    Pixels,

    /// <summary>GetSystemMetrics answers with a switch.</summary>
    MetricFlag,

    /// <summary>SystemParametersInfo answers with a number that is used as it is.</summary>
    ParameterInteger,

    /// <summary>SystemParametersInfo answers with a length in pixels.</summary>
    ParameterPixels,

    /// <summary>SystemParametersInfo answers with a switch.</summary>
    ParameterBoolean,
}
