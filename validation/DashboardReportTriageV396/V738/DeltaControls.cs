// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Rpf.Validation.DashboardClipboardV738;

/// <summary>Exercises only the new delta gate using explicitly synthetic counters.</summary>
internal static class DeltaControls
{
    /// <summary>Reviewed first diagnostic source line, also used as the mutation target.</summary>
    private const int FirstLine = 69;

    /// <summary>Reviewed final diagnostic source line.</summary>
    private const int LastLine = 90;

    /// <summary>Reviewed first changed publication wrapper line.</summary>
    private const int FirstPublishLine = 186;

    /// <summary>Reviewed last changed publication wrapper line.</summary>
    private const int LastPublishLine = 196;

    /// <summary>Runs synthetic gate-policy controls; this does not collect product coverage.</summary>
    /// <returns>Zero if every acceptance/rejection has the intended reason.</returns>
    private static int Main()
    {
        string root = Path.GetFullPath(".");
        string path = Path.Combine(root, "native/rpf-window/src/clipboard/windows_api.rs");
        var complete = Fixture();
        Gate.CheckDiagnostics(root, new() { [path] = complete });

        var missingLine = Fixture();
        missingLine.Lines[FirstLine] = 0;
        Reject(root, path, missingLine, "V738 diagnostic line coverage below 98%");

        var missingBranch = Fixture();
        missingBranch.Branches[(FirstLine, 0, 0)] = (FirstLine, 0);
        Reject(root, path, missingBranch, "V738 diagnostic branch coverage below 98%");

        var outsideOnly = new Gate.FileCoverage();
        outsideOnly.Lines[1] = 1;
        outsideOnly.Branches[(1, 0, 0)] = (1, 1);
        Reject(root, path, outsideOnly, "unmapped V738 diagnostics");

        var noBranches = Fixture();
        noBranches.Branches.Clear();
        Reject(root, path, noBranches, "unmapped V738 diagnostics");
        return 0;
    }

    /// <summary>Builds a policy fixture with abundant covered context outside the delta.</summary>
    /// <returns>Synthetic, fully covered counts for both reviewed ranges and context.</returns>
    private static Gate.FileCoverage Fixture()
    {
        var file = new Gate.FileCoverage();
        for (int line = 1; line < FirstLine; line++)
        {
            file.Lines.Add(line, 1);
            file.Branches.Add((line, 0, 0), (line, 1));
        }

        for (int line = FirstLine; line <= LastLine; line++)
        {
            file.Lines.Add(line, 1);
            file.Branches.Add((line, 0, 0), (line, 1));
        }

        for (int line = FirstPublishLine; line <= LastPublishLine; line++)
        {
            file.Lines.Add(line, 1);
            file.Branches.Add((line, 0, 0), (line, 1));
        }

        return file;
    }

    /// <summary>Requires a policy fixture to fail for the precise expected reason.</summary>
    /// <param name="root">Synthetic source root used only to key the coverage record.</param>
    /// <param name="path">Synthetic source key.</param>
    /// <param name="file">Synthetic counters, never measured execution.</param>
    /// <param name="expected">Required rejection diagnostic.</param>
    private static void Reject(string root, string path, Gate.FileCoverage file, string expected)
    {
        try
        {
            Gate.CheckDiagnostics(root, new() { [path] = file });
        }
        catch (InvalidDataException exception) when (exception.Message == expected)
        {
            return;
        }

        throw new InvalidDataException($"Synthetic gate control was incorrectly accepted: {expected}");
    }
}
