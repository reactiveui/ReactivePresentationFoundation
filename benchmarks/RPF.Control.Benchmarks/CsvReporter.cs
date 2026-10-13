// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Control.Benchmarks;

/// <summary>Writes benchmark metadata and invariant-culture CSV rows to a supplied output stream.</summary>
internal sealed class CsvReporter
{
    /// <summary>The destination for the structured benchmark report.</summary>
    private readonly TextWriter _destination;

    /// <summary>Initializes a new instance of the <see cref="CsvReporter"/> class.</summary>
    /// <param name="destination">The report destination.</param>
    internal CsvReporter(TextWriter destination) => _destination = destination;

    /// <summary>Writes a formatted metadata line or CSV row.</summary>
    /// <param name="line">The complete report line.</param>
    internal void Report(string line) => _destination.WriteLine(line);
}
