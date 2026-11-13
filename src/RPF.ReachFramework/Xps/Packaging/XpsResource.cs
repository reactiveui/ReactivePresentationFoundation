// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsResource.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a resource part of an XPS package, such as a font, an image or a color profile.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Design", "SST2300", Justification = "WPF declares Dispose() without a Dispose(bool) overload on this type.")]
public class XpsResource : XpsPartBase, INode, IDisposable
{
    /// <summary>Stores the package part of the resource; null once the resource is committed.</summary>
    private PackagePart _part;

    /// <summary>Stores the editor of the part data; null once the resource is committed.</summary>
    private XpsPartEditor _editor;

    /// <summary>Initializes a new instance of the <see cref="XpsResource"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the resource belongs to.</param>
    /// <param name="parent">The node that uses the resource.</param>
    /// <param name="part">The package part of the resource.</param>
    internal XpsResource(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager)
    {
        ArgumentNullException.ThrowIfNull(part);
        _ = parent;
        Uri = part.Uri;
        _part = part;
        _editor = new(part);
    }

    /// <summary>Commits the resource and closes its data stream.</summary>
    public void Commit() => CommitInternal();

    /// <summary>Gets the data stream of the resource. The same stream is returned until the resource is committed.</summary>
    /// <returns>The data stream.</returns>
    public virtual Stream GetStream() => _editor.DataStream;

    /// <summary>Writes the path from this resource to another part as a relative URI.</summary>
    /// <param name="inUri">The name of the other part.</param>
    /// <returns>The relative URI.</returns>
    public Uri RelativeUri(Uri inUri)
    {
        ArgumentNullException.ThrowIfNull(inUri);
        return new(XpsManager.MakeRelativePath(Uri, inUri), UriKind.Relative);
    }

    /// <inheritdoc/>
    void INode.Flush() => _editor?.Flush();

    /// <inheritdoc/>
    void INode.CommitInternal() => Commit();

    /// <inheritdoc/>
    PackagePart INode.GetPart() => _part;

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        _editor?.Close();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    internal override void CommitInternal()
    {
        _editor?.Close();
        _editor = null;
        _part = null;
    }
}
