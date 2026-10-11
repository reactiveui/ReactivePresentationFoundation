// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OperationsDashboard.App;

/// <summary>Demonstrates routed plain text drag and drop with keyboard alternatives.</summary>
public sealed class DragDropWindow : Window
{
    /// <summary>The InstructionGap layout dimension.</summary>
    private const double InstructionGap = 16;

    /// <summary>The TrayPadding layout dimension.</summary>
    private const double TrayPadding = 14;

    /// <summary>The WindowWidth layout dimension.</summary>
    private const double WindowWidth = 760;

    /// <summary>The ActionPadding layout dimension.</summary>
    private const double ActionPadding = 10;

    /// <summary>The ActionGap layout dimension.</summary>
    private const double ActionGap = 8;

    /// <summary>The HeadingFontSize layout dimension.</summary>
    private const double HeadingFontSize = 24;

    /// <summary>The SmallGap layout dimension.</summary>
    private const double SmallGap = 5;

    /// <summary>The WorkspaceMargin layout dimension.</summary>
    private const double WorkspaceMargin = 20;

    /// <summary>The TrayOutline layout dimension.</summary>
    private const double TrayOutline = 2;

    /// <summary>The WindowHeight layout dimension.</summary>
    private const double WindowHeight = 510;

    /// <summary>The work order available for transfer.</summary>
    private readonly TextBlock _sourceText = new() { Text = DragDropWorkspace.InitialText, TextWrapping = TextWrapping.Wrap };

    /// <summary>The receiving tray text.</summary>
    private readonly TextBlock _targetText = new() { Text = "Drop plain text here", TextWrapping = TextWrapping.Wrap };

    /// <summary>The visible and accessible transfer result.</summary>
    private readonly TextBlock _status = new() { Text = "Ready. Drag the work order to the receiving tray.", TextWrapping = TextWrapping.Wrap };

    /// <summary>The optional test callback replacing the operating-system drag loop.</summary>
    private readonly Func<DependencyObject, IDataObject, DragDropEffects>? _transfer;

    /// <summary>The armed gesture's initial pointer position.</summary>
    private Point? _dragOrigin;

    /// <summary>The source generation, including resets to identical text.</summary>
    private long _sourceVersion;

    /// <summary>Whether a transfer is running its nested event loop.</summary>
    private bool _dragInProgress;

    /// <summary>Initializes a new instance of the <see cref="DragDropWindow"/> class.</summary>
    public DragDropWindow()
        : this(null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DragDropWindow"/> class.</summary>
    /// <param name="transfer">The optional test callback replacing the operating-system drag loop.</param>
    internal DragDropWindow(Func<DependencyObject, IDataObject, DragDropEffects>? transfer)
    {
        _transfer = transfer;
        Title = "Nexus Operations · drag and drop";
        Width = WindowWidth;
        Height = WindowHeight;
        Background = Brushes.WhiteSmoke;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new(WorkspaceMargin) };
        _ = panel.Children.Add(new TextBlock { Text = "Transfer a work order", FontSize = HeadingFontSize });
        _ = panel.Children.Add(new TextBlock
        {
            Text = "Drag the source card to move its text. Hold Ctrl to copy. The tray also accepts plain text from other applications. Use the buttons for keyboard access.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new(0, ActionPadding, 0, InstructionGap),
        });
        _ = panel.Children.Add(new TextBlock { Text = "Source work order" });
        var source = CreateTray("DragSource", "Source work order; drag to transfer", _sourceText);
        source.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (_dragInProgress || string.IsNullOrEmpty(_sourceText.Text) || !source.CaptureMouse() || !source.IsMouseCaptured)
            {
                return;
            }

            _dragOrigin = e.GetPosition(source);
        };
        PreviewMouseMove += (_, e) => StartDrag(source, e);
        PreviewMouseLeftButtonUp += (_, _) => EndGesture(source);
        source.LostMouseCapture += (_, _) => _dragOrigin = null;
        Deactivated += (_, _) => EndGesture(source);
        Closed += (_, _) => EndGesture(source);
        _ = panel.Children.Add(source);
        _ = panel.Children.Add(new TextBlock { Text = "Receiving tray" });
        var target = CreateTray("DropTarget", "Receiving tray for plain text", _targetText);
        target.AllowDrop = true;
        target.DragEnter += PreviewTransfer;
        target.DragOver += PreviewTransfer;
        target.Drop += ReceiveDrop;
        _ = panel.Children.Add(target);
        var actions = new WrapPanel();
        AddAction(actions, "Copy to tray", () => TransferFromKeyboard(DragDropEffects.Copy));
        AddAction(actions, "Move to tray", () => TransferFromKeyboard(DragDropEffects.Move));
        AddAction(actions, "Clear tray", () =>
        {
            _targetText.Text = "Drop plain text here";
            _status.Text = "Receiving tray cleared.";
        });
        AddAction(actions, "Reset source", () =>
        {
            SetSource(DragDropWorkspace.InitialText);
            _status.Text = "Source work order restored.";
        });
        _ = panel.Children.Add(actions);
        _status.Name = "DragDropStatus";
        _status.Margin = new(0, TrayPadding, 0, 0);
        AutomationProperties.SetLiveSetting(_status, AutomationLiveSetting.Polite);
        _ = panel.Children.Add(_status);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    /// <summary>Runs a transfer while protecting source mutations and rejecting nested transfers.</summary>
    /// <param name="transfer">The operating-system transfer or deterministic test callback.</param>
    internal void ExecuteDrag(Func<IDataObject, DragDropEffects> transfer)
    {
        if (_dragInProgress || string.IsNullOrEmpty(_sourceText.Text))
        {
            return;
        }

        var version = _sourceVersion;
        var data = new DataObject(DataFormats.UnicodeText, _sourceText.Text);
        _dragInProgress = true;
        try
        {
            var result = transfer(data);
            if (result == DragDropEffects.Move && version == _sourceVersion)
            {
                SetSource(string.Empty);
            }

            _status.Text = result == DragDropEffects.None ? "Transfer cancelled; source retained." : $"Transfer completed: {result}.";
        }
        finally
        {
            _dragInProgress = false;
        }
    }

