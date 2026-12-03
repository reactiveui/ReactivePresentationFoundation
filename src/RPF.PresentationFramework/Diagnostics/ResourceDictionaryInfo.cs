// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf 10.0.13; retained source and license:
// validation/COHORTS.md (cohort ResourceDictionaryInfoParityV3824); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.Reflection;

namespace System.Windows.Diagnostics;

#nullable disable annotations

/// <summary>Describes a loaded resource dictionary and its assembly context.</summary>
[System.Diagnostics.DebuggerDisplay("Assembly = {Assembly?.GetName()?.Name}, ResourceDictionary SourceUri = {SourceUri?.AbsoluteUri}")]
public class ResourceDictionaryInfo
{
    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryInfo"/> class.</summary>
    /// <param name="assembly">The assembly that uses the dictionary.</param>
    /// <param name="resourceDictionaryAssembly">The assembly containing the dictionary.</param>
    /// <param name="resourceDictionary">The loaded resource dictionary.</param>
    /// <param name="sourceUri">The source URI of the dictionary.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical internal accessibility and parameter metadata.")]
    internal ResourceDictionaryInfo(
        Assembly assembly,
        Assembly resourceDictionaryAssembly,
        ResourceDictionary resourceDictionary,
        Uri sourceUri)
    {
        Assembly = assembly;
        ResourceDictionaryAssembly = resourceDictionaryAssembly;
        ResourceDictionary = resourceDictionary;
        SourceUri = sourceUri;
    }

    /// <summary>Gets the assembly that uses the resource dictionary.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public Assembly Assembly { get; private set; }

    /// <summary>Gets the assembly containing the resource dictionary.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public Assembly ResourceDictionaryAssembly { get; private set; }

    /// <summary>Gets the resource dictionary.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public ResourceDictionary ResourceDictionary { get; private set; }

    /// <summary>Gets the source URI of the resource dictionary.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    public Uri SourceUri { get; private set; }
}

#nullable restore annotations
