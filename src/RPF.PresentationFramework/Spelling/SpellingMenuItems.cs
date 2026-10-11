// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace RPF.Presentation.Spelling;

/// <summary>Builds the items of the default context menu of a text control that offer the correction of a misspelled word.</summary>
internal static class SpellingMenuItems
{
    /// <summary>The text of the item that shows when there are no suggestions.</summary>
    internal const string NoSuggestionsHeader = "(no spelling suggestions)";

    /// <summary>The text of the item that ignores a word.</summary>
    internal const string IgnoreAllHeader = "_Ignore All";

    /// <summary>Adds the suggestions, the item that ignores the word, and a separator to a menu when the selection start of the control is in a misspelled word.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="scope">The text control, which is the target of the commands of the items.</param>
    internal static void AddTo(ContextMenu menu, UIElement scope)
    {
        if (scope is not TextBoxBase { SpellSession: not null } box || box.GetSpellingErrorAtSelection() is not { } error)
        {
            return;
        }

        var addedSuggestion = false;
        foreach (var suggestion in error.Suggestions)
        {
            _ = menu.Items.Add(new MenuItem
            {
                Header = new TextBlock { FontWeight = FontWeights.Bold, Text = suggestion },
                Command = EditingCommands.CorrectSpellingError,
                CommandParameter = suggestion,
                CommandTarget = scope,
            });
            addedSuggestion = true;
        }

        if (!addedSuggestion)
        {
            _ = menu.Items.Add(new MenuItem { Header = NoSuggestionsHeader, IsEnabled = false });
        }

        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(new MenuItem { Header = IgnoreAllHeader, Command = EditingCommands.IgnoreSpellingError, CommandTarget = scope });
        _ = menu.Items.Add(new Separator());
    }
}
