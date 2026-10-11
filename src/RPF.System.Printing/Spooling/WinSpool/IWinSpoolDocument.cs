// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.WinSpool;

/// <summary>A document that is being sent to a Windows printer.</summary>
internal interface IWinSpoolDocument : IDisposable
{
    /// <summary>Gets the identifier the spooler gave the job; zero when the spooler has not named one.</summary>
    int JobIdentifier { get; }

    /// <summary>Sends the next bytes of the document.</summary>
    /// <param name="data">The bytes.</param>
    void Write(ReadOnlySpan<byte> data);

    /// <summary>Completes the document, which lets the spooler print it.</summary>
    void End();

    /// <summary>Gives the document up and removes its job.</summary>
    void Abort();
}
