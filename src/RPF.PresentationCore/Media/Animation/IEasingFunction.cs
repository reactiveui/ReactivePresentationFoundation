// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

/// <summary>Transforms normalized progress to control the pace of an animation.</summary>
public interface IEasingFunction
{
    /// <summary>Transforms normalized time to control the pace of an animation.</summary>
    /// <param name="normalizedTime">The normalized progress of the animation.</param>
    /// <returns>The transformed progress.</returns>
    double Ease(double normalizedTime);
}
