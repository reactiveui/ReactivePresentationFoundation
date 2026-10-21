// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

#nullable disable annotations
/// <summary>Describes a file-dialog shortcut by path or known-folder identifier.</summary>
public sealed class FileDialogCustomPlace
{
    /// <summary>Initializes a new instance of the <see cref="FileDialogCustomPlace"/> class using a known-folder identifier.</summary>
    /// <param name="knownFolder">The known-folder identifier.</param>
    public FileDialogCustomPlace(Guid knownFolder) => KnownFolder = knownFolder;

    /// <summary>Initializes a new instance of the <see cref="FileDialogCustomPlace"/> class using a file-system path.</summary>
    /// <param name="path">The path; null is stored as an empty string.</param>
    public FileDialogCustomPlace(string path) => Path = path ?? string.Empty;

    /// <summary>Gets the known-folder identifier, or an empty identifier for path shortcuts.</summary>
    [SuppressMessage("Roslynator", "RCS1170", Justification = "Retain WPF's private setter metadata.")]
    [SuppressMessage("Style", "SST2332", Justification = "Retain WPF's private setter metadata.")]
    public Guid KnownFolder { get; private set; }

    /// <summary>Gets the supplied path, or null for known-folder shortcuts.</summary>
    [SuppressMessage("Roslynator", "RCS1170", Justification = "Retain WPF's private setter metadata.")]
    [SuppressMessage("Style", "SST2332", Justification = "Retain WPF's private setter metadata.")]
    public string Path { get; private set; }
}
#nullable restore annotations
