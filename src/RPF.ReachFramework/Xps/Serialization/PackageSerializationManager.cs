// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the package serialization manager.</summary>
[SuppressMessage("Design", "SST2300", Justification = "WPF declares Dispose() without a Dispose(bool) overload on this type.")]
public abstract class PackageSerializationManager : IDisposable
{
    /// <summary>Performs the save as xaml operation.</summary>
    /// <param name="serializedObject">The serialized object.</param>
    public abstract void SaveAsXaml(object serializedObject);

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
