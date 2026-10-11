// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Options exposed by the folder chooser laboratory.</summary>
/// <param name="Title">The dialog title.</param>
/// <param name="InitialDirectory">The initial directory.</param>
/// <param name="DefaultDirectory">The fallback directory.</param>
/// <param name="RootDirectory">The root directory.</param>
/// <param name="FolderName">The initial folder name.</param>
/// <param name="CustomPlace">An optional custom place.</param>
/// <param name="ClientGuid">The optional client identity.</param>
/// <param name="Multiselect">Whether multiple folders can be selected.</param>
/// <param name="AddToRecent">Whether to add the selection to recent items.</param>
/// <param name="DereferenceLinks">Whether to follow links.</param>
/// <param name="ShowHiddenItems">Whether hidden items are shown.</param>
/// <param name="ValidateNames">Whether names are validated.</param>
/// <param name="RejectSelection">Whether to veto a selection.</param>
/// <param name="KnownFolder">An optional known-folder shortcut identifier.</param>
/// <param name="RejectFirstSelection">Whether to veto only the first selection.</param>
/// <param name="AdditionalCustomPlaces">Optional additional literal places, one per line.</param>
/// <param name="UseNullCustomPlaces">Whether to replace the custom-place collection with null.</param>
/// <param name="OrderedCustomPlaces">Additional mixed path and known-folder shortcuts in display order.</param>
internal sealed record FolderDialogOptions(
    string Title,
    string InitialDirectory,
    string DefaultDirectory,
    string RootDirectory,
    string FolderName,
    string CustomPlace,
    Guid? ClientGuid,
    bool Multiselect,
    bool AddToRecent,
    bool DereferenceLinks,
    bool ShowHiddenItems,
    bool ValidateNames,
    bool RejectSelection,
    Guid? KnownFolder = null,
    bool RejectFirstSelection = false,
    string? AdditionalCustomPlaces = null,
    bool UseNullCustomPlaces = false,
    IReadOnlyList<Microsoft.Win32.FileDialogCustomPlace>? OrderedCustomPlaces = null);
