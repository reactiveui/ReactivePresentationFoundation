// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Identifies base value sources in increasing property value precedence.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST2313", Justification = "Canonical WPF stores this internal source enum as Int16.")]
internal enum BaseValueSourceInternal : short
{
    /// <summary>The source is unknown.</summary>
    Unknown = 0,

    /// <summary>The metadata default.</summary>
    Default = 1,

    /// <summary>An inherited value.</summary>
    Inherited = 2,

    /// <summary>A theme style setter.</summary>
    ThemeStyle = 3,

    /// <summary>A theme style trigger.</summary>
    ThemeStyleTrigger = 4,

    /// <summary>A style setter.</summary>
    Style = 5,

    /// <summary>A template trigger.</summary>
    TemplateTrigger = 6,

    /// <summary>A style trigger.</summary>
    StyleTrigger = 7,

    /// <summary>An implicit style reference.</summary>
    ImplicitReference = 8,

    /// <summary>The template that created the element.</summary>
    ParentTemplate = 9,

    /// <summary>A trigger in the template that created the element.</summary>
    ParentTemplateTrigger = 10,

    /// <summary>A local value.</summary>
    Local = 11,
}
