// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps resource.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Design", "SST2300", Justification = "WPF declares Dispose() without a Dispose(bool) overload on this type.")]
public class XpsResource : XpsPartBase, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="XpsResource"/> class.</summary>
    internal XpsResource()
    {
    }

    /// <summary>Performs the commit operation.</summary>
    public void Commit() => throw new NotSupportedException("XpsResource.Commit is not implemented by RPF yet.");

    /// <summary>Gets the stream.</summary>
    /// <returns>The stream.</returns>
    public virtual Stream GetStream() => throw new NotSupportedException("XpsResource.GetStream is not implemented by RPF yet.");

    /// <summary>Performs the relative uri operation.</summary>
    /// <param name="inUri">The in uri.</param>
    /// <returns>The uri.</returns>
    public Uri RelativeUri(Uri inUri) => throw new NotSupportedException("XpsResource.RelativeUri is not implemented by RPF yet.");

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
