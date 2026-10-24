// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Describes resolved font decoration pen placement in device-independent units.</summary>
/// <param name="UnderlinePosition">The signed nominal offset from the baseline to the underline pen's centerline; positive values extend downward.</param>
/// <param name="UnderlineThickness">The nonnegative underline thickness.</param>
/// <param name="StrikethroughPosition">The signed nominal offset from the baseline to the strikethrough pen's centerline; positive values extend downward.</param>
/// <param name="StrikethroughThickness">The nonnegative strikethrough thickness.</param>
public readonly record struct TextDecorationMetrics(double UnderlinePosition, double UnderlineThickness, double StrikethroughPosition, double StrikethroughThickness);
