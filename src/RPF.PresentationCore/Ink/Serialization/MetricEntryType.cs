// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/MetricEntry.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Tells when the metrics of a stylus point property are written to a stream.</summary>
internal enum MetricEntryType
{
    /// <summary>The metrics are written when they differ from the defaults.</summary>
    Optional = 0,

    /// <summary>The metrics are written when they differ from the neutral metrics.</summary>
    Must,

    /// <summary>The metrics are never written.</summary>
    Never,

    /// <summary>The property is not reserved, and its metrics are written when they differ from the neutral metrics.</summary>
    Custom,
}
