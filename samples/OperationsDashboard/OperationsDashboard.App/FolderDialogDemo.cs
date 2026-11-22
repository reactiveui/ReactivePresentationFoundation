// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace OperationsDashboard.App;

/// <summary>Builds the shared folder chooser demonstration.</summary>
internal static class FolderDialogDemo
{
    /// <summary>Applies the laboratory options to a fresh dialog.</summary>
    /// <param name="options">The selected dialog options.</param>
    /// <returns>The configured dialog.</returns>
    internal static OpenFolderDialog Create(FolderDialogOptions options)
    {
        var dialog = new OpenFolderDialog
        {
            Title = options.Title,
            InitialDirectory = options.InitialDirectory,
            DefaultDirectory = options.DefaultDirectory,
            RootDirectory = options.RootDirectory,
            FolderName = options.FolderName,
            ClientGuid = options.ClientGuid,
            Multiselect = options.Multiselect,
            AddToRecent = options.AddToRecent,
            DereferenceLinks = options.DereferenceLinks,
            ShowHiddenItems = options.ShowHiddenItems,
            ValidateNames = options.ValidateNames,
        };
        if (!string.IsNullOrEmpty(options.CustomPlace))
        {
            dialog.CustomPlaces.Add(new(options.CustomPlace));
        }

        if (!string.IsNullOrEmpty(options.AdditionalCustomPlace))
        {
            dialog.CustomPlaces.Add(new(options.AdditionalCustomPlace));
        }

        if (options.KnownFolder is { } knownFolder)
        {
            dialog.CustomPlaces.Add(new(knownFolder));
        }

        if (options.RejectSelection)
        {
            dialog.FolderOk += static (_, e) => e.Cancel = true;
        }
        else if (options.RejectFirstSelection)
        {
            var first = true;
            dialog.FolderOk += (_, e) =>
            {
                e.Cancel |= first;
                first = false;
            };
        }

        return dialog;
    }

    /// <summary>Formats the result without treating cancellation as an accepted selection.</summary>
    /// <param name="result">The dialog result.</param>
    /// <param name="dialog">The dialog containing the selected folders.</param>
    /// <returns>A description of the result.</returns>
    internal static string Describe(bool? result, OpenFolderDialog dialog) => result == true
        ? $"Selected folders:{Environment.NewLine}{string.Join(Environment.NewLine, dialog.FolderNames)}"
        : "Selection cancelled.";

    /// <summary>Shows accepted safe names or the retained state after cancellation.</summary>
    /// <param name="result">The dialog result.</param>
    /// <param name="dialog">The dialog containing the selected folders.</param>
    /// <returns>The selection details, with cancellation clearly identified.</returns>
    internal static string DescribeNames(bool? result, OpenFolderDialog dialog) => result == true
        ? string.Join(
            Environment.NewLine,
            $"First folder: {dialog.FolderName}",
            $"First safe name: {dialog.SafeFolderName}",
            "Safe names:",
            string.Join(Environment.NewLine, dialog.SafeFolderNames))
        : string.Join(
            Environment.NewLine,
            $"Folder name after cancellation: {dialog.FolderName}",
            $"Stored folder count: {dialog.FolderNames.Length}",
            $"Safe name after cancellation: {dialog.SafeFolderName}");
}
