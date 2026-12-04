// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the OLE <c>STATSTG</c> that <c>IStream::Stat</c> fills in.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct StreamStatus
{
    /// <summary>Gets or sets the name of the stream, which this host never returns.</summary>
    internal nint Name { get; set; }

    /// <summary>Gets or sets the <c>STGTY_</c> type of the storage object.</summary>
    internal uint Type { get; set; }

    /// <summary>Gets or sets the size of the stream in bytes.</summary>
    internal ulong Size { get; set; }

    /// <summary>Gets or sets the time of the last modification as a <c>FILETIME</c>.</summary>
    internal ulong ModifiedTime { get; set; }

    /// <summary>Gets or sets the time of the creation as a <c>FILETIME</c>.</summary>
    internal ulong CreatedTime { get; set; }

    /// <summary>Gets or sets the time of the last access as a <c>FILETIME</c>.</summary>
    internal ulong AccessedTime { get; set; }

    /// <summary>Gets or sets the access mode, <c>STGM_READ</c> for zero.</summary>
    internal uint Mode { get; set; }

    /// <summary>Gets or sets the kinds of region locking the stream supports.</summary>
    internal uint LocksSupported { get; set; }

    /// <summary>Gets or sets the class identifier of the object.</summary>
    internal Guid Class { get; set; }

    /// <summary>Gets or sets the state bits.</summary>
    internal uint StateBits { get; set; }

    /// <summary>Gets or sets the reserved field.</summary>
    internal uint Reserved { get; set; }
}
