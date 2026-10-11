// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace RoutedCommandParitySample;

/// <summary>Hosts one independent routed-command route and its deterministic receipt.</summary>
public partial class CommandWorkspace : System.Windows.Controls.UserControl
{
    /// <summary>The expected minimum number of preview queries in the deterministic scenario.</summary>
    private const int ExpectedPreviewQueries = 4;

    /// <summary>The expected number of preview executions in the deterministic scenario.</summary>
    private const int ExpectedPreviewExecutions = 3;

    /// <summary>Counts successful Save executions.</summary>
    private int _saveExecutions;

    /// <summary>Counts successful Promote executions.</summary>
    private int _promoteExecutions;

    /// <summary>Counts command queries observed during the preview route.</summary>
    private int _previewQueries;

    /// <summary>Counts command executions observed during the preview route.</summary>
    private int _previewExecutions;

    /// <summary>Tracks whether raw route observers were attached after construction.</summary>
    private bool _routeObserversAttached;

    /// <summary>Initializes a new instance of the <see cref="CommandWorkspace"/> class.</summary>
    public CommandWorkspace()
    {
        InitializeComponent();
        Toolbar.SetTarget(Editor);
        Editor.StateChanged += OnEditorStateChanged;
        var gesture = new ClearOnKeyGesture(Key.F11);
        var temporary = new InputBinding(WorkspaceCommands.Save, gesture);
        gesture.Binding = temporary;
        InputBindings.Add(new KeyBinding(WorkspaceCommands.Save, Key.F11, ModifierKeys.None));
        InputBindings.Add(temporary);
        var replacementIndex = InputBindings.Count;
        InputBindings.Add(new KeyBinding(WorkspaceCommands.Save, Key.F12, ModifierKeys.None));
        InputBindings.Add(new InputBinding(WorkspaceCommands.Save, new ReplaceOnF12Gesture(InputBindings, replacementIndex)));
        var contextGesture = new ClearOnKeyGesture(Key.F7);
        var contextBinding = new InputBinding(WorkspaceCommands.Save, contextGesture) { CommandTarget = Editor, CommandParameter = "shortcut-context" };
        contextGesture.Binding = contextBinding;
        InputBindings.Add(contextBinding);
        CommandBindings.Add(new CommandBinding(WorkspaceCommands.Context, OnContext));
    }

    /// <summary>Gets the most recent deterministic scenario receipt.</summary>
    public string LastReceipt { get; private set; } = "Not run";

    /// <summary>Clears its shortcut during a matching key event.</summary>
    /// <param name="key">The key that clears the shortcut.</param>
    private sealed class ClearOnKeyGesture(Key key) : InputGesture
    {
        /// <summary>Gets or sets the temporary binding.</summary>
        public InputBinding Binding { get; set; } = null!;

        /// <inheritdoc/>
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            if (inputEventArgs is not KeyEventArgs keyEvent || keyEvent.Key != key)
            {
                return false;
            }

