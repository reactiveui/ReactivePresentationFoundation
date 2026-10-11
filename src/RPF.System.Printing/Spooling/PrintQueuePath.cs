// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>Builds and splits the paths of print queues on print servers, in the form \\server\queue.</summary>
internal static class PrintQueuePath
{
    /// <summary>The prefix of a server name and of the path of a queue on a server.</summary>
    internal const string Prefix = @"\\";

    /// <summary>Builds the full name of a queue: its name on the local server, its path on another server.</summary>
    /// <param name="spooler">The print system, which names the local server.</param>
    /// <param name="serverName">The name of the server the queue is on.</param>
    /// <param name="queueName">The name of the queue.</param>
    /// <returns>The full name.</returns>
    internal static string GetFullName(IPrintSpooler spooler, string? serverName, string? queueName) =>
        string.IsNullOrEmpty(serverName) || string.Equals(serverName, spooler.LocalServerName, StringComparison.Ordinal)
            ? queueName ?? string.Empty
            : serverName + '\\' + queueName;

    /// <summary>Splits the path of a queue into its server and its queue name.</summary>
    /// <param name="path">The path, in the form \\server\queue.</param>
    /// <param name="server">The server, with its prefix.</param>
    /// <param name="queue">The name of the queue.</param>
    /// <returns>True when the path has both parts.</returns>
    internal static bool TrySplit(string? path, out string server, out string queue)
    {
        server = string.Empty;
        queue = string.Empty;
        if (path?.StartsWith(Prefix, StringComparison.Ordinal) != true)
        {
            return false;
        }

        var separator = path.IndexOf('\\', Prefix.Length);
        if (separator <= Prefix.Length || separator == path.Length - 1)
        {
            return false;
        }

        server = path[..separator];
        queue = path[(separator + 1)..];
        return true;
    }
}