    /// <summary>Creates a source or receiving tray with an accessible label.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="accessibleName">The tray's accessible label.</param>
    /// <param name="text">The visible tray content.</param>
    /// <returns>The tray border.</returns>
    private static Border CreateTray(string name, string accessibleName, TextBlock text)
    {
        var border = new Border
        {
            Name = name, Child = text, Background = Brushes.White,
            BorderBrush = Brushes.SteelBlue, BorderThickness = new(TrayOutline),
            Padding = new(TrayPadding), Margin = new(0, SmallGap, 0, TrayPadding),
        };
        AutomationProperties.SetName(border, accessibleName);
        return border;
    }

    /// <summary>Adds a keyboard-accessible transfer action.</summary>
    /// <param name="panel">The action container.</param>
    /// <param name="title">The button label.</param>
    /// <param name="action">The action invoked by the button.</param>
    private static void AddAction(Panel panel, string title, Action action)
    {
        var button = new Button { Content = title, Padding = new(ActionPadding, SmallGap, ActionPadding, SmallGap), Margin = new(0, 0, ActionGap, ActionGap) };
        AutomationProperties.SetName(button, title);
        button.Click += (_, _) => action();
        _ = panel.Children.Add(button);
    }

    /// <summary>Chooses an effect using the payload, modifiers and source restrictions.</summary>
    /// <param name="e">The routed drag event.</param>
    /// <returns>The permitted transfer effect.</returns>
    private static DragDropEffects GetEffect(DragEventArgs e) => DragDropWorkspace.ChooseEffect(
        e.Data.GetDataPresent(DataFormats.UnicodeText) && e.Data.GetData(DataFormats.UnicodeText) is string { Length: > 0 },
        e.AllowedEffects,
        (e.KeyStates & DragDropKeyStates.ControlKey) != 0);

    /// <summary>Negotiates feedback for a potential plain text transfer.</summary>
    /// <param name="sender">The receiving tray.</param>
    /// <param name="e">The routed drag event.</param>
    private static void PreviewTransfer(object sender, DragEventArgs e)
    {
        e.Effects = GetEffect(e);
        e.Handled = true;
    }

    /// <summary>Starts a transfer after the captured pointer crosses the system threshold.</summary>
    /// <param name="source">The source tray.</param>
    /// <param name="e">The routed pointer motion.</param>
    private void StartDrag(Border source, MouseEventArgs e)
    {
        if (_dragInProgress)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndGesture(source);
            return;
        }

        if (_dragOrigin is not { } origin || string.IsNullOrEmpty(_sourceText.Text))
        {
            return;
        }

        var current = e.GetPosition(source);
        if (Math.Abs(current.X - origin.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - origin.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        EndGesture(source);
        ExecuteDrag(data => _transfer is null ? DragDrop.DoDragDrop(source, data, DragDropEffects.Copy | DragDropEffects.Move) : _transfer(source, data));
    }

    /// <summary>Disarms a gesture and releases its capture.</summary>
    /// <param name="source">The source tray.</param>
    private void EndGesture(Border source)
    {
        _dragOrigin = null;
        if (!source.IsMouseCaptured)
        {
            return;
        }

        source.ReleaseMouseCapture();
    }

    /// <summary>Receives a supported text payload.</summary>
    /// <param name="sender">The receiving tray.</param>
    /// <param name="e">The routed drop event.</param>
    private void ReceiveDrop(object sender, DragEventArgs e)
    {
        var effect = GetEffect(e);
        if (effect != DragDropEffects.None && e.Data.GetData(DataFormats.UnicodeText) is string text)
        {
            _targetText.Text = text;
            _status.Text = $"Received text: {effect}.";
        }
        else
        {
            effect = DragDropEffects.None;
            _status.Text = "Only nonempty plain text can be received.";
        }

        e.Effects = effect;
        e.Handled = true;
    }

    /// <summary>Transfers the work order through a keyboard-accessible action.</summary>
    /// <param name="effect">Whether the action copies or moves the work order.</param>
    private void TransferFromKeyboard(DragDropEffects effect)
    {
        if (string.IsNullOrEmpty(_sourceText.Text))
        {
            _status.Text = "Source is empty. Reset the source to transfer again.";
            return;
        }

        _targetText.Text = _sourceText.Text;
        if (effect == DragDropEffects.Move)
        {
            SetSource(string.Empty);
        }

        _status.Text = $"Keyboard transfer completed: {effect}.";
    }

    /// <summary>Updates the source and advances its generation even for identical text.</summary>
    /// <param name="text">The new source text.</param>
    private void SetSource(string text)
    {
        _sourceVersion++;
        _sourceText.Text = text;
    }
}
