// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Resources;

#nullable disable annotations

/// <summary>Associates an assembly with a relative path identifying a content file.</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class AssemblyAssociatedContentFileAttribute : Attribute
{
    /// <summary>Stores the supplied content path without normalization.</summary>
    private readonly string _path;

    /// <summary>Initializes a new instance of the <see cref="AssemblyAssociatedContentFileAttribute"/> class.</summary>
    /// <param name="relativeContentFilePath">The content path, retained exactly as supplied.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit constructor preserves the canonical public constructor metadata.")]
    public AssemblyAssociatedContentFileAttribute(string relativeContentFilePath)
    {
        _path = relativeContentFilePath;
    }

    /// <summary>Gets the content file path supplied to the constructor.</summary>
    public string RelativeContentFilePath => _path;
}

#nullable restore annotations
