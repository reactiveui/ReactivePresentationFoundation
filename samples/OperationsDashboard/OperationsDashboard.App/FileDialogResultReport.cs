// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Formats the file chooser's actual selected paths and safe-name projections.</summary>
internal static class FileDialogResultReport
{
    /// <summary>Formats a result without reading retained dialog selection properties.</summary>
    /// <param name="result">The chooser result.</param>
    /// <returns>The report for the result without selection values.</returns>
    internal static string Format(bool? result) => Format(result, [], string.Empty, [], 0);

    /// <summary>Formats an accepted selection or replaces it with the cancellation report.</summary>
    /// <param name="result">The chooser result.</param>
    /// <param name="fileNames">The complete selected paths.</param>
    /// <param name="firstSafeName">The dialog's first safe name.</param>
    /// <param name="safeNames">The dialog's ordered safe-name list.</param>
    /// <param name="filterIndex">The selected one-based filter.</param>
    /// <returns>The report displayed by the file workspace.</returns>
    internal static string Format(
        bool? result,
        IEnumerable<string?> fileNames,
        string? firstSafeName,
        IEnumerable<string?> safeNames,
        int filterIndex)
    {
        if (result != true)
        {
            return "Selection cancelled.";
        }

        ArgumentNullException.ThrowIfNull(fileNames);
        ArgumentNullException.ThrowIfNull(safeNames);
        return $"Selected files:{Environment.NewLine}{string.Join(Environment.NewLine, fileNames)}{Environment.NewLine}" +
            $"First safe name: {firstSafeName}{Environment.NewLine}Safe names:{Environment.NewLine}{string.Join(Environment.NewLine, safeNames)}{Environment.NewLine}" +
            $"Filter index: {filterIndex}";
    }
}
