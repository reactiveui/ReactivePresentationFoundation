// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/InkCanvas.cs.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Class level defaults and the clipboard, delete, select-all and deselect commands of <see cref="InkCanvas"/>.</summary>
public partial class InkCanvas
{
    /// <summary>The command that clears the selection.</summary>
    internal static readonly RoutedCommand DeselectCommand = new("Deselect", typeof(InkCanvas));

    /// <summary>The minimum width applied while the width is automatic.</summary>
    private const double AutomaticMinWidth = 350;

    /// <summary>The minimum height applied while the height is automatic.</summary>
    private const double AutomaticMinHeight = 250;

    /// <summary>Overrides the metadata of inherited properties and creates the default style.</summary>
    private static void OverrideInheritedMetadata()
    {
        var ownerType = typeof(InkCanvas);
        ClipToBoundsProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
        FocusVisualStyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata((object?)null));
    }

    /// <summary>Creates the sealed default style: window background, no feedback and minimum sizes while the size is automatic.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        Style style = new(typeof(InkCanvas));
        style.Setters.Add(new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Stylus.IsTapFeedbackEnabledProperty, false));
        style.Setters.Add(new Setter(Stylus.IsTouchFeedbackEnabledProperty, false));
        style.Triggers.Add(CreateMinimumTrigger(WidthProperty, MinWidthProperty, AutomaticMinWidth));
        style.Triggers.Add(CreateMinimumTrigger(HeightProperty, MinHeightProperty, AutomaticMinHeight));
        style.Seal();
        return style;
    }

    /// <summary>Creates a trigger that applies a minimum while the size is automatic.</summary>
    /// <param name="sizeProperty">The width or height property.</param>
    /// <param name="minimumProperty">The matching minimum property.</param>
    /// <param name="minimum">The minimum to apply.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateMinimumTrigger(DependencyProperty sizeProperty, DependencyProperty minimumProperty, double minimum)
    {
        Trigger trigger = new() { Property = sizeProperty, Value = double.NaN };
        trigger.Setters.Add(new Setter(minimumProperty, minimum));
        return trigger;
    }

    /// <summary>Registers the class command bindings and their shortcuts.</summary>
    private static void RegisterCommands()
    {
        Register(ApplicationCommands.Cut, Key.Delete, ModifierKeys.Shift);
        Register(ApplicationCommands.Copy, Key.Insert, ModifierKeys.Control);
        Register(ApplicationCommands.Paste, Key.Insert, ModifierKeys.Shift);
        Register(ApplicationCommands.Delete, Key.None, ModifierKeys.None);
        Register(ApplicationCommands.SelectAll, Key.A, ModifierKeys.Control);
        Register(DeselectCommand, Key.Escape, ModifierKeys.None);
    }

    /// <summary>Registers one command binding and, when a key is given, its shortcut.</summary>
    /// <param name="command">The command.</param>
    /// <param name="key">The shortcut key, or none.</param>
    /// <param name="modifiers">The shortcut modifiers.</param>
    private static void Register(RoutedCommand command, Key key, ModifierKeys modifiers)
    {
        CommandManager.RegisterClassCommandBinding(typeof(InkCanvas), new(command, OnCommandExecuted, OnQueryCommandEnabled));
        if (key == Key.None)
        {
            return;
        }

        CommandManager.RegisterClassInputBinding(typeof(InkCanvas), new KeyBinding(command, key, modifiers));
    }

    /// <summary>Runs a command on the canvas when it is enabled and not collecting input.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The command data.</param>
    private static void OnCommandExecuted(object sender, ExecutedRoutedEventArgs args)
    {
        var canvas = (InkCanvas)sender;
        if (!canvas.IsEnabled || canvas._session is not null)
        {
            return;
        }

        var command = args.Command;
        if (command == ApplicationCommands.Delete)
        {
            canvas.DeleteSelection();
        }
        else if (command == ApplicationCommands.Cut)
        {
            canvas.CutSelection();
        }
        else if (command == ApplicationCommands.Copy)
        {
            canvas.CopySelection();
        }
        else if (command == ApplicationCommands.SelectAll)
        {
            canvas.SelectAllContent();
        }
        else if (command == ApplicationCommands.Paste)
        {
            canvas.Paste();
        }
        else if (command == DeselectCommand)
        {
            _ = canvas.ClearSelectionRaiseSelectionChanging();
        }
    }

    /// <summary>Evaluates whether a command can run on the canvas.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="args">The command data.</param>
    private static void OnQueryCommandEnabled(object sender, CanExecuteRoutedEventArgs args)
    {
        var canvas = (InkCanvas)sender;
        var command = args.Command;
        args.CanExecute = canvas.IsEnabled && canvas._session is null && canvas.CanRun(command);
        args.Handled |= command == ApplicationCommands.Cut || command == ApplicationCommands.Copy || command == ApplicationCommands.Paste;
    }

    /// <summary>Determines whether the canvas state allows a command.</summary>
    /// <param name="command">The command.</param>
    /// <returns>True when the command has something to act on.</returns>
    private bool CanRun(ICommand command)
    {
        if (command == ApplicationCommands.Paste)
        {
            return CanPaste();
        }

        return command == ApplicationCommands.SelectAll
            ? ActiveEditingMode == InkCanvasEditingMode.Select && (Strokes.Count > 0 || Children.Count > 0)
            : _selectedStrokes.Count > 0 || _selectedElements.Count > 0;
    }

    /// <summary>Selects all strokes and children in select mode.</summary>
    private void SelectAllContent()
    {
        if (ActiveEditingMode != InkCanvasEditingMode.Select)
        {
            return;
        }

        List<UIElement> children = [];
        foreach (UIElement child in _innerCanvas.InternalChildren)
        {
            children.Add(child);
        }

        Select(Strokes, children);
    }

    /// <summary>Clears the selection, raising the changing event, and reports whether nothing stays selected.</summary>
    /// <returns>True when nothing is selected afterwards.</returns>
    private bool ClearSelectionRaiseSelectionChanging()
    {
        if (_selectedStrokes.Count == 0 && _selectedElements.Count == 0)
        {
            return true;
        }

        ChangeSelection([], []);
        return _selectedStrokes.Count == 0 && _selectedElements.Count == 0;
    }
}
