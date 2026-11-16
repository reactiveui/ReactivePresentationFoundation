// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/MetricEntry.cs.
using System.Windows.Input;

namespace System.Windows.Ink.Serialization;

/// <summary>Pairs the tag of a stylus point property with its default metrics.</summary>
/// <param name="Tag">The tag of the property.</param>
/// <param name="PropertyMetrics">The default metrics of the property.</param>
internal readonly record struct OptionalMetric(uint Tag, StylusPointPropertyInfo PropertyMetrics);
