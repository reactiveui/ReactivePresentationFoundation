// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace RoutedCommandParitySample;

/// <summary>Provides an independently routed editor command target.</summary>
public partial class EditorPane : System.Windows.Controls.UserControl
{
    /// <summary>Suppresses dirty tracking during controlled state publication.</summary>
    private bool _publishing;

    /// <summary>Initializes a new instance of the <see cref="EditorPane"/> class.</summary>
    public EditorPane() => InitializeComponent();

    /// <summary>Occurs when editor eligibility changes.</summary>
    public event EventHandler? StateChanged;

    /// <summary>Gets whether the current value differs from the latest commit.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>Gets the editor text.</summary>
    public string Text => EditorText.Text;

    /// <summary>Gets how many Clear executions were handled locally.</summary>
    public int ClearExecutions { get; private set; }

    /// <summary>Loads a clean value.</summary>
    /// <param name="value">The value to load.</param>
    public void Load(string value)
    {
        Publish(value, dirty: false);
        ClearExecutions = 0;
    }

    /// <summary>Simulates user editing for deterministic host validation.</summary>
    /// <param name="value">The new text.</param>
    public void Edit(string value) => Publish(value, dirty: true);

    /// <summary>Marks the current value as committed.</summary>
    public void Commit()
    {
        IsDirty = false;
        UpdateState("Committed");
    }

    /// <summary>Promotes the current text while preserving dirty state.</summary>
    public void Promote()
    {
        Publish(EditorText.Text.ToUpperInvariant(), dirty: true);
        UpdateState("Promoted and dirty");
    }

    /// <summary>Returns focus to the editor for keyboard-gesture validation.</summary>
    /// <returns>Whether focus was accepted.</returns>
    public bool FocusEditor() => EditorText.Focus();

    /// <summary>Publishes a controlled editor value.</summary>
    /// <param name="value">The new value.</param>
    /// <param name="dirty">The new dirty state.</param>
    private void Publish(string value, bool dirty)
    {
        _publishing = true;
        try
        {
            EditorText.Text = value;
        }
        finally
        {
            _publishing = false;
        }

        IsDirty = dirty;
        UpdateState(dirty ? "Dirty" : "Clean");
    }

    /// <summary>Marks ordinary text changes dirty.</summary>
    /// <param name="sender">The editor.</param>
    /// <param name="args">The text event.</param>
    private void OnEditorTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs args)
    {
        if (_publishing)
        {
            return;
        }

        IsDirty = true;
        UpdateState("Dirty");
    }

    /// <summary>Enables Clear only while the editor contains text.</summary>
    /// <param name="sender">The editor route node.</param>
    /// <param name="args">The eligibility state.</param>
    private void OnCanClear(object sender, CanExecuteRoutedEventArgs args) => args.CanExecute = EditorText.Text.Length != 0;

    /// <summary>Handles Clear at the nearest nested UserControl.</summary>
    /// <param name="sender">The editor route node.</param>
    /// <param name="args">The execution state.</param>
    private void OnClear(object sender, ExecutedRoutedEventArgs args)
    {
        ClearExecutions++;
        Publish(string.Empty, dirty: true);
        UpdateState("Cleared locally");
    }

    /// <summary>Refreshes visible state and command eligibility.</summary>
    /// <param name="text">The state label.</param>
    private void UpdateState(string text)
    {
        EditorState.Text = $"{text} | length={EditorText.Text.Length} | local-clear={ClearExecutions}";
        StateChanged?.Invoke(this, EventArgs.Empty);
        CommandManager.InvalidateRequerySuggested();
    }
}
