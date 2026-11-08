// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Writes metadata back to the original bitmap container.</summary>
/// <remarks>Creation requires a host implementation capable of committing metadata to the original container.</remarks>
public sealed class InPlaceBitmapMetadataWriter : BitmapMetadata
{
    /// <summary>The error reported for unsupported writer cloning.</summary>
    private const string CloneError = "In-place bitmap metadata writers cannot be cloned.";

    /// <summary>The host-provided commit operation.</summary>
    private readonly Func<bool> _commit;

    /// <summary>Initializes a new instance of the <see cref="InPlaceBitmapMetadataWriter"/> class.</summary>
    /// <param name="format">The metadata format.</param>
    /// <param name="commit">The host commit operation.</param>
    internal InPlaceBitmapMetadataWriter(string format, Func<bool> commit)
        : base(format)
    {
        ArgumentNullException.ThrowIfNull(commit);
        _commit = commit;
    }

    /// <summary>Commits pending metadata changes to the original bitmap.</summary>
    /// <returns>Whether the commit succeeded.</returns>
    public bool TrySave() => _commit();

    /// <summary>Attempts to clone this metadata writer.</summary>
    /// <returns>This method does not return because WPF writers cannot be cloned.</returns>
    public new InPlaceBitmapMetadataWriter Clone() => (InPlaceBitmapMetadataWriter)base.Clone();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => throw new InvalidOperationException(CloneError);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable) => throw new InvalidOperationException(CloneError);

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable) => throw new InvalidOperationException(CloneError);

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable) => throw new InvalidOperationException(CloneError);

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable) => throw new InvalidOperationException(CloneError);
}
