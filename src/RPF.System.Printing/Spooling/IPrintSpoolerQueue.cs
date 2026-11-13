// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling;

/// <summary>An open print queue.</summary>
/// <remarks>An operation the print system refuses throws <see cref="Win32Exception"/> with a code of <see cref="PrintSpoolerError"/>.</remarks>
internal interface IPrintSpoolerQueue : IDisposable
{
    /// <summary>Gets a value indicating whether the queue takes XPS documents without conversion.</summary>
    bool IsXpsDevice { get; }

    /// <summary>Reads a setting of the queue.</summary>
    /// <param name="name">The name of the setting, one of <see cref="PrintQueueValueNames"/>.</param>
    /// <returns>The value, of the type <see cref="PrintQueueValueNames"/> documents.</returns>
    object? GetValue(string name);

    /// <summary>Changes a setting of the queue.</summary>
    /// <param name="name">The name of the setting, one of <see cref="PrintQueueValueNames"/>.</param>
    /// <param name="value">The new value.</param>
    void SetValue(string name, object? value);

    /// <summary>Pauses, resumes or purges the queue.</summary>
    /// <param name="command">What to do.</param>
    void Control(PrintQueueCommand command);

    /// <summary>Removes the queue from its server.</summary>
    /// <returns>True when the queue was removed.</returns>
    bool Delete();
}
