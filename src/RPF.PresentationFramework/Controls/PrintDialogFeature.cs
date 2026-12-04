// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Controls;

/// <summary>
/// A setting of a printer the properties page of the print dialog offers, such as the paper size, with the options the printer supports.
/// The options come from what the printer reports: on Linux and macOS, the <c>printer-*-supported</c> attributes of IPP.
/// </summary>
/// <param name="name">The name of the setting, which names its control.</param>
/// <param name="title">The text shown for the setting.</param>
/// <param name="labels">The texts of the options.</param>
/// <param name="selected">The index of the option the print ticket has; negative when none.</param>
/// <param name="apply">Writes an option into a print ticket.</param>
internal sealed class PrintDialogFeature(string name, string title, string[] labels, int selected, Action<PrintTicket, int> apply)
{
    /// <summary>Gets the name of the setting.</summary>
    internal string Name { get; } = name;

    /// <summary>Gets the text shown for the setting.</summary>
    internal string Title { get; } = title;

    /// <summary>Gets the texts of the options.</summary>
    internal string[] Labels { get; } = labels;

    /// <summary>Gets or sets the index of the chosen option; negative when the user has not chosen and the printer default applies.</summary>
    internal int Selected { get; set; } = selected;

    /// <summary>Writes the chosen option into a print ticket; does nothing while no option is chosen.</summary>
    /// <param name="ticket">The print ticket.</param>
    internal void Apply(PrintTicket ticket)
    {
        if (Selected < 0 || Selected >= Labels.Length)
        {
            return;
        }

        apply(ticket, Selected);
    }
}