            Binding.Command = null!;
            return true;
        }
    }

    /// <summary>Displays the retained shortcut parameter and command target.</summary>
    /// <param name="sender">The workspace receiving the command.</param>
    /// <param name="args">The command execution.</param>
    private void OnContext(object sender, ExecutedRoutedEventArgs args) =>
        WorkspaceStatus.Text = $"F7 parameter={args.Parameter} target={args.OriginalSource?.GetType().Name}";

    /// <summary>Replaces an earlier shortcut while F12 is being matched.</summary>
    /// <param name="bindings">The live input bindings.</param>
    /// <param name="index">The earlier shortcut index.</param>
    private sealed class ReplaceOnF12Gesture(InputBindingCollection bindings, int index) : InputGesture
    {
        /// <inheritdoc/>
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            if (inputEventArgs is KeyEventArgs { Key: Key.F12 })
            {
                bindings[index] = new KeyBinding(WorkspaceCommands.Promote, Key.F12, ModifierKeys.None);
            }

            return false;
        }
    }

    /// <summary>Configures this independently routed workspace.</summary>
    /// <param name="name">The visible workspace name.</param>
    /// <param name="initialValue">The initial clean editor value.</param>
    public void Configure(string name, string initialValue)
    {
        WorkspaceTitle.Text = name;
        Editor.Load(initialValue);
        History.Reset();
        Volatile.Write(ref _saveExecutions, 0);
        Volatile.Write(ref _promoteExecutions, 0);
        Volatile.Write(ref _previewQueries, 0);
        Volatile.Write(ref _previewExecutions, 0);
        LastReceipt = "Not run";
    }

    /// <summary>Returns focus to the nested editor so physical gestures start at the deepest route node.</summary>
    /// <returns>Whether the focus request succeeded.</returns>
    public bool FocusEditor() => Editor.FocusEditor();

    /// <summary>Runs nested routing, eligibility, execution, target, and isolation checks.</summary>
    /// <param name="scenarioName">A stable name included in the receipt.</param>
    /// <returns>Whether every routed-command check passed.</returns>
    public bool RunScenario(string scenarioName)
    {
        History.Reset();
        Volatile.Write(ref _saveExecutions, 0);
        Volatile.Write(ref _promoteExecutions, 0);
        Volatile.Write(ref _previewQueries, 0);
        Volatile.Write(ref _previewExecutions, 0);
        Editor.Load("draft");

        var initialSaveDenied = !WorkspaceCommands.Save.CanExecute("initial", Editor);
        Editor.Edit("portable commands");
        var editedSaveAllowed = WorkspaceCommands.Save.CanExecute("edited", Editor);
        var clearAllowed = WorkspaceCommands.Clear.CanExecute("clear-query", Editor);

        WorkspaceCommands.Save.Execute("scenario-save", Editor);

        var saveCommitted = ReadCount(ref _saveExecutions) == 1 && !Editor.IsDirty && Editor.Text == "portable commands";
        var promoteAllowed = WorkspaceCommands.Promote.CanExecute("promote-query", Editor);
        WorkspaceCommands.Promote.Execute("scenario-promote", Editor);

        var promoted = ReadCount(ref _promoteExecutions) == 1 && Editor.IsDirty && Editor.Text == "PORTABLE COMMANDS";
        WorkspaceCommands.Clear.Execute("scenario-clear", Editor);
        var clearStayedLocal = Editor.ClearExecutions == 1 && Editor.Text.Length == 0 &&
            ReadCount(ref _saveExecutions) == 1 && ReadCount(ref _promoteExecutions) == 1;
        var routeObserved = ReadCount(ref _previewQueries) >= ExpectedPreviewQueries &&
            ReadCount(ref _previewExecutions) == ExpectedPreviewExecutions;
        bool[] checks = [initialSaveDenied, editedSaveAllowed, clearAllowed, saveCommitted, promoteAllowed, promoted, clearStayedLocal, routeObserved];
        var pass = Array.TrueForAll(checks, static check => check);

        LastReceipt = string.Join(
            "; ",
            $"{scenarioName}={(pass ? "PASS" : "FAIL")}",
            $"initial-save-denied={initialSaveDenied}",
            $"edited-save-allowed={editedSaveAllowed}",
            $"save-count={ReadCount(ref _saveExecutions)}",
            $"promote-count={ReadCount(ref _promoteExecutions)}",
            $"local-clear-count={Editor.ClearExecutions}",
            $"preview-queries={ReadCount(ref _previewQueries)}",
            $"preview-executions={ReadCount(ref _previewExecutions)}",
            $"final-text-length={Editor.Text.Length}");
        History.Record(LastReceipt);
        return pass;
    }

    /// <summary>Reads a callback-owned counter without inviting constant-flow assumptions.</summary>
    /// <param name="value">The counter.</param>
    /// <returns>The current value.</returns>
    private static int ReadCount(ref int value) => Interlocked.CompareExchange(ref value, 0, 0);

    /// <summary>Reports Save eligibility from the nested editor state.</summary>
    /// <param name="sender">The workspace binding owner.</param>
    /// <param name="args">The routed eligibility state.</param>
    private void OnCanSave(object sender, CanExecuteRoutedEventArgs args) =>
        args.CanExecute = Editor.IsDirty && Editor.Text.Length != 0;

    /// <summary>Commits the nested editor through the ancestor command binding.</summary>
    /// <param name="sender">The workspace binding owner.</param>
    /// <param name="args">The routed execution state.</param>
    private void OnSave(object sender, ExecutedRoutedEventArgs args)
    {
        _ = Interlocked.Increment(ref _saveExecutions);
        History.Record($"Save parameter={args.Parameter} source={args.OriginalSource?.GetType().Name ?? "null"}");
        Editor.Commit();
    }

    /// <summary>Reports Promote eligibility from the nested editor state.</summary>
    /// <param name="sender">The workspace binding owner.</param>
    /// <param name="args">The routed eligibility state.</param>
    private void OnCanPromote(object sender, CanExecuteRoutedEventArgs args) =>
        args.CanExecute = Editor.Text.Length != 0;

    /// <summary>Promotes the nested editor through the ancestor command binding.</summary>
    /// <param name="sender">The workspace binding owner.</param>
    /// <param name="args">The routed execution state.</param>
    private void OnPromote(object sender, ExecutedRoutedEventArgs args)
    {
        _ = Interlocked.Increment(ref _promoteExecutions);
        History.Record($"Promote parameter={args.Parameter} source={args.OriginalSource?.GetType().Name ?? "null"}");
        Editor.Promote();
    }

    /// <summary>Records preview eligibility without claiming the command.</summary>
    /// <param name="sender">The preview route node.</param>
    /// <param name="args">The routed eligibility state.</param>
    private void OnPreviewCanExecuteObserved(object sender, CanExecuteRoutedEventArgs args)
    {
        _ = Interlocked.Increment(ref _previewQueries);
    }

    /// <summary>Records preview execution without claiming the command.</summary>
    /// <param name="sender">The preview route node.</param>
    /// <param name="args">The routed execution state.</param>
    private void OnPreviewExecutedObserved(object sender, ExecutedRoutedEventArgs args)
    {
        _ = Interlocked.Increment(ref _previewExecutions);
    }

    /// <summary>Attaches route observers only after the control is fully constructed.</summary>
    /// <param name="sender">The loaded workspace.</param>
    /// <param name="args">The routed event data.</param>
    private void OnWorkspaceLoaded(object sender, System.Windows.RoutedEventArgs args)
    {
        if (_routeObserversAttached)
        {
            return;
        }

        _routeObserversAttached = true;
        CommandManager.AddPreviewCanExecuteHandler(this, OnPreviewCanExecuteObserved);
        CommandManager.AddPreviewExecutedHandler(this, OnPreviewExecutedObserved);
    }

    /// <summary>Records eligibility changes caused by nested edits.</summary>
    /// <param name="sender">The editor.</param>
    /// <param name="args">The event data.</param>
    private void OnEditorStateChanged(object? sender, EventArgs args) =>
        WorkspaceStatus.Text = $"Save={WorkspaceCommands.Save.CanExecute(null, Editor)} | " +
            $"Promote={WorkspaceCommands.Promote.CanExecute(null, Editor)} | " +
            $"Clear={WorkspaceCommands.Clear.CanExecute(null, Editor)}";
}
