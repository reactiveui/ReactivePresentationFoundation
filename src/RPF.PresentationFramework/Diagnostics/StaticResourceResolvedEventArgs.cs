// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf 10.0.13; retained source and license:
// validation/COHORTS.md (cohort DiagnosticCarriersParityV3607); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Diagnostics;

#nullable disable annotations

/// <summary>Provides data describing the resolution of a static resource reference.</summary>
public class StaticResourceResolvedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StaticResourceResolvedEventArgs"/> class.</summary>
    /// <param name="targetObject">The target receiving the resource.</param>
    /// <param name="targetProperty">The target property receiving the resource.</param>
    /// <param name="rd">The dictionary containing the resource.</param>
    /// <param name="key">The resource key.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves the canonical internal accessibility and parameter metadata.")]
    internal StaticResourceResolvedEventArgs(
        object targetObject,
        object targetProperty,
        ResourceDictionary rd,
        object key)
    {
        TargetObject = targetObject;
        TargetProperty = targetProperty;
        ResourceDictionary = rd;
        ResourceKey = key;
    }

    /// <summary>Gets the target receiving the resource.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public object TargetObject { get; private set; }

    /// <summary>Gets the target property receiving the resource.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public object TargetProperty { get; private set; }

    /// <summary>Gets the dictionary containing the resource.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public ResourceDictionary ResourceDictionary { get; private set; }

    /// <summary>Gets the resource key.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public object ResourceKey { get; private set; }
}

#nullable restore annotations
