// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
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
        if (options.UseNullCustomPlaces)
        {
            dialog.CustomPlaces = null!;
        }
        else
        {
            if (!string.IsNullOrEmpty(options.CustomPlace))
            {
                dialog.CustomPlaces.Add(new(options.CustomPlace));
            }

            AddCustomPlaces(dialog, options.AdditionalCustomPlaces);

            if (options.KnownFolder is { } knownFolder)
            {
                dialog.CustomPlaces.Add(new(knownFolder));
            }

            if (options.OrderedCustomPlaces is { } orderedPlaces)
            {
                foreach (var place in orderedPlaces)
                {
                    dialog.CustomPlaces.Add(place);
                }
            }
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

    /// <summary>Captures the tentative selection while a FolderOk callback is running.</summary>
    /// <param name="dialog">The dialog raising the callback.</param>
    /// <param name="cancelled">Whether the callback vetoes the selection.</param>
    /// <returns>The callback state, including all folder-name properties and the tag.</returns>
    internal static string DescribeAttempt(OpenFolderDialog dialog, bool cancelled) => string.Join(
        Environment.NewLine,
        $"Last FolderOk: {(cancelled ? "vetoed" : "allowed")}",
        string.Join(Environment.NewLine, dialog.FolderNames),
        $"FolderName: {dialog.FolderName}",
        "FolderNames:",
        string.Join(Environment.NewLine, dialog.FolderNames),
        $"SafeFolderName: {dialog.SafeFolderName}",
        "SafeFolderNames:",
        string.Join(Environment.NewLine, dialog.SafeFolderNames),
        $"Tag: {dialog.Tag}");

    /// <summary>Parses editable mixed shortcuts while retaining literal path whitespace.</summary>
    /// <param name="text">One path: or known: entry per line.</param>
    /// <param name="places">The parsed shortcuts in order.</param>
    /// <param name="error">The invalid line description, if any.</param>
    /// <returns>Whether every entry is valid.</returns>
    internal static bool TryParseOrderedPlaces(string text, out IReadOnlyList<FileDialogCustomPlace> places, out string error)
    {
        const string PathPrefix = "path:";
        const string KnownPrefix = "known:";
        var parsed = new List<FileDialogCustomPlace>();
        places = parsed;
        error = string.Empty;
        using var reader = new StringReader(text);
        var number = 0;
        while (reader.ReadLine() is { } line)
        {
            number++;
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith(PathPrefix, StringComparison.OrdinalIgnoreCase) && line.Length > PathPrefix.Length)
            {
                parsed.Add(new(line[PathPrefix.Length..]));
            }
            else if (line.StartsWith(KnownPrefix, StringComparison.OrdinalIgnoreCase) && Guid.TryParse(line[KnownPrefix.Length..], out var identifier))
            {
                parsed.Add(new(identifier));
            }
            else
            {
                error = $"Ordered custom place line {number}: enter path: followed by a path, or known: followed by a valid GUID.";
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds each nonempty line without trimming literal paths.</summary>
    /// <param name="dialog">The dialog being configured.</param>
    /// <param name="text">Additional paths, one per line.</param>
    private static void AddCustomPlaces(OpenFolderDialog dialog, string? text)
    {
        if (text is null)
        {
            return;
        }

        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } path)
        {
            if (path.Length != 0)
            {
                dialog.CustomPlaces.Add(new(path));
            }
        }
    }
}
