// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.Animation;

#nullable disable annotations

/// <summary>Provides untyped access to a key frame animation's key frame collection.</summary>
public interface IKeyFrameAnimation
{
    /// <summary>Gets or sets the key frame collection associated with the animation.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "The collection setter is required by the canonical WPF interface.")]
    IList KeyFrames { get; set; }
}
