// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation.AtSpiTreeProbe;

/// <summary>Retries a read-only search when AT-SPI retires an object during traversal.</summary>
internal static class MissingNameSearch
{
    /// <summary>Retries only discovery, leaving operations that may change state single-shot.</summary>
    /// <param name="search">The search or operation.</param>
    /// <param name="wait">The delay between read-only attempts.</param>
    /// <param name="attempts">The maximum number of read-only attempts.</param>
    /// <param name="readOnly">Whether repeating the operation is safe.</param>
    /// <returns>The completed result.</returns>
    internal static bool RunEntry(Func<bool> search, Action wait, int attempts, bool readOnly) =>
        readOnly ? Run(search, wait, attempts) : search();

    /// <summary>Runs a complete search or propagates its final error.</summary>
    /// <param name="search">The read-only search.</param>
    /// <param name="wait">The delay between attempts.</param>
    /// <param name="attempts">The maximum number of attempts.</param>
    /// <returns>Whether the name was found in a completed traversal.</returns>
    internal static bool Run(Func<bool> search, Action wait, int attempts)
    {
        for (var attempt = 1; attempt < attempts; attempt++)
        {
            try
            {
                return search();
            }
            catch (InvalidOperationException error) when (IsRetiredObject(error.Message))
            {
                wait();
            }
        }

        return search();
    }

    /// <summary>Recognizes the observed AT-SPI error for a retired accessible object.</summary>
    /// <param name="message">The query failure message.</param>
    /// <returns>Whether the message describes a retired object.</returns>
    private static bool IsRetiredObject(string message) =>
        message.StartsWith("An AT-SPI query failed: Method \"", StringComparison.Ordinal) &&
        message.Contains(" could not be processed as object /org/a11y/atspi/accessible/", StringComparison.Ordinal) &&
        message.TrimEnd().EndsWith(" does not exist", StringComparison.Ordinal);
}
