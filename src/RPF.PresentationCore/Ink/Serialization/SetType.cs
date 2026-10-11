// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/MetricEntry.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Tells how a metric block relates to another one that holds the same entries.</summary>
internal enum SetType
{
    /// <summary>The block holds no more entries than the other one.</summary>
    SubSet = 0,

    /// <summary>The block holds more entries than the other one.</summary>
    SuperSet,
}
