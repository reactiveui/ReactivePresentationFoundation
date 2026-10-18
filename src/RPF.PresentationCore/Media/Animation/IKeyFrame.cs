// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

#nullable disable annotations

/// <summary>Provides untyped access to a key frame's time and value.</summary>
public interface IKeyFrame
{
    /// <summary>Gets or sets the key time associated with the key frame.</summary>
    KeyTime KeyTime { get; set; }

    /// <summary>Gets or sets the value associated with the key frame.</summary>
    object Value { get; set; }
}
