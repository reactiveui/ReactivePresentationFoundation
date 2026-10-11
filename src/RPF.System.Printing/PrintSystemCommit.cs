// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Printing.IndexedProperties;

namespace System.Printing;

/// <summary>Writes the changed properties of a print system object to the print system.</summary>
internal static class PrintSystemCommit
{
    /// <summary>Writes the changed properties among the named ones and marks them as supplied by the print system.</summary>
    /// <typeparam name="TState">The type of the object the properties belong to.</typeparam>
    /// <param name="state">The object the properties belong to.</param>
    /// <param name="names">The names of the properties to look at.</param>
    /// <param name="write">Writes one property to the print system; it reports a refusal with <see cref="Win32Exception"/>.</param>
    /// <param name="resourceKey">The resource key of the message of a refusal.</param>
    /// <exception cref="PrintCommitAttributesException">A property was refused; the exception lists the properties written and those not written.</exception>
    internal static void Write<TState>(TState state, string[] names, Action<TState, PrintProperty> write, string resourceKey)
        where TState : PrintSystemObject
    {
        List<PrintProperty> dirty = [];
        foreach (var name in names)
        {
            if (state.PropertiesCollection.GetProperty(name) is { IsDirty: true } property)
            {
                dirty.Add(property);
            }
        }

        Collection<string> committed = [];
        for (var index = 0; index < dirty.Count; index++)
        {
            try
            {
                write(state, dirty[index]);
            }
            catch (Win32Exception failure)
            {
                Collection<string> failed = [];
                for (var rest = index; rest < dirty.Count; rest++)
                {
                    failed.Add(dirty[rest].Name);
                }

                throw new PrintCommitAttributesException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), resourceKey, committed, failed, state.Name);
            }

            // The print system now holds this value, so a later read does not fetch it again.
            committed.Add(dirty[index].Name);
            dirty[index].MarkSupplied();
        }
    }
}
