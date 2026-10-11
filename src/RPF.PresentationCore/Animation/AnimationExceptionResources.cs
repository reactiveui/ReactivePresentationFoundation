// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Media.Animation;

/// <summary>Supplies the WPF animation failure diagnostic.</summary>
internal static class AnimationExceptionResources
{
    /// <summary>Provides the localized animation failure diagnostic.</summary>
    private static readonly ResourceManager _resources = new(typeof(AnimationExceptionResources));

    /// <summary>Formats the property, target, and timeline identities.</summary>
    /// <param name="property">The animated property name.</param>
    /// <param name="target">The target type name.</param>
    /// <param name="timeline">The timeline type name.</param>
    /// <returns>The localized diagnostic.</returns>
    internal static string Format(string property, string? target, string? timeline) =>
        string.Format(CultureInfo.CurrentCulture, _resources.GetString("Animation_Exception", CultureInfo.CurrentUICulture)!, property, target, timeline);
}
