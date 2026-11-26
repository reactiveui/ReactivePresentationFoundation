// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Tracks the explicitly requested filter-replacement experiment without scheduling work.</summary>
internal sealed class FileDialogFilterReplacementExperiment
{
    /// <summary>The original native filter list, with two inclusive choices.</summary>
    internal const string OriginalFilters = "First inclusive filter|*.*|Second inclusive filter|*.*";

    /// <summary>The shortened managed list, which leaves the native second index out of range.</summary>
    internal const string ReplacementFilter = "First inclusive filter|*.*";

    /// <summary>The native filter required for the experiment.</summary>
    internal const int SecondFilter = 2;

    /// <summary>Gets whether the first valid callback has replaced the managed list.</summary>
    internal bool Applied { get; private set; }

    /// <summary>Gets the callbacks actually delivered by the native chooser.</summary>
    internal int Callbacks { get; private set; }

    /// <summary>Gets the next operator action for the experiment.</summary>
    internal string Instruction => Applied
        ? "Managed Filter now contains one pair. Keep the native second filter selected and confirm again. " +
            "A preprocessing failure should finish without another FileOk; retained names are not a new selection."
        : "Select the second inclusive filter and an existing file, then confirm. " +
            "The first FileOk will shorten only the managed filter and veto once; confirm again without changing the native filter.";

    /// <summary>Vetoes until the second native filter can be replaced once.</summary>
    /// <param name="nativeFilter">The filter exposed inside FileOk.</param>
    /// <param name="replace">Replaces only the managed dialog's Filter property.</param>
    /// <returns>Whether this callback should veto acceptance.</returns>
    internal bool HandleFileOk(int nativeFilter, Action<string> replace)
    {
        ArgumentNullException.ThrowIfNull(replace);
        Callbacks++;
        if (Applied)
        {
            return false;
        }

        if (nativeFilter != SecondFilter)
        {
            return true;
        }

        replace(ReplacementFilter);
        Applied = true;
        return true;
    }

    /// <summary>Reports the actual outcome without advertising retained names as accepted files.</summary>
    /// <param name="result">The native completion result.</param>
    /// <param name="names">The retained managed names.</param>
    /// <param name="filterIndex">The retained managed filter index.</param>
    /// <returns>The experiment report, which never authorizes file operations.</returns>
    internal string FormatResult(bool? result, IEnumerable<string?> names, int filterIndex)
    {
        ArgumentNullException.ThrowIfNull(names);
        return $"Filter replacement experiment: result={result}; managed filter shortened={Applied}; FileOk callbacks={Callbacks}." +
            $"{Environment.NewLine}Retained names (not a new file selection):{Environment.NewLine}{string.Join(Environment.NewLine, names)}" +
            $"{Environment.NewLine}Retained filter index: {filterIndex}. Read and write actions remain disabled for this experiment.";
    }
}
