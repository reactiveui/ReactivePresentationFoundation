// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace OperationsDashboard.App;

/// <summary>Describes an isolated mode of the existing showcase executable.</summary>
internal static class FolderDialogShutdownProtocol
{
    /// <summary>The private same-executable scenario selector.</summary>
    internal const string Switch = "--folder-dispatcher-experiment";

    /// <summary>The parent wait budget.</summary>
    internal static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);

    /// <summary>The finite forced-stop join budget.</summary>
    internal static readonly TimeSpan JoinBudget = TimeSpan.FromSeconds(5);

    /// <summary>The explicit owner mode.</summary>
    private const string OwnedMode = "owned";

    /// <summary>The explicit ownerless mode.</summary>
    private const string OwnerlessMode = "ownerless";

    /// <summary>The receipt argument offset after the private switch.</summary>
    private const int ReceiptOffset = 2;

    /// <summary>Records setup or cleanup failure without replacing a normal receipt.</summary>
    /// <param name="receipt">The isolated child's receipt path.</param>
    /// <param name="failure">The worker failure.</param>
    internal static void ReportWorkerFailure(string receipt, Exception failure)
    {
        try
        {
            using var writer = new StreamWriter(new FileStream($"{receipt}.error", FileMode.CreateNew, FileAccess.Write, FileShare.Read));
            writer.WriteLine($"Isolated caller failed: {failure}");
        }
        catch (Exception reportingFailure)
        {
            Trace.TraceError("Could not record isolated caller failure: {0}", new AggregateException(failure, reportingFailure));
        }
    }

    /// <summary>Builds an argument-safe invocation for apphost and dotnet-hosted showcases.</summary>
    /// <param name="executable">The current process executable.</param>
    /// <param name="entryArgument">The current managed entry argument.</param>
    /// <param name="owned">Whether the chooser receives a managed owner.</param>
    /// <param name="receipt">The new receipt file in the parent's isolated temporary directory.</param>
    /// <returns>The exact child-process start description.</returns>
    internal static ProcessStartInfo CreateStartInfo(string executable, string entryArgument, bool owned, string receipt)
        => CreateStartInfo(executable, entryArgument, owned ? FolderDispatcherScenario.Owned : FolderDispatcherScenario.Ownerless, receipt);

    /// <summary>Builds an argument-safe invocation for the selected caller lifetime.</summary>
    /// <param name="executable">The current process executable.</param>
    /// <param name="entryArgument">The managed entry argument.</param>
    /// <param name="scenario">The caller lifetime.</param>
    /// <param name="receipt">The new observation journal.</param>
    /// <returns>The exact child invocation.</returns>
    internal static ProcessStartInfo CreateStartInfo(string executable, string entryArgument, FolderDispatcherScenario scenario, string receipt)
    {
        ArgumentException.ThrowIfNullOrEmpty(executable);
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = AppContext.BaseDirectory };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            ArgumentException.ThrowIfNullOrEmpty(entryArgument);
            start.ArgumentList.Add(entryArgument);
        }

        start.ArgumentList.Add(Switch);
        start.ArgumentList.Add(scenario switch
        {
            FolderDispatcherScenario.Owned => OwnedMode,
            FolderDispatcherScenario.Ownerless => OwnerlessMode,
            FolderDispatcherScenario.DirectCaller => "direct-caller",
            FolderDispatcherScenario.FinishedCaller => "finished-caller",
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        });
        start.ArgumentList.Add(receipt);
        return start;
    }

    /// <summary>Recognizes only the bounded isolated scenario command line.</summary>
    /// <param name="arguments">The executable command line.</param>
    /// <param name="owned">The requested chooser ownership.</param>
    /// <param name="receipt">The exclusively created receipt destination.</param>
    /// <returns>Whether this is an isolated scenario invocation.</returns>
    internal static bool TryRead(IReadOnlyList<string> arguments, out bool owned, out string receipt)
    {
        var found = TryReadScenario(arguments, out var scenario, out receipt);
        owned = scenario == FolderDispatcherScenario.Owned;
        return found;
    }

    /// <summary>Reads the explicit isolated caller lifetime.</summary>
    /// <param name="arguments">The process command line.</param>
    /// <param name="scenario">The requested scenario.</param>
    /// <param name="receipt">The new receipt path.</param>
    /// <returns>Whether the command line selects an experiment.</returns>
    internal static bool TryReadScenario(IReadOnlyList<string> arguments, out FolderDispatcherScenario scenario, out string receipt)
    {
        scenario = FolderDispatcherScenario.Ownerless;
        receipt = string.Empty;
        for (var index = 0; index < arguments.Count; index++)
        {
            if (!string.Equals(arguments[index], Switch, StringComparison.Ordinal))
            {
                continue;
            }

            if (index + ReceiptOffset != arguments.Count - 1 ||
                arguments[index + 1] is not (OwnedMode or OwnerlessMode or "direct-caller" or "finished-caller") ||
                string.IsNullOrWhiteSpace(arguments[index + ReceiptOffset]))
            {
                throw new ArgumentException("The isolated folder experiment requires an ownership mode and a new receipt path.");
            }

            scenario = arguments[index + 1] switch
            {
                OwnedMode => FolderDispatcherScenario.Owned,
                "direct-caller" => FolderDispatcherScenario.DirectCaller,
                "finished-caller" => FolderDispatcherScenario.FinishedCaller,
                _ => FolderDispatcherScenario.Ownerless,
            };
            receipt = arguments[index + ReceiptOffset];
            return true;
        }

        return false;
    }
}
